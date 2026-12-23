using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckSocketHover(Action<string> log){
    var hero=new Run{Hero="npc_dota_hero_lina",Stage=10,Lives=2,Gold=5057,
       Ranks=new[]{4,4,4,4,0,0,0},Spent=16};
    hero.AddRelic("splintered_bolt");
    foreach(int h in new[]{1440,1080,720})using(var image=new Bitmap(h*16/9,h)){
       var eye=new Vision(true);eye.Arm(hero.Hero,true);
       var plane=new Plane(image);
       Func<int,int> px=n=>(int)Math.Round(n*h/1440.0);
       Func<string,int,int,Readout> label=(t,x,y)=>new Readout(t,new Rectangle(px(x-55),px(y-7),px(110),px(14)));
       var lines=new List<Readout>{label("Lina",858,1232),label("Backstage",1280,44),
          label("Click to Socket",2045,1240),label("Splintered Bolt",1932,1272),
          label("Extra Bolts: +2",1925,1305),label("Legendary",2045,1358),
          label("Spell amplification: -4%",1960,1392)};
       Func<Reading> read=()=>eye.ForFrame().Evaluate(lines,plane,hero.Clone(),new Profile());
       var hover=read();
       var grades=hover.Display(false,true).Where(m=>m.Grade!=null).OrderBy(m=>m.Box.Top).ToArray();
       Check(grades.Length==2&&grades[1].Grade=="≈0"&&!grades[1].Gold&&grades[1].Box.Contains(px(2160),px(1392)),
          "Show the separate spell amplification penalty on the socket card at "+h);
       var card=grades[0];
       Check(card!=null&&card.Grade=="S"&&!card.Gold&&card.Box.Contains(px(2208),px(1358))&&
          !hover.Display(true,true).Any(m=>m.Grade!=null)&&hover.Shop==null,
          "Grade Click to Socket without starring Extra Bolts for a damage target at "+h);
       lines[4].Text="Damage: +150";
       card=read().Display(false,true).Single(m=>m.Grade!=null&&m.Gold);
       Check(card.Gold&&card.Box.Width>card.Box.Height*2&&card.Box.Right<=px(2242),
          "Combine the target star and grade inside the rarity strip at "+h);
       lines[6].Text="All stats: -8";
       var severe=read().Display(false,true).Where(m=>m.Grade!=null).OrderBy(m=>m.Box.Top).ToArray();
       Check(severe.Length==2&&severe[0].Grade==card.Grade&&severe[0].Gold&&!severe[1].Gold&&severe[1].Grade=="≈0",
          "Even an all-stats loss paired with a benefit uses the mixed estimate");
       lines[6].Text="Shop Item Cost:";
       Check(read().Display(false,true).Any(m=>m.Grade=="?"&&!m.Gold&&m.Box.Contains(px(2160),px(1392))),
          "An unreadable shop cost has no assumed penalty");
       lines.RemoveAt(2);
       Check(!read().Display(false,true).Any(m=>m.Grade!=null),"A rarity alone cannot open a socket grade");
    }
    log("Click to Socket · grade, exact target star and missing prompt at three resolutions");
 }
 static void CheckInventoryTooltips(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_lina",Stage=6,Lives=2,Gold=5570};
    run.AddRelic("splintered_bolt");
    var eye=new Vision(true);eye.Arm(run.Hero,true);
    using(var frame=new Bitmap(2560,1440)){
       // Inventory tooltips have a second column for sockets and a vertically centered title.
       Func<string,Point,List<Mark>> read=(id,cursor)=>{
          int y=id=="item_force_staff"?501:893,bottom=id=="item_force_staff"?1205:1269;
          var lines=new List<Readout>{Line("Lina",773,1218),Line("Backstage",1180,30),
             Line("Re-roll Shop 47",1250,1171),Line("5,570",1053,1170),
             Line("Maelstrom",573,160),Line("TOTAL: 3,590",573,332),
             Line("Sange",976,160),Line("TOTAL: 2,050",976,332)};
          using(var g=Graphics.FromImage(frame)){
             g.Clear(Color.FromArgb(32,22,35));
             g.FillRectangle(Brushes.Gray,1471,1248,1,135);
             g.FillRectangle(Brushes.Gray,1736,1248,1,135);
             g.DrawImage(Art.Icons[id=="item_ultimate_scepter"?id:"item_force_staff"],1477,1257,81,60);
             g.DrawImage(Art.Icons["item_robe"],1477,1321,81,60);
             g.FillRectangle(Brushes.White,1534,1321,23,24);
             if(id!=null){
                g.FillRectangle(Brushes.Black,1112,y,811,bottom-y);
                g.FillRectangle(Brushes.DarkSlateGray,1115,y+3,805,bottom-y-6);
                g.DrawImage(Art.Icons[id],1131,y+14,88,64);
                if(id=="item_force_staff")g.FillRectangle(Brushes.Black,1158,y+47,61,31);
                lines.Add(id=="item_dc_quickening_charm"?
                   new Readout("UICKENING CHARM",new Rectangle(1256,y+29,250,20)):
                   new Readout(DB.Name(id),new Rectangle(1233,y+36,200,20)));
             }
          }
          eye=eye.ForFrame();eye.ShopCursor=cursor;
          var result=eye.Evaluate(lines,new Plane(frame),run.Clone(),new Profile());
          run=result.State;
          var marks=result.Display(false,true);
          if(id=="item_ultimate_scepter"){
             Check(result.Popup!=null&&result.Popup.Id==id&&!marks.Any(m=>m.Diagram!=null),
                "Hide the automatic recipe for a finished Scepter");
          }else if(id!=null){
             var chart=marks.Last().Diagram;
             Check(chart!=null&&chart.Id==id&&chart.Paths.Count>0&&chart.Popup.Contains(1910,y+55),
                "Read the full inventory tooltip including the socket column for "+id);
             var avoid=new List<RectangleF>{new RectangleF(1305,382,347,81),new RectangleF(1707,600,360,135)};
             var layout=Ink.Arrange(chart,frame.Size,4f/3,avoid,false);
             Check(layout!=null&&layout.Box.Bottom<y&&!avoid.Concat(chart.Offers).Any(layout.Box.IntersectsWith),
                "Read recipes above the inventory tooltip and clear of visible offers for "+id);
          }else Check(!marks.Any(m=>m.Diagram!=null),"Dismiss inventory recipes on mouse-out");
          return marks;
       };
       read(null,Point.Empty);
       foreach(var marks in new[]{read("item_force_staff",new Point(1516,1285)),
             read("item_robe",new Point(1516,1350)),read(null,Point.Empty)}){
          Check(marks.Count(m=>m.Badge&&m.Gear&&m.ItemId=="item_force_staff"&&m.Upgrade=="item_dc_force_boots"&&
             m.Box.IntersectsWith(new Rectangle(1477,1257,40,30))&&m.Box.Right<1516)==1,
             "Keep one Force Boots icon on the upper left of Force Staff across hovers and mouse-out");
       }
       read("item_dc_quickening_charm",new Point(1516,1350));
       Check(!read("item_ultimate_scepter",new Point(1536,1285)).Any(m=>m.Badge&&m.ItemId=="item_force_staff"),
          "A replaced inventory item loses its destination icon immediately");
       log("Inventory tooltips · Force Staff, locked Robe of the Magi, persistent icon and mouse-out");
    }
 }
 static void CheckTallAugments(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_bex",Stage=10,Lives=2,Spent=15,Ranks=new[]{4,4,4,3,0,0,0}};
    run.AddRelic("bloated_bilesac");
    var eye=new Vision(true);eye.Arm(run.Hero,true);
    foreach(int h in new[]{1440,1080,720})using(var frame=new Bitmap(h*16/9,h)){
       Func<int,int> px=n=>(int)Math.Round(n*h/1440.0);
       var lines=new List<Readout>();
       Action<string,int,int> add=(s,x,y)=>lines.Add(new Readout(s,new Rectangle(px(x-46),px(y-8),px(92),px(16))));
       Action<int,int> dual=(x,y)=>{
          add("THE HOWLING MASS",x-70,y);add("COOLDOWN:",x-95,y+32);add("MANA COST:",x-95,y+52);
          add("ENGORGE",x-110,y+83);add("COOLDOWN:",x-95,y+115);add("MANA COST:",x-95,y+135);
          add("COMMON",x,y+166);
       };
       add("Bex & Bogg",863,1232);add("Backstage",1280,44);
       add("TOTAL: 2,155",673,347);add("TOTAL: 2,295",1075,347);
       add("AUGMENTS",1876,173);dual(1887,226);add("500",1887,431);add("LIMITED TIME OFFER",1887,482);
       add("ELDRITCH",1075,560);add("COSMIC HORRORS",1001,696);add("HORROR HEALTH: +80",1014,786);
       add("COMMON",1075,858);
       var shop=Vision.ScanShop(new Plane(frame),lines,1114,n=>(int)Math.Round(n*h/1080.0));
       var read=new Reading{State=run,Shop=shop,Backstage=new Coach(run).Forecast(),ShoppingBreak=true};
       var grades=read.Display(false,true).Where(m=>m.Grade!=null).ToArray();
       var side=grades.SingleOrDefault(m=>m.Box.Contains(px(2014),px(392)));
       Check(side!=null&&"SABCD".Contains(side.Grade)&&grades.Any(m=>m.Box.Contains(px(1200),px(858))&&m.Grade!="?"),
          "Read the title above both effects and the full height of a long component augment at "+h);
       lines.RemoveRange(2,lines.Count-2);
       using(var g=Graphics.FromImage(frame)){
          g.Clear(Color.FromArgb(32,22,35));
          g.FillRectangle(Brushes.Black,px(1199),px(227),px(811),px(980));
          g.FillRectangle(Brushes.DarkSlateGray,px(1202),px(230),px(805),px(974));
          g.DrawImage(Art.Icons["item_dc_trickster_cloak"],px(1219),px(241),px(88),px(64));
       }
       add("TRICKSTER CLOAK",1366,265);add("AUGMENTS",1725,338);
       dual(1835,372);add("THE HOWLING MASS",1775,576);add("DURATION: +1",1746,608);add("COMMON",1835,661);
       add("ELDRITCH GRASP",1759,699);add("DAMAGE ON PULL: +150",1784,751);add("UNCOMMON",1835,784);
       add("EMPTY",1835,848);add("RARE",1370,900);
       var hover=eye.ForFrame().Evaluate(lines,new Plane(frame),run.Clone(),new Profile());
       var ranks=hover.Display(false,true).Where(m=>m.Grade!=null).OrderBy(m=>m.Box.Top).ToArray();
       Check(hover.Popup!=null&&ranks.Length==3&&ranks[0].Grade==side.Grade&&
          ranks.All(m=>hover.Popup.Box.Contains(m.Box)&&"SABCD".Contains(m.Grade))&&
          ranks.Select((m,i)=>m.Box.Contains(px(1960),px(538+123*i))).All(b=>b)&&
          !hover.Display(true,true).Any(m=>m.Grade!=null)&&hover.Mode!="Augment"&&hover.Shop==null,
          "Grade each occupied tooltip socket once, separate from offers and empty slots at "+h);
       add("TOTAL: 2,155",673,347);add("TOTAL: 2,295",1075,347);
       add("COSMIC HORRORS",593,477);add("DAMAGE: +125",593,507);add("COMMON",673,560);
       var behind=Vision.ScanShop(new Plane(frame),lines,1114,n=>(int)Math.Round(n*h/1080.0));
       read.Shop=behind;read.Popup=behind.Popup;
       Check(behind.Cards.Count==1&&behind.Cards[0].Lines.Any(t=>t.Text=="COSMIC HORRORS")&&
          read.Display(false,true).Count(m=>m.Grade!=null)==4,
          "Keep socket ranks out of shop offers and grade the unobscured shop card at "+h);
    }
    log("Bex & Bogg · tall shop cards and three Trickster Cloak augments at three resolutions");
 }
 static void CheckShopGrades(Action<string> log){
    CheckTallAugments(log);
    var run=new Run{Hero="npc_dota_hero_snapfire",Stage=7,Lives=2,Spent=8,Ranks=new[]{4,1,1,2,0,0,0}};
    run.AddRelic("dragon_shells");
    var plan=new Coach(run).Forecast();
    foreach(bool wide in new[]{false,true})foreach(int height in new[]{1440,1080,720}){
       Func<int,int> px=v=>(int)Math.Round(v*height/1440.0);
       Func<int,int> z=v=>(int)Math.Round(v*height/1080.0);
       int x=wide?472:673,side=wide?2087:1887;
       var lines=new List<Readout>();
       Action<string,int,int> add=(t,cx,cy)=>lines.Add(new Readout(t,new Rectangle(px(cx)-36,px(cy)-6,72,12)));
       add("TOTAL: 2,000",x,347);add("TOTAL: 3,100",x+403,347);
       add("SCATTERBLAST",x-84,477);add("DAMAGE: +125",x-75,507);add("COMMON",x,560);
       add("AGILITY: -3",x-74,601);
       add("STRENGTH: -3",x+335,510);add("ELDRITCH",x+403,560);
       add("COMMON",x+806,777);
       add("DRAGON SHELLS",side-79,226);add("CHARGES: +2",side-70,262);add("RARE",side,311);
       using(var picture=new Bitmap(px(2560),height)){
          var shop=Vision.ScanShop(new Plane(picture),lines,0,z);
          var read=new Reading{State=run,Shop=shop,Backstage=plan,ShoppingBreak=true};
          var all=read.Display(false,true).Where(m=>m.Grade!=null).ToArray();
          var loss=all.SingleOrDefault(m=>m.Box.Contains(px(x+90),px(601)));
          Check(all.Length==5&&loss!=null&&loss.Grade=="≈0"&&!loss.Gold,"Show the attached penalty once on its own row");
          var badges=all.Except(new[]{loss}).OrderBy(m=>m.Box.Left).ToArray();
          Check(badges.Length==4&&"SABC".Contains(badges[0].Grade)&&badges[1].Grade=="HIGH"&&!badges[1].Gold&&
             badges[2].Grade=="?"&&badges[3].Grade=="S","Rate each augment independently of price · "+
             height+" · "+wide+" · "+string.Join(",",badges.Select(t=>t.Grade)));
          Check(shop.Cards[0].Lines.Any(t=>t.Text=="AGILITY: -3")&&read.Primary==null,
             "Keep a drawback on its card without issuing a purchase");
       }
    }
    log("Shop augment grades · component, penalty, unreadable, souvenir · 3 and 4 columns at 1440p, 1080p and 720p");
 }
 static void CheckHoverPaths(Action<string> log){
    using(var image=new Bitmap(2560,1440)){
       var run=new Run{Hero="npc_dota_hero_snapfire",Stage=2,Lives=2,Gold=1119};
       run.AddRelic("dragon_shells");run.Owned.Add("item_boots");
       using(var g=Graphics.FromImage(image)){
          g.DrawImage(Art.Icons["item_blade_of_alacrity"],509,392,84,61);
          g.DrawImage(Art.Icons["item_belt_of_strength"],509,612,84,61);
       }
       var plane=new Plane(image);
       var eye=new Vision(true);eye.Arm(run.Hero,true);
       var lines=new List<Readout>{Line("Re-roll Shop 47",1250,1171),Line("1,119",1053,1170),
          Line("Dragon Lance",573,160),Line("Satanic",976,160),Line("Black King Bar",1379,160),
          Line("TOTAL: 4,300",1379,332),Line("Blade of Alacrity",733,272),Line("ABILITY: Passive",620,352)};
       Func<Reading> read=()=>eye.Evaluate(lines,plane,run.Clone(),new Profile());
       eye.ShopCursor=new Point(548,421);
       var blade=read();
       Check(blade.HoverItem=="item_blade_of_alacrity"&&blade.HoverSlot!=null&&
          !blade.Display(false,true).Any(m=>m.Badge&&m.ItemId==blade.HoverItem),
          "Keep an off-plan Blade of Alacrity inspectable without highlighting it when two totals are covered");
       eye.ShopCursor=new Point(548,645);
       var belt=read();
       Check(belt.HoverItem=="item_belt_of_strength"&&belt.Display(false,true).Any(m=>m.Badge&&m.ItemId==belt.HoverItem),
          "Keep the second visible ingredient in the same column inspectable");
       Check(!belt.Marks.Any(m=>m.PurchasePrice>0)&&belt.HoverSlot.Price<=0,
          "A visible icon never supplies a missing price");
       var price=Line("350",570,638);
       lines.Add(price);
       var duplicate=new Vision.Shelf(belt.HoverItem,450,new Rectangle(1730,520,67,48),Rectangle.Empty);
       Func<Mark[]> offers=()=>{
          var visit=read();
          visit.Shop.Specials.Add(duplicate);
          Check(!visit.Marks.Any(m=>m.PurchasePrice>0),"A covered total never supplies purchase advice");
          return visit.Display(false,true).Where(m=>m.ItemId==belt.HoverItem).ToArray();
       };
       Check(offers().Single().UpgradeLink.X==belt.HoverSlot.Icon.Left,
          "Rank a readable Belt price ahead of the dearer limited offer even with the column total covered");
       price.Text="OWNED";
       Check(offers().Length==0,"An owned Belt under a covered total clears the limited offer too");
       lines.Remove(price);
       using(var g=Graphics.FromImage(image)){
          g.FillRectangle(Brushes.Black,618,255,480,335);
          g.FillRectangle(Brushes.DarkSlateGray,621,258,474,329);
          g.DrawImage(Art.Icons["item_blade_of_alacrity"],637,269,88,64);
       }
       plane=new Plane(image);
       lines[6]=Line("Blade of Alacrity",739,279);
       eye.ShopCursor=new Point(1972,896);
       var popup=read();
       var panel=popup.Display(false,true).Last();
       // List prices in a tooltip can land exactly where a discounted
       // component's price would normally appear.
       using(var g=Graphics.FromImage(image)){
          g.FillRectangle(Brushes.Black,618,255,480,445);
          g.FillRectangle(Brushes.DarkSlateGray,621,368,474,329);
          g.DrawImage(Art.Icons["item_blade_of_alacrity"],637,379,88,64);
       }
       plane=new Plane(image);
       lines[6]=Line("Blade of Alacrity",739,389);
       lines.Add(Line("TOTAL: 2,000",573,332));
       lines.Add(new Readout("1,000",new Rectangle(701,422,58,24)));
       var covered=read();
       Check(covered.Popup!=null&&covered.Shop.Slots.Any(s=>s.Id=="item_blade_of_alacrity"&&s.Price<=0)&&
          !covered.Shop.Slots.Any(s=>s.Id=="item_blade_of_alacrity"&&s.Price>0),
          "Do not treat the tooltip's list price as shop inventory");
       lines[6]=Line("Blade of Alacrity",739,279);
       lines.RemoveRange(lines.Count-2,2);
       Check(!RecipePaths.Parents("item_ultimate_scepter").Any()&&
          !RecipePaths.Parents("item_claymore").Contains("item_invis_sword")&&
          !RecipePaths.Parents("item_blade_of_alacrity").Contains("item_diffusal_blade"),
          "Exclude regular Dota upgrades including Aghanim's Blessing");
       Check(popup.HoverItem=="item_blade_of_alacrity"&&panel.Diagram!=null&&
          panel.Diagram.Rows.Any(row=>row.Output=="item_dragon_lance"&&
             row.Inputs.SequenceEqual(new[]{"item_blade_of_alacrity","item_belt_of_strength"})&&row.Fee==550)&&
          panel.Diagram.Rows.Any(row=>row.Output=="item_hurricane_pike"&&row.Inputs.Contains("item_force_staff"))&&
          panel.Diagram.Rows.Any(row=>row.Output=="item_ultimate_scepter"&&row.Inputs.Length==4),
          "A real popup overrides the viewer cursor and shows each full combination through later upgrades");
       using(var reaver=new Bitmap(2560,1440)){
          using(var g=Graphics.FromImage(reaver)){
             g.FillRectangle(Brushes.DarkSlateGray,400,256,474,329);
             g.DrawImage(Art.Icons["item_reaver"],416,267,88,64);
          }
          plane=new Plane(reaver);
          lines[6]=new Readout("RAVER",new Rectangle(518,277,96,19));
          var inspected=read().Display(false,true).Last();
          Check(inspected.Diagram!=null&&inspected.Diagram.Id=="item_reaver"&&
             inspected.Diagram.Rows.Any(t=>t.Output=="item_satanic"),
             "Snapfire replay · recover dropped E in REAVER from the matching tooltip icon");
          lines[6]=new Readout("SANGE",new Rectangle(518,277,96,19));
          Check(read().Popup==null,"Reject a tooltip where the name and artwork disagree");
          lines[6]=Line("Blade of Alacrity",739,279);
       }
       Check(panel.Diagram.Paths.Any(p=>p.Last().Output=="item_ultimate_scepter"),
          "Scepter is the last step on that Midway route");
       var aghs=panel.Diagram.Rows.First(step=>step.Output=="item_ultimate_scepter");
       Check(!panel.Diagram.Blue(aghs.Output)&&aghs.Inputs.Where(panel.Diagram.Blue).OrderBy(k=>k)
             .SequenceEqual(new[]{"item_ogre_axe","item_point_booster","item_staff_of_wizardry"})&&
          aghs.Inputs.Where(panel.Diagram.CoreParts.Contains).OrderBy(k=>k)
             .SequenceEqual(new[]{"item_point_booster","item_staff_of_wizardry"}),
          "Highlight only shared Scepter parts needed for the current six");
       Check(panel.Diagram.Goals.SetEquals(panel.Panel.Loadout.ShoppingItems)&&panel.Diagram.Core.Contains("item_dc_spell_prism")&&
          !popup.Display(true,true).Any(m=>m.Diagram!=null),
          "The full chart only highlights active goals");
       var ring=new RecipeDiagram("item_ring_of_health",panel.Panel,popup.Shop.Popup.Box);
       Check(ring.CoreParts.Contains("item_ring_of_health")&&ring.Rows.Any(row=>row.Output=="item_dc_spell_prism"),
          "Trace priorities through multiple intermediate upgrades");
       var clay=new RecipeDiagram("item_claymore",panel.Panel,popup.Shop.Popup.Box);
       Check(!clay.Rows.Any(row=>row.Output=="item_dc_imp_claw"||row.Output=="item_dc_khanda")&&
          RecipePaths.Parents("item_lesser_crit","npc_dota_hero_hoodwink").Contains("item_dc_khanda")&&
          RecipePaths.InPool("item_dc_timeless_relic",run.Hero),
          "Hide unused Imp Claw and reserve Khanda for eligible heroes");
       Check(clay.Paths.Any(p=>p.Length==2&&p[0].Output=="item_lesser_crit"&&
          p[0].Inputs.SequenceEqual(new[]{"item_claymore","item_blades_of_attack"})&&p[1].Output=="item_greater_crit"&&
          p[1].Inputs.SequenceEqual(new[]{"item_lesser_crit","item_demon_edge"}))&&
          !clay.Paths.Any(p=>p.Last().Output=="item_lesser_crit"),
          "Group Claymore and Blades into Crystalys on the same line as Demon Edge and Daedalus");
       var vambrace=new RecipeDiagram("item_dc_vambrace",panel.Panel,popup.Shop.Popup.Box);
       Check(vambrace.Rows.Where(row=>row.Output=="item_dc_vambrace"&&row.Inputs.Length==2&&row.Inputs[0]==row.Inputs[1])
          .Select(row=>row.Inputs[0]).Distinct().Count()==3,
          "Alternative recipes retain every required copy");
       using(var empty=new Bitmap(2560,1440)){
          plane=new Plane(empty);
          Check(read().Display(false,true).Last().Diagram==null,"A loose item name cannot open a popup");
       }
       foreach(var id in DB.Data.Guides.Equipment){
          var diagram=new RecipeDiagram(id,panel.Panel,popup.Popup.Box);
          if(diagram.Paths.Count==0)continue;
          var layout=Ink.Arrange(diagram,image.Size,4f/3,new List<RectangleF>(),false);
          Check(layout!=null&&!layout.Box.IntersectsWith(popup.Popup.Box)&&layout.Box.Bottom<=image.Height*.8f&&
             diagram.Rows.All(step=>DB.Data.Guides.Products.Contains(step.Output)&&step.Inputs.Length>0),
             "Keep every Midway path clear of the tooltip and wallet for "+id);
       }
       log("Hover paths and visible parts with obscured recipe totals");
    }
 }
 static void CheckCasterShopping(Action<string> log){
    var r=new Run{Hero="npc_dota_hero_snapfire",Stage=5,Lives=2,Gold=2846,
       Ranks=new[]{4,1,2,2,0,0,0},Spent=9,Owned=new List<string>{"item_sange","item_boots","item_bracer"}};
    r.AddRelic("dragon_shells");
    using(var image=new Bitmap(2560,1440)){
       var eye=new Vision();eye.Arm(r.Hero,true);
       var plane=new Plane(image);
       var extra=new List<Readout>();
       Func<string,int,string,int,Reading> shop=(one,a,two,b)=>{
          var lines=new List<Readout>{Line("Re-roll Shop 118",1250,1171),Line(r.Gold.ToString("N0"),1053,1170),
             Line(one,372,160),Line("TOTAL: "+a,372,332),Line(two,775,160),Line("TOTAL: "+b,775,332)};
          lines.AddRange(extra);
          return eye.Evaluate(lines,plane,r.Clone(),new Profile());
       };
       Check(shop("Pavise",1750,"Kaya",2250).Primary.PurchaseName=="Kaya","Pair Sange with Kaya");
       r.Owned[0]="item_kaya_and_sange";r.Stage=6;r.Gold=4757;
       var plan=new Coach(r).Forecast();
       Check(plan.Direction==BuildPlan.Cast&&!plan.FinalBuild.Contains("Daedalus")&&!plan.FinalBuild.Contains("Dragon Lance"),
          "Spellcasting plan excludes conflicting chapter targets · "+plan.FinalBuild);
       Check(shop("Yasha",2750,"Aether Lens",1680).Primary.PurchaseName=="Aether Lens","Lens over Yasha");
       extra.AddRange(new[]{Line("Limited time offer",1987,386),Line("Aether Lens",1987,457),Line("1,680",1987,513)});
       var before=shop("Yasha",2750,"Desolator",3440);
       eye.ShopCursor=new Point(1960,465);
       extra.AddRange(new[]{Line("Aether Lens",1250,418),Line("2,100",1280,452),Line("ABILITY: Passive",1220,496)});
       var sale=shop("Yasha",2750,"Desolator",3440);
       Check(sale.Display(false,true).Last().Parts.Price==1680&&sale.Primary.Title==before.Primary.Title&&
          sale.Backstage.FinalBuild==before.Backstage.FinalBuild,"Lens sale stays at 1,680 under the list price tooltip");
       eye.ShopCursor=null;extra.Clear();r.Stage=7;r.Gold=5443;
       r.Owned.Add("item_aether_lens");
       extra.AddRange(new[]{Line("Blade of Alacrity",775,409),Line("800",724,435)});
       var escape=shop(DB.Name(FinalBoss.Euls),2600,"Specialist's Array",3200);
       Check(escape.Primary.PurchaseName!="Blade of Alacrity"&&!escape.Display(false,true).Any(m=>m.ItemId==FinalBoss.Euls),
          "Stage 2-3 · skip the attack component and wait on Eul's");
       extra.Clear();r.Stage=8;r.Gold=9259;
       var force=shop("Phase Boots",1200,"Force Staff",2000);
       Check(force.Primary.PurchaseName=="Force Staff"&&force.Primary.Why.Contains("Force Boots"),
          "Stay on Force Boots · "+force.Summary);
       var preview=force.Display(false,true).Last().Parts;
       Check(preview.Id=="item_dc_force_boots"&&preview.Rows.Count(row=>row.Have)==2&&
          preview.Rows.Single(row=>row.Id=="item_force_staff").Now&&preview.Rows.Single(row=>row.Id=="item_force_staff").Quote==2000,
          "In-game Force Boots recipe shows two owned parts and the live Force Staff price");
       Check(force.Backstage.BuildGoals.Contains("item_dc_force_boots")&&!force.Backstage.BuildGoals.Any(FinalBoss.IsEscape),
          "Stage 2 finale · keep the current upgrade and defer the escape path");
       using(var screen=new Bitmap(2560,1440)){
          Desk.Stamp(screen,force.Display(false,true,true),0,0);
          screen.Save(System.IO.Path.Combine(DB.Root,"parts-overlay.png"));
       }
       eye.ShopCursor=new Point(471,275);
       var inspect=shop("Phase Boots",1200,"Force Staff",2000);
       var hovering=inspect.Display(false,true).Last().Parts;
       Check(hovering.Id=="item_phase_boots"&&hovering.Inspect&&inspect.Primary.PurchaseName=="Force Staff",
          "Hovering another item only changes the inspected recipe");
       Check(hovering.Warning!=null&&hovering.Warning.Contains("Force Boots"),"Warn about consuming reserved boots");
       eye.ShopCursor=null;
       r.Stage=9;
       inspect=shop("Phase Boots",1200,"Force Staff",2000);
       Check(inspect.Display(false,true,true,FinalBoss.Euls).Last().Diagram.Id==FinalBoss.Euls&&
          inspect.Display(false,true,true).Last().Diagram==null&&
          inspect.Display(true,true).Count==0,"Cycle to Eul's, then hide the shop overlay");
       eye.ShopCursor=null;
       r.Stage=8;
       r.Owned=new List<string>{"item_dc_force_boots","item_kaya_and_sange","item_bracer","item_bracer"};
       r.Stage=9;r.Gold=11455;
       Check(shop("Crystalys",2000,"Vambrace",990).Primary.PurchaseName=="Vambrace","Combine two Bracers over Crystalys");
       r.Owned=new List<string>{"item_dc_force_boots","item_dc_vambrace","item_kaya_and_sange"};
       r.Stage=10;r.Gold=13949;
       extra.AddRange(new[]{Line("Morbid Mask",372,409),Line("1,150",324,435),Line("Scatterblast",372,468),
          Line("DAMAGE: +125",372,495),Line("COMMON",372,532)});
       var weak=shop("Mask of Madness",2550,"Specialist's Array",3200);
       Check(!weak.Marks.Any(t=>t.PurchaseName!=null||t.ShopPin),"No speculative attack detour · "+weak.Summary);
       extra.Clear();
       // Different shop for the paid souvenir, independent of Mask modifiers.
       extra.AddRange(new[]{Line("Limited time offer",1987,386),Line("Autocannon",1987,457),Line("3,200",1987,522)});
       var combo=shop("Yasha",2750,"Crystalys",2000);
       var label=combo.Display(false,true).Single(m=>m.Souvenir!=null);
       Check(label.ItemId=="autocannon"&&!label.Gold&&label.Souvenir.Evidence.Rating=="Conditional"&&
             label.Souvenir.Evidence.Reason.Contains("Dragon Shells")&&label.Souvenir.Details.Count==0,
          "Shared spells alone cannot justify a star · "+combo.Summary);
       eye.ShopCursor=new Point(1960,465);
       combo=shop("Yasha",2750,"Crystalys",2000);
       eye.ShopCursor=null;
       var badges=combo.Display(false,true);
       var rates=badges.Single(m=>m.Souvenir!=null).Souvenir.Details;
       using(var screen=new Bitmap(2560,1440)){
          Desk.Stamp(screen,combo.Display(false,true,true),0,0);
          screen.Save(System.IO.Path.Combine(DB.Root,"souvenir-overlay.png"));
       }
       Check(rates.Any(s=>s.StartsWith("Bought"))&&rates.Any(s=>s.StartsWith("Combination"))&&
          !badges.Last().Notes.Any(s=>rates.Contains(s))&&!combo.Display(true,true).Any(m=>m.Souvenir!=null),
          "Offer inspection separates purchase and combination statistics");
       Check(shop("Mask of Madness",2550,DB.Name(FinalBoss.Euls),2600).Primary.PurchaseName==DB.Name(FinalBoss.Euls),
          "Visible escape still comes first");
       var paid=extra.ToArray();extra.Clear();r.Stage=12;r.Gold=2200;
       using(var g=Graphics.FromImage(image))g.FillEllipse(Brushes.MediumPurple,2143,155,36,36);
       plane=new Plane(image);
       var unknownPin=shop(DB.Name(FinalBoss.Euls),2600,"Crystalys",2000);
       Check(!unknownPin.Marks.Any(m=>m.ShopPin),"An unreadable pinned augment blocks a new Eul's pin");
       using(var g=Graphics.FromImage(image))g.Clear(Color.Black);
       plane=new Plane(image);
       Check(shop(DB.Name(FinalBoss.Euls),2600,"Crystalys",2000).Primary.Title.StartsWith("PIN"),"Late affordable escape exception after freeing the pin");
       extra.AddRange(paid);r.Stage=10;r.Gold=3500;r.Lives=1;
       Check(shop("Mask of Madness",2550,"Crystalys",2000).Primary.PurchaseName==null,"Keep life money");
       r.Lives=2;r.Ranks[3]=0;
       Check(shop("Mask of Madness",2550,"Crystalys",2000).Primary.PurchaseName==null,"No synergy from an unlearned ultimate");
       extra.Clear();
       r=new Run{Hero=r.Hero,Stage=2,Lives=2,Gold=1550};
       using(var g=Graphics.FromImage(image))g.FillRectangle(Brushes.BlueViolet,455,194,34,33);
       plane=new Plane(image);
       var pin=shop("Dragon Lance",2000,"Sange",2000);
       Check(pin.State.Pin!=null&&pin.State.Pin.Id=="item_dragon_lance"&&!pin.Summary.Contains("UNPIN"),
          "Keep a nearby chapter goal pinned while it still fits · "+pin.Summary);
    }
    log("Snapfire · Dragon Shells, Force Boots, Vambrace, Autocannon, compatible goals and confirmed pin");
 }
}
}
