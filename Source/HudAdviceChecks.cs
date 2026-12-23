using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckBarLayouts(Action<string> log){
    CheckLargoBackstage(log);
    using(var bmp=new Bitmap(2560,1440)){
       foreach(int width in new[]{4,5,6}){
          int[] xs=width==4?new[]{1089,1176,1263,1350}:width==5?new[]{1065,1142,1219,1372}:new[]{1027,1103,1180,1411};
          int y=width==4?1298:1294,size=width==4?72:63;
          using(var g=Graphics.FromImage(bmp)){
             g.Clear(Ink.Bg);
             for(int i=0;i<4;i++)for(int n=0;n<=i;n++)
                g.FillRectangle(Brushes.Wheat,xs[i]-31+17*n,width==4?1343:1337,11,5);
          }
          var screen=new Plane(bmp);
          foreach(var hero in DB.Heroes.Where(id=>DB.Skills[id].Length==4)){
             var ids=DB.Skills[hero];
             var skills=new List<Found>{new Found(ids[1],new Rectangle(xs[1]-size/2,y-size/2,size,size),.97),
                 new Found(ids[3],new Rectangle(xs[3]-size/2-16,y-size/2,size,size),.86)};
             var r=new Run{Hero=hero};
             Vision.ReadRanks(screen,r,skills,true);
             Check(r.Ranks.Take(4).SequenceEqual(new[]{1,2,3,4}),hero+" · "+width+" slots and a weak off-center icon");
          }
       }
       foreach(var hero in DB.Heroes.Where(id=>DB.Skills[id].Length!=4)){
          var r=new Run{Hero=hero};
          var skills=DB.Skills[hero].Select((id,i)=>new Found(id,new Rectangle(1020+76*i,1262,63,63),.98)).ToList();
          using(var g=Graphics.FromImage(bmp)){
             g.Clear(Ink.Bg);
             foreach(var hit in skills)g.FillRectangle(Brushes.Gold,hit.Box.X+14,1337,9,5);
          }
          Vision.ReadRanks(new Plane(bmp),r,skills,true);
          Check(DB.Skills[hero].All(r.Learned),hero+" · read nonstandard skills at their own icons");
       }
    }
    log("Ability HUD · four to six slots, obscured icons and nonstandard kits across the roster");
 }
 static void CheckLargoBackstage(Action<string> log){
    const string hero="npc_dota_hero_largo",target="Croak of Genius · Damage Portion Pct";
    var spells=DB.Skills[hero];
    int[] slots={0,1,2,4},ranks={1,2,2,1};
    if(!slots.All(i=>Art.Icons.ContainsKey(spells[i])))return;
    using(var bmp=new Bitmap(2560,1440)){
       using(var g=Graphics.FromImage(bmp)){
          g.Clear(Ink.Bg);
          for(int i=0;i<4;i++){
             int x=1089+87*i;
             g.DrawImage(Art.Icons[spells[slots[i]]],x-36,1262,72,72);
             if(i<3)g.FillRectangle(Brushes.Gold,x-39,1204,78,42);
             for(int j=0;j<ranks[i];j++)g.FillRectangle(Brushes.Wheat,x-(i==3?22:31)+j*17,1343,11,5);
          }
       }
       var lines=new List<Readout>{Line("Largo",773,1218),Line("Backstage",1180,30),Line("UP NEXT: SIDESHOW 1",1180,85)};
       var eye=new Vision();eye.Arm(hero);
       Func<Reading> scan=()=>eye.Evaluate(lines,new Plane(bmp),new Run{Hero=hero,Relics={"oyo_malt_draught"}},new Profile());
       Func<Reading,bool> level=read=>read.State.LevelButtons==7&&read.Display(false,true).Any(m=>
          m.Quiet&&m.Title=="Level Frogstomp"&&m.Box.Contains(1176,1226));
       Check(level(scan()),"Largo · level W with Q, W and E available");
       int hudLines=lines.Count;
       lines.Add(Line("AUGMENT TARGETS",36,546));
       lines.Add(Line(target,62,580));
       var captured=scan();
       Check(level(captured),"Largo · ignore the guide's own augment list while leveling · "+captured.Summary);
       lines.Add(Line("Choose an augment",1180,280));
       lines.Add(Line(target,1180,580));
       var offer=scan();
       Check(offer.Mode=="Augment"&&offer.Marks.Single().Box.Contains(1280,596),
          "A real augment picker takes priority and targets the game card");
       lines.RemoveRange(hudLines,lines.Count-hudLines);
       using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Black,1135,1257,81,81);
       var hidden=scan();
       Check(level(hidden)&&hidden.State.Ranks.Take(5).SequenceEqual(new[]{1,2,2,0,1}),
          "Largo · a covered Frogstomp icon still has pips and a level button · "+hidden.Summary);
       using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Black,1048,1257,351,81);
       Check(level(scan()),"Largo · recover the four visible abilities from the nameplate, buttons and pips");
       using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Gold,1311,1204,78,42);
       var ultimate=scan();
       Check(ultimate.State.LevelButtons==23&&ultimate.Marks.Single().Title=="Level Amphibian Rhapsody"&&
          ultimate.Marks[0].Box.Contains(1350,1226),"Largo · the fourth button levels the ultimate, leaving the hidden song alone");
       using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Black,1048,1195,351,58);
       Check(!scan().Marks.Any(m=>m.Quiet),"Largo · clear the level prompt as soon as the buttons disappear");
       log("Largo · Backstage level button, captured plan, real augment picker and obscured spells");
    }
 }
 static void CheckLinaPriority(Action<string> log){
   const string hero="npc_dota_hero_lina";
   var run=new Run{Hero=hero};
   run.AddRelic("splintered_bolt");
   var eye=new Vision();eye.Arm(hero);
   var lines=new List<Readout>{Line("Lina",773,1218),Line("Defeat",94,213),Line("Boss",171,213),Line("Get Backstage",60,273)};
   using(var bmp=new Bitmap(2560,1440)){
      Func<int,int,Reading> scan=(q,mask)=>{
         using(var g=Graphics.FromImage(bmp)){
            g.Clear(Ink.Bg);
            int[] ranks={q,2,1,2};
            for(int i=0;i<4;i++){
               int x=1089+87*i;
               if((mask&(1<<i))!=0)g.FillRectangle(Brushes.Gold,x-39,1204,78,42);
               for(int j=0;j<ranks[i];j++)g.FillRectangle(Brushes.Wheat,x-31+j*17,1343,11,5);
            }
         }
         return eye.Evaluate(lines,new Plane(bmp),run,new Profile());
      };
      var read=scan(3,7);
      var guide=new Coach(read.State);
      var order=guide.Plan();
      Check(order.Select(p=>p.Id).SequenceEqual(new[]{"lina_laguna_blade","lina_dragon_slave_dc",
        "lina_light_strike_array","lina_fiery_soul"})&&order[1].Why.Contains("Next point")&&
        read.Marks.Single().Box.Contains(1089,1226)&&read.Marks[0].Title=="Level Dragon Slave",
        "Lina priority list and overlay agree, even when OCR splits the Defeat Boss objective");
      Check(scan(4,6).Marks.Single().Title=="Level Light Strike Array","Move on when Q has no button");
      Check(scan(4,7).Marks.Single().Title=="Level Dragon Slave","Honor an available rank beyond the estimated cap");
      Check(scan(4,15).Marks.Single().Title=="Level Laguna Blade","An available ultimate always comes first");
      Check(scan(4,0).Marks.Count==0&&run.LevelButtons==0,"Clear every button after the point is spent");
      log("Lina HUD · 3/2/1/2, over-cap button, available ultimate, no stale highlight");
   }
 }
 static void CheckHudAdvice(Action<string> log,Profile profile){
   string hero="npc_dota_hero_windrunner";
   var ids=DB.Skills[hero];
   if(!Art.Items.ContainsKey("item_boots")||!ids.All(Art.Icons.ContainsKey))return;
   using(var bmp=new Bitmap(2560,1440)){
     var run=new Run{Hero=hero};
     var reader=new Vision();reader.Arm(hero);
     var lines=new List<Readout>{Line("Get Backstage",60,273),Line("Windranger",773,1218)};
     using(var g=Graphics.FromImage(bmp)){
       g.Clear(Ink.Bg);
       int[] learned={2,2,1,0};
       for(int i=0;i<4;i++){
         int cx=1089+i*87;
         if(i>=2)g.DrawImage(Art.Icons[ids[i]],cx-36,1262,72,72);
         g.FillRectangle(Brushes.Gold,cx-39,1204,78,42);
         int first=cx-(i==3?17:25);
         for(int j=0;j<learned[i];j++)g.FillRectangle(Brushes.Wheat,first+j*17-5,1343,11,5);
         g.DrawRectangle(Pens.Gold,first+17*learned[i]-5,1343,11,5);
       }
     }
     var read=reader.Evaluate(lines,new Plane(bmp),run,profile);
     Check(read.State.Ranks.Take(4).SequenceEqual(new[]{2,2,1,0})&&read.State.Spent==5,
        "Ignore outlined pips and read ranks under cooldowns");
     Check(read.Marks.Count==1&&read.Marks[0].Quiet&&read.Marks[0].Box.Contains(1350,1226),
        "Level six points to Focus Fire");
     using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Black,1048,1257,351,81);
     var hidden=reader.Evaluate(lines,new Plane(bmp),new Run{Hero=hero},profile);
     Check(hidden.State.Spent==5&&hidden.Marks.Count==1&&hidden.Marks[0].Title=="Level Focus Fire"&&
       hidden.Marks[0].Box.Contains(1350,1226),"Nameplate, ranks and level buttons survive fully obscured ability icons");
     using(var g=Graphics.FromImage(bmp))g.FillRectangle(Brushes.Black,1048,1195,351,58);
     Check(reader.Evaluate(lines,new Plane(bmp),run,profile).Marks.Count==0,"Hide level advice immediately after spending");
     log("Four-skill HUD with cooldown numbers and empty outlined pips");
     lines.Add(Line("Choose a socket to apply this augment to",1717,917));
     using(var g=Graphics.FromImage(bmp)){
       g.Clear(Ink.Bg);
       g.DrawImage(Art.Icons["item_boots"],1213,965,80,59);
       g.FillEllipse(Brushes.DimGray,1305,969,50,50);
       g.FillEllipse(Brushes.Black,1311,977,38,34);
     }
     lines.Add(Line("Windrun",1602,786));
     var slot=reader.Evaluate(lines,new Plane(bmp),run,profile);
     Check(slot.Marks.Count==1&&slot.Marks[0].Box.Contains(1330,994)&&
       slot.Marks[0].Title=="SLOT NOW · "+DB.Name("item_boots")&&slot.Marks[0].Why.Contains("Windrun"),"Place the augment in Boots on a fresh HUD");
     var fresh=new Run{Hero=hero,Spent=1};fresh.Ranks[0]=1;
     var hold=reader.Evaluate(lines,new Plane(bmp),fresh,profile).Marks.Single();
     Check(hold.Title=="HOLD"&&hold.Box.IsEmpty&&hold.Why.Contains("Windrun"),"Hold for an unlearned skill");
     var unknown=new Run{Hero=hero,Stage=13};
     Check(reader.Evaluate(lines,new Plane(bmp),unknown,profile).Marks.Single().Title=="HOLD",
       "A missing skill read cannot justify socketing at the last shop");
     new Coach(unknown).SetPoints(12);
     Check(unknown.Ranks[2]>0&&reader.Evaluate(lines,new Plane(bmp),unknown,profile).Marks.Single().Title=="HOLD",
       "Manual totals project a build without confirming a particular ability");
     Check(!SocketRules.Supports("item_active_bonus","item_boots")&&!SocketRules.Supports("item_active_bonus","item_ogre_axe")&&
       !SocketRules.Supports("item_active_bonus","item_ristuls_devotion")&&!SocketRules.Supports("item_active_bonus","item_unknown")&&
       SocketRules.Supports("item_active_bonus","item_phase_boots")&&SocketRules.Supports("item_active_bonus","item_shivas_guard")&&
       !SocketRules.Supports("item_extra_charge","item_armlet"),"Use Midway's active bonus flags and reject unknown gear");
     var active=lines.Take(lines.Count-1).ToList();
     active.Add(Line("ITEM ACTIVE ABILITY",1660,786));
     active.Add(Line("Windrun",1100,530));
     var passive=reader.Evaluate(active,new Plane(bmp),run,profile).Marks.Single();
     Check(passive.Title=="HOLD"&&passive.Box.IsEmpty&&passive.Why.Contains("active"),"An empty passive item cannot use Item Active Ability");
     var shopBehind=lines.Concat(new[]{Line("ITEM ACTIVE ABILITY",1100,530)}).ToList();
     Check(reader.Evaluate(shopBehind,new Plane(bmp),run,profile).Marks.Single().Why.Contains("Windrun"),
       "Only consider the augment card above the socket grid");
     using(var g=Graphics.FromImage(bmp))g.FillEllipse(Brushes.ForestGreen,1311,977,38,34);
     Check(reader.Evaluate(lines,new Plane(bmp),run,profile).Marks.Single().Title=="HOLD","Do not replace a socketed augment");
     if(Art.Icons.ContainsKey("item_phase_boots")){
        using(var g=Graphics.FromImage(bmp)){
          g.DrawImage(Art.Icons["item_phase_boots"],2025,965,80,59);
          for(int i=0;i<3;i++){
             int x=2142+i*43;
             g.FillEllipse(Brushes.DimGray,x-25,969,50,50);
             g.FillEllipse(i<2?Brushes.ForestGreen:Brushes.Black,x-19,977,38,34);
          }
          g.FillEllipse(Brushes.DimGray,1519,969,50,50);
          g.FillEllipse(Brushes.Black,1525,977,38,34);
        }
        var plane=new Plane(bmp);
        var empties=Vision.PlacementSockets(plane,lines[2],n=>(int)Math.Round(n*4.0/3));
        Check(empties.Count==2&&empties[0].Box.Contains(1544,994)&&empties[1].Box.Contains(2228,994),
          "Check the sixth socket and third socket separately, skipping filled neighbors");
        var target=reader.Evaluate(active,plane,run,profile).Marks.Single();
        Check(target.Title=="SLOT NOW · "+DB.Name("item_phase_boots")&&target.Box.Contains(2228,994),
          "Choose the verified open socket on a compatible active item");
        using(var g=Graphics.FromImage(bmp))g.FillEllipse(Brushes.Blue,2209,977,38,34);
        Check(reader.Evaluate(active,new Plane(bmp),run,profile).Marks.Single().Title=="HOLD",
          "Hold if active gear is full even when passive gear still has room");
     }
     log("Placement grid, occupied gear, later sockets, active compatibility and background shop isolation");
     var captain=new Run{Hero="npc_dota_hero_kunkka"};
     ids=DB.Skills[captain.Hero];
     if(!ids.All(Art.Icons.ContainsKey))return;
     using(var g=Graphics.FromImage(bmp)){
       g.Clear(Ink.Bg);
       g.DrawImage(Art.Icons[ids[2]],1188,1262,63,63);
       g.DrawImage(Art.Icons[ids[3]],1341,1262,63,63);
       g.FillRectangle(Brushes.Wheat,1111,1337,11,5);
       g.FillRectangle(Brushes.Wheat,1128,1337,11,5);
       g.FillRectangle(Brushes.Wheat,1188,1337,11,5);
       g.FillRectangle(Brushes.Wheat,1290,1337,11,5);
     }
     var more=new Vision();more.Arm(captain.Hero);
     var hud=new List<Readout>{Line("Get Backstage",60,273),Line("Kunkka",773,1218)};
     var extra=more.Evaluate(hud,new Plane(bmp),captain,profile);
     Check(extra.State.Ranks.Take(4).SequenceEqual(new[]{0,2,1,0})&&extra.Marks.Count==0,
        "Skip the extra command between X Marks the Spot and Ghostship");
     log("Kunkka ranks with Tidebringer obscured by cooldown");
   }
 }
}
}
