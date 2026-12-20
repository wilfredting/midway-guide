using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckAuraFrame(string filename,Action<string> log){
   var heroes=new[]{"npc_dota_hero_lina","npc_dota_hero_mars","npc_dota_hero_muerta","npc_dota_hero_crystal_maiden"};
   var auras=new[]{"item_bloodstone","item_dc_arcanists_armor","item_ristuls_devotion"};
   var carriers=new[]{heroes[0],heroes[1],heroes[1]};
   var centers=new[]{new Point(1852,425),new Point(1794,503),new Point(1971,503)};
   var ocr=new Reader();var profile=new Profile();
   using(var original=new Bitmap(filename))
   foreach(int h in new[]{1440,1080,900,720})using(var shot=new Bitmap(original,h*16/9,h)){
      var lines=ocr.Scan(shot);var screen=new Plane(shot);
      foreach(string hero in heroes.Concat(new string[]{null})){
         // No nameplate in Directed Camera. A saved hero alone must not
         // assign a player or turn another player's items into our own.
         var eye=new Vision(true);var run=new Run{Hero=hero??heroes[0]};
         if(hero!=null)eye.Arm(hero,hero==heroes[1]);
         var first=eye.Evaluate(lines,screen,run,profile);
         Check(run.AllyAuras.Count==0&&first.Marks.Count==0,h+"p scoreboard waits for confirmation");
         var next=eye.ForFrame().Evaluate(lines,screen,run.Clone(),profile);run=next.State;
         Check(run.Lineup.SequenceEqual(heroes)&&run.Owned.Count==0,h+"p scoreboard lineup and separate local gear");
         var expected=Enumerable.Range(0,auras.Length).Where(i=>carriers[i]!=hero).ToArray();
         Check(next.Marks.Count==expected.Length&&expected.All(i=>next.Marks.Any(m=>
            m.Box.Contains(centers[i].X*h/1440,centers[i].Y*h/1440)&&m.Title.Contains(DB.Name(auras[i])))),
            h+"p highlights on the correct socketed inventory slots");
         if(hero==null)Check(run.Mine==null&&run.Viewing==null&&run.Team.Count==0&&run.AllyAuras.Count==0,
            h+"p unassigned replay shows team items without inferring ownership");
         else Check((hero==heroes[1]?run.Mine:run.Viewing)==hero&&run.Team.SequenceEqual(heroes.Where(id=>id!=hero))&&
            run.AllyAuras.SetEquals(expected.Select(i=>auras[i]))&&
            expected.All(i=>run.AuraLabel(auras[i]).EndsWith(DB.Name(carriers[i]))),h+"p "+DB.Name(hero)+" sees only allied auras");
      }
      log(h+"p · Lina's Bloodstone, Mars's Arcanist's Armor and Ristul's Devotion · four heroes and unassigned replay");
   }
 }

 static void CheckAuras(Action<string> log,Profile profile){
   var eye=new Vision();eye.Arm(DB.Sniper);
   var run=new Run{Hero=DB.Sniper,ManualTeam=true,Team=new List<string>{"npc_dota_hero_mars"}};
   var board=new List<Readout>{Line("Abilities",888,261),Line("Souvenirs",1106,261),
       Line("Sniper",250,312),Line("Oracle",250,370),Line("Kunkka",250,428),Line("Axe",250,486)};
   using(var image=new Bitmap(1920,1080)){
      using(var g=Graphics.FromImage(image)){
         g.Clear(Ink.Bg);
         g.DrawImage(Art.Icons["item_pipe"],1326,304,40,30);
         g.DrawImage(Art.Icons["item_boots_of_bearing"],1546,362,40,30);
         g.DrawImage(Art.Icons["item_dc_telescope"],1370,420,40,30);
         g.DrawImage(Art.Icons["item_assault"],1414,478,40,30);
      }
      var plane=new Plane(image);
      eye.ForFrame().Evaluate(board,plane,run.Clone(),profile);
      eye.Evaluate(board,plane,run,profile);
      Check(run.AllyAuras.Count==0,"Discarded frames cannot confirm auras");
      eye.Evaluate(board,plane,run,profile);
      Check(run.AllyAuras.Count==3&&run.Covered("item_assault")&&run.Covered("item_dc_telescope")&&
         run.Covered("item_dc_boots_of_bearing")&&run.Covered("item_boots_of_bearing")&&run.Team.Count==1,
         "Missing Items heading, last slot, Boots alias and manual team");
      var local=new GameSample{Hero="npc_dota_hero_oracle"};
      local.Picks.AddRange(new[]{DB.Sniper,local.Hero,"npc_dota_hero_kunkka","npc_dota_hero_axe"});
      var current=new Vision{LiveData=local};
      var feedRun=new Run();
      var liveBoard=board.Concat(new[]{Line("Backstage",810,31)}).ToList();
      current.Evaluate(liveBoard,plane,feedRun,profile);
      Check(feedRun.Mine==null&&feedRun.AllyAuras.Count==0,"Wait for full live scoreboard confirmation");
      current.Evaluate(liveBoard,plane,feedRun,profile);
      Check(feedRun.Mine==local.Hero&&feedRun.Hero==local.Hero&&current.DataUsed.Contains("scoreboard")&&
         feedRun.Covered("item_pipe")&&!feedRun.Covered("item_boots_of_bearing"),"Use matching local player on a full board");
      var spectator=new Vision(true){LiveData=local};
      var neutral=new Run();
      for(int i=0;i<2;i++)spectator.Evaluate(liveBoard,plane,neutral,profile);
      Check(neutral.Mine==null&&neutral.AllyAuras.Count==0,"Ignore local feed in a replay");
      run.IgnoredAuras.Add("item_boots_of_bearing");run.AddedAuras.Add("item_pipe");
      Check(!run.Covered("item_dc_boots_of_bearing"),"Boots correction covers both IDs");
      using(var g=Graphics.FromImage(image))g.Clear(Ink.Bg);
      var empty=new Plane(image);var incomplete=board.Take(5).ToList();
      eye.Evaluate(incomplete,empty,run,profile);eye.Evaluate(incomplete,empty,run,profile);
      Check(run.AllyAuras.Count==3,"Partial readings cannot retire confirmed items");
      eye.Evaluate(board,empty,run,profile);
      Check(run.AllyAuras.Count==3,"One complete reading cannot retire an item");
      eye.Evaluate(board,empty,run,profile);
      Check(run.AllyAuras.Count==0&&run.AuraOwners.Count==0&&run.Covered("item_pipe")&&run.IgnoredAuras.Count==1,"Sold auras clear without losing corrections");
      eye.Evaluate(board,plane,run,profile);
      eye.Evaluate(new List<Readout>(),empty,run,profile);
      eye.Evaluate(board,plane,run,profile);
      Check(run.AllyAuras.Count==0,"Interrupted scoreboard readings are not consecutive");
      // Fill every allied slot, including two similar non-aura icons.
      var gear=Vision.AuraIds.Concat(new[]{"item_gauntlets","item_cheese"}).ToArray();
      using(var g=Graphics.FromImage(image)){
         for(int i=0;i<gear.Length;i++){
            int x=1326+i%6*44,y=362+i/6*58;
            g.DrawImage(Art.Icons[gear[i]],x,y,40,30);
            for(int k=0;k<6;k++)g.FillEllipse(k%2==0?Brushes.Red:Brushes.Cyan,x+2+k%2*7,y+20-4*k,10,10);
         }
      }
      var socketed=new Plane(image);
      eye=new Vision();eye.Arm(DB.Sniper);run=new Run{Hero=DB.Sniper};
      eye.Evaluate(board,socketed,run,profile);
      var confirmed=eye.Evaluate(board,socketed,run,profile);
      Check(run.AllyAuras.SetEquals(Vision.AuraIds)&&confirmed.Marks.Count==Vision.AuraIds.Length,
         "Every tracked aura is recognizable through six sockets without counting lookalikes");
      log("Allied auras · partial OCR, final slot, Boots aliases, manual corrections, sales and discarded frames");
   }
 }
}
}
