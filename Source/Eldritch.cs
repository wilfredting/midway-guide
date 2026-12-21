using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
// Visible drawbacks belong to individual offers. A rejected offer never changes the run.
public class Drawback {
 public string Stat;public int Amount;public bool Percent;
 public string Label {get{return (Stat=="Item cost"?"+":"−")+Amount+(Percent?"%":"")+" "+Stat;}}
 static readonly Dictionary<string,string> names=new Dictionary<string,string>{
   {"movementspeed","Movement speed"},{"movespeed","Movement speed"},{"attackspeed","Attack speed"},
   {"damage","Attack damage"},{"attackdamage","Attack damage"},{"baseattackdamage","Attack damage"},
   {"spellamplification","Spell amplification"},{"spellamp","Spell amplification"},
   {"health","Max health"},{"maxhealth","Max health"},{"mana","Max mana"},{"maxmana","Max mana"},
   {"itemcost","Item cost"},{"shopitemcost","Item cost"},{"itemgoldcost","Item cost"},{"strength","Strength"},
   {"agility","Agility"},{"intelligence","Intelligence"},{"intelucence","Intelligence"},{"intellect","Intelligence"},{"allstats","All stats"}
 };
 internal static bool PenaltyRow(string line){
   return Parse(line)!=null||line.TrimEnd().EndsWith(":")&&names.ContainsKey(DB.Key(line));
 }
 public static Drawback Parse(string line){
   string value=line.Trim().ToLowerInvariant().Replace('−','-').Replace('–','-').TrimEnd('.','!');
   value=Regex.Replace(value,@"^eldritch\s*[:\-]?\s*","");
   // Windows OCR can read the percent sign on a door prize as 0/0.
   if(value.StartsWith("lose "))value=Regex.Replace(value,@"(?<=\d)0/0(?=\s)","%");
   var m=Regex.Match(value,@"^lose\s+(?<n>\d{1,3})\s*(?<pct>%?)\s*(?<stat>[a-z ]+)$");
   if(!m.Success)m=Regex.Match(value,@"^(?<stat>[a-z ]+?)\s*:?\s*(?<sign>[-+])\s*(?<n>\d{1,3})\s*(?<pct>%?)$");
   if(!m.Success)m=Regex.Match(value,@"^(?<sign>[-+])\s*(?<n>\d{1,3})\s*(?<pct>%?)\s*(?<stat>[a-z ]+)$");
   if(!m.Success){
     var shop=Regex.Match(value,@"^shop items cost\s+(\d{1,2})\s*%\s+more gold$");
     if(!shop.Success)return null;
     return new Drawback{Stat="Item cost",Amount=int.Parse(shop.Groups[1].Value),Percent=true};
   }
   string stat;
   if(!names.TryGetValue(DB.Key(m.Groups["stat"].Value),out stat))return null;
   if((m.Groups["sign"].Value=="+")!=(stat=="Item cost"))return null;
   return new Drawback{Stat=stat,Amount=int.Parse(m.Groups["n"].Value),Percent=m.Groups["pct"].Value=="%"};
 }
 // thewondercow, https://www.youtube.com/watch?v=VjzXnWd2TuE&t=1318s
 // Magnitudes in percentage points per item across heroes. The chart
 // at 22:00 groups by stat, with no multiplier for the printed amount.
 internal const double FullAverage=.85,PairedEstimate=.01;
 static readonly Dictionary<string,double> fullPoints=new Dictionary<string,double>{
    {"All stats",1.86},{"Strength",1.26},{"Spell amplification",1.12},
    {"Movement speed",1.08},{"Max health",.93},{"Item cost",.86},
    // Approximate centers of the five unlabeled dots on the same axis.
    {"Attack speed",.82},{"Agility",.49},{"Intelligence",.43},{"Attack damage",.38},{"Max mana",.19}
 };
 internal static Drawback Read(IEnumerable<Readout> lines){
    var losses=lines.Select(l=>Parse(l.Text)).Where(d=>d!=null)
       .GroupBy(d=>new{d.Stat,d.Amount,d.Percent}).Take(2).ToArray();
    return losses.Length==1?losses[0].First():null;
 }
 internal double Points(Run run,bool paired){
    if(Amount==0||Stat=="Max mana"&&run.Relics.Contains("berserkers_blood"))return 0;
    if(paired)return PairedEstimate;
    return fullPoints[Stat];
 }
 // These bands only control the badge. Scoring uses the unrounded estimate.
 internal string Harm(Run run,bool paired){
    double points=Points(run,paired);
    return points==0?"NONE":paired?"≈0":points<FullAverage?"LOW":points<1?"MED":points<1.5?"HIGH":"SEVERE";
 }
 // The guide treats the paired estimate as negligible, as advised at 21:40.
 // Only a penalty without a positive augment gets a score deduction.
 public double Cost(Run run){return Points(run,false)/100;}
 public static List<Pick> Rank(IEnumerable<Pick> options,Dictionary<string,Readout> slots,List<Readout> labels,Run r,Func<int,int> z,bool door,ICollection<Pick> bonuses=null){
   var penalties=new Dictionary<string,Drawback>();
   var badges=new HashSet<string>();
   foreach(var l in labels){
     var loss=Parse(l.Text);
     bool badge=Regex.IsMatch(l.Text,@"^(?:(?:rare|common|uncommon|legendary)\s+)?eldritch(?:\s+(?:rare|common|uncommon|legendary))?$",RegexOptions.IgnoreCase);
     if(loss==null&&!badge)continue;
     var near=slots.Select(s=>new {id=s.Key,x=Math.Abs(s.Value.X-l.X),dy=l.Y-s.Value.Y})
       .Where(s=>s.x<z(door?122:106)&&s.dy>=z(door?130:-60)&&s.dy<=z(door?398:230))
       .OrderBy(s=>s.x+Math.Abs(s.dy)*.22).ToArray();
     if(near.Length==0)continue;
     if(near.Length>1&&Math.Abs(near[0].x-near[1].x)<z(18)&&Math.Abs(near[0].dy-near[1].dy)<z(36))continue;
     if(badge)badges.Add(near[0].id);else penalties[near[0].id]=loss;
   }
   var ranked=new List<Pick>();
   foreach(var option in options.Where(p=>slots.ContainsKey(p.Id))){
     var p=new Pick(option.Id,option.Score,option.Why){Goal=option.Goal,Source=option.Source};
     // The picker and text-only shop already identify positive augments,
     // including innates with no leveled skill or common name prefix.
     bool mixed=bonuses!=null&&bonuses.Contains(option);
     Drawback loss;
     if(penalties.TryGetValue(p.Id,out loss)){
       // Door-prize costs use the same stat table as a proxy. The video
       // does not report separate estimates for those offers.
       if(!mixed)p.Score-=loss.Cost(r);
       string reason=DB.Name(r.Hero);
       if(DB.Links.ContainsKey(p.Id)){
          var skill=DB.Links[p.Id].LastOrDefault(DB.Skills[r.Hero].Contains);
          if(skill!=null)reason=DB.Name(skill);
       }
       p.Why=(mixed||p.Id.EndsWith("_souvenir_augment")?p.Why:reason)+" · "+loss.Label;
     }else if(badges.Contains(p.Id)){
       if(!mixed)p.Score-=FullAverage/100;
       p.Why="Eldritch · check the drawback";
     }
     ranked.Add(p);
   }
   return ranked.OrderByDescending(p=>p.Score).ToList();
 }
}
}
