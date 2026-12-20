using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 readonly bool replay;
 bool pinned,postPick;
 public Vision(bool replayTest=false){replay=replayTest;}
 void ClearHistory(){
   ResetShopAdvice();recentRoster=null;walletMatched=false;
   earlier.Clear();priorIcons=null;seenInventory=null;priorRelics.Clear();seenRelics=null;priorAuras=null;
   previousHearts=null;observedStage=0;lastSockets=null;wins=0;prevVictory="";
   lastHero="";seenHero=0;pinned=postPick=false;
 }
 static string HeroName(string value){
   string key=DB.Key(value);
   if(key=="windrunner")key="windranger";
   if(key=="bexandbogg")key="bexbogg";
   return DB.Heroes.FirstOrDefault(h=>DB.Key(DB.Name(h))==key);
 }
 static string NamedHero(List<Readout> lines,string prefix){
   foreach(var l in lines){
     var m=Regex.Match(l.Text.Trim(),"^(?:"+prefix+@")\s*[:\-]?\s+(.+)$",RegexOptions.IgnoreCase);
     if(m.Success){var id=HeroName(m.Groups[1].Value);if(id!=null)return id;}
   }
   return null;
 }
 // Midway's own confirmation is a centered title, "<hero> Locked In".
 // Exclude player names and chat announcements elsewhere on the screen.
 static string LockedHero(List<Readout> lines,int width,int height){
   foreach(var line in lines.Where(t=>Math.Abs(t.X-width/2)<width*.18&&t.Box.Height>=height*.014)){
     var match=Regex.Match(line.Text.Trim(),@"^(.+?)\s+locked\s+in[!.]?$",RegexOptions.IgnoreCase);
     if(match.Success){
       var id=HeroName(match.Groups[1].Value);
       if(id!=null)return id;
     }
   }
   return null;
 }
 // Two different aligned skills are a stronger cue than a portrait or a single icon.
 // Both styles of the same spell have one canonical ID and only count once.
 static string SkillOwner(List<Found> hits){
   if(hits.Count<2)return null;
   string result=null;
   foreach(var id in DB.Heroes){
     var group=hits.Where(x=>DB.Skills[id].Contains(x.Id)).ToList();
     if(!group.Any(x=>x.Fit>=.91&&group.Any(y=>x.Id!=y.Id&&Math.Abs(x.Box.Y-y.Box.Y)<x.Box.Height*.24&&
        Math.Abs(x.Box.X-y.Box.X)>x.Box.Width*.7)))continue;
     if(result!=null)return null;
     result=id;
   }
   return result;
 }
 static List<Found> ReadBar(Plane plane,Rectangle hud,Func<int,int> z,string current){
   var pool=Art.SkillArt;
   if(current!=null)pool=pool.Where(p=>DB.Skills[current].Contains(p.Id));
   var first=plane.Search(pool,hud,z(54),z(54),Math.Max(2,z(4)),false,.85);
   if(SkillOwner(first)!=null)return first;
   var small=plane.Search(pool,hud,z(47),z(47),Math.Max(2,z(4)),false,.84);
   if(SkillOwner(small)!=null)return small;
   // A cooldown may leave only one clear spell in a coarse scan. Check
   // its neighbors at both sizes before discarding the partial matches.
   var aligned=RecoverBar(plane,first.Concat(small));
   return aligned??(small.Count>first.Count?small:first);
 }
 void Follow(Run r,string id){
   if(id!=r.Hero){
     ClearHistory();
     r.Owned.Clear();r.Relics.Clear();r.IgnoredRelics.Clear();r.Passed.Clear();r.AllyAuras.Clear();r.AuraOwners.Clear();r.AddedAuras.Clear();r.IgnoredAuras.Clear();
     r.Ranks=new int[7];r.Spent=r.Projected=0;r.Gold=r.Lives=-1;
     r.Pin=null;r.Note=null;
     r.Budget=null;r.Sockets=new SocketInvestment[0];r.AllyLives=new[]{-1,-1,-1};
     r.Hero=id;
   }
   r.Team.RemoveAll(h=>h==id);
   Arm(id);
 }
 bool ReadHero(Reading a,Plane screen,List<Readout> lines,Func<int,int> z,out List<Found> skills,out bool identified){
   identified=false;
   var r=a.State;int w=screen.W,h=screen.H;
   var hud=new Rectangle(w/2-z(284),h-z(153),z(505),z(151));
   var self=NamedHero(lines,@"(?:you are )?playing as|your hero|you locked in");
   // The selected hero's nameplate sits directly above the portrait. It remains readable
   // when level-one spells are gray or the player has different cosmetic artwork.
   var names=lines.Where(t=>t.X>w/2-z(460)&&t.X<w/2-z(175)&&t.Y>h-z(190)&&t.Y<h-z(105))
       .Select(t=>HeroName(t.Text)).Where(n=>n!=null).Distinct().ToList();
   string name=names.Count==1?names[0]:null;
   skills=ReadBar(screen,hud,z,name??(known?r.Hero:null));
   var bar=SkillOwner(skills);
   if(known&&bar==null&&name==null){
     skills=ReadBar(screen,hud,z,null);
     bar=SkillOwner(skills);
   }
   if(self!=null&&(!known||!pinned))Follow(r,self);
   string who=name??bar;
   // In a replay, the HUD and small camera portrait can independently
   // confirm the same hero, even if the previous view had them as an ally.
   bool viewMatch=cameraFrame&&who!=null&&PlayerView(screen,lines,DB.Heroes.ToList())==who;
   if(viewMatch&&(!known||!pinned&&r.Hero!=who))Follow(r,who);
   if(Local!=null&&Local.Hero!=null&&!pinned&&self==null){
     if(who!=null&&who!=Local.Hero){
       a.Mode="Waiting for "+DB.Name(Local.Hero)+" HUD";return false;
     }
     if(who==Local.Hero&&!known){Follow(r,who);a.Unlocked.Add(who);}
   }
   if(who!=null&&(!known||who!=r.Hero)){
      // Never transfer an inspected ally's loadout into the player's build.
      if(known&&(pinned||self!=null||(!replay&&!cameraFrame&&(r.Mine==r.Hero||r.Team.Contains(who))))){
        lastHero="";seenHero=0;
        a.Mode="Waiting for "+DB.Name(r.Hero)+" HUD";return false;
      }
      seenHero=lastHero==who?seenHero+1:1;lastHero=who;
      if(seenHero<2&&!singlePreview){a.Mode="Checking "+DB.Name(who);return false;}
      Follow(r,who);
      if(!replay)a.Unlocked.Add(who);
   }else{lastHero="";seenHero=0;}
   if(!known){a.Mode="Waiting for your hero · set it in Run guide";return false;}
   identified=who==r.Hero;
   if(!identified)skills.Clear();
   else{
     if(replay||cameraFrame||r.Viewing!=null&&r.Mine==null&&!pinned&&Local==null)r.Viewing=r.Hero;
     else{r.Mine=r.Hero;r.Viewing=null;}
     skills.RemoveAll(s=>!DB.Skills[r.Hero].Contains(s.Id));
     lastEvent=DateTime.UtcNow;
   }
   a.Mode="Following "+DB.Name(r.Hero);
   return true;
 }
}
}
