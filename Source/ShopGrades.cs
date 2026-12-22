using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Vision {
 internal sealed class AugmentCard {
    internal Rectangle Box;
    internal bool Standalone,PairedPenalty;
    internal List<Readout> Lines;
    internal string Rarity;
    // Keep the red strip tied to its benefit when grading it separately.
    internal IEnumerable<AugmentCard> GradeRows(){
       if(Rarity=="eldritch"){
          // A pure penalty has the full end of the rarity strip available.
          var space=new Rectangle(Box.Right-3*Box.Height,Box.Top,3*Box.Height,Box.Height);
          yield return new AugmentCard{Box=space,Rarity=Rarity,Standalone=Standalone,Lines=Lines};
          yield break;
       }
       var red=Lines.Where(t=>t.Y>Box.Top+Box.Height/2&&Drawback.PenaltyRow(t.Text)).ToList();
       if(red.Count==0){yield return this;yield break;}
       yield return new AugmentCard{Box=Box,Rarity=Rarity,Standalone=Standalone,Lines=Lines.Except(red).ToList()};
       // Stay to the left of the curse icon and clear of the printed amount.
       int right=Box.Right-Box.Height*3/2;
       int left=Math.Max(right-3*Box.Height,red.Max(t=>t.Box.Right)+Box.Height/5);
       int top=red[0].Y-Box.Height/2;
       if(top>=Box.Bottom&&right-left>=Box.Height)
          yield return new AugmentCard{Box=new Rectangle(left,top,right-left,Box.Height),Rarity="eldritch",PairedPenalty=true,Lines=red};
    }
 }
 static readonly string[] GradesByRarity={"common","uncommon","rare","legendary","eldritch"};
 internal static bool IsRarity(string text){return GradesByRarity.Contains(DB.Key(text));}
 // The unsocketed augment tooltip follows the HUD tray, independently
 // of the shop. Its rarity and penalty belong only to this inspection.
 static AugmentCard ReadSocketHover(List<Readout> lines,int w,int h,Func<int,int> z){
    var title=lines.FirstOrDefault(t=>t.X>w/2+z(240)&&t.Y>h-z(330)&&DB.Key(t.Text)=="clicktosocket");
    if(title==null)return null;
    var band=lines.FirstOrDefault(t=>Math.Abs(t.X-title.X)<z(24)&&t.Y>title.Y+z(42)&&
       t.Y<title.Y+z(155)&&IsRarity(t.Text));
    if(band==null)return null;
    var block=lines.Where(t=>Math.Abs(t.X-band.X)<z(146)&&t.Y>title.Y+z(10)&&
       (t.Y<=band.Y+z(7)||t.Y<=band.Y+z(38)&&Drawback.PenaltyRow(t.Text))).ToList();
    var box=new Rectangle(band.X+z(104),band.Y-z(10),z(29),z(20));
    if(box.Right>w||box.Bottom>h)return null;
    return new AugmentCard{Box=box,Lines=block,Rarity=DB.Key(band.Text)};
 }
 static string Rarity(List<Readout> details){
    return details.Select(l=>DB.Key(l.Text)).FirstOrDefault(GradesByRarity.Contains);
 }
 static string GenericAugment(List<Readout> details){
    return SocketRules.Generic(string.Concat(details.Select(l=>DB.Key(l.Text))));
 }
 // The same ability can introduce several different rolls.
 // Match the complete printed effect, including modifiers split over rows.
 internal static bool IsAugmentTarget(AugmentCard card,RunPlan plan){
    if(card.Rarity=="eldritch")return false;
    string generic=GenericAugment(card.Lines);
    if(generic!=null)return plan.AugmentTargets.Contains(generic);
    var labels=card.Lines.OrderBy(t=>t.Y).Where(t=>Drawback.Parse(t.Text)==null)
       .Select(t=>DB.Key(t.Text.Split(':','+','−','-')[0]))
       .Where(k=>k.Any(char.IsLetter)&&!GradesByRarity.Contains(k))
       .Select(k=>k=="levels"?"level":k).ToArray();
    string full=string.Concat(labels);
    return plan.AugmentTargets.Any(id=>{
       string name=DB.Key(Coach.AugName(id,plan.Hero));
       return name==full||labels.Contains(name);
    });
 }
 static bool WorthPremium(Coach coach,List<Readout> details,string rarity){
    // A tolerable penalty never justifies paying extra.
    if(rarity==null||rarity=="eldritch")return false;
    var grade=Grade(coach,new AugmentCard{Lines=details,Rarity=rarity});
    return grade=="S"||grade=="A"||grade=="B";
 }
 // Compare the final quote with list price even if the UI also shows
 // a sale. Allow for small shop-wide increases on otherwise clean gear.
 static bool Surcharge(string id,int price){
    int list=DB.Cost(id);
    return list>0&&price-list>Math.Min(100,list/20);
 }
 // Innate modifiers can use a hero-specific title outside the leveled
 // ability bar. Only accept a unique title from this hero's data.
 static Pick OtherModifier(Coach coach,List<Readout> details){
    var hero=coach.R.Hero;
    var generic=GenericAugment(details);
    var names=new HashSet<string>(details.Select(l=>DB.Key(l.Text)));
    var other=coach.Augments().Where(p=>Coach.AugmentSkill(p.Id,hero)==null).ToArray();
    var exact=other.FirstOrDefault(p=>p.Id==generic||names.Contains(DB.Key(Coach.AugName(p.Id,hero))));
    if(exact!=null)return exact;
    string prefix=hero.Substring("npc_dota_hero_".Length)+"_";
    var matches=other.Where(p=>p.Id.StartsWith(prefix,StringComparison.Ordinal)).Where(p=>{
          var words=Coach.AugName(p.Id,hero).Split(' ');
          return Enumerable.Range(1,words.Length-1).Any(n=>{
             string title=DB.Key(string.Concat(words.Take(n)));
             return title.Length>=5&&names.Contains(title);
          });
       }).Take(2).ToArray();
    return matches.Length==1?matches[0]:null;
 }
 // A small colored inventory pip cannot prove there is space next to it.
 // Match the last socket grid to a single copy still in the same HUD slot.
 string ShopHost(Reading read,string rule){
    if(rule==null||lastSockets==null)return null;
    var candidates=new Dictionary<string,int>();
    for(int index=1;index<=6;index++){
       var slot=read.Facts.Get("Item "+index);
       if(slot==null||slot.Confidence!=VisionFacts.Current||slot.Value=="Empty")continue;
       var ids=read.State.Owned.Where(id=>DB.Name(id)==slot.Value).ToArray();
       if(ids.Length!=1||!SocketRules.Supports(rule,ids[0]))continue;
       string key="Host "+index;
       if(!lastSockets.Any(f=>f.Key==key&&f.Confidence==VisionFacts.Current&&f.Value==slot.Value))continue;
       var sockets=Enumerable.Range(1,6).Select(n=>lastSockets.FirstOrDefault(f=>
          f.Key==key+" socket "+n&&f.Confidence==VisionFacts.Current)).ToArray();
       for(int i=0;i<sockets.Length;i++){
          if(sockets[i]==null||sockets[i].Value!="Empty")continue;
          int power=rule==SocketRules.BaseStats?(ids[0]==SocketRules.Daedalus?2:1):
             sockets.Where((s,j)=>s!=null&&(rule=="support_all"||Math.Abs(i-j)==1))
             .Sum(s=>SocketInvestment.Power(s.Value));
          int best;
          if(power>0&&(!candidates.TryGetValue(ids[0],out best)||power>best))candidates[ids[0]]=power;
       }
    }
    return candidates.OrderByDescending(p=>p.Value).ThenByDescending(p=>DB.Cost(p.Key)).Select(p=>p.Key).FirstOrDefault();
 }
 // A long modifier or two linked abilities can put the title 125 logical
 // pixels above its rarity strip. Stop at the preceding card in a stack.
 static IEnumerable<AugmentCard> GradeColumn(List<Readout> lines,int x,int top,int bottom,Func<int,int> z,bool tooltip=false){
    var section=lines.Where(l=>Math.Abs(l.X-x)<z(tooltip?117:128)&&l.Y>=top&&l.Y<=bottom+z(36)).ToList();
    var strips=section.Where(t=>Math.Abs(t.X-x)<=z(tooltip?20:35)&&IsRarity(t.Text)).OrderBy(t=>t.Y);
    foreach(var band in strips){
       if(band.Y<=top||band.Y>=bottom)continue;
       string rarity=DB.Key(band.Text);
       var box=new Rectangle(x+z(83),band.Y-z(10),z(29),z(20));
       var block=section.Where(l=>l.Y>=Math.Max(top,band.Y-z(138))&&l.Y<=band.Y+z(7)).ToList();
       // A red penalty below a normal rarity modifies the same card.
       if(rarity!="eldritch")block.AddRange(section.Where(l=>l.Y>band.Y+z(7)&&l.Y<=band.Y+z(36)&&
          Drawback.PenaltyRow(l.Text)));
       top=block.Where(t=>t.Y>band.Y+z(7)).Select(t=>t.Y+z(7)).DefaultIfEmpty(band.Y+z(10)).Max();
       yield return new AugmentCard{Box=box,Lines=block,Rarity=rarity};
    }
 }
 static void ReadAugments(ShopScan shop,List<Readout> lines,int width,Func<int,int> z){
    int count=shop.WideGrid?4:3;
    for(int col=0;col<=count;col++){
       bool side=col==count;
       int x=width/2+z((shop.WideGrid?-606:-455)+302*col);
       int top=side?z(150):z(335),bottom=side?z(336):z(846);
       foreach(var card in GradeColumn(lines,x,top,bottom,z)){
          if(shop.Popup!=null&&shop.Popup.Box.IntersectsWith(card.Box))continue;
          if(shop.Cards.Any(c=>c.Box.IntersectsWith(card.Box)))continue;
          // On short cards the longer search also reaches the merchandise.
          // Keep its name and price out of the exact augment target match.
          if(!side){
             int edge=shop.Recipes.SelectMany(r=>r.Parts).Where(p=>p.Icon.Left<x&&p.Icon.Right>x-z(132)&&
                p.Icon.Bottom<card.Box.Top).Select(p=>p.Icon.Bottom).DefaultIfEmpty(0).Max();
             card.Lines.RemoveAll(t=>t.Y<=edge);
          }
          card.Standalone=side;
          shop.Cards.Add(card);
       }
    }
 }
 const double UncommonBonus=.04,RareBonus=.08,LegendaryBonus=.14;
 internal static string ValueGrade(double value){
    return value>=.52?"S":value>=.34?"A":value>=.24?"B":value>=.14?"C":"D";
 }
 // Grade the modifier itself. A great roll on an expensive or off-plan
 // host should never override the separate BUY / SAVE / PIN decision.
 internal static string Grade(Coach coach,AugmentCard card){
    var details=card.Lines;
    var r=coach.R;
    if(card.Rarity=="eldritch"){
       var loss=Drawback.Read(details);
       return loss==null?"?":loss.Harm(r,card.PairedPenalty);
    }
    // A paired penalty must neither lower the benefit grade nor be
    // mistaken for a positive modifier such as bonus attack damage.
    details=details.Where(l=>Drawback.Parse(l.Text)==null).ToList();
    var skill=ShopSkill(r.Hero,details);
    var bonus=SouvenirBonus(r,details);
    double value;
    if(bonus!=null){
       value=bonus.Score*.65+(new BuildPlan(r).Matches(bonus.Id)?.09:0);
    }else if(skill!=null){
       int rank=Coach.AugmentRank(r,skill);
       if(rank==0)return r.Spent>0?"C":"?";
       var plan=new BuildPlan(r);
       if(plan.Secondary(skill))return card.Rarity=="common"?"D":"C";
       string premium=PremiumBonus(r,skill,null,details);
       var offer=SkillOffer(coach,skill,details,premium);
       value=offer.Score;
       if(offer.Source!=null&&plan.Matches(offer.Source))value+=.08;
       else if(plan.AttackSkill(skill))value+=.06;
       if(ExtraCharge(details))value+=.07;
    }else{
       var other=OtherModifier(coach,details);
       if(other==null)return "?";
       // Retention alone does not establish exceptional build synergy.
       value=other.Id.StartsWith(r.Hero.Substring("npc_dota_hero_".Length)+"_")?
          Math.Min(.28,other.Score):other.Score;
    }
    value+=card.Rarity=="legendary"?LegendaryBonus:card.Rarity=="rare"?RareBonus:card.Rarity=="uncommon"?UncommonBonus:0;
    return ValueGrade(value);
 }
}
}
