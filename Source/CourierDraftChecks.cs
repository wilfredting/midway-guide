using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace Midway {
public static partial class Program {
 static void CheckWatchedDraft(Action<string> log){
    const string mars="npc_dota_hero_mars";
    using(var image=new Bitmap(1920,1080)){
       var screen=new Plane(image);
       var locked=new List<Readout>{Line("Choose your hero",810,730),Line("MARS LOCKED IN",860,790),Line("100 Cogs",900,280)};
       var profile=new Profile();
       foreach(string label in new[]{"Player View","Directed Camera","Free Camera","Player Perspective","Playback Paused","Next Highlight"}){
          var eye=new Vision();
          var controls=label=="Playback Paused"?Line(label,860,380):Line(label,1640,label=="Next Highlight"?220:74);
          var frame=eye.Evaluate(locked.Concat(new[]{controls}).ToList(),screen,new Run(),profile);
          Check(frame.State.Hero==mars&&frame.State.Mine==null&&frame.State.Viewing==mars&&
             frame.Unlocked.Count==0&&!profile.ApplyProgress(frame),label+" follows the viewed pick without owning it");
          eye=eye.ForFrame();
          var hidden=eye.Evaluate(locked,screen,frame.State.Clone(),profile);
          Check(hidden.Unlocked.Count==0&&!profile.ApplyProgress(hidden),label+" protects the draft when the camera UI disappears");
          eye.Evaluate(new List<Readout>{Line("Find Match",900,240)},screen,hidden.State,profile);
          var local=eye.Evaluate(locked,screen,new Run(),profile);
          Check(local.State.Mine==mars&&local.Unlocked.Contains(mars),"A new live draft can still unlock a hero");
       }
       var viewing=new Vision().Evaluate(locked,screen,new Run{Viewing=mars},profile);
       Check(viewing.Unlocked.Count==0&&!profile.ApplyProgress(viewing),"An existing player view cannot become a local lock");
       foreach(var eye in new[]{new Vision(true),new Vision{ObserveOnly=true}}){
          var view=eye.Evaluate(locked,screen,new Run(),profile);
          Check(view.Unlocked.Count==0&&!profile.ApplyProgress(view),"Replay and observation leave the profile unchanged");
       }
       var conflict=new Vision{LiveData=new GameSample{Hero=DB.Sniper}}.Evaluate(locked,screen,new Run(),profile);
       Check(!conflict.Unlocked.Contains(mars)&&!profile.Owned.Contains(mars),"Another player's lock conflicts with local identity");
    }
    log("Watched drafts · camera changes, hidden controls, local identity and return to live selection");
 }
 static void CheckCourierTooltip(Action<string> log){
   string[] heroes={"legion_commander","lina","mars","oracle","sniper","windrunner"};
   var ids=heroes.Select(id=>"npc_dota_hero_"+id).ToArray();
   Func<string,string> icon=id=>"heroes/icons/"+id+"_png";
   if(!DB.Heroes.All(id=>Art.Examples.ContainsKey(icon(id))))return;
   var profile=new Profile{Owned=DB.Free.Concat(new[]{DB.Sniper}).ToList()};
   profile.Clears=DB.Heroes.ToList();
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
     Check(profile.ApplyProgress(confirmed)&&!profile.ApplyProgress(confirmed)&&profile.Clears.SequenceEqual(ids)&&
       profile.Owned.SequenceEqual(owned),"Remove extra Courier checks without changing unlocks");
     profile.Save();
     var saved=Profile.Load();
     Check(saved.Clears.SequenceEqual(ids)&&saved.Owned.SequenceEqual(owned),"Persist corrected Courier progress separately from unlocks");
     screen=paint(ids.Take(5).ToArray());
     Check(read(eye).CourierClears==null&&!profile.ApplyProgress(read(eye))&&profile.Clears.SequenceEqual(ids),
        "A missing or unreadable portrait cannot erase a clear");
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
     lines[3].Text="Progress 0 / 31";
     Check(read(eye).CourierClears==null&&read(eye).CourierClears==null,"Colored portraits contradict a zero count");
     screen=paint(new string[0]);
     Check(read(eye).CourierClears==null&&read(eye).CourierClears==null,"An empty tooltip cannot clear the checklist");
     // Render a completed grid of uncredited portraits from the same test art.
     paint(DB.Heroes.ToArray());
     for(int y=1017;y<1190;y++)for(int x=554;x<1435;x++){
        var p=image.GetPixel(x,y);
        int gray=(p.R*5+p.G*9+p.B*2)/16;
        image.SetPixel(x,y,Color.FromArgb(gray,gray,gray));
     }
     screen=new Plane(image);
     Check(read(eye).CourierClears==null&&profile.Clears.SequenceEqual(ids),"Wait for a second zero reading");
     Check(profile.ApplyProgress(read(eye))&&profile.Clears.Count==0&&profile.Owned.SequenceEqual(owned),
        "Confirm 0/31 only with all 31 gray portraits");
     profile.Save();
     Check(Profile.Load().Clears.Count==0,"Do not restore a default check after a confirmed zero");
     var win=new Reading{State=new Run{Diff=5},Clear=ids[0]};
     Check(profile.ApplyProgress(win)&&!profile.ApplyProgress(win)&&profile.Clears.SequenceEqual(ids.Take(1)),
        "A qualifying win still adds one clear after a sync");
   }
   log("Courier tooltip · corrected clears, 0/31, conflicting counts, replays and separate unlocks");
 }
 static void CheckCourierDraft(Action<string> log){
   CheckWatchedDraft(log);
   CheckCourierTooltip(log);
   const string hero="npc_dota_hero_spirit_breaker";
   var profile=new Profile{Owned=DB.Heroes.ToList()};
   var coach=new Coach(new Run());
   var cards=new[]{DB.Sniper,hero};
   var locks=new[]{hero};
   var shortfall=new DraftChoices(coach,profile,99,cards,locks);
   Check(shortfall.TeamFit==null&&shortfall.Uncleared==null&&shortfall.Blocked=="1 more Cog for Spirit Breaker",
     "A visible lock overrides stale ownership and cleared heroes cannot fill the gap");
   var split=new DraftChoices(coach,profile,100,cards,locks);
   Check(split.Uncleared.Id==hero&&!split.Unlocked(hero)&&profile.Owned.Contains(hero),"100 Cogs opens a locked courier option");
   Check(split.Why(split.Uncleared,4).Contains("Tier 5")&&split.Why(split.Uncleared,5).Contains("Courier pick"),
     "Warn about low difficulty without changing recorded clears");
   using(var blank=new Bitmap(2560,1440)){
     var plane=new Plane(blank);
     var words=new List<Readout>{Line("Choose your hero",810,730),Line("Midway of Madness",810,50),
        Line("Sniper",630,1190),Line("Spirit Breaker",980,1190),Line("x100 available",1200,250)};
     var top=new Vision().Evaluate(words,plane,new Run(),profile);
     Check(top.Marks.Single().Crown&&top.Primary.Why.Contains("Courier pick")&&top.Summary.EndsWith("Spirit Breaker"),
       "Both draft rankings skip cleared Sniper even when he would win on team fit");
     var display=top.Display(false,true);
     var red=display.Single(m=>m.CourierClear);
     Check(red.Quiet&&red.Title==""&&red.Tint==Ink.CourierRed&&red.Box.X<top.Primary.Box.X&&red.Box.Height>red.Box.Width,
        "Outline the complete cleared card without a recommendation");
     using(var output=new Bitmap(blank.Width,blank.Height)){
        Desk.Stamp(output,display,12,-5);
        Check(output.GetPixel(red.Box.Left+12,red.Box.Top+8).ToArgb()==Ink.CourierRed.ToArgb(),
           "Respect the draft alignment offset when outlining clears");
     }
     profile.OutlineClears=false;
     profile.Save();
     Check(!Profile.Load().OutlineClears,"Keep the outline preference across restarts");
     var hidden=new Vision().Evaluate(words,plane,new Run(),profile);
     Check(hidden.Display(false,true).Single().Title==top.Primary.Title&&hidden.Summary==top.Summary,
        "Turning off outlines keeps both exclusions");
     profile.OutlineClears=true;
     profile.Save();
     profile.Clears.Add(hero);
     var none=new Vision().Evaluate(words,plane,new Run(),profile);
     Check(none.Primary==null&&none.Summary.Contains("No uncleared hero")&&none.Display(false,true).Count==2&&
        none.Display(false,true).All(m=>m.CourierClear),"Every visible card cleared leaves only progress outlines");
     profile.Clears.Remove(hero);
     words.Add(Line("O'RECTED CAMERA",2250,72));
     var spectator=new Vision();
     var read=spectator.Evaluate(words,plane,new Run(),profile);
     Check(spectator.cameraFrame&&read.Balance<0,"Small directed-camera header protects Cogs");
   }
   profile.Clears=DB.Heroes.Except(locks).ToList();
   coach.R.Team.Add(hero);
   var taken=new DraftChoices(coach,profile,100,DB.Heroes,locks);
   Check(taken.Uncleared==null&&taken.TeamFit==null&&taken.Blocked.Contains("taken"),"Last courier target already taken");
   profile.Clears.Add(hero);
   var complete=new DraftChoices(coach,profile,100,DB.Heroes,locks);
   Check(complete.Blocked.Contains("31")&&complete.Uncleared==null&&complete.TeamFit==null,"No recommendations after 31 clears");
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
