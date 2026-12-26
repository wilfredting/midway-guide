using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckOpeningMedal(Action<string> log){
    // Ursa's 1440p opening. Keep the actual OCR error even on Windows
    // versions that can read the apostrophe and the following letters.
    var lines=new List<Readout>{
       Line("Ursa",773,1218),Line("CRUMPY",548,413),Line("Choose your free souvenir!",548,454),
       Line("ZARUWNA CAPE",972,540),Line("DIRTY CLAWS",1394,540),Line("CLASZUREME CLOAK",1816,540)};
    var run=new Run{Hero="npc_dota_hero_ursa",Stage=1};
    using(var frame=new Bitmap(2560,1440)){
       foreach(string id in new[]{null,"dirty_claws","tailwind"}){
          if(id!=null)using(var g=Graphics.FromImage(frame)){
             var art=Art.Icons[Vision.RelicPrefix+id];
             int side=Math.Min(art.Width,art.Height);
             g.DrawImage(art,new Rectangle(1033,438,79,79),
                new Rectangle((art.Width-side)/2,(art.Height-side)/2,side,side),GraphicsUnit.Pixel);
          }
          var eye=new Vision(true);eye.Arm(run.Hero);
          var read=eye.Evaluate(lines,new Plane(frame),run.Clone(),new Profile());
          if(id!="tailwind"){
             Check(read.Mode=="Checking reward cards"&&read.Primary.Box.IsEmpty,
                "An absent or duplicate medal cannot confirm the third door prize");
             continue;
          }
          var cards=read.Display(false,true).Where(m=>m.Souvenir!=null).OrderBy(m=>m.Box.X).ToArray();
          Check(read.DoorPrize&&read.Mode=="Souvenir"&&read.State.Relics.Count==0&&
             cards.Select(m=>m.ItemId).SequenceEqual(new[]{"tailwind","dirty_claws","clasureme_cloak"})&&
             cards[0].Box.Contains(1072,478)&&cards.Any(m=>m.Box==read.Primary.Box&&m.ItemId==read.Primary.ItemId),
             "Ursa · recover Zaru'Kina Cape and mark one of three opening medals · "+read.Summary);
          Desk.Stamp(frame,read.Display(false,true),0,0);
          foreach(var card in cards){
             var box=Ink.SouvenirBox(card.Souvenir,card.Box,1440f/1080);
             Check(box.Bottom<540&&frame.GetPixel((int)box.Left+5,(int)(box.Top+box.Height/2)).A>0,
                "Show the role and stats between the recommendation and the card title · "+card.ItemId);
          }
       }
    }
    log("Ursa · opening medal recovery, missing artwork and duplicate offers");
 }
 static void CheckMedalArt(Action<string> log){
   int count=0;
   foreach(var id in DB.Costs.Keys.Where(s=>s.StartsWith(Vision.RelicPrefix))){
     string key=id.Substring(Vision.RelicPrefix.Length);
     var hero=DB.Links.ContainsKey(key)?DB.Heroes.Single(h=>DB.Links[key].Any(DB.Skills[h].Contains)):DB.Sniper;
     Check(Art.Icons.ContainsKey(id),"Missing souvenir art for "+key);
     var image=Art.Icons[id];var screen=new Plane(image);
     int width=Math.Min(image.Width,image.Height);
     var actual=Vision.MedalAt(screen,image.Width/2,image.Height/2,width,hero);
     Check(actual==key,"Souvenir texture for "+hero+" · "+key+" read as "+actual);
     count++;
   }
   Check(count>=186,"Incomplete souvenir catalogue");
   log("Souvenir artwork · "+count+" installed textures matched in hero context");
 }
 static void CheckMedalEvidence(string file,Action<string> log){
   var eye=new Vision();
   var run=new Run{Hero="npc_dota_hero_gyrocopter"};
   Func<int,int> z=v=>(int)Math.Round(v*4.0/3);
   Action<Plane> twice=p=>{eye.ReadSouvenirs(run,p,z);eye.ReadSouvenirs(run,p,z);};
   using(var shot=new Bitmap(file)){
     var original=new Plane(shot);
     twice(original);
     Check(run.Relics.SetEquals(new[]{"napalm_array"}),"Only Napalm Array is equipped");

     // Background color ramps previously passed the pooled RGB check.
     // Test the empty upper strip and the two vacant slots beside Napalm.
     foreach(int top in new[]{1254,1350})
     using(var terrain=(Bitmap)shot.Clone()){
       for(int i=0;i<11;i++){
         int k=i-5;
         var left=Color.FromArgb(111-5*k,88-5*k,32-5*k);
         var right=Color.FromArgb(148+k,85+k,66+k);
         for(int dy=i*59/11;dy<(i+1)*59/11;dy++)for(int dx=0;dx<59;dx++){
           terrain.SetPixel(1976+dx,top+dy,left);
           terrain.SetPixel(2152+dx,top+dy,right);
         }
       }
       twice(new Plane(terrain));
       Check(run.Relics.SetEquals(new[]{"napalm_array"}),"Terrain cannot grant Backplate or Metronome");
     }
     run.Relics.Add("tag_team"); // user choice, never managed by the reader
     using(var row=(Bitmap)shot.Clone()){
       using(var g=Graphics.FromImage(row)){
         g.DrawImage(Art.Icons[Vision.RelicPrefix+"bristleback"],2006,1350,59,59);
         g.DrawImage(Art.Icons[Vision.RelicPrefix+"stomping_metronome"],2123,1350,59,59);
       }
       twice(new Plane(row));
       Check(!run.Relics.Contains("stomping_metronome"),"Largo's Stomping Metronome cannot belong to Gyro");
       using(var g=Graphics.FromImage(row))
          g.DrawImage(Art.Icons[Vision.RelicPrefix+"aviators_radio"],2123,1350,59,59);
       twice(new Plane(row));
       var larger=new[]{"tag_team","napalm_array","bristleback","aviators_radio"};
       Check(run.Relics.SetEquals(larger),"Recognize real artwork beside the center medal");
       // Cover the two outer icons while leaving their frames visible.
       using(var g=Graphics.FromImage(row)){
         foreach(int x in new[]{2035,2152}){
           var rect=new Rectangle(x-29,1338,59,81);
           g.DrawImage(shot,rect,new Rectangle(2064,1338,59,81),GraphicsUnit.Pixel);
           g.FillRectangle(Brushes.Black,x-29,1350,59,59);
         }
       }
       twice(new Plane(row));
       Check(run.Relics.SetEquals(larger),"Unreadable outer medals cannot evict known souvenirs");
       using(var g=Graphics.FromImage(row))g.Clear(Color.Black);
       twice(new Plane(row));
       Check(run.Relics.SetEquals(larger),"Missing HUD cannot clear ownership");
       eye=eye.Restart(run);
       eye.ReadSouvenirs(run,original,z);
       Check(run.Relics.SetEquals(larger),"A single smaller read is provisional");
       eye.ReadSouvenirs(run,original,z);
       Check(run.Relics.SetEquals(new[]{"napalm_array","tag_team"}),"Correct stale automatic entries, keep manual additions");
       run.RemoveGear("napalm_array");
       eye.Reset();twice(original);
       Check(run.Relics.SetEquals(new[]{"tag_team"}),"A manual exclusion survives reset of automatic evidence");
       run.AddRelic("napalm_array");twice(original);
       Check(!run.IgnoredRelics.Contains("napalm_array")&&run.Relics.Contains("napalm_array"),"Manual addition restores a souvenir");
     }
   }
   log("Souvenirs · Napalm Array, false terrain matches, covered medals, missing HUD and a shorter confirmed row");
 }
}
}
