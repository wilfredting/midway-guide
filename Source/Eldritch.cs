using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
// Visible drawbacks belong to individual offers. A rejected offer never changes the run.
public class Drawback {
 public string Stat;public int Amount;public bool Percent;
 // Pure Eldritch rolls, ordered by the chart at 22:08 in thewondercow's
 // Midway analysis. This is a relative order, not a purchase score.
 static readonly string[] mostHarmfulFirst={
    "All stats","Strength","Spell amplification","Movement speed","Max health","Item cost",
    "Attack speed","Agility","Intelligence","Attack damage","Max mana"
 };
 internal int HarmRank {get{return Array.IndexOf(mostHarmfulFirst,Stat)+1;}}
 public string Label {get{return (Stat=="Item cost"?"+":"−")+Amount+(Percent?"%":"")+" "+Stat;}}
 static readonly Dictionary<string,string> names=new Dictionary<string,string>{
   {"movementspeed","Movement speed"},{"movespeed","Movement speed"},{"attackspeed","Attack speed"},
   {"damage","Attack damage"},{"attackdamage","Attack damage"},{"baseattackdamage","Attack damage"},
   {"spellamplification","Spell amplification"},{"spellamp","Spell amplification"},
   {"health","Max health"},{"maxhealth","Max health"},{"mana","Max mana"},{"maxmana","Max mana"},
   {"itemcost","Item cost"},{"shopitemcost","Item cost"},{"itemgoldcost","Item cost"},{"strength","Strength"},
   {"agility","Agility"},{"intelligence","Intelligence"},{"intelucence","Intelligence"},{"intellect","Intelligence"},{"allstats","All stats"}
 };
 public static Drawback Parse(string line){
   string value=line.Trim().ToLowerInvariant().Replace('−','-').Replace('–','-').TrimEnd('.','!');
   value=Regex.Replace(value,@"^eldritch\s*[:\-]?\s*","");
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
 // These are recommendation weights, not win probabilities. A loss matters more if the
 // current build depends on the affected stat, or if there are many shops left to visit.
 public double Cost(Run r){
   var plan=new BuildPlan(r);
   bool attacks=plan.Direction==BuildPlan.Attack||!plan.Casting&&(Coach.Carry(r.Hero)||r.Hero.EndsWith("_kunkka")||r.Hero.EndsWith("_axe"));
   bool spells=plan.Casting||!attacks||r.Owned.Any(i=>i.Contains("kaya")||i.Contains("octarine"));
   double weight;
   switch(Stat){
     case "Movement speed":weight=Percent?.014:.0028;break;
     case "Attack speed":weight=(attacks?.014:.005)*(Percent?1:.55);break;
     case "Attack damage":weight=(attacks?.013:.004)*(Percent?1:.6);break;
     case "Spell amplification":weight=spells?.016:.005;break;
     case "Max health":weight=(Percent?.014:.00055)*(r.Lives==0?1.6:1);break;
     case "Max mana":weight=r.Relics.Contains("berserkers_blood")?0:(Percent?.009:.0004)*(spells?1.35:1);break;
     case "Item cost":weight=.004+.0011*Math.Max(0,13-r.Stage);break;
     case "All stats":weight=.028;break;
     case "Intelligence":weight=spells?.012:.007;break;
     case "Strength":weight=Coach.Front(r.Hero)||r.Lives==0?.014:.009;break;
     default:weight=attacks?.012:.006;break;
   }
   string affected=Stat=="Max mana"?"mana":Stat=="Max health"?"health":
      Stat=="Spell amplification"?"spell amp":Stat=="All stats"?"attributes":
      Stat=="Strength"||Stat=="Intelligence"||Stat=="Agility"?Stat:Stat.ToLowerInvariant();
   if(SouvenirItems.Values(r,affected))weight*=1.5;
   return Math.Min(.40,weight*Amount);
 }
 public static List<Pick> Rank(IEnumerable<Pick> options,Dictionary<string,Readout> slots,List<Readout> labels,Run r,Func<int,int> z,bool door){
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
     // In the text-only shop and augment picker an ability or equipped
     // souvenir upgrade carries a positive effect of its own. Preserve
     // that rating while still showing the player the drawback.
     bool mixed=!door&&(Coach.AugmentSkill(p.Id,r.Hero)!=null||
       r.Relics.Any(s=>p.Id.StartsWith("relic_"+s+"_"))||
       (p.Id=="item_active_bonus"||p.Id=="item_extra_charge")&&r.Owned.Any(id=>SocketRules.Supports(p.Id,id)));
     Drawback loss;
     if(penalties.TryGetValue(p.Id,out loss)){
       if(!mixed)p.Score-=loss.Cost(r);
       string reason=DB.Name(r.Hero);
       if(DB.Links.ContainsKey(p.Id)){
          var skill=DB.Links[p.Id].LastOrDefault(DB.Skills[r.Hero].Contains);
          if(skill!=null)reason=DB.Name(skill);
       }
       p.Why=(mixed||p.Id.EndsWith("_souvenir_augment")?p.Why:reason)+" · "+loss.Label;
     }else if(badges.Contains(p.Id)){
       if(!mixed)p.Score-=.055;
       p.Why="Eldritch · check the drawback";
     }
     ranked.Add(p);
   }
   return ranked.OrderByDescending(p=>p.Score).ToList();
 }
}
}
