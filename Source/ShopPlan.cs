using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Vision {
 // Value of pursuing the whole recipe, kept separate from the value of taking
 // one component for its attached augment.
 sealed class ShopRoute {
   internal string Id,Release,Skipped;
   internal int Cost,Parts;
   internal double Base,Value,Bonus;
   internal bool Pinned,Side,Consolidates,PartsReady,PureLoss;
   internal Rectangle Pin;
   // A pin preserves one particular offer. The price on that offer can
   // be very different from the total for finishing its recipe.
   internal int ProtectedCost;
   internal string Protects;
   internal int PinPrice{get{return ProtectedCost;}}
   internal void Protect(int cost,string benefit){
     if(cost<=0||benefit==null||ProtectedCost>0&&cost>=ProtectedCost)return;
     ProtectedCost=cost;Protects=benefit;
   }
 }
 static bool ExtraCharge(List<Readout> details){
   return details.Any(d=>DB.Key(d.Text).StartsWith("charges")&&
      System.Text.RegularExpressions.Regex.IsMatch(d.Text,@"\+\s*[1-9]"));
 }
 static bool FocusFire(string skill,List<Readout> details){
   return skill=="windrunner_focusfire_dc"&&details.Any(t=>DB.Key(t.Text).StartsWith("damagereduction"));
 }
 static string PremiumBonus(Run r,string skill,Pick souvenir,List<Readout> details){
   bool legendary=Find(details,"Legendary")!=null;
   bool rare=Find(details,"Rare")!=null;
   if(souvenir!=null)return (legendary||rare)&&new BuildPlan(r).Matches(souvenir.Id)?souvenir.Why:null;
   if(Coach.AugmentRank(r,skill)==0)return null;
   if(new BuildPlan(r).Secondary(skill))return null;
   if((legendary||rare)&&ExtraCharge(details)&&(Coach.AugmentRank(r,skill)>=2||new BuildPlan(r).Links().Contains(skill)))
      return DB.Name(skill)+" · extra charge";
   if((legendary||rare)&&new BuildPlan(r).Links().Contains(skill))
      return DB.Name(skill)+" · souvenir synergy";
   // Keep the existing Windranger exception for damage on a leveled ultimate.
   if(FocusFire(skill,details))
      return "Focus Fire damage";
   return null;
 }
 static bool PinModifier(string skill,List<Readout> details){
   return ExtraCharge(details)||FocusFire(skill,details);
 }
 static bool MajorPart(string id){return DB.Parts.ContainsKey(id)&&DB.Cost(id)>=1500;}
 static bool LowRarity(List<Readout> details){
   return details.Any(l=>DB.Key(l.Text)=="common"||DB.Key(l.Text)=="uncommon");
 }
 // Compare two finished items that feed into the same recommended upgrade.
 // Avoid selling either and leave the higher-value item in play.
 static string SharedUpgrade(string first,string second,Dictionary<string,Pick> stock){
   if(!MajorPart(first)||!MajorPart(second)||first==second)return null;
   return DB.Parts.Where(pair=>pair.Value.Contains(first)&&pair.Value.Contains(second)&&
      stock.ContainsKey(pair.Key)&&stock[pair.Key].Score>=.34)
      .OrderByDescending(pair=>stock[pair.Key].Score).Select(pair=>pair.Key).FirstOrDefault();
 }
 static Mark PlanEquip(string incoming,List<Found> equipped,Dictionary<string,Pick> stock){
   foreach(var old in equipped.OrderBy(t=>DB.Cost(t.Id))){
     if(DB.Cost(incoming)<=DB.Cost(old.Id))continue;
     var parent=SharedUpgrade(incoming,old.Id,stock);
     if(parent!=null)return new Mark(old.Box,"EQUIP · "+DB.Name(incoming),
         "Backpack "+DB.Name(old.Id)+" for "+DB.Name(parent)){Gear=true};
   }
   return null;
 }
 static Mark PackPlan(List<Found> equipped,List<Found> packed,Dictionary<string,Pick> stock){
   var escape=packed.FirstOrDefault(t=>FinalBoss.IsEscape(t.Id));
   if(escape!=null&&!equipped.Any(t=>FinalBoss.IsEscape(t.Id)))
      return EscapeSwap(escape.Id,equipped)??new Mark(escape.Box,"EQUIP · "+DB.Name(escape.Id),"Choose a backpack swap for the final boss"){Gear=true};
   foreach(var item in packed.Where(t=>MajorPart(t.Id))){
      var swap=PlanEquip(item.Id,equipped,stock);
      if(swap!=null)return swap;
      foreach(var active in equipped){
         var parent=SharedUpgrade(active.Id,item.Id,stock);
         if(parent!=null)return new Mark(item.Box,"HOLD · "+DB.Name(item.Id),
            "Keep "+DB.Name(active.Id)+" equipped · combine later"){Gear=true};
      }
   }
   return null;
 }
 static double AbilityValue(Coach coach,string skill,List<Readout> details,bool routine,out string source){
   var run=coach.R;
   int rank=Coach.AugmentRank(run,skill);
   source=null;
   if(rank==0)return 0;
   double affinity=coach.AugmentAffinity(skill,out source);
   // A linked spell can break a tie on a common scroll, but buying the
   // scroll on its own still needs evidence or a stronger modifier.
   double value=.02+.01*(routine?Math.Min(rank,4):rank)+(routine?Math.Min(.02,affinity):affinity);
   if(!Coach.Carry(run.Hero)&&!new BuildPlan(run).AttackSkill(skill))return value;
   // Rank damage modifiers on the boss skill above generic utility or mana.
   if(skill=="windrunner_focusfire_dc")
      return value+(details.Any(t=>DB.Key(t.Text).StartsWith("damagereduction"))?.265:.115);
   if(details.Any(t=>DB.Key(t.Text).StartsWith("attackdamage")&&!Drawback.PenaltyRow(t.Text)))return value+.12;
   return value;
 }
 // Only a matching modifier's purchase history is relevant. A popular
 // damage upgrade says nothing about a regen roll on the same skill.
 static Row ScrollHistory(Coach coach,string skill,List<Readout> details,string exact){
   var stats=coach.S.scrolls;
   if(stats==null)return null;
   if(exact!=null)return stats.FirstOrDefault(s=>s.augment!=null&&s.augment.Replace("_dc_","_")==exact.Replace("_dc_","_")&&s.offered>0);
   var names=new HashSet<string>();
   var ordered=new List<string>();
   foreach(var line in details.OrderBy(t=>t.Y)){
      int end=line.Text.IndexOf(':');
      if(end<1||Drawback.Parse(line.Text)!=null)continue;
      string label=DB.Key(line.Text.Substring(0,end));
      if(label=="levels")label="level";
      if(label.Length>=4){names.Add(label);ordered.Add(label);}
   }
   if(names.Count==0)return null;
   names.Add(string.Concat(ordered));
   var matches=stats.Where(s=>s.offered>0&&Coach.AugmentSkill(s.augment,coach.R.Hero)==skill&&
      names.Contains(DB.Key(Coach.AugName(s.augment,coach.R.Hero).Split('·').Last()))).Take(2).ToList();
   return matches.Count==1?matches[0]:null;
 }
 // Score raw purchases separately from gear with an attached bonus.
 // Routine boosts alone stay below the regular buy threshold. Learned
 // synergies, premium modifiers and Tier 4+ evidence can lift them.
 static bool Standalone(Run r,Pick pick,List<Readout> details){
   if(r.FinalShop||FocusFire(pick.Id,details))return true;
   if(new BuildPlan(r).Secondary(Coach.AugmentSkill(pick.Id,r.Hero)))return false;
   if(pick.Source!=null&&new BuildPlan(r).Matches(pick.Source)&&pick.Score>=.34)return true;
   return pick.Score>=.23&&ExtraCharge(details);
 }
 // During Stage 3 a strong roll for a primary attack skill can justify
 // spare gold without a linked souvenir. This never relaxes pin criteria.
 static string LateAttackGrade(Coach coach,Pick pick,int price,List<Readout> details,FinalBoss boss){
   var r=coach.R;
   if(r.Stage<9||r.FinalShop||pick.Score<.23||Coach.AugmentRank(r,pick.Id)==0)return null;
   if(BuildPlan.Delay(r,r.Gold,price)!=null||r.Gold-price<r.Budget.Life+(boss.HasEuls?0:boss.Estimate))return null;
   string rarity=Rarity(details);
   if(rarity!="rare"&&rarity!="legendary")return null;
   string grade=Grade(coach,new AugmentCard{Lines=details,Rarity=rarity});
   return grade=="S"||grade=="A"?grade:null;
 }
 internal static Pick SkillOffer(Coach coach,string skill,List<Readout> details,string premium,string exact=null){
   var r=coach.R;
   int rank=Coach.AugmentRank(r,skill);
   if(rank==0)return new Pick(exact??skill,0,"Skill rank unconfirmed");
   string source;
   double score=.14+AbilityValue(coach,skill,details,premium==null&&!r.FinalShop,out source)+(premium!=null?.10:0);
   var history=ScrollHistory(coach,skill,details,exact);
   string why=premium??(r.Learned(Coach.AugmentSlot(skill))?"Rank "+rank+" ability":"Required orbs learned");
   if(history!=null){
      double take=(history.take_rate-.10)*history.offered/(history.offered+150.0);
      score+=Math.Max(-.05,Math.Min(.16,.60*take+.30*Coach.Evidence(history,coach.S.wr)));
      why=Math.Round(history.take_rate*100)+"% bought · Tier 4+";
   }
   if(source!=null)why="Pairs with "+DB.Name(source);
   if(r.FinalShop)score=Math.Max(.18,score);
   return new Pick(exact??skill,score,why){Source=source};
 }
 // Check actual purple pins separately from the shortlist of things to
 // buy. A pin is a preference, never enough on its own to justify a buy.
 static string ReviewPin(ShopRoute p,Run r){
   if(p.Release!=null||!p.Pinned||p.Cost<=0)return p.Release;
   int gap=p.Cost-r.Gold;
   if(r.FinalShop&&gap>0)return "Last shop · "+gap.ToString("N0")+" gold short";
   if(p.PinPrice>0)gap=p.PinPrice-r.Gold;
   if(r.Stage>=12&&gap>900)return "Too little time · "+gap.ToString("N0")+" gold short";
   if(p.Consolidates||p.Bonus>=.47&&!r.FinalShop)return null;
   if(p.Value<(r.FinalShop?.18:.23))return "Low value for "+DB.Name(r.Hero);
   if(gap<=0)return null;
   if(p.Side&&p.PinPrice==0)return "Save the slot for a stronger augment";
   if(p.Parts==0&&p.PinPrice==0)return "Keep the slot open for new offers";
   if(p.Parts==0&&gap>Math.Max(900,r.Stage*375))return gap.ToString("N0")+" gold short · no parts owned";
   return null;
 }
 static void ShowReleases(Reading a,List<ShopRoute> routes){
   foreach(var p in routes.Where(p=>p.Pinned&&p.Release!=null)){
     if(a.Marks.Any(m=>m.ShopPin&&m.Box.IntersectsWith(p.Pin)))continue;
     a.Marks.Add(new Mark(p.Pin,"UNPIN · "+DB.Name(p.Id),p.Release){ShopPin=true,Tint=Ink.Red});
   }
 }
 static string RollTarget(Run run,Dictionary<string,Pick> stock,List<ShopRoute> routes,bool six){
   // Preserve free rolls until the Stage 3 boss or the Grand Finale.
   // Only name a target the wallet could support.
   if(run.Stage!=12)return null;
   var target=stock.Values.Where(p=>p.Score>=.23&&DB.Cost(p.Id)>0&&DB.Cost(p.Id)<=run.Gold&&
       (!six||p.Id=="item_aghanims_shard")&&!p.Id.StartsWith("item_recipe_")&&
       !routes.Any(q=>q.Id==p.Id)).OrderByDescending(p=>p.Score).FirstOrDefault();
   if(target!=null)return target.Label;
   int skill=Array.IndexOf(run.Ranks,run.Ranks.Max());
   return skill<DB.Skills[run.Hero].Length&&run.Learned(DB.Skills[run.Hero][skill])?DB.Name(DB.Skills[run.Hero][skill])+" augment":null;
 }
 static bool CanWait(Run r){return r.Lives>=2&&r.Stage<12&&r.Stage%4!=0;}
 static void PlanShop(Reading a,List<Offer> options,List<ShopRoute> routes,ShopScan scan,Readout roll,Func<int,int> z,
     Dictionary<string,Pick> stock,bool six,FinalBoss boss){
   var r=a.State;
   var pinned=routes.Where(t=>t.Pinned&&t.Release==null&&t.Cost>0&&stock.ContainsKey(t.Id)&&
       stock[t.Id].Goal==t.Id).OrderByDescending(t=>t.Value).FirstOrDefault();
   r.Pin=pinned==null?null:new PinnedOffer(pinned.Id,r.Stage,pinned.Cost);
   if(r.Lives==0&&!options.Any(o=>o.Pick.Id=="Extra life")){
      int life=scan.Life==null?0:Math.Max(0,scan.Life.Price);
      int price=life>0?life:800;
      a.Marks.Add(new Mark(Rectangle.Empty,r.Gold<price?"SAVE":"CHECK LIFE",r.Gold<price?
         (life>0?"":"Est. ")+(price-r.Gold)+" short for a life":"Verify the spare life offer"){
            PlanCost=life,PlanTarget="Extra life"});return;
   }
   int reserve=EscapeBudget(boss,r,routes);
   if(reserve>0)options.RemoveAll(o=>o.Cost>r.Gold-reserve&&o.Pick.Id!="Extra life"&&
       !FinalBoss.IsEscape(o.Pick.Id)&&o.Toward!=boss.Target&&o.Pick.Goal!=boss.Target);
   // Keep confirmed emergencies and stage goals ahead of optional extras.
   // A finished upgrade for an occupied slot matters more than a scroll
   // at the final shop, when a future recipe has no value.
   // A common or uncommon scroll is a use for spare gold. Keep funds for
   // useful gear now, or a nearly affordable recipe already in progress.
   if(!r.FinalShop||options.Any(o=>!o.RoutineBoost&&o.Pick.Score>=.23))
      options.RemoveAll(o=>o.RoutineBoost);
   var ranked=options.OrderByDescending(o=>o.Pick.Id=="Extra life"&&r.Lives==0?5:
       boss.Active&&o.Pick.Id==FinalBoss.Wind?4:boss.Active&&o.Pick.Id==FinalBoss.Euls?3:
       o.Pick.Id=="Extra life"&&r.NeedsTeamLife?2:
       o.Pick.Goal!=null&&o.Pick.Score>=(r.FinalShop?.18:r.Lives==1&&r.Stage>=9?.50:.23)?2:
       o.Finishes&&r.FinalShop&&o.Pick.Score>=.23?1:0)
       .ThenByDescending(o=>o.Pick.Score).ToArray();
   var ready=ranked.FirstOrDefault();
   // A small, verified shortfall is cheaper than rebuilding the wallet.
   // A component that advances this same recipe is still worth buying.
   var goal=routes.Where(p=>p.Release==null&&!p.Side&&p.Cost>r.Gold&&
       p.Cost-r.Gold<=900&&stock.ContainsKey(p.Id)&&stock[p.Id].Goal==p.Id&&!FinalBoss.IsEscape(p.Id))
       .OrderByDescending(p=>p.Value+(p.Pinned?.08:0)).FirstOrDefault();
   if(goal!=null&&CanWait(r)&&reserve==0&&
      (goal.Pinned||scan.PinCount<2)&&
      (ready==null||ready.Pick.Id!="Extra life"&&ready.Toward!=goal.Id&&ready.Pick.Goal!=goal.Id&&
       !FinalBoss.IsEscape(ready.Pick.Id)&&ready.Pick.Score<goal.Value+(stock[goal.Id].Source!=null?.15:-.08))){
      string gap=(goal.Cost-r.Gold).ToString("N0")+" more gold";
      bool exceptional=!goal.Pinned&&goal.PinPrice==goal.Cost&&!goal.Pin.IsEmpty&&scan.PinCount==0;
      a.Marks.Add(exceptional?new Mark(goal.Pin,"PIN · "+DB.Name(goal.Id),gap+" · "+goal.Protects,true){ShopPin=true}:
         new Mark(Rectangle.Empty,"SAVE",gap+" for "+DB.Name(goal.Id)));
      a.Marks[0].BuildId=goal.Id;a.Marks[0].PlanTarget=DB.Name(goal.Id);a.Marks[0].PlanCost=goal.Cost;
      return;
   }
   bool buy=ready!=null&&ready.Pick.Score>=(r.FinalShop?.18:.23);
   string target=roll!=null&&r.CanUseFreeRoll?RollTarget(r,stock,routes,six):null;
   if(boss.Active&&r.Stage>=12&&r.Gold>=boss.Estimate&&!routes.Any(p=>p.Id==boss.Target))
      target=boss.HasEuls?"Wind Waker":"Eul's";
   bool refresh=roll!=null&&r.CanUseFreeRoll&&(r.FinalShop||target!=null);
   // Last chance to look for a damage upgrade. The life offer remains in
   // the shop through a refresh. Never risk passing a confirmed strong buy.
   if(r.FinalShop&&refresh&&buy&&ready.Pick.Id=="Extra life"&&r.Lives>=2)buy=false;
   string toward=buy?ready.Toward:null;
   int funds=r.Gold-(buy?ready.Cost:0);
   if(buy)a.Marks.Add(new Mark(ready.Icon,"BUY · "+ready.Pick.Label,ready.Cost.ToString("N0")+" gold · "+ready.Pick.Why){
      ItemId=ready.Pick.Id,BuildId=ready.Pick.Goal??ready.Toward??ready.Pick.Id,
      PurchaseName=ready.Pick.Label,PurchasePrice=ready.Cost});
   if(buy&&r.Lives>0&&a.Primary!=null&&ready.Equip==null){
      var alternative=ShopAlternative(r,scan,ranked,six,boss,z);
      if(alternative!=null){
         alternative.Tint=Ink.C("D6A6FF");
         a.Primary.Alternative=alternative;
      }
   }

   if(buy&&ready.Equip!=null)a.Marks.Add(ready.Equip);
   var ordered=routes.Where(p=>p.Release==null&&p.Cost>r.Gold)
       .OrderByDescending(p=>p.Id==toward)
       .ThenByDescending(p=>p.Value+.07*p.Parts+.25*p.Bonus+(p.Pinned?.06:0))
       .ThenBy(p=>p.Cost).ThenBy(p=>p.Pin.X).ToList();
   // Do not crowd out new rolls by locking several speculative builds.
   // Release a distant pin only when there is a stronger route to pursue.
   int reach=r.Stage>=12?900:Math.Max(900,Math.Min(1800,r.Stage*375));
   foreach(var p in ordered.Where(p=>p.Pinned&&p.Id!=toward)){
     if(p.PinPrice>0)continue;
     bool far=p.Cost-funds>reach;
     if(far&&p.Bonus<.47&&ordered.Any(q=>q!=p&&q.Release==null&&
          (q.Id==toward&&p.Value<.52||q.Pinned&&q.Value>p.Value&&q.Cost<p.Cost&&q.Parts>=p.Parts)))
        p.Release=(p.Cost-funds).ToString("N0")+" gold short · lower priority";
   }
   var keep=ordered.Where(p=>p.Pinned&&p.Release==null).ToList();
   if(keep.Count>=2&&keep.Take(2).Sum(p=>p.PinPrice>0?p.PinPrice:p.Cost)+BuildPlan.LifeReserve(r)>funds+reach)
      keep[1].Release="Cannot fund both pins · keep "+DB.Name(keep[0].Id);
   foreach(var excess in keep.Skip(2))excess.Release="Keep the two stronger pins";
   keep.RemoveAll(p=>p.Release!=null);
   var chosen=new List<ShopRoute>();
   int locked=scan.PinCount;
   if(!r.FinalShop&&r.Lives>=2&&!r.NeedsTeamLife&&locked==routes.Count(p=>p.Pinned&&p.Cost>0)){
     int protectedGold=routes.Where(p=>p.Pinned).Sum(p=>p.PinPrice>0?p.PinPrice:p.Cost);
     foreach(var p in ordered.Where(p=>!p.Pinned&&p.PinPrice>r.Gold&&!p.Pin.IsEmpty)){
       if(locked+chosen.Count>=2)break;
       if(locked+chosen.Count>0&&(p.Value<.65||p.PinPrice+protectedGold+BuildPlan.LifeReserve(r)>funds+reach||
           chosen.Any(k=>k.Value<.65)||routes.Any(k=>k.Pinned&&(k.Release!=null||k.Value<.65||k.PinPrice==0||k.Protects=="Keep current goal"))))continue;
       if(keep.Count+chosen.Count>=2)break;
       if(p.Value<.23||p.Base<.23&&p.Bonus<.47||chosen.Any(q=>q.Id==p.Id||q.Pin.IntersectsWith(p.Pin)))continue;
       int shortfall=p.PinPrice-funds;
       if(shortfall>(p.Side||FinalBoss.IsEscape(p.Id)?900:reach))continue;
       if(!FinalBoss.IsEscape(p.Id)&&shortfall+reserve>reach)continue;
       chosen.Add(p);
       protectedGold+=p.PinPrice;
     }
   }
   if(!buy&&!refresh&&chosen.Count==0&&keep.Count==0){
      var search=PaidSearch(r,scan,stock,boss,six,z);
      if(search!=null){a.Marks.Add(search);return;}
   }
   if(!buy&&chosen.Count==0){
     if(refresh&&chosen.Count==0&&(r.FinalShop||!keep.Any(p=>p.Parts>0&&p.Cost-r.Gold<=900))){
       string why=r.FinalShop?"Last shop · look for an upgrade":"Before the boss · look for "+target;
       if(r.FinalShop&&boss.Active&&target!=null)why="Final boss · look for "+target;
       if(r.FinalShop&&ready!=null&&ready.Pick.Id=="Extra life")why="Last shop · keep "+ready.Cost.ToString("N0")+" for +1 life";
       a.Marks.Add(new Mark(RollButton(roll,z),"FREE REROLL",why));
     }else if(r.FinalShop)a.Marks.Add(new Mark(Rectangle.Empty,"DONE","Last shop · no useful buy in reach"));
     else{
       string why=keep.Count>0?"Keep "+DB.Name(keep[0].Id)+" pinned":r.Gold.ToString("N0")+" gold · wait for a better buy";
       if(keep.Count==0&&reserve>0)why="Final boss · keep gold for "+(boss.HasEuls?"Wind Waker":"Eul's");
       if(keep.Count>0&&keep[0].Consolidates)why=DB.Name(keep[0].Id)+" · "+(keep[0].Cost-r.Gold).ToString("N0")+" gold short";
       var save=new Mark(Rectangle.Empty,"SAVE",why);
       if(keep.Count==0&&reserve==0){
          var finish=routes.Where(t=>t.Release==null&&t.Cost>r.Gold&&t.PartsReady&&
             stock.ContainsKey(t.Id)&&stock[t.Id].Goal==t.Id)
             .OrderBy(t=>t.Cost).FirstOrDefault();
          if(finish!=null){
             save.PlanCost=finish.Cost;save.BuildId=finish.Id;save.PlanTarget=DB.Name(finish.Id);
             save.Why=(finish.Cost-r.Gold).ToString("N0")+" short for "+save.PlanTarget;
          }else save.Why=routes.Select(t=>t.Skipped).FirstOrDefault(s=>s!=null)??save.Why;
       }
       if(keep.Count>0){
          save.PlanCost=keep[0].PinPrice>0?keep[0].PinPrice:keep[0].Cost;
          save.BuildId=keep[0].Id;save.PlanTarget=DB.Name(keep[0].Id);
          if(save.PlanCost>r.Gold&&!why.Contains("short"))save.Why+=" · "+(save.PlanCost-r.Gold).ToString("N0")+" short";
       }
       a.Marks.Add(save);
     }
   }
   ShowReleases(a,routes);
   if(chosen.Count>1)a.Mode="Shop · "+chosen.Count+" pins";
   for(int i=0;i<chosen.Count;i++){
     var p=chosen[i];
     int shortfall=p.PinPrice-funds;
     string label=chosen.Count==1?"PIN":"PIN "+(i+1);
     string why=shortfall.ToString("N0")+" short · "+p.Protects;
     a.Marks.Add(new Mark(p.Pin,label+" · "+DB.Name(p.Id),why,true){ShopPin=true,BuildId=p.Id,PlanTarget=DB.Name(p.Id),PlanCost=p.PinPrice});
   }
   // A bare SAVE obscures the only action when an unwanted pin is present.
   if(a.Marks.Count>1&&a.Marks[0].Title=="SAVE"&&keep.Count==0&&a.Marks[1].Title.StartsWith("UNPIN"))
      a.Marks.RemoveAt(0);
   // Release old pins before refreshing their offers.
   if(a.Marks[0].Title=="FREE REROLL"&&a.Marks.Count>1){
     a.Marks[0].Title="THEN FREE REROLL";a.Marks[0].AfterRelease=true;
     a.Mode="Shop · unpin first";
   }
 }
}

public partial class Plane {
 // Confirm all three bronze heart frames and solid centers. Shortened
 // life rows or other layouts must not be interpreted as zero lives.
 // At max lives the disabled row is dim and centered, with no +1
 // button. Only accept this layout when all three red centers agree.
 internal bool MaxShopHearts(int cx,int cy,Func<int,int> z){
   int d=Math.Max(1,z(4)),y=cy+z(53);
   foreach(int offset in new[]{-30,0,30}){
     int x=cx+z(offset),red=0;
     if(x-d<0||x+d>=W||y-d<0||y+d>=H)return false;
     for(int j=-d;j<=d;j++)for(int i=-d;i<=d;i++){
       int p=pixels[(y+j)*W+x+i],r=p>>16&255,g=p>>8&255,b=p&255;
       if(r>=40&&r<120&&r>=g*3&&g>b)red++;
     }
     if(red*4<3*(2*d+1)*(2*d+1))return false;
   }
   return true;
 }
 internal int ShopHearts(int cx,int cy,Func<int,int> z){
   int filled=0;
   foreach(int offset in new[]{-52,-23,7}){
     int x=cx+z(offset),y=cy+z(55),d=Math.Max(1,z(4));
     if(x-d<0||x+d>=W||y-z(18)<0||y+z(18)>=H)return -1;
     int red=0,empty=0,top=0,bottom=0;
     for(int j=-z(18);j<=z(18);j++)for(int i=-d;i<=d;i++){
       int p=pixels[(y+j)*W+x+i],r=(p>>16)&255,g=(p>>8)&255,b=p&255;
       if(j<-z(6)&&r>130&&g>85&&r>g+15&&g>b+8)top++;
       if(j>z(7)&&r>90&&g>60&&r>g+10)bottom++;
       if(Math.Abs(j)>d)continue;
       if(r>120&&r>g+60&&g>b)red++;
       if(r<65&&g<45&&b<45)empty++;
     }
     int min=(2*d+1)*(2*d+1)*3/4;
     if(top<d||bottom<d||Math.Max(red,empty)<min)return -1;
     if(red>=min)filled++;
   }
   return filled;
 }
}
}
