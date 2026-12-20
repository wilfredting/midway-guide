using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Midway {
public static partial class Program {
 // Only the decision regions are public. Restore their HUD coordinates and
 // supply the screen labels that were outside the saved region.
 static void CheckPublicScreens(string root,Action<string> log){
    using(var frame=new Bitmap(2560,1440)){
       Action<string,int,int> place=(name,x,y)=>{
          using(var g=Graphics.FromImage(frame))
          using(var region=new Bitmap(Path.Combine(root,name+".png"))){
             g.Clear(Color.Black);
             g.DrawImageUnscaled(region,x,y);
          }
       };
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
       Check(eye.Evaluate(lines,screen,run,profile).CourierClears==null,"Wait for repeat Courier scan");
       var board=eye.ForFrame().Evaluate(lines,screen,run.Clone(),profile);
       var expected="legion_commander lina mars oracle sniper windrunner".Split(' ').Select(s=>"npc_dota_hero_"+s);
       Check(board.CourierClears!=null&&board.CourierClears.SequenceEqual(expected)&&board.Unlocked.Count==0,
          "Courier screenshot · six clears without draft unlocks");
       log("Public screenshot regions · Lina level button and Courier progress");
    }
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
