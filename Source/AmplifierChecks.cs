using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckAmplifiers(Action<string> log){
   if(!Art.Icons.ContainsKey("item_boots"))return;
   var run=new Run{Hero="npc_dota_hero_oracle"};
   var eye=new Vision();eye.Arm(run.Hero);
   var card=Line("Augment Amplifier",1700,786);
   var lines=new List<Readout>{Line("Get Backstage",60,273),Line("Oracle",773,1218),
     Line("Choose a socket to apply this augment to",1717,917),card};
   using(var shot=new Bitmap(2560,1440)){
     Func<Mark> read=()=>eye.Evaluate(lines,new Plane(shot),run,new Profile()).Marks.Single();
     Action<int,Brush> gear=(x,rim)=>{
       using(var g=Graphics.FromImage(shot)){
         g.FillEllipse(rim??Brushes.DimGray,x-25,969,50,50);
         g.FillEllipse(rim==null?Brushes.Black:Brushes.Wheat,x-19,977,38,34);
       }
     };
     using(var g=Graphics.FromImage(shot)){
       g.Clear(Ink.Bg);
       g.DrawImage(Art.Icons["item_boots"],1213,965,80,59);
       g.DrawImage(Art.Icons["item_boots"],1619,965,80,59);
     }
     gear(1330,Brushes.Red);gear(1373,null);
     gear(1736,null);gear(1779,null);
     var empty=read();
     Check(empty.Title=="HOLD"&&empty.Box.IsEmpty,"An amplifier needs beneficial art on the same item");
     gear(1822,Brushes.Orchid);
     var all=read();
     Check(all.Box.Contains(1736,994)&&all.Why.Contains("Rare"),"Only the second copy has an augment to boost");
     card.Text="Adjacent Amplifier";
     Check(read().Box.Contains(1779,994),"Adjacent Amplifier needs a neighboring benefit");
     card.Text="AUGMENT POWER: +25%";
     gear(1330,Brushes.CornflowerBlue);gear(1416,Brushes.CornflowerBlue);
     var pair=read();
     Check(pair.Box.Contains(1373,994)&&pair.Why.Contains("2 beneficial"),"Two uncommon augments outrank a single rare");
     gear(1373,Brushes.Red);
     Check(read().Box.Contains(1736,994),"Never replace a filled socket even on the stronger item");
     // Same placement grid as the reported physical Snapfire build.
     run=new Run{Hero="npc_dota_hero_snapfire",Gold=5831,Lives=2,Stage=8,Spent=8,Ranks=new[]{3,0,4,1,0,0,0}};
     run.Owned.AddRange(new[]{"item_greater_crit","item_satanic"});
     run.AddRelic("eldwurms_heart");
     eye=new Vision(true);eye.Arm(run.Hero,true);lines[1].Text="Snapfire";
     using(var g=Graphics.FromImage(shot)){
        g.Clear(Ink.Bg);
        g.DrawImage(Art.Icons["item_greater_crit"],1213,965,80,59);
     }
     gear(1330,null);card.Text="MORTIMER KISSES";
     Check(read().Title=="HOLD","Preserve the last Daedalus socket");
     using(var g=Graphics.FromImage(shot))g.DrawImage(Art.Icons["item_satanic"],1619,965,80,59);
     gear(1736,null);gear(1779,Brushes.Orchid);
     Check(read().Box.Contains(1736,994),"Keep ordinary spell bonuses off Daedalus");
     card.Text="ITEM BASE STATS";
     Check(read().Box.Contains(1330,994),"Prioritize Daedalus for Item Base Stats");
     var shop=new Vision.ShopScan{Augment=Quote("Augment Amplifier",1500,"AUGMENTAMPLIFIER","AUGMENT POWER: +25%","RARE")};
     Func<Mark> offer=()=>{
        var a=new Reading{State=run.Clone()};
        a.Facts.Put("Item 1","Daedalus",Rectangle.Empty,"test");
        a.Facts.Put("Item 2","Satanic",Rectangle.Empty,"test");
        eye.Grid(a,shop,1440,new Coach(a.State),new List<Found>(),n=>n);
        return a.Primary;
     };
     var buy=offer();
     Check(buy.PurchaseName=="Augment Amplifier"&&buy.Why.Contains("Satanic"),"Amplifier with a confirmed positive and room · "+buy.Title);
     gear(1736,Brushes.Red);read();
     Check(offer().PurchasePrice==0,"No amplifier purchase when only Daedalus has room");
     log("Daedalus reservation · spell, hold, Item Base Stats and Amplifier shop host");
     log("Amplifier · rarity, duplicate items, adjacent slots, curses, full gear and no useful target");
   }
 }
}
}
