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
     Check(first.Mode=="Vendor"&&first.Marks.Single().Title==DB.Name("tonko.cooldown_reduction")&&
         first.Marks.Single().Why=="Video 13:35"&&first.Primary.Alternative==null,
         "Mars · adjusted cooldown choice agrees with Tier 4+");
     run.AddRelic("boomstick");
     run.ObserveRanks(new[]{4,2,1,2});
     var focused=read();
     Check(focused.Primary.Title==DB.Name("tonko.cooldown_reduction")&&
        focused.Primary.Why.Contains("Spear of Mars")&&focused.Primary.Alternative==null,
        "Explain the confirmed build even when it agrees with the default");
     run.Relics.Clear();
     lines.RemoveAt(2);
     var second=read();
     Check(second.Mode=="Vendor"&&second.Primary.Title==DB.Name("tonko.gold")&&second.Marks.Single().Why.StartsWith("Tier 4+")&&
         lines.Any(l=>l.Text==second.Marks.Single().Title),"Missing video pick falls back to visible Keeno options");
     lines.RemoveAt(1);
     Check(!read().Marks.Any(m=>m.Title==DB.Name("tonko.aoe_bonus")),"A partial read cannot turn a skipped card into a pick");
     lines.Insert(1,Line("Take the Gold",1200,460));
     lines[0]=Line("Tubby",520,300);lines[2]=Line("Shrink Augment",950,460);
     var neutral=read().Marks.Single();
     Check(neutral.Title==DB.Name("tubby.gold")&&neutral.Why.StartsWith("Tier 4+"),"Even Tubby choices use hero history");
     lines[0]=Line("Bashy",520,300);lines[2]=Line("Glass Cannon Augment",950,460);
     var bashy=read();var alt=bashy.Primary.Alternative;
     Check(bashy.Primary.Title==DB.Name("bashy.glass_cannon")&&alt!=null&&alt.Title=="ALT · "+DB.Name("bashy.gold")&&
        alt.Why.Contains("% wins")&&alt.Why.Contains(" picks")&&alt.Box.Contains(1300,393)&&
        bashy.Display(false,true).Contains(alt)&&!bashy.Display(true,true).Contains(alt),
        "Bashy · separate Tier 4+ result and its sample on the actual alternative");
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
 static void CheckSouvenirPriority(string hero,string relic){
   var run=new Run{Hero=hero,Lives=2};
   var guide=new Coach(run);
   var skills=DB.Skills[hero];
   var original=guide.Strategy.Priority.ToArray();
   run.AddRelic(relic);
   var order=guide.Plan().Select(p=>p.Id).ToArray();
   var basics=order.Where(skills.Take(3).Contains).ToArray();
   var links=DB.Links[relic];
   string label=DB.Name(hero)+" / "+DB.Name(relic);
   Check(order.Length==skills.Length&&!skills.Except(order).Any(),label+" lists every skill once");
   Check(new[]{original,guide.Strategy.Alternate}.Any(path=>path!=null&&
      path.First(skills.Take(3).Contains)==basics[0]&&
      skills.Skip(3).All(id=>Array.IndexOf(path,id)==Array.IndexOf(order,id))),
      label+" · keep an established opening and special skill order");
   Check(!links.Contains(basics[2])||links.Contains(basics[1]),
      label+" should prefer "+DB.Name(basics[2])+" over "+DB.Name(basics[1]));
   for(int mask=1;mask<1<<skills.Length;mask++){
      run.LevelButtons=mask;
      Check(guide.NextSkill()==order.First(s=>(mask&(1<<Array.IndexOf(skills,s)))!=0),
         label+" · pick the first available skill on the plan for buttons "+mask);
   }
   run.LevelButtons=0;
   if(!DB.Early.Contains(relic)){
      guide.Advance(basics[0]);
      Check(guide.NextSkill()==basics[1],label+" · estimated second point matches the plan");
   }
   run.RemoveGear(relic);
   Check(guide.Plan().Select(p=>p.Id).SequenceEqual(original),label+" · restore the default order");
 }
 static void CheckUpdatedSheets(Action<string> log){
   var axe=new Run{Hero="npc_dota_hero_axe",Lives=2};
   var c=new Coach(axe);
   Check(c.Relics().First().Id=="raging_rotor"&&c.Vendors().First(p=>p.Id.StartsWith("tonko.")).Id=="tonko.aoe_bonus",
      "Axe · Raging Rotor opening and area at Keeno");
   var lastLife=axe.Clone();lastLife.Lives=0;
   Check(!new Coach(lastLife).Vendors().Any(p=>p.Id=="zappy.spell_amp"||p.Id=="tubby.shrink"),
      "Keep resistance and health on the last life even when the sheet favors spell amp");
   var read=new Reading{State=axe,DoorPrize=true,HoverItem="raging_rotor"};
   Check(new SouvenirLabel(c,read.HoverItem,read,null).Details.Contains("Video 10:27 · starter #1"),
      "The door tooltip identifies the chapter separately from the observed results");
   read.DoorPrize=false;
   Check(!new SouvenirLabel(c,read.HoverItem,read,null).Details.Any(s=>s.StartsWith("Video ")),
      "Starter ranks stay off later rewards");
   var hood=new Coach(new Run{Hero="npc_dota_hero_hoodwink"});
   string[] trio={"gummy_vitamin","bandits_net","overload"};
   Check(hood.Relics().First(p=>trio.Contains(p.Id)).Id=="gummy_vitamin",
      "Hoodwink · the popular Net no longer overtakes Gummy Vitamin on a free, equal-cost opening");
   Check(HeroStrategy.For("npc_dota_hero_void_spirit").Starters.First()=="death_ward"&&
      HeroStrategy.For("npc_dota_hero_largo").Starters.First()=="wisp_spirits",
      "Revised starter results for Voodoo Staff and Ball of Light");
   var lina=HeroStrategy.For("npc_dota_hero_lina");
   Check(lina.Timing("item_dc_spell_prism",9)=="By 3-1"&&lina.Discouraged("item_dragon_lance",9)&&
      !lina.Discouraged("item_dragon_lance",10)&&lina.Discouraged("item_maelstrom",10),
      "Lina · separate checkpoint goals, delays and ongoing cautions");
   var later=c.Relics(false).Single(p=>p.Id=="raging_rotor");
   axe.Stage=2;
   Check(!c.AtDoor&&c.Relics().Single(p=>p.Id==later.Id).Score==later.Score,
      "A missed opening scan cannot carry door evidence into the next round");
   axe.Stage=1;axe.AddRelic("raging_rotor");
   Check(!c.AtDoor&&!c.Relics().Any(p=>p.Id=="raging_rotor"),"An owned starter ends the opening comparison");
   log("Revised hero sheets · opening ranks, reward context and Keeno");
 }
 static void CheckStrategies(Action<string> log){
   CheckUpdatedSheets(log);
   int starts=0,souvenirs=0;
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
     foreach(var link in DB.Links.Where(pair=>pair.Value.Any(skills.Contains))){
        CheckSouvenirPriority(id,link.Key);
        souvenirs++;
     }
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
         Check(DB.Cost(k)>0&&RecipePaths.InPool(k,id),id+" obtainable item "+k);
     Check(!sheet.Avoid.Concat(sheet.Defer).Intersect(sheet.Early.Concat(sheet.Targets)).Any(),id+" consistent priorities");
     Check(sheet.Starters.Length<=3&&sheet.Starters.Distinct().Count()==sheet.Starters.Length&&
        sheet.Starters.All(k=>DB.Names.ContainsKey(Vision.RelicPrefix+k)),id+" known, distinct starters");
     Check(!sheet.Vendors.Overlaps(sheet.VendorSkips)&&sheet.VendorSkips.All(DB.NPC.ContainsKey),id+" valid vendor skips");
     var vendors=c.Vendors();
     foreach(var tag in sheet.Vendors){
        Check(DB.NPC.ContainsKey(tag),id+" vendor "+tag);
        var group=tag.Split('.')[0]+".";
        if(vendors.Any(v=>v.Id==tag))Check(vendors.First(v=>v.Id.StartsWith(group)).Id==tag,id+" first choice "+tag);
     }
     Check(vendors.Any(p=>p.Why.StartsWith("Video "))&&list.Any(p=>!p.Why.StartsWith("Video ")),id+" mixed advice");
   }
   var hood=new Run{Hero="npc_dota_hero_hoodwink"};
   var hoodGuide=new Coach(hood);
   hood.AddRelic("bandits_net");
   Check(hoodGuide.NextSkill()=="hoodwink_acorn_shot","Bandit's Net keeps the Acorn Shot opening");
   hoodGuide.Advance("hoodwink_acorn_shot");
   hood.LevelButtons=6; // W and E
   Check(hoodGuide.NextSkill()=="hoodwink_bushwhack","Bandit's Net puts Bushwhack ahead of Scurry at level two");
   hood.LevelButtons=4;
   Check(hoodGuide.NextSkill()=="hoodwink_scurry","A locked Bushwhack leaves Scurry available");
   hood.LevelButtons=0;
   Check(hoodGuide.Forecast().NextSkill=="Bushwhack","The estimated level-two plan agrees with the HUD");
   hood.RemoveGear("bandits_net");
   Check(hoodGuide.NextSkill()=="hoodwink_scurry","Without Bandit's Net the default order still applies");
   var lina=new Run{Hero="npc_dota_hero_lina",LevelButtons=6,Relics={"dancing_dragon","smoldering_soul"}};
   var linaGuide=new Coach(lina);
   lina.Owned.AddRange(new[]{"item_greater_crit","item_monkey_king_bar"});
   Check(linaGuide.NextSkill()=="lina_fiery_soul","Two boosted follow-ups favor the invested attack build");
   lina.Owned=new List<string>{"item_kaya","item_octarine_core"};
   Check(linaGuide.NextSkill()=="lina_light_strike_array","The same souvenirs favor Light Strike Array for a caster");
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
   Check(guide.Vendors().First(v=>v.Id.StartsWith("tonko.")).Id=="tonko.cooldown_reduction","Mars at Keeno");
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
   log(souvenirs+" souvenir skill orders · every combination of visible buttons and removal across "+DB.Heroes.Count+" heroes");
   log(starts+" openings simulated through 14 points with and without early unlocks");
   log("31 video chapters · skill priorities, visible buttons, hero items, vendors, early unlocks and duplicate auras");
 }
}
}
