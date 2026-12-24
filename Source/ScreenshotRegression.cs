using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Midway {
public static partial class Program {
 static void CheckKeeperHud(Bitmap frame,Action<string,int,int> place,Action<string> log){
    const string hero="npc_dota_hero_keeper_of_the_light",greaves="item_guardian_greaves",scepter="item_ultimate_scepter";
    var profile=new Profile();
    var eye=new Vision();eye.Arm(hero);
    var run=new Run{Hero=hero,Stage=2};
    var lines=new List<Readout>{Line("Keeper of the Light",773,1218),Line("Get Backstage",60,273)};
    Func<Reading> scan=()=>{
       eye=eye.ForFrame();
       var read=eye.Evaluate(lines,new Plane(frame),run.Clone(),profile);
       run=read.State;
       return read;
    };
    place("keeper-level",1040,1195);
    Func<Reading,bool> illuminate=read=>read.State.LevelButtons==3&&
       read.Display(false,true).Any(m=>m.Quiet&&m.Title=="Level Illuminate"&&m.Box.Contains(1089,1225));
    Check(illuminate(scan())&&illuminate(scan())&&run.Ranks.Take(5).SequenceEqual(new[]{1,0,2,0,0}),
       "Keeper · highlight Q without counting the gold outline on unlearned W");
    using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,1050,1260,82,75);
    Check(illuminate(scan()),"Keeper · retain the level button when Illuminate is obscured");
    using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,1048,1257,351,81);
    Check(illuminate(scan()),"Keeper · recover the level prompt from the nameplate, pips and buttons alone");
    using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,1040,1195,188,58);
    Check(!scan().Marks.Any(m=>m.Quiet),"Keeper · clear the prompt when the buttons disappear");

    lines.Add(Line("Backstage",1180,30));
    run.Stage=6;
    run.EndgamePins=ItemPins.Empty.With(0,greaves).With(3,scepter);
    place("keeper-components",1040,1240);
    var parts=scan().Display(false,true).Where(m=>m.Gear).ToList();
    Check(parts.Any(m=>m.ItemId=="item_arcane_boots"&&m.Upgrade==greaves)&&
       parts.Any(m=>m.ItemId=="item_mekansm"&&m.Upgrade==greaves)&&
       parts.Any(m=>m.ItemId=="item_staff_of_wizardry"&&m.Upgrade==scepter)&&
       !parts.Any(m=>m.ItemId=="item_fluffy_hat"),"Keeper · show planned upgrades through a cooldown and a lock");
    Check(run.Ranks.Take(5).SequenceEqual(new[]{4,2,4,0,1}),"Keeper · read Q and Spirit Form under cooldowns");
    run.Stage=13;
    run.EndgamePins=run.EndgamePins.With(4,"item_ristuls_devotion");
    place("keeper-greaves",1020,1240);
    Check(scan().Display(false,true).Any(m=>m.Gear&&m.Gold&&m.ItemId==greaves&&m.Box.Contains(1672,1259)),
       "Keeper · immediately star socketed Greaves on cooldown in the upper right");
    var stars=scan().Display(false,true).Where(m=>m.Gear&&m.Gold).ToList();
    Check(stars.Count==6&&stars.Any(m=>m.ItemId==greaves)&&run.Owned.Contains(greaves),
       "Keeper · star all six items once the loadout is confirmed");
    Check(run.Ranks.Take(5).SequenceEqual(new[]{4,4,4,1,3}),"Keeper · separate the extra spell from Spirit Form");
    using(var g=Graphics.FromImage(frame))g.FillRectangle(Brushes.Black,1668,1254,86,64);
    Check(!scan().Display(false,true).Any(m=>m.Gear&&m.ItemId==greaves),
       "Keeper · a pinned, owned item cannot earn a star in a covered slot");
    log("Keeper · level buttons, four and five spells, locked components and six completed items");
 }
 // Only the decision regions are public. Restore their HUD coordinates and
 // supply the screen labels that were outside the saved region.
 static void CheckPublicScreens(string root,Action<string> log){
    CheckOpeningMedal(log);
    using(var frame=new Bitmap(2560,1440)){
       Action<string,int,int> add=(name,x,y)=>{
          using(var g=Graphics.FromImage(frame))
          using(var region=new Bitmap(Path.Combine(root,name+".png"))){
             g.DrawImageUnscaled(region,x,y);
          }
       };
       Action<string,int,int> place=(name,x,y)=>{
          using(var g=Graphics.FromImage(frame))g.Clear(Color.Black);
          add(name,x,y);
       };
       CheckKeeperHud(frame,place,log);
       place("lina-level",1040,1196);
       var run=new Run{Hero="npc_dota_hero_lina"};
       run.AddRelic("splintered_bolt");
       var profile=new Profile();
       var eye=new Vision();eye.Arm(run.Hero);
       var lines=new List<Readout>{Line("Get Backstage",60,273),Line("Lina",773,1218)};
       var hud=eye.Evaluate(lines,new Plane(frame),run,profile);
       Check(hud.State.Ranks.Take(4).SequenceEqual(new[]{3,2,1,2})&&hud.Marks.Count==1&&
          hud.Marks[0].Title=="Level Dragon Slave"&&hud.Marks[0].Box.Contains(1089,1226),
          "Lina screenshot · finish Dragon Slave at 3/2/1/2");
       place("courier-progress",533,921);
       lines=new Reader().Scan(frame);
       lines.Add(Line("The Midway of Madness",1000,200));
       lines.Add(Line("Spend points to unlock upgrades",974,250));
       var screen=new Plane(frame);
       eye=new Vision();
       var expected="legion_commander lina mars oracle sniper windrunner".Split(' ').Select(s=>"npc_dota_hero_"+s).ToArray();
       // Same total as the tooltip, but one incorrect checkmark.
       profile.Clears=expected.Take(5).Concat(new[]{"npc_dota_hero_axe"}).ToList();
       profile.Owned.Add("npc_dota_hero_axe");
       var owned=profile.Owned.ToArray();
       var first=eye.Evaluate(lines,screen,run,profile);
       Check(first.CourierClears==null&&!profile.ApplyProgress(first),"Wait for repeat Courier scan");
       var board=eye.ForFrame().Evaluate(lines,screen,run.Clone(),profile);
       Check(board.CourierClears!=null&&board.CourierClears.SequenceEqual(expected)&&board.Unlocked.Count==0,
          "Courier screenshot · six clears without draft unlocks");
       Check(profile.ApplyProgress(board)&&profile.Clears.SequenceEqual(expected)&&profile.Owned.SequenceEqual(owned),
          "Replace Axe with Windranger in Courier even when the total stays at six");
       Check(!profile.ApplyProgress(board),"Matching Courier progress should not trigger another save");
       log("Public screenshot regions · Lina level button and Courier progress");
       place("asmodeal",800,438);
       lines=new Reader().Scan(frame);
       lines.Add(Line("Lina",773,1218));
       screen=new Plane(frame);
       eye=new Vision(true);eye.Arm(run.Hero);
       for(int i=0;i<3;i++){
          var trade=eye.Evaluate(lines,screen,run.Clone(),profile);
          Check(trade.Mode=="Asmodeal"&&trade.Primary.Title=="LEAVE"&&trade.Primary.Box.Contains(1664,524)&&
             trade.Display(false,true).Any(m=>m.Panel!=null&&!m.HideSide),"Stable life trade despite obscured vendor and Backstage headings");
          lines.RemoveAll(t=>t.Text.IndexOf("deal",StringComparison.OrdinalIgnoreCase)>=0);
       }
       log("Asmodeal · repeated life trade with obscured headings");
       place("asmodeal-bargain",800,438);
       lines=new Reader().Scan(frame);
       lines.Add(Line("Legion Commander",773,1218));
       screen=new Plane(frame);
       var legion=new Run{Hero="npc_dota_hero_legion_commander",Stage=3,Lives=2};
       eye=new Vision(true);eye.Arm(legion.Hero);
       for(int i=0;i<3;i++){
          var trade=eye.Evaluate(lines,screen,legion.Clone(),profile);
          Check(trade.Mode=="Asmodeal"&&trade.Primary.Title=="LEAVE"&&trade.Primary.Box.Contains(1664,524)&&
             trade.Primary.Alternative==null&&trade.ShoppingBreak,"Hexed Bargain · keep maximum lives");
          lines.RemoveAll(t=>Vision.LifeTrade(t.Text)||DB.Key(t.Text)=="asmodeal");
       }
       log("Legion Commander · Hexed Bargain with obscured heading and missing trade text");
       place("victory-title",272,510);
       add("victory-columns",382,663);
       CheckResultBoard(frame,log);
       place("keeno",618,409);
       lines=new Reader().Scan(frame);
       screen=new Plane(frame);
       var darkSeer=new Run{Hero="npc_dota_hero_dark_seer",Lives=2,Stage=13};
       eye=new Vision(true);eye.Arm(darkSeer.Hero);
       var cards=eye.Evaluate(lines.Concat(new[]{Line("Dark Seer",773,1218)}).ToList(),screen,darkSeer,profile);
       Check(cards.Primary!=null&&cards.Primary.Box.Contains(1151,523)&&cards.Primary.Alternative!=null&&
          cards.Primary.Alternative.Box.Contains(1836,523),"Keeno · Dark Seer cooldown and gold ALT land on printed cards");
       lines.Add(Line("Mars",773,1218));
       var mars=new Run{Hero="npc_dota_hero_mars",Lives=2,Stage=13};
       eye=new Vision(true);eye.Arm(mars.Hero);
       cards=eye.Evaluate(lines,screen,mars.Clone(),profile);
       Check(cards.Primary!=null&&cards.Primary.Box.Contains(1151,523)&&cards.Primary.Why=="Video 13:35"&&
          cards.Primary.Alternative==null,"Keeno · Mars gets a single cooldown pick despite the old area label");
       mars.AddRelic("boomstick");mars.ObserveRanks(new[]{4,4,4,3});
       cards=eye.Evaluate(lines,screen,mars,profile);
       Check(cards.Primary.Box.Contains(1151,523)&&cards.Primary.Why.Contains("Spear of Mars")&&cards.Primary.Alternative==null,
          "Keeno · the same offers adapt to confirmed ability investment");
       log("Keeno · visible cards with and without a matching build");
       place("lina-inventory",1460,1240);
       lines=new List<Readout>{Line("Lina",773,1218),Line("Get Backstage",60,273)};
       screen=new Plane(frame);
       var hero=new Run{Hero=run.Hero,Stage=7,Lives=2};
       hero.AddRelic("splintered_bolt");
       eye=new Vision();eye.Arm(hero.Hero);
       var inventoryRun=hero.Clone();
       Func<int,int,Reading> hover=(x,y)=>{
          eye=eye.ForFrame();eye.ShopCursor=new Point(x,y);
          var result=eye.Evaluate(lines,screen,inventoryRun.Clone(),profile);
          inventoryRun=result.State;
          return result;
       };
       var boots=hover(1685,1283);
       Check(boots.State.Owned.Count==0&&boots.HoverItem=="item_dc_force_boots"&&
          !boots.Display(false,true).Any(m=>m.Diagram!=null),
          "Recognize finished Force Boots without showing how to craft them");
       boots=hover(1685,1283);
       var marks=boots.Display(false,true);
       Func<Mark,bool> starred=m=>m.Badge&&m.Gear&&m.Gold&&m.ItemId=="item_dc_force_boots"&&
          m.Box.Contains(boots.HoverGear.Box.Location);
       Check(marks.Any(starred)&&!marks.Any(m=>m.Diagram!=null||m.Panel!=null&&!m.HideSide),
          "Star completed Force Boots without opening the shop");
       Check(!boots.Display(true,true).Any(m=>m.Badge||m.Diagram!=null),"Hidden plan also hides inventory recipes");
       var pack=hover(1510,1415).Display(false,true);
       Check(pack.Any(m=>m.Diagram!=null&&m.Diagram.Id=="item_vitality_booster"&&m.Diagram.Paths.Count>1),
          "Hover the backpack for all eligible build paths");
       var away=hover(1599,1405).Display(false,true);
       Check(!away.Any(m=>m.Diagram!=null)&&away.Any(starred),
          "An empty slot dismisses the recipe and leaves the star on Force Boots");
       lines.Add(Line("Backstage",1180,30));
       Check(hover(1685,1283).Display(false,true).Any(m=>m.Panel!=null&&!m.HideSide),"Keep the plan visible at a break");
       log("Inventory hover · active slots, backpack, empty slot, plan toggle and Backstage");
       CheckInventoryTooltips(log);
       CheckSocketHover(log);
       place("laguna-offer",445,145);
       add("lina-five-slots",1020,1242);
       lines=new Reader().Scan(frame);
       lines.AddRange(new[]{Line("Lina",773,1218),Line("Re-roll Shop 190",1250,1171),Line("4,272",1053,1170)});
       hero.Stage=10;
       eye=new Vision(true);eye.Arm(hero.Hero);
       screen=new Plane(frame);
       eye.Evaluate(lines,screen,hero,profile);
       var shop=eye.Evaluate(lines,screen,hero,profile);
       var standalone=shop.Shop.Cards.Single(c=>c.Standalone);
       var grades=shop.Display(false,true).Where(m=>m.Grade!=null&&m.Box.Left>standalone.Box.Left-80&&
          m.Box.Top>=standalone.Box.Top&&m.Box.Top<standalone.Box.Bottom+45).OrderBy(m=>m.Box.Top).ToArray();
       Check(shop.State.Ranks[3]==4&&shop.Primary!=null&&shop.Primary.PurchaseName=="Laguna Blade"&&
          shop.Primary.PurchasePrice==1600&&shop.Primary.Why.Contains("Intelligence")&&
          grades.Length==2&&grades[0].Grade=="S"&&grades[0].Gold&&grades[1].Grade=="≈0"&&!grades[1].Gold&&
          Vision.Grade(new Coach(shop.State),standalone)=="S",
          "Five-slot Lina · S benefit keeps its grade with an Intelligence penalty · "+shop.Summary+
          " · "+string.Join(", ",grades.Select(m=>m.Grade)));
       var other=new Vision.AugmentCard{Rarity="rare",Lines=new List<Readout>{
          Line("Laguna Blade",1731,220),Line("Cast range: +200",1731,252)}};
       Check(!Vision.IsAugmentTarget(other,shop.Backstage),"A different effect for the same skill gets no target star");
       log("Lina · five-slot HUD and Laguna Blade cooldown and mana cost offer");
    }
 }

 static void CheckResultBoard(Bitmap frame,Action<string> log){
    var lines=new Reader().Scan(frame);
    var screen=new Plane(frame);
    var profile=new Profile();
    var owned=profile.Owned.ToArray();
    var eye=new Vision();
    var run=new Run{Diff=4};
    Func<Reading> scan=()=>{eye=eye.ForFrame();return eye.Evaluate(lines,screen,run.Clone(),profile);};
    Check(scan().Clear==null,"One victory image is insufficient");
    var result=scan();
    Check(result.Clear=="npc_dota_hero_legion_commander"&&result.State.Diff==5&&result.Balance<0&&
       profile.ApplyProgress(result)&&!profile.ApplyProgress(scan())&&profile.Clears.Count==2&&
       profile.Owned.SequenceEqual(owned),"Credit the highlighted hero once without crediting teammates · "+result.Mode);
    eye=new Vision(true);
    Check(scan().Clear==null&&scan().Clear==null,"No replay credit");
    eye=new Vision();eye.Arm(DB.Sniper);
    Check(scan().Clear==null&&scan().Clear==null,"No credit on a conflicting local hero");
    eye=new Vision();
    lines.RemoveAll(l=>l.X<900&&l.Y>510&&l.Y<620);
    var title=Line("Defeat",370,548);var badge=Line("Puppet King",672,577);
    lines.Add(title);lines.Add(badge);
    Check(scan().Clear==null&&scan().Clear==null,"No credit on defeat");
    title.Text="Victory";badge.Text="Harlequin";
    lines.Add(Line("Insanity",1820,620));
    Check(scan().Clear==null&&scan().Clear==null,"A player name cannot raise the difficulty");
    badge.Text="Insanity";
    lines.RemoveAll(l=>l.X>950&&l.Y>580&&l.Y<620);
    var roster=DB.Heroes.ToArray();
    for(int i=0;i<roster.Length;i++){
       lines.RemoveAll(l=>l.X>950&&l.Y>580&&l.Y<620);
       for(int k=0;k<4;k++)lines.Add(Line(DB.Name(roster[(i+k)%roster.Length]),1046+380*k,587));
       Check(scan().Clear==null&&scan().Clear==roster[(i+2)%roster.Length],"Match only the highlighted hero · "+i);
    }
    log("Victory · qualifying badge and highlighted column across 31 heroes, conflicting identity, replay and defeat");
 }

 // Keep the reference list in the tested binary, but keep player screenshots
 // in Guide data, separate from the executable and the live capture folder.
 static string[] VerifyScreenshots(string[] args,Action<string> log){
    int option=Array.IndexOf(args,"--regression-root");
    string root=option<0?Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guide data","Regression"):
        Path.GetFullPath(args[option+1]);
    if(!Directory.Exists(root))throw new DirectoryNotFoundException("Required screenshot folder missing: "+root);
    var pending=new SortedSet<string>(Directory.GetFiles(root,"*.png").Select(Path.GetFileName),StringComparer.OrdinalIgnoreCase);
    var verified=new List<string>();
    using(var index=new StreamReader(DB.Res("screenshots.sha256")))
    using(var hash=SHA256.Create()){
       string line;
       while((line=index.ReadLine())!=null){
          if(string.IsNullOrWhiteSpace(line))continue;
          Check(Regex.IsMatch(line,@"^[0-9A-F]{64}  [a-z0-9-]+\.png$"),"Invalid screenshot manifest entry");
          string name=line.Substring(66),path=Path.Combine(root,name);
          Check(File.Exists(path),"Missing reference screenshot "+name);
          Check(pending.Remove(name),"Duplicate screenshot entry "+name);
          using(var input=File.OpenRead(path)){
             string actual=BitConverter.ToString(hash.ComputeHash(input)).Replace("-","");
             Check(actual==line.Substring(0,64),"Reference screenshot changed: "+name);
          }
          verified.Add(path);
       }
    }
    Check(pending.Count==0,"Unregistered screenshots: "+string.Join(", ",pending));
    log("Verified "+verified.Count+" original screenshot files (SHA-256)");
    return verified.ToArray();
 }

 static void RunScreenshots(string[] files,Action<string> log){
    // Each registered image must reach a behavioral assertion. Numbered
    // sequences replay in order so inventory and draft state carry forward.
    var unused=new HashSet<string>(files);
    Func<string,string> single=name=>{
       string path=files.SingleOrDefault(f=>Path.GetFileName(f)==name+".png");
       Check(path!=null&&unused.Remove(path),"Missing or reused screenshot case "+name);
       return path;
    };
    Func<string,int,string[]> series=(prefix,count)=>{
       var batch=files.Where(f=>Path.GetFileName(f).StartsWith(prefix+"-",StringComparison.Ordinal))
          .OrderBy(f=>f,StringComparer.Ordinal).ToArray();
       Check(batch.Length==count,"Expected "+count+" "+prefix+" screenshots");
       for(int i=0;i<batch.Length;i++){
          string label=prefix+"-"+(i+1).ToString("00")+"-";
          Check(Path.GetFileName(batch[i]).StartsWith(label,StringComparison.Ordinal)&&unused.Remove(batch[i]),
             "Missing or reused screenshot case "+label);
       }
       return batch;
    };
    var partial=single("draft-partial");
    CheckBoardFrame(single("upgrade-board"),log);
    CheckDraftFrame(partial,log);
    CheckFullDraft(single("draft-full"),log);
    CheckCrumpy(single("crumpy-mars"),log);
    CheckAuraFrame(single("allied-auras"),log);
    CheckLegionFrame(single("legion-press"),log);
    CheckMarsFrames(partial,series("mars",11),log);
    CheckWindFrames(null,log,series("wind",7));
    CheckOracleFrames(series("oracle",14),log);
    var gyro=series("gyro",3);
    CheckSmitty(gyro[0],log);
    CheckMedalEvidence(gyro[1],log);
    CheckMedalArt(log);
    CheckGemUpgrade(gyro[1],log);
    CheckGyroBuild(gyro,log);
    CheckSouvenirItems(log);
    CheckAugmentAffinity(log);
    CheckVision(files,log);
    CheckPlanning(log);CheckHearts(files,log);
    Check(unused.Count==0,"Missing screenshot assertions for "+string.Join(", ",unused.Select(Path.GetFileName)));
    log("Screenshot regression passed for "+files.Length+" originals");
 }
}
}
