using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace Midway {
public static partial class Program {
 static void CheckDraftFrame(string path,Action<string> log){
   using(var shot=new Bitmap(path)){
     var expected=new[]{"npc_dota_hero_mars","npc_dota_hero_lina","npc_dota_hero_muerta"};
     var profile=new Profile{Owned=DB.Heroes.ToList(),Cogs=100};
     var r=new Vision(true).Read(shot,new Run{Diff=1},profile);
     Check(r.Mode.StartsWith("Draft")&&r.State.Diff==5,"Puppet King heading outranks player named clown");
     Check(r.State.Team.Count==3&&expected.All(r.State.Team.Contains),"Three confirmed picks, no tentative Crystal Maiden");
     var screen=new Plane(shot);
     int previews;
     var upper=Vision.DraftRoster(screen,out previews);
     Check(upper.Count==3&&expected.All(upper.Contains)&&previews==1,"Top strip identifies three locks and one preview");
     // After Muerta locks, the fourth portrait is still a gray preview.
     // Neither an earlier sighting nor a delayed draft packet can fill it.
     const string mirana="npc_dota_hero_mirana";
     var words=new List<Readout>{Line("The Midway of Madness",1100,45),Line("MUERTA LOCKED IN",1100,1060)};
     var eye=new Vision();
     var prior=new Run{Team={mirana,expected[0]}};
     for(int i=0;i<2;i++){
        if(i==1){
           eye.LiveData=new GameSample{Hero=expected[2]};
           eye.LiveData.Picks.AddRange(expected.Concat(new[]{mirana}));
        }
        eye=eye.ForFrame();
        var locked=eye.Evaluate(words,screen,prior.Clone(),profile);
        prior=locked.State;
        Check(prior.Mine==expected[2]&&prior.Team.Count==2&&expected.Take(2).All(prior.Team.Contains)&&
           prior.Lineup.Length<4&&locked.Marks.Count==0,"Gray draft preview cannot confirm Mirana · "+locked.Summary);
     }
     Check(r.Marks.Count>0&&r.Marks.All(m=>m.Box.Y>shot.Height*.78&&expected.All(h=>!m.Title.StartsWith(DB.Name(h)))),"Draft marks on available cards");
     Check(r.Clear==null&&r.Unlocked.Count==0&&r.Balance<0,"Draft replay leaves progress unchanged");
     log("Draft screenshot · Puppet King · "+string.Join(", ",r.State.Team.Select(DB.Name))+" · "+r.Marks.First().Title);
     // Check the dimmed portraits independently, without title OCR or the
     // player strip. No source image or crop is kept by the guide.
     using(var row=new Bitmap(shot.Width,shot.Height)){
       int y=shot.Height*3/4;
       var band=new Rectangle(0,y,shot.Width,shot.Height-y);
       using(var g=Graphics.FromImage(row))g.DrawImage(shot,band,band,GraphicsUnit.Pixel);
       var lower=new Vision(true).Evaluate(new List<Readout>(),new Plane(row),new Run(),profile);
       Check(lower.State.Team.Count==3&&expected.All(lower.State.Team.Contains),"Bottom row recovers the three picks without OCR or upper portraits");
     }
   }
 }
 static void CheckDraftChanges(Action<string> log,Profile profile){
   const string mars="npc_dota_hero_mars",lina="npc_dota_hero_lina",muerta="npc_dota_hero_muerta";
   using(var test=new Bitmap(1920,1080)){
     var words=new List<Readout>{Line("Midway of Madness",810,50),Line("Choose your hero",810,730)};
     var blank=new Plane(test);
     var reader=new Vision();
     words.Add(Line("Picked: Mars",220,50));
     var run=reader.Evaluate(words,blank,new Run(),profile).State;
     words[2]=Line("Ally: Lina",390,50);
     run=reader.Evaluate(words,blank,run,profile).State;
     Check(run.Team.SequenceEqual(new[]{mars,lina}),"A partial read retains earlier picks");
     words.RemoveAt(2);
     using(var g=Graphics.FromImage(test)){
       g.InterpolationMode=InterpolationMode.HighQualityBicubic;
       g.DrawImage(Art.Portrait[mars],400,860,48,80);
     }
     var changed=new Plane(test);
     reader.ForFrame().Evaluate(words,changed,run.Clone(),profile);
     run=reader.Evaluate(words,changed,run,profile).State;
     Check(run.Team.Contains(mars),"A single bright frame cannot remove a pick");
     words.Add(Line("Teammate: Muerta",300,50));
     run=reader.Evaluate(words,changed,run,profile).State;
     Check(run.Team.SequenceEqual(new[]{lina,muerta}),"Confirmed release and replacement");
     words.Add(Line("LINA LOCKED IN",860,790));
     run=reader.Evaluate(words,blank,run,profile).State;
     Check(run.Hero==lina&&run.Team.SequenceEqual(new[]{muerta}),"Lock removes self from allies");
     words[2]=Line("Ally: Mars",340,50);
     run=reader.Evaluate(words,blank,run,profile).State;
     Check(run.Team.SequenceEqual(new[]{muerta,mars}),"Late teammate after lock");
     var manual=new Run{ManualTeam=true,Team=new List<string>{muerta}};
     var pinned=new Vision();
     words.RemoveAt(3);
     manual=pinned.Evaluate(words,blank,manual.Clone(),profile).State;
     words.Add(Line("LINA LOCKED IN",860,790));
     manual=pinned.Evaluate(words,blank,manual,profile).State;
     Check(manual.ManualTeam&&manual.Team.SequenceEqual(new[]{muerta}),"Manual team survives draft and lock");
     using(var g=Graphics.FromImage(test))using(var shade=new ImageAttributes()){
       g.Clear(Ink.Bg);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
       shade.SetColorMatrix(new ColorMatrix{Matrix00=.15f,Matrix11=.15f,Matrix22=.15f});
       for(int i=0;i<DB.Heroes.Count;i++){
         string id=DB.Heroes[i];var art=Art.Portrait[id];var tile=new Rectangle(48+58*i,864,48,80);
         if(id==mars||id==lina||id==muerta||id==DB.Sniper)g.DrawImage(art,tile,0,0,art.Width,art.Height,GraphicsUnit.Pixel,shade);
         else g.DrawImage(art,tile);
         if(id==DB.Sniper)g.FillRectangle(Brushes.AntiqueWhite,tile.X+15,tile.Y+32,18,16);
       }
     }
     var row=new Vision().Evaluate(new List<Readout>(),new Plane(test),new Run(),profile);
     Check(row.Mode.StartsWith("Draft")&&row.State.Team.Count==3&&new[]{mars,lina,muerta}.All(row.State.Team.Contains),
        "Dimmed allies identified without any OCR");
     Check(!row.Unlocked.Contains(DB.Sniper)&&row.Marks.Count>0,"A locked card is separate from picked and owned heroes");
     var progress=new Profile{Owned=new List<string>()};
     Check(progress.ApplyProgress(row)&&progress.Owned.Contains("npc_dota_hero_axe")&&
       !progress.Owned.Intersect(new[]{DB.Sniper,mars,lina,muerta}).Any(),"Only bright, unlocked draft cards update ownership");
     var observer=new Vision{SpectatorData=true};
     var watching=new Profile();
     var viewed=observer.Evaluate(new List<Readout>(),new Plane(test),new Run(),watching);
     observer=observer.ForFrame();observer.SpectatorData=false;
     var faded=observer.Evaluate(new List<Readout>(),new Plane(test),viewed.State.Clone(),watching);
     Check(viewed.Facts.Screen=="Draft"&&faded.Facts.Screen=="Draft"&&viewed.Unlocked.Count==0&&faded.Unlocked.Count==0&&
        !watching.ApplyProgress(viewed)&&!watching.ApplyProgress(faded),"Spectator draft cards stay out of ownership across missing updates");
     var choice=new Vision().Evaluate(new List<Readout>{Line("Choose your hero",810,730),Line("MARS LOCKED IN",860,790)},
        blank,new Run(),progress);
     Check(progress.ApplyProgress(choice)&&progress.Owned.Contains(mars),"Local draft confirmation also grants ownership");
     log("Draft without OCR, partial reads, release, late picks, self exclusion and manual team checked");
   }
 }
 static void CheckAdaptation(Action<string> log,Profile profile){
    var first=new Run{Spent=1};first.Ranks[1]=1;
    Check(new Coach(first).NextSkill()=="sniper_shrapnel","Headshot first leaves Shrapnel available");
    var alternate=new Run{Spent=4};alternate.Ranks[0]=2;alternate.Ranks[1]=1;alternate.Ranks[2]=1;
    Check(new Coach(alternate).NextSkill()=="sniper_shrapnel","Return to Shrapnel after an off-plan point");
    var sniper=new Run();
    var guide=new Coach(sniper);
    double before=guide.Items().First(x=>x.Id=="item_dc_ballista").Score;
    sniper.Owned.Add("item_dragon_lance");
    var changed=guide.Items();
    Check(changed.All(x=>x.Id!="item_dragon_lance")&&changed.First(x=>x.Id=="item_dc_ballista").Score>before,"Prioritize upgrades for an owned part");
    sniper.Relics.Add("drum_magazine");
    Check(guide.Relics().All(x=>x.Id!="drum_magazine")&&guide.NextSkill()!="sniper_assassinate_dc","Ignore declined Training Scope");
    log("Off-plan skills, owned components, alternate opening and declined Souvenir checked");
    var later=new Run{Hero="npc_dota_hero_windrunner",Stage=8,Gold=1495};
    later.Owned.AddRange(new[]{"item_treads_of_ermacor","item_greater_crit","item_belt_of_strength"});
    var planned=new Coach(later).Items();
    Check(!planned.Any(p=>p.Id=="item_bracer"||p.Id=="item_power_treads"||p.Id=="item_lesser_crit"),
       "Avoid rebuilding items consumed by finished upgrades");
    Check(planned.Any(p=>p.Id=="item_sange"&&p.Why.Contains("Belt of Strength")),"A spare component still counts for a new path");
    log("Completed build steps excluded and spare parts retained");
    if(Art.Examples.Count==0){log("No installed cosmetic samples available");return;}
    CheckDraftChanges(log,profile);
    var wr="npc_dota_hero_windrunner";
    var name="heroes/selection/"+wr+"_alt1_png";
    Check(Art.Examples.ContainsKey(name),"Installed Windranger selection art");
    var names=Art.Examples.Keys.Where(p=>p.StartsWith("heroes/selection/")).ToList();
    using(var test=new Bitmap(2560,1440)){
       using(var g=Graphics.FromImage(test)){
         g.Clear(Ink.Bg);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
         for(int i=0;i<names.Count;i++)g.DrawImage(Art.Examples[names[i]],70+i*134,1152,65,107);
       }
       var draftPlane=new Plane(test);
       for(int i=0;i<names.Count;i++){
         var found=draftPlane.Search(Art.DraftArt,new Rectangle(64+i*134,1146,80,125),65,107,3,true,.81);
         var owner=DB.Heroes.Single(h=>names[i].Contains("/"+h+"_"));
         Check(found.Count==1&&found[0].Id==owner,"Draft alias "+names[i]);
       }
       int icons=0;
       using(var source=new StreamReader(DB.Res("cosmetics.tsv"))){
         string row;while((row=source.ReadLine())!=null){
           var parts=row.Split('\t');Bitmap img;
           if(!Art.Examples.TryGetValue("spellicons/"+parts[1]+"_png",out img))continue;
           using(var small=new Bitmap(img,68,68)){
             var read=new Plane(small).Search(Art.SkillArt,new Rectangle(0,0,68,68),68,68,4,false,.85);
             Check(read.Count==1&&read[0].Id==parts[0],"Cosmetic alias "+parts[1]);icons++;
           }
         }
       }
       Check(icons==Art.ExtraSkills.Count&&icons>0,"Loaded alias coverage");
       log(names.Count+" alternate portraits and "+icons+" ability icons matched to canonical IDs");
       using(var g=Graphics.FromImage(test))using(var attrs=new ImageAttributes()){
         g.Clear(Ink.Bg);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
         var cm=new ColorMatrix{Matrix00=.15f,Matrix11=.15f,Matrix22=.15f};
         attrs.SetColorMatrix(cm);
         var img=Art.Examples[name];
         g.DrawImage(img,new Rectangle(650,1152,65,107),0,0,img.Width,img.Height,GraphicsUnit.Pixel,attrs);
         g.DrawImage(Art.Portrait[DB.Sniper],800,1152,65,107);
       }
       var draft=new List<Readout>{Line("Midway of Madness",810,50),Line("Choose your hero",810,730),Line("100 Cogs",1080,280)};
       var ally=new Vision().Evaluate(draft,new Plane(test),new Run(),profile);
       Check(ally.State.Team.Contains(wr)&&ally.Marks.All(m=>!m.Title.Contains("Windranger")),"Dimmed Arcana is a teammate");
       using(var g=Graphics.FromImage(test))g.FillRectangle(Brushes.AntiqueWhite,671,1199,22,18);
       var decision=new Vision();
       var locked=decision.Evaluate(draft,new Plane(test),new Run(),profile);
       Check(locked.Mode.StartsWith("Draft · 2 heroes"),"Ignore overlapping false portrait");
       Check(!locked.State.Team.Contains(wr)&&locked.Marks.Any(m=>m.Title.Contains("Windranger")),"Lock distinguishes purchasable Arcana from ally");
       draft.Add(Line("LINA LOCKED IN",1180,780));
       var opted=decision.Evaluate(draft,new Plane(test),locked.State,profile);
       Check(opted.State.Hero=="npc_dota_hero_lina"&&opted.Marks.Count==0&&opted.Mode.StartsWith("Locked in"),"Honor off-plan draft choice even with grid visible");
       draft.RemoveAt(draft.Count-1);
       var faded=decision.Evaluate(draft,new Plane(test),opted.State,profile);
       Check(faded.State.Hero=="npc_dota_hero_lina"&&faded.Marks.Count==0,"Keep chosen hero through fading draft");
       log("Off-plan Lina lock overrides draft suggestions. Unowned Arcana ally distinguished from locked card.");
       var run=new Run{Hero=DB.Sniper,Gold=1000,Spent=1,Stage=3};run.Ranks[0]=1;
       run.Owned.Add("item_greater_crit");run.Relics.Add("training_scope");
       var reader=new Vision();reader.Arm(DB.Sniper);
       var words=new List<Readout>{Line("Backstage",980,100)};
       Action<string[]> show=paths=>{
          using(var g=Graphics.FromImage(test)){
             g.Clear(Ink.Bg);g.InterpolationMode=InterpolationMode.HighQualityBicubic;
             for(int i=0;i<paths.Length;i++)g.DrawImage(Art.Examples["spellicons/"+paths[i]+"_png"],1072+86*i,1307,68,68);
          }
       };
       show(new[]{"windrunner_powershot_arcana","windrunner_powershot_arcana_alt"});
       var repeated=new Plane(test);
       for(int i=0;i<2;i++)reader.Evaluate(words,repeated,run,profile);
       Check(run.Hero==DB.Sniper,"Two skins of the same skill do not prove identity");
       show(new[]{"windrunner_shackleshot_arcana","windrunner_powershot_arcana","windrunner_windrun_arcana","windrunner_focusfire_arcana"});
       var arcana=new Plane(test);
       var pending=reader.Evaluate(words,arcana,run,profile);
       Check(run.Hero==DB.Sniper&&pending.Marks.Count==0,"One frame cannot replace hero");
       var confirmed=reader.Evaluate(words,arcana,run,profile);
       Check(confirmed.State.Hero==wr&&run.Owned.Count==0&&run.Relics.Count==0&&run.Spent==0&&run.Gold==-1&&run.Stage==3,"Arcana recognition and clean hero switch");
       var pinned=new Vision();pinned.Arm(DB.Sniper,true);
       var fixedRun=new Run();var teammate=new Vision();teammate.Arm(DB.Sniper);
       fixedRun.Team.Add(wr);
       for(int i=0;i<3;i++){pinned.Evaluate(words,arcana,fixedRun,profile);teammate.Evaluate(words,arcana,fixedRun,profile);}
       Check(fixedRun.Hero==DB.Sniper,"Manual selection and teammate inspection");
       var player=new Run{Mine=DB.Sniper};player.Owned.Add(FinalBoss.Euls);
       var observing=new Vision();observing.Arm(player.Hero);
       for(int count=0;count<3;count++)observing.Evaluate(words,arcana,player,profile);
       Check(player.Hero==DB.Sniper&&player.Owned.SequenceEqual(new[]{FinalBoss.Euls}),"Unknown inspected player cannot replace a confirmed local hero");
       log("Windranger Arcana draft ally, duplicated spell, confirmed hero correction, clean build and teammate protection");
       var replay=new Vision(true);var temp=new Run();
       var none=new List<Readout>();
       replay.Evaluate(none,arcana,temp,profile);
       var view=replay.Evaluate(none,arcana,temp,profile);
       Check(temp.Hero==wr&&view.Unlocked.Count==0,"Arcana in replay without draft");
       show(new[]{"invoker_quas_persona1","invoker_wex_persona1","invoker_exort_persona1"});
       var persona=new Plane(test);
       replay.Evaluate(none,persona,temp,profile);replay.Evaluate(none,persona,temp,profile);
       Check(temp.Hero=="npc_dota_hero_invoker","Persona after perspective change");
       var end=new List<Readout>{Line("Midway of Madness",800,100),Line("Puppet King",800,200),Line("Victory",800,300),Line("Gold Earned",800,400),Line("900 Cogs",800,500)};
       replay.Evaluate(end,persona,temp,profile);
       var res=replay.Evaluate(end,persona,temp,profile);
       Check(res.Clear==null&&res.Balance<0&&res.Unlocked.Count==0,"Replay cannot award credit");
       log("Replay follows Arcana to Persona, ignores victory, unlocks and Cog balance");
       using(var g=Graphics.FromImage(test)){
         g.Clear(Ink.Bg);int i=0;
         foreach(var id in DB.Skills[DB.Sniper])g.DrawImage(Art.Icons[id],1072+86*i++,1307,68,68);
         g.FillRectangle(Brushes.Gold,1183,1378,9,5);
         g.DrawImage(Art.Icons["item_heart"],1535,1290,77,56);
         g.DrawImage(Art.Icons["item_dark_carnival_relic_drum_magazine"],2065,1350,58,58);
       }
       var inventory=new Plane(test);var offPlan=new Run();
       var scan=new Vision();scan.Arm(DB.Sniper);
       scan.Evaluate(words,inventory,offPlan,profile);scan.Evaluate(words,inventory,offPlan,profile);
       Check(offPlan.Owned.Contains("item_heart")&&offPlan.Relics.Contains("drum_magazine"),"Uncommon item and alternate souvenir");
       Check(offPlan.Ranks[1]==1&&offPlan.Spent==1,"Actual skill instead of recommended opening");
       Check(new Coach(offPlan).NextSkill()=="sniper_take_aim_dc","Drum Magazine makes Take Aim the next skill");
       log("Sniper HUD · Heart, Drum Magazine and Headshot detected · next skill "+DB.Name(new Coach(offPlan).NextSkill()));
    }
 }
}
}
