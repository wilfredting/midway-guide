using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Midway {
public static partial class Program {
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
