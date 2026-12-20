using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace Midway {
public partial class Desk {
 internal void RenderObservation(string path){
    try{
       SelectRecord(path);Tab=4;
       fieldIndex=selected.Facts.Fields.FindIndex(f=>f.Key=="Column 1 price");
       using(var image=new Bitmap(1192,788)){
          using(var canvas=Graphics.FromImage(image))Draw(canvas,image.Size);
          image.Save(Path.Combine(DB.Root,"vision.png"));
       }
    }finally{SelectRecord(null);}
 }
}
public static partial class Program {
 static void CheckVision(string[] files,Action<string> log){
    var profile=new Profile();
    using(var blank=new Bitmap(2560,1440)){
       var screen=new Plane(blank);
       var gold=Line("7,000",1053,1170);
       var lines=new List<Readout>{Line("Limited time offer",1990,385),gold,
          Line(DB.Name(FinalBoss.Euls),372,160),Line("TOTAL: 2,600",372,332),
          Line(DB.Name(FinalBoss.Wind),775,160),Line("TOTAL: 6,800",775,332)};
       Func<Run,Reading> test=r=>{var v=new Vision();v.Arm(r.Hero);return v.Evaluate(lines,screen,r.Clone(),profile);};
       foreach(string hero in DB.Heroes){
          var r=new Run{Hero=hero,Stage=10,Lives=2};
          gold.Text="7,000";
          var both=test(r);
          Check(both.Marks.First().PurchaseName==DB.Name(FinalBoss.Wind),hero+" · prefer Wind Waker when affordable · "+both.Summary);
          gold.Text="2,600";
          var cheaper=test(r);
          Check(cheaper.Marks.First().PurchaseName==DB.Name(FinalBoss.Euls),hero+" · Eul's fallback · "+cheaper.Summary);
          Check(cheaper.Facts.Get("Column 2 status").Value=="Unaffordable","Record inaccessible goal");
          r.Owned.Add(FinalBoss.Euls);
          gold.Text="7,000";
          var upgrade=test(r);
          Check(upgrade.Marks.First().PurchaseName==DB.Name(FinalBoss.Wind),hero+" · upgrade owned Eul's");
          r.Owned.Clear();r.Owned.Add(FinalBoss.Wind);
          Check(!test(r).Marks.Any(m=>m.PurchasePrice>0),hero+" · Wind Waker satisfies both");
       }
       var run=new Run{Stage=12};
       gold.Text="2,200";
       Check(!test(run).Marks.Any(m=>m.ShopPin),"Confirm spare lives before waiting");
       run.Lives=2;
       Check(test(run).Marks.Any(m=>m.ShopPin&&m.Title.Contains("Eul")), "Pin near-affordable Eul's");
       run.Stage=13;
       Check(!test(run).Marks.Any(m=>m.ShopPin),"No future pin before the Grand Finale");
       run.Owned.Add(FinalBoss.Euls);
       lines[5].Text="TOTAL: 4,200";
       gold.Text="4,200";
       var final=test(run).Marks.First();
       Check(final.PurchaseName==DB.Name(FinalBoss.Wind)&&final.PurchasePrice==4200,"Read the current upgrade total once, including the owned Eul's");
       run.Owned.Clear();
       var options=lines.ToList();
       options[3]=Line("TOTAL: 7,800",372,332);
       options[5]=Line("TOTAL: 6,800",775,332);
       options.Add(Line(DB.Name(FinalBoss.Euls),800,392));
       options.Add(Line("2,600",733,419));
       gold.Text="2,600";
       var lastReader=new Vision();lastReader.Arm(run.Hero);
       var last=lastReader.Evaluate(options,screen,run.Clone(),profile);
       Check(last.Marks.First().PurchaseName==DB.Name(FinalBoss.Euls),"Buy the Eul's component when Wind Waker is out of reach · "+last.Summary);
       gold.Text="2,200";
       lines.Add(Line("2,000",2300,1380));
       var conflict=test(run);
       Check(conflict.Facts.Get("Gold").Confidence==VisionFacts.Unsure&&conflict.Marks.All(m=>m.PurchasePrice==0)&&
          conflict.Facts.Get("Column 1").Value==DB.Name(FinalBoss.Euls),"Conflicting counters keep offers but block purchases");
       log("Final boss · "+DB.Heroes.Count+" heroes · Eul's fallback, Wind Waker upgrade, no repeat, pins and conflicting gold");
    }
    const string heroId="npc_dota_hero_oracle";
    var before=new Run{Hero=heroId};
    var eye=new Vision();eye.Arm(before.Hero);
    using(var image=new Bitmap(files.Single(p=>Path.GetFileName(p).StartsWith("oracle-06-")))){
       var lines=new Reader().Scan(image);var plane=new Plane(image);
       var advised=eye.ForFrame().Evaluate(lines,plane,before.Clone(),profile);
       var isolated=eye.ForFrame();isolated.ObserveOnly=true;
       var observed=isolated.Evaluate(lines,plane,before.Clone(),profile);
       Check(observed.Marks.Count==0&&observed.Facts.Signature()==advised.Facts.Signature(),"Identical shop with strategy off");
       var facts=observed.Facts;
       Check(facts.Get("Gold").Value=="11096"&&facts.Get("Stage").Value=="3-1","Independent wallet and stage");
       Check(facts.Get("Item 2")!=null&&facts.Get("Item 2").Value=="Guardian Greaves"&&facts.Get("Item 9")!=null,
           "An unclear slot does not renumber visible equipment or hide the backpack");
       Check(facts.Get("Column 1 price").Value=="5040"&&facts.Get("Column 1 part 1 price").Value=="2640","Read total and discounted component separately");
       Check(facts.Fields.Any(t=>t.Key.StartsWith("Limited ")&&t.Value.Contains("Midas Tonic")),"Keep discouraged Midas Tonic in observed shop");
       Check(facts.Fields.Select(f=>f.Key).Distinct().Count()==facts.Fields.Count,"Inspector keys are unique");
       var record=eye.Record(before,advised,Calibration.Session(),"Decision changed",187,new[]{"Earlier reading"});
       var dir=Path.Combine(DB.Root,"vision-test-"+Calibration.Session());
       string protectedDir=Path.Combine(dir,"Approved"),temporary=Path.Combine(dir,"Samples");
       string saved;
       using(var marked=(Bitmap)image.Clone()){
          Desk.Stamp(marked,advised.Marks,0,0);
          saved=Calibration.Save(temporary,record,image,marked,1000000000);
       }
       using(var desk=new Desk())desk.RenderObservation(saved);
       var copy=Calibration.Load(saved);
       Check(copy.Recent.Length==1&&copy.Facts.Signature()==facts.Signature()&&copy.Advice.Contains("Ultimate Orb"),"Lossless facts round trip");
       using(var clean=Calibration.Image(saved))
       using(var marked=Calibration.Image(saved,true)){
          Check(clean.Size==image.Size&&marked.Size==clean.Size,"Same-size pair");
          var rect=advised.Marks.First().Box;
          Check(Enumerable.Range(rect.Left-5,15).Any(x=>clean.GetPixel(x,rect.Top+rect.Height/2)!=marked.GetPixel(x,rect.Top+rect.Height/2)),"Marked image contains the recorded action");
       }
       var protectedFile=Calibration.Approve(saved,protectedDir,"Gold","11096");
       var replay=Calibration.ReplaySession(temporary,record.Session,System.Threading.CancellationToken.None);
       Check(replay.StartsWith("1 image · 0 of"),"Calibration replay · "+replay);
       var wrong=Calibration.Load(protectedFile);wrong.Expected="96";
       Check(!Calibration.Matches(wrong,facts),"Reject incorrect approved values");
       string newer=Calibration.Save(temporary,record,image,image,1000000000);
       Calibration.Trim(temporary,new FileInfo(newer).Length);
       Check(!File.Exists(saved)&&File.Exists(newer),"Expire the oldest diagnostic first");
       Calibration.Trim(temporary,0);
       Check(!File.Exists(newer)&&File.Exists(protectedFile),"Cleanup preserves approved examples");
       Calibration.CheckApproved(protectedDir,s=>{});
       Calibration.Trim(protectedDir,0);
       Directory.Delete(temporary);Directory.Delete(protectedDir);Directory.Delete(dir);
       log("Vision · independent shop, recorded PNG pair, field inspector, approval, replay, retention and cleanup");
    }
    using(var image=new Bitmap(files.Single(p=>Path.GetFileName(p).StartsWith("oracle-10-")))){
       var reader=new Vision{ObserveOnly=true};reader.Arm(heroId);
       var scan=reader.Read(image,before.Clone(),profile).Facts;
       var offer=scan.Fields.FirstOrDefault(t=>t.Value=="Shopkeeper's Favor"&&t.Key.StartsWith("Limited"));
       Check(offer!=null&&scan.Get(offer.Key+" status").Value=="Disabled","Dimmed Shopkeeper's Favor must not be buyable");
    }
    using(var image=new Bitmap(files.Single(p=>Path.GetFileName(p).StartsWith("gyro-02-")))){
       var gyro=new Run{Hero="npc_dota_hero_gyrocopter"};
       var reader=new Vision{ObserveOnly=true};reader.Arm(gyro.Hero);
       var read=reader.Read(image,gyro,profile);
       Check(read.Facts.Screen=="Augment Upgrader"&&read.Marks.Count==0&&read.Facts.Fields.Count(t=>t.Key.Contains(" socket ")&&t.Value=="Rare")>=3,
             "Per-slot rarity before selecting a target");
       Check(gyro.Relics.Count==0&&read.Facts.Fields.Any(f=>f.Value=="Napalm Array"&&f.Confidence==VisionFacts.Unsure),
             "One image is insufficient to establish ownership");
       log("Independent vision · disabled offer, per-slot rarity and provisional Napalm Array");
    }
 }
}
}
