using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace Midway {
public static partial class Program {
 static void CheckCourierTooltip(Action<string> log){
   string[] heroes={"legion_commander","lina","mars","oracle","sniper","windrunner"};
   var ids=heroes.Select(id=>"npc_dota_hero_"+id).ToArray();
   Func<string,string> icon=id=>"heroes/icons/"+id+"_png";
   if(!DB.Heroes.All(id=>Art.Examples.ContainsKey(icon(id))))return;
   var profile=new Profile{Owned=DB.Free.Concat(new[]{DB.Sniper}).ToList()};
   var owned=profile.Owned.ToArray();
   using(var image=new Bitmap(2560,1440)){
     var lines=new List<Readout>{Line("The Midway of Madness",1000,200),Line("Spend points to unlock upgrades",974,250),
       Line("Defeat Cogliacci on Puppet King Difficulty or higher with every hero",553,934),Line("Progress 6 / 31",553,966)};
     Func<string[],Plane> paint=order=>{
       using(var g=Graphics.FromImage(image)){
         g.Clear(Ink.Layer);
         for(int i=0;i<order.Length;i++)
           g.DrawImage(Art.Examples[icon(order[i])],554+59*(i%15),1017+59*(i/15),55,55);
       }
       return new Plane(image);
     };
     var screen=paint(ids);
     var eye=new Vision();
     Func<Vision,Reading> read=v=>v.Evaluate(lines,screen,new Run{Diff=1},profile);
     read(eye.ForFrame());
     Check(read(eye).CourierClears==null,"Discarded tooltip cannot confirm clears");
     var confirmed=read(eye);
     Check(confirmed.CourierClears!=null&&confirmed.CourierClears.SequenceEqual(ids)&&confirmed.Clear==null&&confirmed.Unlocked.Count==0,
       "Read colored achievement icons independently of the hidden upgrade counter and current difficulty");
     Check(profile.ApplyProgress(confirmed)&&!profile.ApplyProgress(confirmed)&&profile.Clears.Count==6&&
       profile.Owned.SequenceEqual(owned),"Save each clear once without granting an unlock");
     profile.Save();
     var saved=Profile.Load();
     Check(saved.Clears.Count==6&&saved.Owned.SequenceEqual(owned),"Reloading Courier progress cannot unlock heroes");
     lines[3].Text="Progress 7 / 31";
     Check(read(eye).CourierClears==null&&read(eye).CourierClears==null,"Reject a missing or unreadable portrait");
     lines[3].Text="Progress 6 / 31";
     screen=paint(ids.Take(5).Concat(new[]{ids[0]}).ToArray());
     Check(read(eye).CourierClears==null&&read(eye).CourierClears==null,"Never count a duplicate portrait");
     screen=paint(DB.Heroes.ToArray());lines[3].Text="Progress 31 / 31";
     var replay=new Vision(true);
     Check(read(replay).CourierClears==null&&read(replay).CourierClears==null,"Replay cannot import the checklist");
     lines.Add(Line("Directed Camera",2210,74));
     Check(read(eye).CourierClears==null&&read(eye).CourierClears==null,"Spectator cannot import the checklist");
     lines.RemoveAt(4);
     Check(read(eye).CourierClears==null,"Camera frames cannot contribute a confirmation");
     var full=read(eye).CourierClears;
     Check(full!=null&&full.SequenceEqual(DB.Heroes),
        "Identify every hero across all three rows");
   }
   log("Courier tooltip · two matching scans, 31 portraits, conflicting counts, replays and separate unlocks");
 }
 static void CheckCourierDraft(Action<string> log){
   CheckCourierTooltip(log);
   const string hero="npc_dota_hero_spirit_breaker";
   var profile=new Profile{Owned=DB.Heroes.ToList()};
   var coach=new Coach(new Run());
   var cards=new[]{DB.Sniper,hero};
   var locks=new[]{hero};
   var shortfall=new DraftChoices(coach,profile,99,cards,locks);
   Check(shortfall.Overall.Id==DB.Sniper&&shortfall.Uncleared==null&&shortfall.Blocked=="1 more Cog for Spirit Breaker",
     "A visible lock overrides stale ownership without removing a saved unlock");
   var split=new DraftChoices(coach,profile,100,cards,locks);
   Check(split.Uncleared.Id==hero&&!split.Unlocked(hero)&&profile.Owned.Contains(hero),"100 Cogs opens a locked courier option");
   Check(split.Why(split.Uncleared,4).Contains("Tier 5")&&split.Why(split.Uncleared,5).Contains("Courier pick"),
     "Warn about low difficulty without changing recorded clears");
   using(var blank=new Bitmap(2560,1440)){
     var plane=new Plane(blank);
     var words=new List<Readout>{Line("Choose your hero",810,730),Line("Midway of Madness",810,50),
        Line("Sniper",630,1190),Line("Spirit Breaker",980,1190),Line("x100 available",1200,250)};
     var top=new Vision().Evaluate(words,plane,new Run(),profile);
     Check(top.Marks.Count==2&&top.Marks.First(m=>m.Gold).Why.Contains("Courier pick")&&top.Summary.EndsWith("Spirit Breaker"),
       "The summary leads with the gold uncleared pick and preserves the overall highlight");
     words.Add(Line("O'RECTED CAMERA",2250,72));
     var spectator=new Vision();
     var read=spectator.Evaluate(words,plane,new Run(),profile);
     Check(spectator.cameraFrame&&read.Balance<0,"Small directed-camera header protects Cogs");
   }
   profile.Clears=DB.Heroes.Except(locks).ToList();
   coach.R.Team.Add(hero);
   var taken=new DraftChoices(coach,profile,100,DB.Heroes,locks);
   Check(taken.Uncleared==null&&taken.Blocked.Contains("taken"),"Last courier target already taken");
   profile.Clears.Add(hero);
   Check(new DraftChoices(coach,profile,100,DB.Heroes,locks).Blocked.Contains("31"),"Complete collection");
   using(var desk=new Desk()){
      desk.ToggleReplay();
      var real=desk.R;
      string prior=desk.P.LastHero;
      string other=prior==hero?DB.Sniper:hero;
      desk.PreviewGuide(other);
      desk.preview.Owned.Add("item_boots");
      using(var bitmap=new Bitmap(1192,788))using(var g=Graphics.FromImage(bitmap))desk.Draw(g,bitmap.Size);
      Check(desk.R==real&&desk.P.LastHero==prior&&real.Mine==null&&real.Owned.Count==0,
        "Guide preview leaves the current run and selected hero untouched");
      desk.FollowGuide();
      Check(desk.preview==null&&desk.R.Mine==other&&desk.P.LastHero==other,"Explicit Follow chooses the previewed hero");
      desk.ToggleReplay();
   }
   log("Courier draft · uncleared first · 99/100 Cogs · camera protection · preview and Follow");
 }
}
}
