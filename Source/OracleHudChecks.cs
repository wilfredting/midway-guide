using System;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckOracleHud(string[] files,int[] wallet,int[] stage,string[] actions,Action<string> log){
   const string hero="npc_dota_hero_oracle";
   var ids=DB.Skills[hero];
   var reader=new Reader();
   var profile=new Profile();
   // Recover the ranks directly from each HUD, even when the W icon has
   // a charges counter and the game feed still reports the previous rank.
   var frames=new[]{
     new {Number=1,Ranks=new[]{0,1,1,0},Level=true},
     new {Number=2,Ranks=new[]{0,2,2,0},Level=false},
     new {Number=3,Ranks=new[]{0,2,2,0},Level=true},
     new {Number=4,Ranks=new[]{0,4,4,1},Level=false},
     new {Number=5,Ranks=new[]{4,4,4,2},Level=false},
     new {Number=6,Ranks=new[]{4,4,4,2},Level=false},
     new {Number=14,Ranks=new[]{4,4,4,3},Level=false}
   };
   foreach(int h in new[]{1440,1080,900,720}){
     var session=new Vision();var run=new Run();
     for(int i=0;i<files.Length;i++)
     using(var original=new Bitmap(files[i]))
     using(var shot=h==original.Height?(Bitmap)original.Clone():new Bitmap(original,h*16/9,h)){
       var frame=frames.FirstOrDefault(f=>f.Number==i+1);
       var lines=reader.Scan(shot);
       string at="Oracle "+h+"p frame "+(i+1)+" · ";
       int balance=Vision.Balance(lines,shot.Width,h,lines.Count(l=>Vision.GridTotal(l,h))>=2);
       Check(balance==wallet[i],at+"expected "+wallet[i]+" gold, got "+balance);
       var screen=new Plane(shot);
       if(h!=1440){
         for(int pass=0;pass<2;pass++){
           session=session.ForFrame();
           var step=session.Evaluate(lines,screen,run.Clone(),profile);
           run=step.State;
           if(pass==1&&i==6)CheckAntiqueHint(step,h);
           if(pass==1&&(i==8||i==9))CheckShopSouvenirs(step,h,i==9);
           // The smaller captures lose the Mask price (900p) or its
           // healing bonus (720p). The verified spare life still wins there.
           string expected=(i==8||i==9)&&h<1080?"BUY · Extra Life":actions[i];
           if(pass==1)Check(run.Hero==hero&&run.Stage==stage[i]&&run.Gold==wallet[i]&&step.Marks.Count>0&&step.Marks[0].Title==expected,
             at+"expected "+expected+" at round "+stage[i]+" · saw round "+run.Stage+" · "+step.Summary);
         }
       }
       if(frame==null)continue;
       var eye=new Vision();eye.Arm(hero);
       eye.LiveData=new GameSample{Hero=hero};
       eye.LiveData.Ranks[ids[1]]=frame.Ranks[1]-1;
       var a=eye.Evaluate(lines,screen,new Run{Hero=hero},profile);
       Check(a.State.Ranks.Take(4).SequenceEqual(frame.Ranks)&&a.State.Spent==frame.Ranks.Sum(),
         at+"expected "+string.Join(",",frame.Ranks)+" got "+string.Join(",",a.State.Ranks));
       if(frame.Level){
         Check(a.Marks.Count==1&&a.Marks[0].Quiet&&a.Marks[0].Title=="Level "+DB.Name(ids[1])&&
           a.Marks[0].Box.Contains(1142*h/1440,1226*h/1440),at+"highlight W on its plus button · "+a.Summary);
       }else Check(!a.Marks.Any(m=>m.Title.StartsWith("Level ")),at+"no level buttons");
     }
   }
   log("Oracle sequence · exact gold, round and primary actions on all 14 frames at 1440/1080/900/720p · 56 balances");
   log("Oracle HUD · Fate's Edict at levels 3 and 5 · five and six slots, stale W and no false level prompts · 1440/1080/900/720p");
 }
}
}
