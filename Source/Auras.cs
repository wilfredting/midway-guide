using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
namespace Midway {
public partial class Vision {
 public static readonly string[] AuraIds=("dc_arcanists_armor assault bloodstone boots_of_bearing crellas_crozier crimson_guard "+
    "guardian_greaves mekansm dc_ofrenda pipe radiance ristuls_devotion shivas_guard dc_telescope dc_vermillion_robe vladmir")
    .Split(' ').Select(s=>"item_"+s).ToArray();
 // Each accepted read replaces this snapshot. ForFrame can safely share the previous one.
 sealed class AuraBoard {
   public string Focus;
   public readonly Dictionary<string,List<Found>> Rows=new Dictionary<string,List<Found>>();
   public bool Has(string id){return Rows.Any(row=>row.Key!=Focus&&row.Value.Any(hit=>hit.Id==id));}
 }
 AuraBoard priorAuras;

 // Distances to the center of the Items column in the installed 1080p
 // scoreboard layout. Tipping shifts the entire table, not individual columns.
 static readonly Dictionary<string,int> AuraColumns=new Dictionary<string,int>{
   {"items",0},{"ltems",0},{"1tems",0},{"souvenirs",250},{"abilities",468},{"deaths",626},{"lives",726}
 };
 static Point ItemHeading(List<Readout> lines,Plane screen,Func<int,int> z){
   var points=new SortedDictionary<int,Point>();
   foreach(var l in lines.Where(t=>t.Y>z(145)&&t.Y<z(440))){
      int dx;
      if(AuraColumns.TryGetValue(DB.Key(l.Text),out dx))points[dx]=new Point(l.X+z(dx),l.Y);
   }
   foreach(var p in points.Values)
      if(p.X>screen.W/2&&points.Values.Count(q=>Math.Abs(p.X-q.X)<=z(16)&&Math.Abs(p.Y-q.Y)<=z(7))>=2)return p;
   return Point.Empty;
 }

 // Tiny player labels often disappear in whole-frame OCR. The wide hero
 // pictures stay recognizable even when a dead player's row is desaturated.
 static List<Found> AuraRows(Plane screen,List<Readout> lines,Point items,Func<int,int> z){
   var area=new Rectangle(items.X-z(1225),items.Y+z(12),z(98),z(328));
   var rows=screen.Search(Art.TeamArt,area,z(79),z(44),Math.Max(1,z(2)),false,.91);
   foreach(var l in lines.Where(t=>t.Y>items.Y+z(24)&&t.Y<items.Y+z(330)&&
        t.X>items.X-z(1180)&&t.X<items.X-z(885)).OrderByDescending(t=>t.Y)){
      if(rows.Any(row=>Math.Abs(row.Box.Y+row.Box.Height/2-l.Y)<z(32)))continue;
      string hero=HeroName(l.Text);
      if(hero!=null)rows.Add(new Found(hero,new Rectangle(items.X,l.Y-z(9),0,0),1));
   }
   return rows.OrderBy(row=>row.Box.Y+row.Box.Height/2).ToList();
 }

 // Staggered gems cover the left side of a 40 x 30 icon. Re-center and
 // normalize the remaining samples so even six bright gems cannot dominate.
 const int AuraSamples=24;
 static bool AuraShape(float[] raw,float[] shape){
   int n=0;float sum=0,sq=0;
   for(int i=0;i<48;i++){
      if(i%6<3)continue;
      float v=raw[i];shape[n++]=v;sum+=v;sq+=v*v;
   }
   float avg=sum/n,var=sq-sum*avg;if(var<.025f)return false;
   float norm=1f/(float)Math.Sqrt(var);
   for(int i=0;i<n;i++)shape[i]=(shape[i]-avg)*norm;
   return true;
 }
 static List<Found> AuraItems(Plane screen,int cx,Found row,Func<int,int> z,Dictionary<string,float[]> pool){
   int w=z(40),h=z(30),top=row.Box.Y+row.Box.Height/2-h/2;
   int pad=row.Box.Width>0?z(4):z(13);
   var hits=new List<Found>();var raw=new float[48];var shape=new float[AuraSamples];
   for(int slot=0;slot<6;slot++){
      int left=cx+z(-130+44*slot);
      Found best=null;
      for(int y=Math.Max(0,top-pad);y<=top+pad&&y+h<=screen.H;y++)
      for(int x=Math.Max(0,left-pad);x<=left+pad&&x+w<=screen.W;x++){
         if(!screen.Sample(x,y,w,h,false,raw)||!AuraShape(raw,shape))continue;
         foreach(var p in pool){
           float score=0;
           for(int i=0;i<shape.Length;i++)score+=shape[i]*p.Value[i];
           // Smooth highlights on Cheese, Gauntlets and scrolls can look
           // like the crystal or the blade when the left half is obscured.
           double required=p.Key=="item_bloodstone"||p.Key=="item_radiance"?.95:.925;
           if(score>required&&(best==null||score>best.Fit))best=new Found(p.Key,new Rectangle(x,y,w,h),score);
         }
      }
      if(best!=null)hits.Add(best);
   }
   return hits;
 }
 bool ReadScoreboard(Reading a,Plane screen,List<Readout> lines,Func<int,int> z,bool following){
   Point items=ItemHeading(lines,screen,z);
   if(items.IsEmpty)return false;
   var r=a.State;var rows=AuraRows(screen,lines,items,z);
   a.Mode="Scoreboard · checking hero rows";
   string[] heroes=rows.Select(row=>row.Id).Distinct().ToArray();
   if(rows.Count<2||rows.Count>4||heroes.Length!=rows.Count)return true;
   bool mine=known&&r.Mine==r.Hero&&!cameraFrame&&!replay;
   string focus=(following||known&&pinned||mine)&&heroes.Contains(r.Hero)?r.Hero:null;
   // With the HUD hidden, accept the live player's name only if the
   // scoreboard and a complete local feed confirm the same four heroes.
   var feed=Local;
   bool match=feed!=null&&feed.Hero!=null&&heroes.Length==4&&heroes.Contains(feed.Hero)&&
       feed.Picks.Count==4&&heroes.All(feed.Picks.Contains)&&(!known||r.Hero==feed.Hero);
   if(match)focus=feed.Hero;
   var board=new AuraBoard{Focus=focus};
   var pool=new Dictionary<string,float[]>();
   foreach(var id in AuraIds.Where(Art.Items.ContainsKey)){
      var shape=new float[AuraSamples];
      if(AuraShape(Art.Items[id].Mat,shape))pool.Add(id,shape);
   }
   if(pool.Count==0){a.Mode="Scoreboard · item icons unavailable";return true;}
   foreach(var row in rows){
      int cx=row.Box.Width==0?items.X:row.Box.Left+row.Box.Width/2+z(1176);
      board.Rows.Add(row.Id,row.Id==focus?new List<Found>():AuraItems(screen,cx,row,z,pool));
   }
   var last=priorAuras;priorAuras=board;
   a.Mode="Scoreboard · confirming auras";
   if(last==null||last.Focus!=focus)return true;
   if(heroes.Length==4&&last.Rows.Count==4&&heroes.All(last.Rows.ContainsKey)){
      if(match){
         if(!known){Follow(r,focus);priorAuras=board;}
         r.Mine=focus;r.Viewing=null;DataUsed="Hero · scoreboard";
      }
      if(!r.ManualTeam&&(focus!=null||!known)){
         bool watching=!pinned&&(replay||cameraFrame||r.Viewing!=null&&r.Mine==null);
         r.SetLineup(heroes,watching?null:focus,watching?focus:r.Viewing);
      }
      // Only two complete reads can retire a sold item. Manual corrections
      // live in separate sets and survive a sale or a missed row.
      if(focus!=null)r.AllyAuras.RemoveWhere(id=>!board.Has(id)&&!last.Has(id));
   }
   var owners=new Dictionary<string,List<string>>();
   foreach(var row in board.Rows){
      List<Found> previous;
      if(!last.Rows.TryGetValue(row.Key,out previous))continue;
      foreach(var hit in row.Value.Where(h=>previous.Any(p=>p.Id==h.Id))){
         if(focus!=null){
            r.AllyAuras.Add(hit.Id);
            if(!owners.ContainsKey(hit.Id))owners.Add(hit.Id,new List<string>());
            owners[hit.Id].Add(DB.Name(row.Key));
            if(!r.Covered(hit.Id))continue;
         }
         a.Marks.Add(new Mark(hit.Box,DB.Name(row.Key)+" · "+DB.Name(hit.Id),quiet:true));
      }
   }
   foreach(var id in r.AuraOwners.Keys.Where(id=>!r.AllyAuras.Contains(id)).ToArray())r.AuraOwners.Remove(id);
   foreach(var pair in owners)r.AuraOwners[pair.Key]=string.Join(", ",pair.Value.Distinct());
   a.Mode=focus==null?"Team auras · set your hero to identify allies":"Allied auras · "+AuraIds.Count(r.Covered)+" confirmed";
   return true;
 }
}
}
