using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Plane {
 // Hearts overlap by one third. Look for both vertical separators and
 // solid interiors. Never interpret a dark gap in the HUD as an empty row.
 internal int BarLives(int center,int y){
    Func<int,int> px=n=>(int)Math.Round(n*H/1440.0);
    if(center<px(56)||center+px(56)>=W||y<px(10)||y+px(20)>=H||H<720)return -1;
    int result=-1;
    foreach(int count in new[]{3,4}){
       int filled=0;bool valid=true,empty=false;
       for(int j=0;j<count;j++){
          int x=center+px((count==4?-37:-26)+21*j);
          int red=0,dark=0,bar=0,baseLine=0;
          for(int dy=-3;dy<=3;dy++)for(int dx=-3;dx<=3;dx++){
             int c=pixels[(y+px(dy))*W+x+px(dx)],r=c>>16&255,g=c>>8&255,b=c&255;
             if(r>105&&r>g+55&&g>b)red++;
             if(r<68&&g<50&&b<50)dark++;
             int edge=pixels[(y+px(dy))*W+x+px(14+dx)];
             if((edge>>16&255)>82&&(edge>>8&255)>50&&(edge>>16&255)>(edge>>8&255)+12)bar++;
             int tip=pixels[(y+px(15+dy))*W+x+px(dx)];
             if((tip>>16&255)>82&&(tip>>8&255)>50&&(tip>>16&255)>(tip>>8&255)+12)baseLine++;
          }
          if(bar<5||baseLine<10){valid=false;break;}
          if(red>=37&&!empty)filled++;
          else if(dark>=37)empty=true;
          else{valid=false;break;}
       }
       if(valid){if(result>=0)return -1;result=filled;}
    }
    return result;
 }
 // The draft shows even tentative portraits in grayscale with a tinted wash.
 // Only a committed pick has a solid player-color stripe across the top.
 internal bool PickStripe(int x,int y,int halfWidth,out bool preview){
   preview=false;
   if(x-halfWidth<0||x+halfWidth>=W||y<0||y>=H)return false;
   int vivid=0,tinted=0;
   for(int i=x-halfWidth;i<=x+halfWidth;i++){
     int c=pixels[y*W+i],r=c>>16&255,g=c>>8&255,b=c&255;
     if(Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))>55)vivid++;
     else if(r<g&&g<b&&b-r>=12)tinted++;
   }
   // A missing stripe alone could be an occlusion. A preview has the
   // same blue-gray wash across almost the entire width of the portrait.
   preview=tinted*5>=(2*halfWidth+1)*4;
   return vivid>halfWidth;
 }
}
public partial class Vision {
 // The top bar uses landscape art, separate from the vertical picker.
 // Replays can show four small portraits instead of one enlarged player.
 static List<string> ReadRoster(Plane screen,bool draft,bool enlarged,out int previews){
   previews=0;
   var ids=new List<string>();
   if(Art.TeamArt.Count==0)return ids;
   Func<int,int> px=n=>(int)Math.Round(n*screen.H/1440.0);
   var templates=Art.TeamArt.ToArray();
   for(int i=0;i<4;i++){
     int cx=px(draft?239+165*i:enlarged?(i==0?282:303+99*i):263+99*i);
     bool preview,unused;
     if(draft&&!screen.PickStripe(cx,px(4),px(46),out preview)){
        // The lower player-color band stays visible under a preview.
        if(preview&&screen.PickStripe(cx,px(103),px(46),out unused))previews++;
        continue;
     }
     int[] widths=draft?new[]{156,170}:enlarged&&i==0?new[]{134,140}:new[]{96,102,106};
     int[] heights=draft?new[]{86,92}:enlarged&&i==0?new[]{70,76}:new[]{50,54};
     Found best=null;
     foreach(int w in widths)foreach(int h in heights){
       int size=px(w),height=px(h);
       var area=new Rectangle(cx-size/2-px(9),px(draft?3:8),size+px(18),height+px(draft?10:8));
       var hit=screen.Search(templates,area,size,height,Math.Max(1,px(2)),false,.88).FirstOrDefault();
       if(hit!=null&&(best==null||hit.Fit>best.Fit))best=hit;
     }
     if(best!=null&&!ids.Contains(best.Id))ids.Add(best.Id);
   }
   return ids;
 }
 internal static List<string> DraftRoster(Plane screen,out int previews){return ReadRoster(screen,true,false,out previews);}
 static List<string> PartyRoster(Plane screen,bool enlarged){
   int unused;
   return ReadRoster(screen,false,enlarged,out unused);
 }
 // The tiny replay portrait is a minimap icon, not the selection artwork.
 // A spectator's camera never establishes the local player's identity.
 internal static bool HasPlayerView(Plane screen,List<Readout> lines){
   return lines.Any(l=>l.X>screen.W-screen.H*.24&&l.Y<screen.H*.14&&DB.Key(l.Text)=="playerview");
 }
 internal static bool CameraLabel(string key){
   return key=="playerview"||key=="playerperspective"||key=="freecamera"||key=="herochase"||
      key=="simplecamera"||key=="directed"||key.EndsWith("rectedcamera");
 }
 internal static bool SpectatorControl(Plane screen,Readout l){
   int w=screen.W,h=screen.H;
   if(l.X>w-h*.26&&l.Y<h*.25){
      string key=DB.Key(l.Text);
      return l.Y<h*.14&&CameraLabel(key)||key=="nexthighlight";
   }
   return Math.Abs(l.X-w/2)<h*.18&&l.Y>h*.24&&l.Y<h*.60&&DB.Key(l.Text)=="playbackpaused";
 }
 internal static string PlayerView(Plane screen,List<Readout> lines,List<string> strip){
   int h=screen.H,w=screen.W;
   if(strip.Count==0||!HasPlayerView(screen,lines))return null;
   Func<int,int> px=n=>(int)Math.Round(n*h/1440.0);
   int cx=w-px(313),cy=px(95),margin=px(6);
   var hits=new List<Found>();
   for(int side=px(38);side<=px(48);side++){
      var area=new Rectangle(cx-side/2-margin,cy-side/2-margin,side+2*margin,side+2*margin);
      hits.AddRange(screen.Search(Art.ViewArt,area,side,side,1,false,.91));
   }
   var best=hits.OrderByDescending(t=>t.Fit).FirstOrDefault();
   if(best==null||best.Fit<.94||!strip.Contains(best.Id)||hits.Any(t=>t.Id!=best.Id&&t.Fit>best.Fit-.04))return null;
   return best.Id;
 }
 int[] previousHearts;
 int ReadHearts(Reading a,Plane screen,bool identified){
    var r=a.State;r.AllyLives=new[]{-1,-1,-1};
    if(!identified){previousHearts=null;return -1;}
    Func<int,int> px=n=>(int)Math.Round(n*screen.H/1440.0);
    bool compact=screen.BarLives(px(282),px(90))<0;
    var order=new[]{0,1,2,3};
    if(compact){
       if(screen.BarLives(px(267),px(69))<0&&screen.BarLives(px(366),px(69))<0){previousHearts=null;return -1;}
       var roster=PartyRoster(screen,false);
       if(roster.Count!=4||!roster.Contains(r.Hero)){previousHearts=null;return -1;}
       order=order.OrderByDescending(k=>roster[k]==r.Hero).ToArray();
    }else if(cameraFrame||replay||r.Viewing!=null&&r.Mine==null){
       var roster=PartyRoster(screen,true);
       if(roster.Count!=4||roster[0]!=r.Hero){previousHearts=null;return -1;}
    }
    var hearts=new int[4];int mine=-1;
    for(int i=0;i<4;i++){
       int x=px(compact?267+99*order[i]:i==0?282:303+99*i),y=px(!compact&&i==0?90:69);
       hearts[i]=screen.BarLives(x,y);
       bool stable=hearts[i]>=0&&(i==0&&compact||previousHearts!=null&&previousHearts[i]==hearts[i]);
       if(stable){if(i==0)mine=hearts[i];else r.AllyLives[i-1]=hearts[i];}
       a.Facts.Put(i==0?"Player hearts":"Ally lives "+i,hearts[i]<0?null:hearts[i].ToString(),
          new Rectangle(x-px(53),y-px(12),px(104),px(33)),"Portrait hearts",stable?VisionFacts.Current:hearts[i]<0?VisionFacts.Missing:VisionFacts.Unsure);
    }
    previousHearts=hearts;
    return mine;
 }
 string[] recentRoster;
 void ReadParty(Run r,Plane screen){
   if(r.ManualTeam)return;
   var ids=PartyRoster(screen,true);
   if(ids.Count!=4||!ids.Contains(r.Hero))ids=PartyRoster(screen,false);
   if(ids.Count!=4||!ids.Contains(r.Hero)){recentRoster=null;return;}
   if(recentRoster!=null&&ids.SequenceEqual(recentRoster)){
      bool watching=replay||cameraFrame||r.Viewing!=null&&r.Mine==null&&Local==null&&!pinned;
      r.SetLineup(ids,watching?r.Mine:r.Hero,watching?r.Hero:null);
   }
   recentRoster=ids.ToArray();
 }
 static int ObservedDifficulty(List<Readout> lines,int w,int h,bool draft){
   // Player handles can be identical to difficulty names. A draft badge
   // is centered beside the clock. In games it sits below the portrait row.
   var badge=lines.Where(l=>l.Y<h*.135&&(Math.Abs(l.X-w/2)<h*.16||
      !draft&&l.X<h*.15&&l.Y>h*.047)).ToList();
   for(int i=6;i>0;i--){
     var name=Coach.Levels[i];
     if(badge.Any(l=>DB.Key(l.Text)==DB.Key(name)||i==5&&DB.Key(l.Text)=="puppetkinc"))return i;
   }
   if(draft)return 0;
   for(int i=6;i>0;i--){
     var name=Coach.Levels[i];
     if(lines.Any(l=>i>=4&&DB.Key(l.Text)==DB.Key(name)&&l.Y>h*.14||
       Regex.IsMatch(l.Text,"^"+name+@"\s*(difficulty|[:0-9])",RegexOptions.IgnoreCase)))return i;
   }
   return 0;
 }
}
}
