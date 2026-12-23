using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckGyroBuild(string[] files,Action<string> log){
    var reader=new Reader();var eye=new Vision();var run=new Run();var profile=new Profile();
    for(int i=0;i<files.Length;i++)
    using(var shot=new Bitmap(files[i])){
       var lines=reader.Scan(shot);var screen=new Plane(shot);
       for(int pass=0;pass<3;pass++){
          eye=eye.ForFrame();
          var step=eye.Evaluate(lines,screen,run.Clone(),profile);
          if(i==2)Check(step.Marks.Count==0&&step.State.Owned.SequenceEqual(run.Owned),"Encore · selected enemy does not replace gear or get advice");
          run=step.State;
          if(pass!=2)continue;
          Check(run.Hero=="npc_dota_hero_gyrocopter"&&run.Relics.SetEquals(new[]{"napalm_array"}),"Gyro · Napalm only on frame "+i);
          if(i<2)Check(run.Stage==9&&run.Ranks.Take(4).SequenceEqual(new[]{4,4,4,2}),"Gyro · ability layout and stage "+i);
          if(i==1)Check(run.Gold==1115&&step.Marks.Single().Box.Contains(2246,995),"Gyro · mark the Rare gem and use the current wallet");
          log("Gyro · "+step.Summary+" · "+run.Gold+" gold · only Napalm Array");
       }
    }
    // Never combine provisional observations separated by another unit's HUD.
    var fresh=new Vision();fresh.Arm(run.Hero,true);
    var state=new Run{Hero=run.Hero};
    using(var gyro=new Bitmap(files[1]))
    using(var enemy=new Bitmap(files[2])){
       var a=reader.Scan(gyro);var p=new Plane(gyro);
       fresh.Evaluate(a,p,state,profile);
       fresh.Evaluate(reader.Scan(enemy),new Plane(enemy),state,profile);
       fresh.Evaluate(a,p,state,profile);
       Check(state.Relics.Count==0,"No souvenir from non-consecutive frames");
       fresh.Evaluate(a,p,state,profile);
       Check(state.Relics.SetEquals(new[]{"napalm_array"}),"Confirm a second consistent HUD");
    }
 }
 static void CheckSouvenirItems(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_gyrocopter",Stage=9,Gold=6000};
    var c=new Coach(run);
    var plain=c.Items();
    run.AddRelic("napalm_array");
    var picks=c.Items();
    var raw=picks.Single(p=>p.Id=="item_greater_crit");
    Check(raw.Goal==raw.Id&&raw.Why.Contains("Napalm Array")&&raw.Why.Contains("attack damage")&&
       raw.Score>plain.Single(p=>p.Id==raw.Id).Score,"Napalm prioritizes attack damage");
    Check(picks.Single(p=>p.Id=="item_demon_edge").Why.Contains("Napalm Array"),"Napalm goal carries to components");
    Check(picks.Single(p=>p.Id=="item_soul_booster").Score<.1,"Souvenir cannot override avoid list");
    var penalty=Drawback.Parse("DAMAGE: -5");
    var damageCost=penalty.Cost(run);
    run.RemoveGear("napalm_array");
    Check(c.Items().Select(p=>p.Score).SequenceEqual(plain.Select(p=>p.Score))&&penalty.Cost(run)==damageCost,
       "Removing the souvenir restores item priorities and leaves pooled Eldritch estimates unchanged");
    run.AddRelic("shopkeepers_favor");
    Check(c.Items().Select(p=>p.Score).SequenceEqual(plain.Select(p=>p.Score)),"An economy souvenir does not select a damage build");
    run.RemoveGear("shopkeepers_favor");
    var extra=run.Clone();extra.AddRelic("mark");
    Check(new Coach(extra).Items().Any(p=>p.Source=="mark"&&p.Why.Contains("attack damage")),
       "Shared Shodo Tanto rewards attack damage");
    extra.AddRelic("berserkers_blood");
    Check(Drawback.Parse("MANA: -30").Cost(extra)==0,"Berserker's Blood removes the mana penalty");
    var mars=new Run{Hero="npc_dota_hero_mars",Lives=2};
    var guideForMars=new Coach(mars);
    var baseOption=guideForMars.Vendors().First(p=>p.Id=="tonko.cooldown_reduction");
    mars.AddRelic("boomstick");
    var keeno=guideForMars.Vendors().Where(p=>p.Id.StartsWith("tonko.")).ToList();
    Check(keeno.First().Id=="tonko.aoe_bonus"&&keeno.Any(p=>p.Id==baseOption.Id&&p.Source=="boomstick"&&p.Score>baseOption.Score),
       "Boomstick improves the fallback trade without replacing the video choice");
    mars.Lives=0;
    Check(SouvenirItems.VendorSource(mars,"zappy.spell_amp")==null,"No preference for trading resistance on the last life");
    using(var image=new Bitmap(2560,1440)){
       var plane=new Plane(image);var eye=new Vision();eye.Arm(run.Hero,true);
       var lines=new List<Readout>{Line("Re-roll Shop FREE (2)",1250,1171),Line("6,000",1053,1170),
          Line("Daedalus",372,160),Line("TOTAL: 5,200",372,332),
          Line("Octarine Core",775,160),Line("TOTAL: 4,800",775,332)};
       Func<Mark> pick=()=>eye.Evaluate(lines,plane,run.Clone(),new Profile()).Marks.FirstOrDefault();
       var before=pick();
       run.AddRelic("napalm_array");var after=pick();
       log("Same offers · "+(before==null?"none":before.Title)+" → "+(after==null?"none":after.Title+" · "+after.Why));
       Check(before!=null&&before.Title=="BUY · Octarine Core"&&after!=null&&after.Title=="BUY · Daedalus"&&
          after.Why.Contains("Napalm Array"),"Confirmed souvenir redirects the planned purchase");
       run.Owned.Add("item_greater_crit");
       Check(pick().Title!="BUY · Daedalus","No duplicate souvenir goal");
       run.RemoveGear("item_greater_crit");lines[1].Text="4,900";
       run.Lives=2;
       var protect=pick();
       Check(protect.Title=="SAVE"&&protect.Why.Contains("300"),"Preserve the stronger Napalm route · "+protect.Title);
       using(var g=Graphics.FromImage(image))g.FillRectangle(Brushes.BlueViolet,455,194,34,33);
       plane=new Plane(image);
       var held=eye.Evaluate(lines,plane,run.Clone(),new Profile());
       var saved=held.Marks.First();
       var visible=held.Display(false,true);
       Check(visible.Single(m=>!m.Badge).HideFocus&&visible.Any(m=>!m.Gold&&m.Badge&&m.ItemId=="item_greater_crit")&&
          held.Display(true,true).Count==0,"Keep the Daedalus outline and item plan without the save prompt");
       using(var hud=new Bitmap(1920,1080)){
          Desk.Stamp(hud,visible,0,0);
          hud.Save(System.IO.Path.Combine(DB.Root,"plan-overlay.png"));
       }
       var plan=new Coach(held.State).Forecast();
       Check(plan.Direction=="Attack damage"&&plan.Goals.Contains("Daedalus")&&plan.Budget.Contains("300")&&
          plan.FinalBuild.Contains("Daedalus"),"Pinned goal and budget agree with the next action");
       held.State.Owned.Add("item_octarine_core");held.State.Gold=100;
       Check(!new Coach(held.State).Forecast().Budget.Contains("300"),"Ignored recommendation invalidates old shortfall");
       Check(saved.Title=="SAVE"&&saved.Why.Contains("300"),"Show exact gap after confirmed pin · "+saved.Title);
    }
    var rocket=new Run{Hero=run.Hero};rocket.AddRelic("rocket_rig");
    Check(new Coach(rocket).NextSkill()=="gyrocopter_rocket_barrage_dc","Rocket Rig takes the Q-first video opening");
    rocket.RemoveGear("rocket_rig");rocket.AddRelic("napalm_array");
    Check(new Coach(rocket).NextSkill()=="gyrocopter_flak_cannon","Napalm takes the E-first video opening");
    var invested=new Run{Hero=run.Hero,Stage=11,Lives=2,Owned=new List<string>{"item_greater_crit","item_monkey_king_bar","item_satanic"}};
    invested.AddRelic("rocket_rig");
    var late=new Coach(invested).Items();
    Check(late.First(p=>!FinalBoss.IsEscape(p.Id)&&p.Goal==p.Id).Id!="item_octarine_core"&&
       late.Any(p=>Coach.DamageItem(p.Id)&&p.Goal==p.Id&&p.Why.Contains("attack build")),
       "Late Rocket Rig preserves an invested attack build · "+string.Join(", ",late.Take(6).Select(p=>p.Label)));
    int count=0;
    foreach(var hero in DB.Heroes){
       var state=new Run{Hero=hero,Stage=9};var coach=new Coach(state);
       var normal=coach.Items().ToDictionary(p=>p.Id);
       Check(normal.Values.All(p=>p.Id.StartsWith("item_")&&!p.Id.StartsWith("item_dark_carnival_")&&
          !p.Label.StartsWith("#")),"No internal IDs or affixes in items for "+hero);
       var links=DB.Links.Where(pair=>pair.Value.Any(DB.Skills[hero].Contains)).Select(pair=>pair.Key).ToArray();
       Check(links.Length==(hero.EndsWith("_invoker")?5:4),"Unique opening souvenirs for "+hero+" · "+links.Length);
       foreach(var id in links){
          var trial=state.Clone();trial.AddRelic(id);
          var guide=new Coach(trial);
          var gear=guide.Items();
          Check(gear.Any(p=>p.Source==id&&p.Goal==p.Id||p.Source==id&&p.Goal==null&&normal.ContainsKey(p.Id)&&p.Score>normal[p.Id].Score),
                "Missing item adjustment for "+id+" · "+hero);
          for(int point=0;point<14;point++){
             string next=guide.NextSkill();
             Check(guide.CanLearn(Array.IndexOf(DB.Skills[hero],next)),"Legal path · "+id+" point "+(point+1));
             guide.Advance(next);
          }
          count++;
       }
    }
    log("Souvenir builds · "+count+" hero-specific choices across "+DB.Heroes.Count+" heroes · gear changes and 14 legal points each");
 }
}
}
