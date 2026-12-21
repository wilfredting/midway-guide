using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace Midway {
public static partial class Program {
 static void CheckShopPins(Action<string> log,Profile profile){
   if(!Art.Items.ContainsKey("item_vladmir"))return;
   using(var image=new Bitmap(2560,1440)){
     var run=new Run{Hero="npc_dota_hero_kunkka",Stage=10,Lives=2};
     run.Owned.Add("item_ring_of_basilius");
     var reader=new Vision(true);reader.Arm(run.Hero);
     var gold=Line("900",1040,1171);
     var cost=Line("TOTAL: 2,275",775,332);
     var lines=new List<Readout>{
       Line("Re-roll Shop",1250,1171),gold,cost,Line("Vladmir's Offering",775,160),
       Line("TOTAL: 3,750",1580,332),Line("Soul Booster",1580,160),
       Line("Morbid Mask",775,867),Line("900",724,892)
     };
     var plane=new Plane(image);
     Func<List<Mark>> read=()=>reader.Evaluate(lines,plane,run.Clone(),profile).Marks;
     var marks=read();
     Check(marks.Count==1&&marks[0].Title=="BUY · Morbid Mask"&&marks[0].Box.Contains(752,897),
        "Buy a useful component without locking a plain recipe");
     run.Ranks[0]=2;
     lines.AddRange(new[]{
       Line("Blades of Attack",775,409),Line("1,250",724,435),
       Line("Torrent",760,468),Line("CHARGES: +1",760,495),Line("RARE",775,532)
     });
     cost.Text="TOTAL: 2,575";
     marks=read();
     Check(marks.Count==2&&marks[0].Title=="BUY · Morbid Mask"&&marks[0].Box.Contains(752,897)&&
        marks[1].Title=="PIN · Vladmir's Offering"&&marks[1].Gold&&marks[1].Box.Contains(875,210)&&
        marks[1].Why.Contains("1,250")&&marks[1].Why.Contains("Torrent"),
        "Buy a component and preserve the separate rare bonus using its price after the purchase");
     lines.Add(Line("Gold: 5500",1280,670));
     gold.Text="0";
     Check(!read().Any(m=>m.Title.StartsWith("BUY")),"A tooltip cannot overrule an empty shop wallet");
     lines.RemoveAt(lines.Count-1);gold.Text="900";
     lines.Add(Line("TOTAL: 900",775,332));
     Check(!read().Any(m=>m.Title.Contains("Vladmir")||m.Title.Contains("Morbid Mask")),
       "Conflicting totals cannot trigger contradictory buy and pin advice");
     lines.RemoveAt(lines.Count-1);
     int original=lines.Count;
     lines.AddRange(new[]{
       Line("Aghanim's Scepter",372,160),Line("TOTAL: 4,200",372,332),
       Line("Octarine Core",1178,160),Line("TOTAL: 3,600",1178,332),Line("TOTAL: 3,600",1178,332)
     });
     marks=read();
     Check(marks.Count==2&&marks[0].Title=="BUY · Morbid Mask"&&marks[1].Title=="PIN · Vladmir's Offering",
       "Do not lock two unrelated expensive projects on top of the current build");
     run.Owned.Add("item_soul_booster");
     Check(read().Count==2,"Owned Soul Booster alone does not warrant an extra pin");
     lines.AddRange(new[]{Line("Tiara of Selemene",1178,407),Line("1,700 v 1,300",1127,433)});
     marks=read();
     Check(marks.Count==2&&marks[1].Gold&&marks[1].Title=="PIN · Vladmir's Offering"&&marks[1].Box.Contains(875,210),
       "A discount and a lower value pin do not justify two commitments");
     using(var overlay=new Bitmap(image.Width,image.Height)){
       using(var g=Graphics.FromImage(overlay))Ink.DrawMarks(g,marks,overlay.Size,0,0);
       int cx=875;
       {
         Check(overlay.GetPixel(cx-20,210).ToArgb()==Ink.Gold.ToArgb()&&
           overlay.GetPixel(cx+20,210).ToArgb()==Ink.Gold.ToArgb()&&overlay.GetPixel(cx,210).A==0&&
           Enumerable.Range(161,24).All(y=>overlay.GetPixel(cx,y).A==0),
           "Gold square frames the pushpin and leaves the recipe title clear at 1440p");
       }
     }
     gold.Text="0";marks=read();
     Check(marks.Count==1&&marks[0].Gold&&(marks[0].Box.Contains(875,210)||marks[0].Box.Contains(1278,210)),
       "An empty wallet cannot support both exceptional offers · "+string.Join("/",marks.Select(m=>m.Title)));
     gold.Text="900";
     using(var g=Graphics.FromImage(image))g.FillEllipse(Brushes.MediumPurple,1260,192,36,36);
     plane=new Plane(image);marks=read();
     Check(marks.Count==1&&marks[0].Title=="BUY · Morbid Mask",
        "Count the existing Octarine pin against the budget · "+string.Join("/",marks.Select(m=>m.Title)));
     run.Owned.Remove("item_soul_booster");
     run.Stage=13;
     Check(!read().Any(m=>m.Gold),"No future shop pins on the last stage");
     run.Stage=10;
     lines.RemoveRange(original,lines.Count-original);
     using(var g=Graphics.FromImage(image))g.Clear(Color.Black);
     plane=new Plane(image);
     log("Multiple ranked shop pins, OCR duplicates, zero balance, purple pin and last stage");
     run.AllyAuras.Add("item_vladmir");
     Check(!read().Any(m=>m.Title.Contains("Vladmir")||m.Title.Contains("Morbid Mask")),"No duplicate aura plan");
     run.AllyAuras.Clear();
     gold.Text="2,575";
     Check(!read().Any(m=>m.Title.StartsWith("PIN")),"No pin when the finished item is affordable");
     gold.Text="0";cost.Text="TOTAL: 1,675";run.Owned.Add("item_lifesteal");
     marks=read();
     Check(marks.Count==1&&marks[0].Title=="PIN · Vladmir's Offering"&&marks[0].Why.Contains("1,250"),"Pin stays after buying another component");
     gold.Text="900";cost.Text="TOTAL: 2,575";run.Owned.Remove("item_lifesteal");
     using(var g=Graphics.FromImage(image))g.FillEllipse(Brushes.MediumPurple,857,192,36,36);
     plane=new Plane(image);marks=read();
     Check(marks.Count==1&&marks[0].Title=="BUY · Morbid Mask","Already pinned item keeps only the buy marker");
     run.AllyAuras.Add("item_vladmir");
     Check(read().Any(m=>m.Title=="UNPIN · Vladmir's Offering"&&m.Box.Contains(875,210)),"Release duplicate aura pin");
     log("Shop buy and pin, shortfall, completed purchase, allied aura, affordability and existing pin");
   }
 }
 static void CheckUnpin(Action<string> log,Profile profile){
   if(!Art.Items.ContainsKey("item_pavise"))return;
   using(var image=new Bitmap(2560,1440)){
     var r=new Run{Hero="npc_dota_hero_windrunner",Stage=9};
     var gold=Line("602",1053,1170);
     var lines=new List<Readout>{
        gold,Line("Re-roll Shop",1250,1171),Line("Pavise",372,160),Line("TOTAL: 1,075",372,332),
        Line("Monkey King Bar",775,160),Line("TOTAL: 3,300",775,332),
        Line("Aghanim's Shard",1178,160),Line("Aghanim's Shard",1178,389),Line("1,148",1178,414),
        Line("Augments",1978,156),Line("Shackleshot",1894,210),Line("1,000",1972,335)
     };
     r.Owned.Add("item_demon_edge");
     var eye=new Vision(true);eye.Arm(r.Hero);
     Func<List<Mark>> scan=()=>eye.Evaluate(lines,new Plane(image),r.Clone(),profile).Marks;
     Check(!scan().Any(m=>m.Title.StartsWith("UNPIN")),"No removal suggested before a purple pin");
     using(var g=Graphics.FromImage(image)){
        foreach(int x in new[]{472,875,1278})g.FillEllipse(Brushes.MediumPurple,x-18,192,36,36);
        g.FillEllipse(Brushes.MediumPurple,2143,155,36,36);
     }
     var marks=scan();
     Func<string,int,int,bool> release=(label,x,y)=>marks.Any(m=>m.Title=="UNPIN · "+label&&
         m.ShopPin&&m.Tint==Ink.Red&&m.Box.Contains(x,y)&&m.Why.Length>0);
     Check(release("Pavise",472,210)&&release("Shackleshot",2161,173),"Call out weak recipe and side augment on their actual pins");
     Check(!release("Monkey King Bar",875,210)&&marks.Any(m=>m.Title=="SAVE"&&m.Why.Contains("Monkey King Bar")),"Keep a supported damage build · "+string.Join("/",marks.Select(m=>m.Title+" "+m.Why)));
     r.Stage=13;marks=scan();
     Check(release("Aghanim's Shard",1278,210)&&release("Monkey King Bar",875,210),"Last shop includes a standalone pin without TOTAL");
     Check(!marks.Any(m=>m.Title.StartsWith("PIN")||m.Title.StartsWith("BUY")),"Do not re-pin or buy the same offers");
     lines[8].Text="1,1?8";marks=scan();
     Check(!release("Aghanim's Shard",1278,210),"An illegible standalone price does not prove a shortfall");
     using(var g=Graphics.FromImage(image))g.Clear(Color.Black);
     Check(!scan().Any(m=>m.Title.StartsWith("UNPIN")),"Release advice clears after the player unpins");
     log("UNPIN · poor fit, weak augment, supported MKB, standalone Shard, last shop and removal");
   }
 }
 static void CheckScreens(Action<string> log,Profile profile){
   // The guide yields the entire overlay to the separate app, even if
   // a previous shop had advice or the sideshow scoreboard is still up.
   using(var frame=new Bitmap(2560,1440)){
      var eye=new Vision();var screen=new Plane(frame);
      var state=new Run{Stage=9,Lives=2,Gold=3200};eye.Arm(state.Hero,true);
      var shop=new List<Readout>{Line("Re-roll Shop 118",1250,1171),Line("3,200",1053,1170),
         Line("Crystalys",372,160),Line("TOTAL: 2,000",372,332),
         Line("Desolator",775,160),Line("TOTAL: 3,440",775,332)};
      Func<List<Readout>,Reading> scan=lines=>{
         var read=eye.Evaluate(lines,screen,state,profile);state=read.State;return read;
      };
      Func<Reading,bool> visible=read=>read.Display(false,true).Any(m=>m.Panel!=null&&!m.HideSide);
      Check(visible(scan(shop)),"Show the plan in the shop even without a header");
      var fight=scan(new List<Readout>{Line("Stage 1: Finale",1180,5),Line("Defeat Boss",90,210),
         Line("Get Backstage",90,266),Line("Choose an augment",1250,890)});
      Check(!fight.ShoppingBreak&&!visible(fight),"An in-combat dialog cannot bring the plan back");
      var rest=scan(new List<Readout>{Line("Backstage",1180,30),Line("Go shopping",90,210)});
      Check(visible(rest)&&!rest.Display(true,true).Any(m=>m.Panel!=null),"Restore at the break and respect manual hide");
      Check(!visible(scan(new List<Readout>{Line("Stage 3-1",1180,20),Line("Survive",80,210)})),
         "Hide the panel on the first combat frame");
      log("Side panel · shop, boss dialog, Backstage, combat");
      foreach(string phase in new[]{"Remember","Shuffle","Escape!"}){
         var read=scan(new List<Readout>{Line("Mystery Shuffle",105,180),Line("Track the shuffling boxes",105,230),
            Line("Big Coin",105,370),Line(phase,1180,30)});
         Check(read.Marks.Count==0&&read.Display(false,true).Count==0&&state.Stage==9&&state.Gold==3200,
            "No guide overlay or build changes during "+phase);
      }
      Check(scan(shop).Display(false,true).Count>0,"Guide resumes on the next shop");
      log("Mystery Shuffle · guide hidden through Escape and restored at the shop");
   }
   CheckShopPins(log,profile);
   CheckUnpin(log,profile);
   var run=new Run{Hero="npc_dota_hero_kunkka"};
   var coach=new Coach(run);
   var pick=new Pick("item_buckler",.72,"defense");
   var offers=new List<Pick>{pick};
   var prices=new Dictionary<string,int>{{pick.Id,425}};
   Check(coach.Shop(offers,prices,0,false)==null,"Missing balance cannot approve purchase");
   run.Gold=173;
   Check(coach.Shop(offers,prices,0,false).Id!="item_buckler","Reject unaffordable Buckler");
   Check(!coach.Augments().Any(p=>p.Id.StartsWith("eldritch_")),"Never socket pure curse");
   var cases=new[]{"Lose 3% Movement Speed.","DAMAGE: -5","Spell Amplification: -1%","LOSE 5% ATTACK SPEED.","LOSE 10% MAX HEALTH.",
       "MANA: -30","Shop items cost 7% more Gold.","Strength: -3","Agility: -3","Lose 6 Intelligence.","ALL STATS: -2"};
   Check(cases.Select(Drawback.Parse).All(c=>c!=null&&c.Cost(run)>0),"All 11 tradeoffs parse");
   Check(Drawback.Parse("Eldritch Grasp")==null&&Drawback.Parse("Damage: +25%")==null,"Ignore spell name and positive modifiers");
   var slots=new Dictionary<string,Readout>{{"a",Line("A",900,550)},{"b",Line("B",1340,550)}};
   var penalty=Drawback.Rank(new[]{new Pick("a",.525,"a"),new Pick("b",.52,"b")},slots,
     new List<Readout>{Line("Lose 5% Attack Speed",900,957)},run,n=>n*4/3,true);
   Check(penalty.First().Id=="b"&&Math.Abs(penalty.Last().Score-.5168)<1e-9,"Apply one attack speed estimate to a close choice");
   var unknown=Drawback.Rank(new[]{new Pick("a",.54,"a")},slots,
     new List<Readout>{Line("ELDRITCH",900,957)},run,n=>n*4/3,true).Single();
   Check(Math.Abs(unknown.Score-.5315)<1e-9,"Only the full-item average is available without the stat");
   var katana=Vision.SpecialIcon(2089,473,n=>(int)Math.Round(n*4.0/3),true);
   Check(Math.Abs(katana.Left+katana.Width/2-1964)<=1&&Math.Abs(katana.Top+katana.Height/2-473)<=1,"Limited-offer icon center");
   log("11 Eldritch drawbacks, offer re-ranking, insufficient/unknown gold and side-column centering");
   if(!Art.Items.ContainsKey("item_vladmir"))return;
   using(var img=new Bitmap(2560,1440)){
      var r=new Run{Hero=DB.Sniper};var reader=new Vision();reader.Arm(r.Hero);
      var board=new List<Readout>{Line("Abilities",950,248),Line("Items",1560,248),Line("Lives",780,248),
         Line("Sniper",335,320),Line("Oracle",335,398),Line("Kunkka",335,474),Line("Axe",335,550)};
      using(var g=Graphics.FromImage(img)){
        g.Clear(Ink.Bg);g.DrawImage(Art.Icons["item_pipe"],1500,288,53,40);
        g.DrawImage(Art.Icons["item_vladmir"],1500,368,53,40);
      }
      var plane=new Plane(img);
      reader.Evaluate(board,plane,r,profile);
      Check(!r.Covered("item_vladmir"),"Scoreboard needs two readings");
      reader.Evaluate(board,plane,r,profile);
      Check(r.Covered("item_vladmir")&&!r.Covered("item_pipe"),"Only the ally's aura is counted");
      var copy=r.Clone();copy.IgnoredAuras.Add("item_vladmir");
      Check(r.Covered("item_vladmir")&&!copy.Covered("item_vladmir"),"Aura correction remains local to run");
      log("Scoreboard separates local and allied inventory, confirms repeated aura and respects correction");
      CheckAuras(log,profile);
      using(var g=Graphics.FromImage(img))g.Clear(Ink.Bg);
      var socket=new List<Readout>{Line("Choose a socket to apply this augment to",870,216),Line("Power Treads",840,415),Line("Empty",840,502)};
      r.Owned.Add("item_power_treads");
      var view=reader.Evaluate(socket,new Plane(img),r,profile);
      Check(view.Mode=="Socket"&&view.Marks.Count==1&&view.Marks[0].Box.Contains(940,518),"Center on empty socket");
      socket.RemoveAt(2);
      Check(reader.Evaluate(socket,new Plane(img),r,profile).Marks.Single().Title=="HOLD","No socket replacement without evidence");
      if(Art.Examples.ContainsKey("socket")){
         using(var g=Graphics.FromImage(img)){
           g.DrawImage(Art.Icons["item_power_treads"],1030,550,80,59);
           g.DrawImage(Art.Examples["socket"],1122,547,64,64);
         }
         var gear=reader.Evaluate(socket,new Plane(img),r,profile);
         Check(gear.Marks.Count==1&&gear.Marks[0].Box.Contains(1154,579),"Empty gear on placement grid");
      }
      log("Empty socket label, placement grid gear and occupied-slot suppression");
   }
 }
}
}
