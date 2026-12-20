using System;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckLegionFrame(string path,Action<string> log){
   const string hero="npc_dota_hero_legion_commander";
   string w=DB.Skills[hero][1];
   var profile=new Profile();
   var reader=new Reader();
   using(var original=new Bitmap(path))
   foreach(int h in new[]{1440,1080,900,720})
   using(var shot=h==original.Height?(Bitmap)original.Clone():new Bitmap(original,h*16/9,h)){
     var eye=new Vision();eye.Arm(hero);
     var lines=reader.Scan(shot);var plane=new Plane(shot);
     var run=new Run{Hero=hero};
     string at="Legion Commander "+h+"p · ";
     for(int pass=0;pass<3;pass++){
       // A stale W can come from a previous HUD read or a delayed packet.
       // Keep the total the same on the first correction.
       if(pass==1){run.Ranks[1]=1;run.Ranks[3]=0;run.Spent=3;}
       if(pass==2){
         run.Ranks[1]=1;run.Spent=4;
         eye.LiveData=new GameSample{Hero=hero};
         eye.LiveData.Ranks[w]=1;
       }
       var a=eye.Evaluate(lines,plane,run.Clone(),profile);
       run=a.State;
       Check(run.Ranks.Take(4).SequenceEqual(new[]{1,0,1,1})&&run.Spent==3,
         at+"Q1 W0 E1 R1 with four ultimate pips, pass "+pass+" got "+string.Join(",",run.Ranks));
       Check(a.Marks.Count==1&&a.Marks[0].Title=="HOLD"&&a.Marks[0].Box.IsEmpty&&a.Marks[0].Why.Contains(DB.Name(w)),
         at+"hold Press the Attack despite an open socket, pass "+pass+" got "+a.Summary);
     }
     Check(run.Relics.Contains("commanders_warhorn")&&new Coach(run).NextSkill()==DB.Skills[hero][0],
       at+"Commander's Warhorn keeps the next point on Overwhelming Odds");
     log(at+"Q1 W0 E1 R1 · HOLD · "+DB.Name(w)+" · next Q · fresh, stale and conflicting match data");
     if(h!=1440)continue;
     // Keep the original fixture immutable. Simulate the next point going
     // into W by copying the first filled pip from Q on the test bitmap.
     using(var pip=shot.Clone(new Rectangle(1058,1343,11,5),shot.PixelFormat))
     using(var g=Graphics.FromImage(shot))g.DrawImageUnscaled(pip,1145,1343);
     eye.LiveData.Ranks[w]=0;
     var next=eye.Evaluate(lines,new Plane(shot),run.Clone(),profile);
     Check(next.State.Ranks[1]==1&&next.State.Spent==4&&next.Marks.Count==1&&
       next.Marks[0].Title=="SLOT NOW · Phase Boots"&&
       (next.Marks[0].Box.Contains(2184,995)||next.Marks[0].Box.Contains(2228,995)),
       "Allow the visible Phase Boots socket once W is actually learned");
     log("Legion Commander · a new visible W point enables the Phase Boots socket");
   }
 }
}
}
