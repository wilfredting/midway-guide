using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace Midway {
public static partial class Program {
 static void CheckFullDraft(string file,Action<string> log){
   var ids=new[]{"npc_dota_hero_lina","npc_dota_hero_mars","npc_dota_hero_muerta","npc_dota_hero_crystal_maiden"};
   var ocr=new Reader();var profile=new Profile();
   using(var original=new Bitmap(file))
   foreach(int h in new[]{1440,1080,900,720})using(var shot=new Bitmap(original,h*16/9,h)){
      var screen=new Plane(shot);
      var lines=ocr.Scan(shot);
      var stale=new Run{Team=new List<string>{ids[2],ids[0]}};
      var sample=new GameSample{Hero=ids[1]};
      sample.Picks.AddRange(ids);
      var eye=new Vision{LiveData=sample};
      var viewed=eye.Evaluate(lines,screen,stale,profile);
      Check(viewed.State.Lineup.SequenceEqual(ids)&&viewed.State.Mine==null&&viewed.State.Viewing==ids[0]&&
         viewed.State.Team.SequenceEqual(ids.Skip(1))&&eye.DataUsed=="",h+"p player camera and complete lineup");
      Check(viewed.Marks.Single().Title=="VIEWING · Lina"&&viewed.Marks.Single().Box.IsEmpty,"Never suggest a fifth pick");
      var manual=new Vision(true);manual.Arm(ids[1],true);
      var chosen=manual.Evaluate(lines,screen,new Run{Hero=ids[1]},profile);
      Check(chosen.Marks.Single().Title=="YOU · Mars"&&chosen.State.Viewing==ids[0]&&
         chosen.State.Team.SequenceEqual(ids.Where(t=>t!=ids[1])),"Separate personal and viewed hero");
      var noCamera=lines.Where(l=>!Vision.SpectatorControl(screen,l)).ToList();
      var noView=new Vision(true).Evaluate(noCamera,screen,new Run(),profile);
      Check(noView.State.Lineup.Length==4&&noView.State.Mine==null&&noView.State.Viewing==null&&
         noView.Marks.Single().Title=="ALL FOUR PICKED","No guessing based on a saved hero or portrait position");
      var live=eye.Evaluate(noCamera,screen,viewed.State.Clone(),profile);
      Check(live.State.Mine==ids[1]&&live.State.Viewing==null&&live.State.Team.SequenceEqual(ids.Where(t=>t!=ids[1]))
         &&eye.DataUsed.Contains("Draft"),"Live local hero and three allies");
      // Keep the real portrait strip. The animated corner label can lose
      // its final S or disappear while the lock and upgrade hint stay put.
      var title=Line("THE MIDWAY OF MADNESS",shot.Width/2-100,45);
      var hint=Line("Spend points to unlock upgrades before each match or customize your loadout",shot.Width/2-100,h*4/5);
      var draft=new Vision();var run=new Run();
      foreach(string label in new[]{"RECENT CHANGE","RECENT CHANGES",""}){
         var input=new List<Readout>{hint,Line("AGILITY",110,h/5),Line("CRYSTAL MAIDEN LOCKED IN",shot.Width/2-100,h*3/4)};
         if(label!=""){input.Add(title);input.Add(Line(label,shot.Width-210,10));}
         draft=draft.ForFrame();
         var locked=draft.Evaluate(input,screen,run.Clone(),profile);
         run=locked.State;
         Check(run.Mine==ids[3]&&run.Team.SequenceEqual(ids.Take(3))&&
            locked.Display(false,true).Single().Title=="YOU · Crystal Maiden",
            h+"p locked lineup stays visible with '"+label+"' · "+locked.Summary);
      }
      var board=draft.ForFrame().Evaluate(new List<Readout>{title,hint},screen,run.Clone(),profile);
      Check(board.Facts.Screen=="Upgrades"&&board.Marks.Count==0,"Opening the dashboard clears the lineup");
      // A covered portrait is unknown, unlike a visible gray preview.
      using(var g=Graphics.FromImage(shot))using(var cover=new SolidBrush(Ink.Layer))
         g.FillRectangle(cover,h*660/1440,0,h*148/1440,h*108/1440);
      var covered=new Vision{LiveData=sample}.Evaluate(noCamera,new Plane(shot),new Run(),profile);
      Check(covered.State.Lineup.SequenceEqual(ids),h+"p a covered fourth portrait still accepts matching draft data");
      log(h+"p · four picks · "+string.Join(", ",viewed.State.Lineup.Select(DB.Name))+" · viewing Lina · selected Mars");
   }
 }
 static void CheckCrumpy(string file,Action<string> log){
   var profile=new Profile();var ocr=new Reader();
   const string mars="npc_dota_hero_mars",lina="npc_dota_hero_lina";
   using(var original=new Bitmap(file))
   foreach(int h in new[]{1440,1080,900,720})using(var shot=new Bitmap(original,h*16/9,h)){
      var screen=new Plane(shot);var lines=ocr.Scan(shot);
      var eye=new Vision{LiveData=new GameSample{Hero=lina}};
      eye.Arm(lina);
      var run=new Run{Hero=lina,Viewing=lina,Team=new List<string>{mars}};
      for(int i=0;i<3;i++){
         var frame=eye.ForFrame();
         var result=frame.Evaluate(lines,screen,run.Clone(),profile);
         run=result.State;eye=frame;
         Check(run.Viewing==mars&&run.Mine==null&&eye.DataUsed==""&&result.Clear==null,h+"p follow Mars in Player View");
         Check(result.Mode=="Souvenir"&&result.Marks.Single().Title=="Colosseum"&&
              result.Marks[0].Box.Contains(1072*h/1440,478*h/1440),h+"p Crumpy frame "+i+" "+result.Summary);
         if(i==2){
            var rewards=result.Display(false,true).Where(m=>m.Souvenir!=null).OrderBy(m=>m.Box.X).ToArray();
            Check(rewards.Select(m=>m.ItemId).SequenceEqual(new[]{"colosseum","strygwyrs_tooth"}),
               h+"p · compare both souvenirs and skip the random augment");
            foreach(var m in rewards){
               var label=Ink.SouvenirBox(m.Souvenir,m.Box,Math.Max(.72f,h/1080f));
               Check(!m.Souvenir.Paid&&label.Left>m.Box.Right&&label.Right<m.Box.Left+240*h/1440f&&
                  label.Bottom<540*h/1440f&&label.Top<478*h/1440f&&label.Bottom>478*h/1440f,
                  h+"p · stay beside the medal and above the reward title for "+m.ItemId);
            }
         }
         if(i==0)Check(run.Relics.Count==0,"First sighting cannot change saved souvenirs");
         if(h==1440)Check(result.Marks[0].Why.Contains("3%"),"Explain the movement penalty");
      }
      Check(run.Relics.SetEquals(new[]{"tag_team"}),"Keep the existing souvenir");
      lines.RemoveAll(t=>Math.Abs(t.Y*1440/h-556)<22&&Math.Abs(t.X*1440/h-1072)<80);
      Check(new Vision(true).Evaluate(lines,screen,new Run(),profile).Marks.Single().Title=="Colosseum",
         h+"p medal recovers a hidden title");
      log(h+"p · Crumpy first frame and repeat scans · Colosseum on Mars");
   }
 }
}
}
