using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckHearts(string[] files,Action<string> log){
    foreach(string name in new[]{"oracle-09-","gyro-01-","oracle-14-"}){
       bool gyro=name.StartsWith("gyro"),final=name=="oracle-14-";
       var r=new Run{Hero=gyro?"npc_dota_hero_gyrocopter":"npc_dota_hero_oracle"};
       var eye=new Vision{ObserveOnly=true};eye.Arm(r.Hero);
       Func<string,Reading> capture=prefix=>{
          using(var image=new Bitmap(files.Single(p=>System.IO.Path.GetFileName(p).StartsWith(prefix)))){
             eye=eye.ForFrame();
             var lines=new Reader().Scan(image);
             var result=eye.Evaluate(lines,new Plane(image),r.Clone(),new Profile());
             r=result.State;return result;
          }
       };
       var first=capture(name);
       Check(r.TeamLives<0&&first.Facts.Fields.Where(f=>f.Key.StartsWith("Ally lives ")).Count(f=>f.Confidence==VisionFacts.Unsure)==3,
          "A single portrait bar stays provisional · "+name);
       var read=final?first:capture(gyro?"gyro-02-":"oracle-10-");
       if(gyro)Check(r.SocketWeight("item_ultimate_scepter")>=9,"Confirmed host preserves three rare and one uncommon augment");
       Check(read.Display(false,true).Count==0,"No advice when only observing");
       string expected=gyro?"0,2,1":final?"4,1,3":"2,0,2";
       string seen=string.Join(",",read.Facts.Fields.Where(f=>f.Key.StartsWith("Ally lives ")).Select(f=>f.Value));
       log(name+" · "+(r.Lives<0?"unconfirmed":r.Lives.ToString())+" own · "+seen+" on teammates"+(final||gyro?" (provisional)":""));
       if(gyro)Check(first.Facts.Get("Player hearts").Value!=read.Facts.Get("Player hearts").Value&&
          r.Lives<0&&r.TeamLives<0&&r.AllyLives.SequenceEqual(new[]{0,2,-1}),"Changed personal hearts remain provisional · "+first.Facts.Get("Player hearts").Value+" -> "+read.Facts.Get("Player hearts").Value+" allies "+string.Join("/",r.AllyLives));
       else Check(r.Lives==(final?3:1)&&(final||r.TeamLives==5),"Separate personal and team lives · "+name);
       Check(seen==expected,"Read teammates independently · "+name);
    }
 }
 sealed class PlanDesk:Desk {
    internal void Press(int x,int y){
       OnMouseDown(new System.Windows.Forms.MouseEventArgs(System.Windows.Forms.MouseButtons.Left,1,x,y,0));
    }
 }
 static void CheckPlanPage(Action<string> log){
    using(var desk=new PlanDesk())using(var pic=new Bitmap(1192,788))using(var canvas=Graphics.FromImage(pic)){
       desk.Draw(canvas,pic.Size);
       desk.Press(424,41);
       Check(desk.Tab==1&&desk.Detail==Desk.PlanSection,"Run guide opens directly on the plan");
       desk.R=new Run{Hero="npc_dota_hero_gyrocopter",Stage=9,Lives=2,Gold=4900};
       desk.R.AddRelic("napalm_array");desk.R.Owned.Add("item_power_treads");
       desk.Draw(canvas,pic.Size);
       Check(desk.Text.StartsWith("Midway Guide "+System.Windows.Forms.Application.ProductVersion+" "),"Title matches executable version");
       pic.Save(System.IO.Path.Combine(DB.Root,"plan.png"));
       var boots=new Coach(desk.R).Forecast().Loadout.Boots;
       desk.R.Owned.Add(boots);
       desk.Draw(canvas,pic.Size);desk.Press(200,644);
       Check(desk.R.EndgamePins[0]==boots&&desk.R.Owned.Count==2,"Pin owned boots directly from the plan");
       desk.Draw(canvas,pic.Size);desk.Press(200,644);
       Check(!desk.R.EndgamePins.Any&&desk.R.Owned.Contains(boots),"Reset a plan pin without removing the item");
       desk.Press(171,299);
       Check(desk.Detail==0,"Items page remains available");
       desk.Draw(canvas,pic.Size);desk.Press(65,299);
       Check(desk.Detail==Desk.PlanSection,"Return to plan");
       desk.Draw(canvas,pic.Size);
       bool initial=desk.P.HidePlan;
       desk.Press(665,361);
       Check(desk.P.HidePlan!=initial&&Profile.Load().HidePlan!=initial,"Persist the panel toggle");
       desk.Draw(canvas,pic.Size);desk.Press(665,361);
       Check(desk.P.HidePlan==initial&&Profile.Load().HidePlan==initial,"Restore the initial panel setting");
       desk.R=new Run{Hero="npc_dota_hero_snapfire",Stage=8,Gold=9259,Owned=new List<string>{"item_kaya_and_sange","item_boots","item_aether_lens"}};
       desk.R.AddRelic("dragon_shells");
       var original=PlanNote.Context(desk.R);
       desk.Draw(canvas,pic.Size);desk.Press(526,361);
       Check(desk.RecipeItem=="item_dc_force_boots","Recipes opens the current build target");
       desk.Draw(canvas,pic.Size);pic.Save(System.IO.Path.Combine(DB.Root,"recipe.png"));
       desk.Press(690,523);
       Check(desk.RecipeItem=="item_force_staff","Inspect a nested recipe");
       desk.Draw(canvas,pic.Size);desk.Press(82,361);
       Check(desk.RecipeItem=="item_dc_force_boots","Return to the parent recipe");
       desk.Draw(canvas,pic.Size);desk.Press(82,361);
       Check(desk.RecipeItem==null&&PlanNote.Context(desk.R)==original,"Leave recipes without changing the run");
       desk.Draw(canvas,pic.Size);desk.Press(171,299);desk.Draw(canvas,pic.Size);
       desk.Press(720,399);
       Check(desk.RecipeItem!=null&&PlanNote.Context(desk.R)==original,"Items row offers separate recipe and add actions");
       var doublePart=new Run{Hero="npc_dota_hero_snapfire",Owned=new List<string>{"item_bracer"}};
       Check(BuildPlan.Remaining(doublePart,"item_dc_vambrace")==1495,"One Bracer counts only once");
       doublePart.Owned.Add("item_bracer");
       Check(BuildPlan.Remaining(doublePart,"item_dc_vambrace")==990,"Two Bracers leave the recipe price");
       doublePart.Hero="npc_dota_hero_sniper";
       Check(BuildPlan.Remaining(doublePart,"item_dc_vambrace")==990,"Already holding both limited starters unlocks the same recipe");
       log("Desktop · Plan, Items, nested recipes, duplicate parts and persistent panel controls");
    }
 }
 static void CheckReplacement(Action<string> log){
    using(var frame=new Bitmap(2560,1440)){
       var ids=new[]{"item_bracer","item_power_treads","item_heart","item_monkey_king_bar","item_greater_crit","item_ultimate_scepter"};
       using(var g=Graphics.FromImage(frame)){
          g.Clear(Color.Black);g.FillRectangle(Brushes.Gray,1471,1248,1,135);
          g.FillRectangle(Brushes.Gray,1736,1248,1,135);
          for(int i=0;i<6;i++)g.DrawImage(Art.Icons[ids[i]],1477+88*(i%3),1257+64*(i/3),81,60);
       }
       var r=new Run{Hero=DB.Sniper,Stage=13,Lives=3};
       var eye=new Vision();eye.Arm(r.Hero,true);
       var lines=new List<Readout>{Line("Sniper",729,1218),Line("Re-roll Shop 190",1250,1171),Line("2,400",1053,1170),
          Line(DB.Name(FinalBoss.Euls),372,160),Line("TOTAL: 2,600",372,332),
          Line("Yasha",775,160),Line("TOTAL: 8,800",775,332)};
       Func<Reading> step=()=>{var read=eye.Evaluate(lines,new Plane(frame),r.Clone(),new Profile());r=read.State;return read;};
       step();var inspect=step();
       Check(inspect.Summary.Contains("CHECK · Bracer")&&inspect.Marks.First().Why.Contains("Eul"),
          "Request quote for a specific replacement · "+inspect.Summary+" · "+string.Join(" ",r.Owned));
       lines.Add(Line("Bracer",1260,785));lines.Add(Line("Sell Price: 250",1260,876));
       step();Check(!step().Summary.Contains("SELL"),"Unseen sockets do not prove a safe sale");
       lines.Add(Line("Empty sockets: 1/1",1260,826));
       Check(!step().Summary.Contains("SELL"),"Require consistent sale quote and empty sockets");
       var sell=step();
       Check(sell.Summary.Contains("SELL · Bracer")&&sell.Marks[0].Why.Contains("250")&&sell.Marks[0].Why.Contains("Eul")&&
          r.Gold==2400&&r.Owned.Contains("item_bracer"),"No speculative proceeds · "+sell.Summary);
       using(var g=Graphics.FromImage(frame))using(var cloth=new SolidBrush(Color.FromArgb(89,77,74)))g.FillRectangle(cloth,1477,1257,81,60);
       Check(!step().Summary.Contains("BUY"),"Wait for proceeds");
       lines[2].Text="2,650";var bought=step();
       Check(bought.Marks.First().PurchaseName==DB.Name(FinalBoss.Euls)&&!r.Owned.Contains("item_bracer"),"Recheck sale and quoted escape");
       using(var g=Graphics.FromImage(frame)){
          g.DrawImage(Art.Icons["item_bracer"],1477,1257,81,60);
          g.DrawImage(Art.Icons[FinalBoss.Euls],1483,1386,68,44);
       }
       lines.RemoveAll(t=>t.Text.Contains("Sell Price")||t.Text.Contains("Empty sockets"));
       lines[3].Text="Crystalys";
       step();var pack=step();
       Check(pack.Primary.Title.StartsWith("EQUIP · Eul")&&pack.Backstage.Action==pack.Primary.Title&&pack.Display(true,true).Count==0,
          "Keep the backpack escape on the Plan tab without a shop prompt · "+pack.Summary+" · "+string.Join(",",r.Owned));
       log("Replacement · Bracer for Eul's · quote, gear and proceeds rechecked");
    }
 }
 static void CheckPlanning(Action<string> log){
    CheckStrategy(log);
    CheckRecipeAudit(log);
    CheckCasterShopping(log);
    CheckHoverPaths(log);
    CheckShopGrades(log);
    CheckBuildSpending(log);
    CheckReplacement(log);
    var noLives=new Run{Hero=DB.Sniper,Stage=12,Lives=0,Gold=500};
    var saving=new Coach(noLives).Forecast();
    Check(saving.Focus=="Extra life"&&saving.Budget.Contains("300 short"),"Personal life first · "+saving.Budget);
    var pivot=new Run{Hero="npc_dota_hero_gyrocopter",Stage=6,Owned=new List<string>{"item_greater_crit","item_monkey_king_bar"}};
    pivot.Ranks=new[]{1,1,1,0,0,0,0};
    Check(SingleUpgrade(pivot,"gyrocopter_flak_cannon",Brushes.Orchid,true).Title=="CHECK AUGMENTS",
       "Matching art and rarity need a modifier check");
    pivot.Ranks=new int[7];
    pivot.AddRelic("napalm_array");pivot.AddRelic("rocket_rig");
    Check(new Coach(pivot).NextSkill()=="gyrocopter_flak_cannon","Attack investment favors Flak among compatible paths");
    pivot.Ranks=new[]{1,1,1,0,0,0,0};
    double attackScore=new Coach(pivot).Augments().First(p=>p.Id.StartsWith("gyrocopter_flak_cannon_")).Score;
    pivot.Ranks=new int[7];
    pivot.Owned=new List<string>{"item_kaya","item_octarine_core"};
    Check(new Coach(pivot).NextSkill()=="gyrocopter_rocket_barrage_dc","Spell investment favors barrage among compatible paths");
    pivot.Ranks=new[]{1,1,1,0,0,0,0};
    Check(attackScore>new Coach(pivot).Augments().First(p=>p.Id.StartsWith("gyrocopter_flak_cannon_")).Score,
       "Same souvenirs, different investment changes Flak augment value");
    var strong=new Run{Hero=DB.Sniper,Stage=10,Lives=2,Owned=new List<string>{"item_greater_crit","item_monkey_king_bar"}};
    strong.AddRelic("tag_team");
    var one=new Coach(strong).Items().First(p=>p.Id=="item_mjollnir");
    strong.AddRelic("berserkers_blood");
    var two=new Coach(strong).Items().First(p=>p.Id=="item_mjollnir");
    Check(one.Score<.10&&two.Goal==two.Id&&two.Why.Contains("attack speed")&&two.Why.Contains("Video"),
       "Two matching stats and invested gear required for a video exception · "+two.Why);
    var mystic=new Run{Hero=DB.Sniper,Stage=11,Owned=new List<string>{"item_mystic_staff","item_cyclone"}};
    Check(!new Coach(mystic).Forecast().FinalBuild.Contains("Mystic Staff"),"Avoid counting Wind Waker ingredients as final slots");
    foreach(string hero in DB.Heroes){
       var state=new Run{Hero=hero,Stage=9,Lives=2,Gold=4900};
       var plan=new Coach(state).Forecast();
       Check(plan.FinalBuild.Contains("Wind Waker")&&plan.Boss.Contains("3")&&plan.Goals.Contains("Eul")&&
          plan.NextSkill==DB.Name(new Coach(state).NextSkill()),"A linked plan before the finale for "+hero);
    }
    using(var image=new Bitmap(2560,1440)){
       var eye=new Vision();var r=new Run{Hero="npc_dota_hero_oracle",Stage=12,Lives=1};
       eye.Arm(r.Hero,true);
       var lines=new List<Readout>{Line("C' Re-roll Shop 190",1250,1171),Line("1,303",1053,1170),
          Line("Crystalys",372,160),Line("TOTAL: 8,200",372,332),
          Line("Yasha",775,160),Line("TOTAL: 8,800",775,332)};
       var plane=new Plane(image);
       Func<Reading> step=()=>{var read=eye.Evaluate(lines,plane,r.Clone(),new Profile());r=read.State;return read;};
       step();Check(!step().Summary.Contains("REROLL"),"Keep 800 for life and at least 500 for a purchase");
       lines[1].Text="5,900";step();var paid=step();
       Check(paid.Marks.First().Title=="REROLL"&&paid.Marks.First().Why.Contains("190")&&
          paid.Marks.First().Why.Contains("Eul"),"Affordable, bounded search for Eul's · "+paid.Summary);
       Check(paid.Backstage.Focus.Contains("Eul")&&paid.Backstage.Budget.StartsWith("Est. "),"Display the search target as an estimate");
       Check(paid.Display(false,true).Single(m=>!m.Badge).HideFocus&&paid.Display(true,true).Count==0&&
          paid.Backstage.Action==paid.Primary.Title,"Keep the reroll on the Plan tab only");
       lines[3].Text="TOTAL: 8,400";Check(!step().Summary.Contains("REROLL"),"Recheck a changed quote on the same offer");step();
       lines[1].Text="5,710";Check(!step().Summary.Contains("REROLL"),"Wait for the new offers after a roll");
       Check(r.Budget.Used==0,"Wallet alone cannot confirm a roll");
       lines[2].Text="Butterfly";step();Check(step().Summary.Contains("REROLL"),"Recheck the new wallet and target");
       lines[1].Text="5,520";lines[2].Text="Crystalys";step();
       Check(!step().Summary.Contains("REROLL"),"Stop at the paid roll limit");
       r.Stage=8;r.Lives=0;lines[1].Text="500";
       lines.Add(Line("LIVES",1972,958));lines.Add(Line("680",1972,1095));
       var life=step();
       Check(life.Backstage.Focus=="Extra life"&&life.Backstage.Budget.Contains("180 short")&&life.Primary.Why.Contains("180")&&
          life.Display(true,true).Single()==life.Primary&&life.Display(false,true).Contains(life.Primary),
          "One exact discounted life price across displays · "+life.Backstage.Budget);
       log("Budget · life and Eul's reserves, changed offers, two paid rolls at most");
    }
 }
}
}
