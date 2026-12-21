using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 DateTime nextDraftProbe;
 // Replace the array rather than mutating it. A pending scan uses ForFrame().
 string[] priorAvailable;
 static List<Found> DraftCards(Plane screen,Func<int,int> z,bool title){
   int w=screen.W,h=screen.H;
   // The 84px picker has a 2px border. The image width changes with the
   // aspect ratio even at the same display height.
   int width=z(w>2*h?56:w*10<17*h?44:48),height=z(80);
   var region=new Rectangle(0,h-z(384),w,z(384));
   var pool=Art.DraftArt.ToArray();
   var hits=screen.Search(pool,region,width,height,Math.Max(2,z(4)),true,.765);
   var row=hits.Where(p=>p.Fit>.81).OrderByDescending(p=>hits.Count(t=>Math.Abs(t.Box.Y-p.Box.Y)<=z(5))).FirstOrDefault();
   bool aligned=row!=null&&hits.Count(t=>t.Fit>.81&&Math.Abs(t.Box.Y-row.Box.Y)<=z(5))>=7;
   if(!aligned&&!title)return new List<Found>();
   if(aligned){
     // Scan the narrow strip again at pixel precision. A two-pixel error
     // can hide an ally once the portrait is grayed out and desaturated.
     region=new Rectangle(0,row.Box.Y-z(4),w,height+2*z(4));
     hits=screen.Search(pool,region,width,height,1,true,.81);
     // Panorama fills its portrait frame by clipping the sides of the
     // image. Also test the full artwork at its original aspect ratio.
     if(width<z(54))hits.AddRange(screen.Search(pool,region,z(54),height,1,true,.81));
   }else if(hits.Count<12){
     hits.AddRange(screen.Search(pool,region,z(52),z(84),Math.Max(2,z(4)),true,.825));
   }
   var cards=new List<Found>();
   foreach(var hit in hits.OrderByDescending(t=>t.Fit)){
     if(hit.Fit<.81||cards.Any(c=>c.Id==hit.Id))continue;
     // Reject cropped portions of neighboring cards.
     if(cards.Any(c=>{var overlap=Rectangle.Intersect(c.Box,hit.Box);return overlap.Width*overlap.Height>hit.Box.Width*hit.Box.Height*.15;}))continue;
     if(hit.Box.Width>width)hit.Box=new Rectangle(hit.Box.X+(hit.Box.Width-width)/2,hit.Box.Y,width,height);
     screen.DraftShade(hit);
     cards.Add(hit);
   }
   if(!title&&(cards.Count(t=>t.Fit>.86)<8||cards.Max(t=>t.Box.Right)-cards.Min(t=>t.Box.Left)<w*.5))cards.Clear();
   return cards.OrderBy(c=>c.Box.X).ToList();
 }
 static bool ShowConfirmedDraft(Reading a){
   var run=a.State;
   if((run.ManualTeam||run.Lineup.Length!=4)&&run.Mine==null)return false;
   var subject=run.Mine??run.Viewing;
   var names=run.Lineup.Length==4&&!run.ManualTeam?run.Lineup.Where(id=>id!=subject):run.Team;
   string title=run.Mine!=null?"YOU · "+DB.Name(run.Mine):run.Viewing!=null?"VIEWING · "+DB.Name(run.Viewing):"ALL FOUR PICKED";
   string detail=string.Join("  ·  ",names.Select(DB.Name));
   a.Mode=run.Lineup.Length==4?"Draft · 4 picked":"Locked in · "+DB.Name(run.Mine);
   a.Marks.Add(new Mark(Rectangle.Empty,title,detail){Tint=run.Mine!=null?Ink.Mint:Ink.C("A8CCFF")});
   return true;
 }
 void SyncDraft(Run r,List<Readout> lines,List<Found> cards,string self,Plane screen,string viewedPick=null){
   int previews;
   var strip=DraftRoster(screen,out previews);
   if(self==null&&Local!=null&&Local.Hero!=null&&strip.Contains(Local.Hero)){
      self=Local.Hero;DataUsed="Hero";
   }
   var view=viewedPick??PlayerView(screen,lines,strip);
   if(self!=null)r.Team.RemoveAll(h=>h==self);
   if(r.ManualTeam){r.Mine=self;r.Viewing=view;return;}
   // When every slot is accounted for, a gray preview is positive
   // evidence of an open slot. Older picks cannot complete this draft.
   bool open=previews>0&&strip.Count+previews==4&&(self==null||strip.Contains(self));
   if(!open&&strip.Count<4&&Local!=null&&Local.Picks.Count==4&&
      (strip.Count>=2||self!=null&&strip.Contains(self))&&strip.All(Local.Picks.Contains)&&
      (self==null||Local.Picks.Contains(self))){
      // Complete a partially obscured strip only when the visible picks agree.
      strip=Local.Picks.ToList();
      if(self==null&&strip.Contains(Local.Hero))self=Local.Hero;
   }
   if(strip.Count==4||open){
      if(Local!=null&&strip.Count>0&&Local.Picks.Count==strip.Count&&strip.All(Local.Picks.Contains))
         DataUsed=!open&&self!=null&&self==Local.Hero?"Hero · Draft":"Draft";
      r.SetLineup(strip,self??(r.Lineup.Length==4&&r.Lineup.All(strip.Contains)?r.Mine:null),view);
      if(r.Mine!=null||r.Viewing!=null)r.Hero=r.Mine??r.Viewing;
      priorAvailable=null;
      return;
   }
   var seen=strip.Where(h=>h!=self).Distinct().ToList();
   if(Local!=null&&Local.Picks.Count>0&&seen.All(Local.Picks.Contains)&&
      (strip.Count>0||self!=null&&Local.Picks.Contains(self))){
      var confirmed=Local.Picks.Where(h=>h!=self).ToList();
      if(confirmed.Count<=3){seen=confirmed;DataUsed="Draft";}
   }
   if(r.Lineup.Length==4){
      // A partial top-bar read can be occlusion. Release the full lineup
      // only when a formerly picked card is clearly available again.
      var released=cards==null?new string[0]:cards.Where(c=>!c.Dark&&!c.Lock&&c.Fit>.89&&
          r.Lineup.Contains(c.Id)&&!strip.Contains(c.Id)).Select(c=>c.Id).ToArray();
      bool changed=priorAvailable!=null&&released.Any(priorAvailable.Contains);
      priorAvailable=released;
      if(!changed){
         r.SetLineup(r.Lineup,self??r.Mine,view);
         return;
      }
      r.Lineup=new string[0];r.Team.Clear();r.Mine=r.Viewing=null;
   }
   foreach(var line in lines){
     var m=Regex.Match(line.Text.Trim(),@"^(?:ally|picked|teammate)(?:\s*[:\-]\s*|\s+)(.+)$",RegexOptions.IgnoreCase);
     if(!m.Success)continue;
     var id=HeroName(m.Groups[1].Value);
     if(id!=null&&id!=self&&!seen.Contains(id))seen.Add(id);
   }
   if(cards!=null){
     var dim=cards.Where(t=>t.Dark&&!t.Lock&&t.Fit>(cards.Count>=8?.82:.88)&&t.Id!=self).Select(t=>t.Id).ToArray();
     // A ticket filter or menu fade can dim many cards at once.
     var combined=seen.Union(dim).ToList();
     if(self==null&&combined.Count==4&&strip.Count>=2&&dim.Length==4){
        r.SetLineup(combined,null,view);priorAvailable=null;return;
     }
     if(combined.Count<=3)seen=combined;
     var available=cards.Where(t=>(!t.Dark||t.Lock)&&t.Fit>.89).Select(t=>t.Id).Except(seen).ToArray();
     // Occlusion is not a re-pick. Only release a previously seen hero
     // after two good views showing the card is available again.
     if(priorAvailable!=null)r.Team.RemoveAll(h=>available.Contains(h)&&priorAvailable.Contains(h));
     priorAvailable=available;
   }
   if(seen.Count>3)return;
   if(seen.Count==3)r.Team.RemoveAll(h=>!seen.Contains(h));
   foreach(var id in seen)if(r.Team.Count<3&&!r.Team.Contains(id))r.Team.Add(id);
   r.Mine=self;r.Viewing=view;
   if(self!=null)r.Hero=self;
   if(r.Team.Count==3&&self!=null)r.SetLineup(r.Team.Concat(new[]{self}),self,view);
 }
}
public partial class Plane {
 internal void DraftShade(Found hit){
   var b=hit.Box;
   // Dimming is applied before display gamma. Light portraits can remain
   // fairly bright, but they lose nearly all their color. Ignore the
   // padlock and caption when checking the color of the artwork.
   int count=0,chroma=0,light=0,bright=0;
   for(int y=b.Height/12;y<b.Height*3/4;y+=2)for(int x=b.Width/8;x<b.Width*7/8;x+=2){
     int p=pixels[(y+b.Y)*W+x+b.X],red=(p>>16)&255,green=(p>>8)&255,blue=p&255;
     int value=(red+green+blue)/3;
     if(y>b.Height/3&&x>b.Width/5&&x<b.Width*4/5){
       if(value>135)bright++;
       continue;
     }
     light+=value;
     chroma+=Math.Max(red,Math.Max(green,blue))-Math.Min(red,Math.Min(green,blue));
     count++;
   }
   hit.Dark=hit.Dark||light<76*count&&chroma<14*count&&chroma<light*.32;
   hit.Lock=hit.Dark&&bright>b.Width*b.Height/500;
 }
}
}
