using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
namespace Midway {
public static partial class Program {
 static void CheckVendorChoices(Action<string> log){
   using(var image=new Bitmap(1920,1080)){
     var screen=new Plane(image);
     string hero="npc_dota_hero_mars";
     var run=new Run{Hero=hero,Lives=2};
     var eye=new Vision(true);eye.Arm(hero,true);
     var lines=new List<Readout>{Line("Keeno",520,300),Line("Take the Gold",1200,460),
         Line("Cooldown Reduction Augment",950,460),Line("Area of Effect Augment",700,460)};
     Func<Reading> read=()=>eye.Evaluate(lines,screen,run.Clone(),new Profile());
     var first=read();
     Check(first.Mode=="Vendor"&&first.Marks.Single().Title==DB.Name("tonko.aoe_bonus")&&
         first.Marks.Single().Why.StartsWith("Video "),"Visible video-backed Keeno pick");
     var alt=first.Primary.Alternative;
     Check(alt!=null&&alt.Title=="ALT · "+DB.Name("tonko.cooldown_reduction")&&
        alt.Why.Contains("% wins")&&alt.Why.Contains(" picks")&&alt.Box.Contains(1050,393)&&
        first.Display(false,true).Contains(alt)&&!first.Display(true,true).Contains(alt),
        "Keeno · separate Tier 4+ result and its sample on the actual alternative");
     run.AddRelic("boomstick");
     run.ObserveRanks(new[]{4,2,1,2});
     var focused=read();
     Check(focused.Primary.Title==DB.Name("tonko.cooldown_reduction")&&
        focused.Primary.Why.Contains("Spear of Mars")&&focused.Primary.Alternative==null,
        "Confirmed build overrides the default and hides a matching historical pick");
     run.Relics.Clear();
     lines.RemoveAt(3);
     var second=read();
     Check(second.Mode=="Vendor"&&second.Marks.Single().Why.StartsWith("Tier 4+")&&
         lines.Any(l=>l.Text==second.Marks.Single().Title),"Missing video pick falls back to visible Keeno options");
     lines[0]=Line("Tubby",520,300);lines[2]=Line("Shrink Augment",950,460);
     Check(read().Marks.Single().Title==DB.Name("tubby.gold"),"Take the Gold belongs to the named vendor");
     var c=new Coach(run);
     var samples=new List<Pick>{new Pick("a",1,""){Dialog=new Row{wr=.31,picked=500}},
        new Pick("b",0,""){Dialog=new Row{wr=.43,picked=500}}};
     Check(c.HistoricalAlternative(samples)==samples[1],"History is independent of the guide score");
     samples[1].Dialog.picked=3;
     Check(c.HistoricalAlternative(samples)==null,"No ALT from a tiny sample");
     samples[1].Dialog=samples[0].Dialog;
     Check(c.HistoricalAlternative(samples)==null,"No ALT on tied evidence");
     samples[1].Dialog=null;
     Check(c.HistoricalAlternative(samples)==null,"No ALT on a trade that cannot be compared");
   }
   log("NPC cards · Keeno video choice, fallback for an absent card, Tubby with a shared gold label");
 }
 static void CheckStrategies(Action<string> log){
   int starts=0;
   foreach(var id in DB.Heroes){
     var run=new Run{Hero=id,Lives=2};var c=new Coach(run);var sheet=c.Strategy;
     var skills=DB.Skills[id];
     Check(sheet.Chapter.Contains(":"),id+" chapter");
     Check(sheet.Alternate==null||!sheet.Priority.SequenceEqual(sheet.Alternate),id+" distinct priorities");
     foreach(var order in new[]{sheet.Priority,sheet.Alternate}.Where(x=>x!=null))
       Check(order.Length==skills.Length&&!skills.Except(order).Any(),id+" lists each ability exactly once");
     for(int mask=1;mask<1<<skills.Length;mask++){
       run.LevelButtons=mask;
       string expected=sheet.Priority.First(s=>(mask&(1<<Array.IndexOf(skills,s)))!=0);
       Check(c.NextSkill()==expected,id+" chooses the highest visible button "+mask);
     }
     run.LevelButtons=0;
     Check(skills.Take(3).Contains(c.NextSkill()),id+" first point needs no special unlock");
     foreach(string relic in DB.Early.Where(key=>DB.Links[key].Any(skills.Contains)).Concat(new string[]{null})){
       var trial=new Coach(run.Clone());
       if(relic!=null)trial.R.Relics.Add(relic);
       for(int point=0;point<14;point++){
         string next=trial.NextSkill();
         var index=Array.IndexOf(skills,next);
         Check(index>=0&&trial.CanLearn(index),id+" / "+relic+" point "+(point+1));
         if(index>=3&&point<5)Check(relic!=null&&DB.Links[relic].Contains(next),id+" early starter "+relic);
         trial.Advance(next);
       }
       if(relic!=null)Check(skills.Skip(3).Any(s=>DB.Links[relic].Contains(s)&&trial.R.Ranks[Array.IndexOf(skills,s)]>0),id+" unlocked skill used");
       starts++;
     }
     var list=c.Items();
     foreach(var k in sheet.Early.Concat(sheet.Targets).Concat(sheet.Defer).Concat(sheet.Avoid))
         Check(DB.Cost(k)>0,id+" valid item "+k);
     Check(!sheet.Avoid.Overlaps(sheet.Targets)&&!sheet.Early.Overlaps(sheet.Defer),id+" consistent priorities");
     var vendors=c.Vendors();
     foreach(var tag in sheet.Vendors){
        Check(DB.NPC.ContainsKey(tag),id+" vendor "+tag);
        var group=tag.Split('.')[0]+".";
        if(vendors.Any(v=>v.Id==tag))Check(vendors.First(v=>v.Id.StartsWith(group)).Id==tag,id+" first choice "+tag);
     }
     Check(vendors.Any(p=>p.Why.StartsWith("Video "))&&list.Any(p=>!p.Why.StartsWith("Video ")),id+" mixed advice");
   }
   var captain=new Run{Hero="npc_dota_hero_kunkka",Spent=17};
   captain.Ranks[3]=3;captain.Relics.Add("tiny_boat");
   Check(!new Coach(captain).CanLearn(3),"Tiny Boat cannot grant a fourth rank");
   captain.Relics.Add("captains_wheel");
   Check(new Coach(captain).CanLearn(3),"Captain's Wheel grants a fourth rank");
   var mars=new Run{Hero="npc_dota_hero_mars",Lives=2};var guide=new Coach(mars);
   Check(guide.NextSkill()=="mars_spear_dc","Spear opening");
   mars.Ranks[1]=1;mars.Spent=1;
   Check(guide.NextSkill()=="mars_spear_dc","Spear after Rebuke");
   mars.Ranks[2]=1;mars.Spent++;
   Check(guide.NextSkill()=="mars_spear_dc","Spear also takes priority off plan");
   Check(guide.Vendors().First(v=>v.Id.StartsWith("tonko.")).Id=="tonko.aoe_bonus","Mars at Keeno");
   mars.Lives=0;
   Check(!guide.Vendors().Any(x=>x.Id=="bashy.glass_cannon"||x.Id=="eggkeeper.take_egg"),"No unsafe NPC override");
   mars.Stage=8;
   var armor="item_dc_arcanists_armor";
   Check(guide.Items().Single(p=>p.Id==armor).Why.StartsWith("Video "),"Armor goal");
   mars.AllyAuras.Add(armor);
   Check(guide.Items().Single(p=>p.Id==armor).Score<.18,"Ally aura overrides video");
   mars.AllyAuras.Add("item_bloodstone");
   Check(mars.Covered("item_bloodstone")&&!mars.AvoidDuplicate("item_bloodstone"),"Personal Bloodstone still eligible");
   mars.IgnoredAuras.Add(armor);
   Check(guide.Items().Single(p=>p.Id==armor).Score>.7,"Manual correction restores route");
   mars.Owned.Add(armor);
   Check(!guide.Items().Any(p=>p.Id==armor||p.Id=="item_consecrated_wraps"),"No repurchasing the route");
   var sniper=new Run();var sniperGuide=new Coach(sniper);
   Check(sniperGuide.NextSkill()=="sniper_shrapnel","Locked ultimate leaves Shrapnel first");
   sniper.Relics.Add("training_scope");
   Check(sniperGuide.NextSkill()=="sniper_assassinate_dc","Early ultimate unlocked");
   var wind=new Coach(new Run{Hero="npc_dota_hero_windrunner",Stage=6});
   Check(wind.Items().Single(x=>x.Id=="item_aghanims_shard").Score<.18,"Avoid a poor hero-specific shard");
   var oracle=new Coach(new Run{Hero="npc_dota_hero_oracle"});
   Check(oracle.Items().Single(x=>x.Id=="item_aghanims_shard").Score>.5,"Oracle's opening Shard");
   log(starts+" openings simulated through 14 points with and without early unlocks");
   log("31 video chapters · skill priorities, visible buttons, hero items, vendors, early unlocks and duplicate auras");
 }
}
}
