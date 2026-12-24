using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Vision {
 const string Largo="npc_dota_hero_largo";
 const string Keeper="npc_dota_hero_keeper_of_the_light";
 // Coordinates are relative to the middle of a 1440-high HUD. Extra
 // commands can appear before R during a run, independent of the hero.
 sealed class BarLayout {
   internal readonly string[] Ids;
   internal readonly int[] X;
   internal readonly int Y,PipY,Size,Slop;
   internal readonly double Scale;
   internal static IEnumerable<BarLayout> For(Plane screen,string hero){
     // Both heroes can hide their fourth spell and put the ultimate
     // immediately after E. Keeper's extra spell can appear before R.
     var ids=DB.Skills[hero];
     if(hero==Largo||hero==Keeper){
       yield return new BarLayout(screen,new[]{ids[0],ids[1],ids[2],ids[4]},4);
       if(hero==Keeper)yield return new BarLayout(screen,ids,5);
       yield break;
     }
     for(int slots=4;slots<=6;slots++)yield return new BarLayout(screen,ids,slots);
   }
   BarLayout(Plane screen,string[] ids,int slots){
     Ids=ids;
     Scale=screen.H/1440.0;
     Func<int,int> px=v=>(int)Math.Round(v*Scale);
     bool extra=slots>4;
     int[] offsets=slots==6?new[]{-253,-177,-100,131}:ids.Length==5?new[]{-215,-138,-61,15,92}:
       extra?new[]{-215,-138,-61,92}:new[]{-191,-104,-17,70};
     X=offsets.Select(v=>screen.W/2+px(v)).ToArray();
     Y=px(extra?1294:1298);PipY=px(extra?1339:1345);
     Size=px(extra?63:72);Slop=px(8);
   }
   internal bool Matches(Found skill){
     int i=Array.IndexOf(Ids,skill.Id);
     return i>=0&&Math.Abs(skill.Box.Left+skill.Box.Width/2-X[i])<=Slop&&
       Math.Abs(skill.Box.Top+skill.Box.Height/2-Y)<=Slop;
   }
   internal Rectangle Slot(int i){
     return new Rectangle(X[i]-Size/2,Y-Size/2,Size,Size);
   }
   internal int[] Ranks(Plane screen){
     return Enumerable.Range(0,Ids.Length).Select(i=>Ids.Length==5&&i==3?
        screen.PipRow(X[i],PipY,1,Scale):screen.BarRank(X[i],PipY,i==Ids.Length-1,Scale)).ToArray();
   }
   internal IEnumerable<Found> Refine(Plane screen){
     for(int i=0;i<Ids.Length;i++){
       var area=Slot(i);
       area.Inflate(Slop/2,Slop/2);
       var variants=Art.SkillArt.Where(t=>t.Id==Ids[i]).ToArray();
       var hit=new[]{72,63}.Select(n=>(int)Math.Round(n*Scale))
         .SelectMany(n=>screen.Search(variants,area,n,n,1,false,.84))
         .Where(Matches).OrderByDescending(s=>s.Fit).FirstOrDefault();
       if(hit!=null)yield return hit;
     }
   }
 }
 static List<Found> RecoverBar(Plane screen,IEnumerable<Found> coarse){
   var anchors=coarse.Where(s=>s.Fit>=.91).ToList();
   if(anchors.Count==0)return null;
   var matches=new List<Found>();
   foreach(string hero in DB.Heroes){
     if((DB.Skills[hero].Length!=4&&hero!=Keeper)||!anchors.Any(s=>DB.Skills[hero].Contains(s.Id)))continue;
     foreach(var bar in BarLayout.For(screen,hero))
       if(anchors.Any(bar.Matches))matches.AddRange(bar.Refine(screen));
   }
   // The usual two distinct, aligned spells are still required.
   return SkillOwner(matches)!=null?matches:null;
 }
 // Cooldown numbers can hide an icon. On a confirmed ability bar the
 // rank pips and level buttons still occupy their normal positions.
 internal static int[] ReadRanks(Plane screen,Run run,List<Found> skills,bool identified){
   var ids=DB.Skills[run.Hero];
   bool variable=run.Hero==Keeper||run.Hero==Largo&&!skills.Any(s=>s.Id==ids[3]);
   if(identified&&(ids.Length==4||variable)){
     var layouts=BarLayout.For(screen,run.Hero).ToArray();
     var aligned=skills.Where(s=>layouts.Any(b=>Math.Abs(s.Box.Top+s.Box.Height/2-b.Y)<=b.Slop)).ToList();
     // Some HUDs move the entire row. If the icons are clearly outside
     // every standard row, measure directly beneath the recognized icons.
     if(aligned.Count==0&&skills.Count>=2)return ReadIconRanks(screen,run,skills);
     // Without an icon to distinguish possible widths, require a
     // single complete pip layout as well as the level buttons below.
     var candidates=layouts.Where(b=>aligned.All(b.Matches)&&
       (aligned.Count>0||b.Ranks(screen).All(n=>n>=0))).ToArray();
     // A cooldown digit can produce a weak match between two slots.
     // Recover only when the strong icons agree on a unique row and
     // every rank on that row is legible.
     if(candidates.Length==0&&aligned.Any(s=>s.Fit>=.91)){
        var strong=aligned.Where(s=>s.Fit>=.91).ToList();
        candidates=layouts.Where(b=>strong.All(b.Matches)&&b.Ranks(screen).All(n=>n>=0)).ToArray();
        aligned=strong;
     }
     // An unused row of dark pixels also looks like four zero ranks.
     // Prefer positive pip evidence when no skill artwork is readable.
     if(aligned.Count==0&&candidates.Length>1){
        var filled=candidates.Where(b=>b.Ranks(screen).Any(n=>n>0)).ToArray();
        if(filled.Length==1)candidates=filled;
     }
     if(candidates.Length!=1)return variable?ReadIconRanks(screen,run,skills):null;
     var bar=candidates[0];
     // Several cooldown digits at once can obscure every high-scoring
     // icon. Two distinct matching positions also establish this layout.
     bool anchored=aligned.Any(s=>s.Fit>=.90)||aligned.Select(s=>s.Id).Distinct().Count()>=2;
     if(!anchored&&aligned.Count==1)anchored=bar.Refine(screen).Take(2).Count()==2;
     // A readable hero name plus multiple aligned gold buttons can
     // validate this bar even when every spell is grayed out.
     var slots=Enumerable.Range(0,bar.Ids.Length);
     bool buttons=!anchored&&slots.Count(i=>!screen.Plus(bar.Slot(i)).IsEmpty)>=2;
     if(anchored||buttons){
       var ranks=bar.Ranks(screen);
       // Treat visible zeros as evidence, too. Never infer a blank bar
       // just because a panel covers the entire row of level indicators.
       bool offered=buttons||slots.Any(i=>!screen.Plus(bar.Slot(i)).IsEmpty);
       if(!ranks.Any(n=>n>0)&&!offered)return null;
       // A hidden spell is unknown. A game sample may still report it.
       var observed=ranks.Length<ids.Length?new[]{ranks[0],ranks[1],ranks[2],-1,ranks[3]}:ranks;
       run.ObserveRanks(observed);
       // A bonus can change the pip spacing. A confirmed layout still
       // locates the buttons even when a rank or icon is unreadable.
       if(ranks.All(n=>n>=0)||offered){
         skills.Clear();
         foreach(int i in slots)skills.Add(new Found(bar.Ids[i],bar.Slot(i),0));
       }
       return observed;
     }
     // Do not count gold in cooldown artwork or button outlines when
     // an otherwise standard bar could not be aligned reliably.
     if(aligned.Count>0)return null;
   }
   return ReadIconRanks(screen,run,skills);
 }
 static int[] ReadIconRanks(Plane screen,Run run,List<Found> skills){
   if(skills.Count<2)return null;
   var ids=DB.Skills[run.Hero];
   var observed=Enumerable.Repeat(-1,ids.Length).ToArray();
   foreach(var skill in skills){
     int idx=Array.IndexOf(ids,skill.Id);
     if(idx<0)continue;
     int n=screen.Pips(skill.Box);
     if(n<=Run.VisibleRankLimit(run.Hero,idx)&&n>0)
        observed[idx]=Math.Max(run.Learned(skill.Id)?run.Ranks[idx]:0,Math.Max(observed[idx],n));
   }
   run.ObserveRanks(observed);
   return null; // Coarse estimates yield to named ability levels.
 }
}

public partial class Plane {
 // Read the solid center of each pip. The next available level has a
 // pulsing gold outline with a dark center, even on unlearned spells.
 internal int BarRank(int cx,int y,bool ultimate,double scale){
   int four=PipRow(cx,y,4,scale);
   if(!ultimate){
      // Bonus ranks use five smaller pips at a 13-pixel pitch. Require
      // all five filled centers AND the four gaps to reject ordinary rows.
      if(cx>=30*scale&&cx+30*scale<W&&y>=0&&y<H){
         for(int offset=-1;offset<=1;offset++){
            bool match=true;
            for(int i=-4;i<=4;i++){
               int x=cx+offset+(int)Math.Round(i*6.5*scale);
               int p=pixels[y*W+x],r=p>>16&255,g=p>>8&255,b=p&255;
               bool fill=r>145&&g>125&&b>65&&r>b*1.18&&g>b;
               if(fill!=(i%2==0)){match=false;break;}
            }
            if(match)return 5;
         }
      }
      return four;
   }
   // Some souvenirs add a fourth ultimate rank, moving every pip by
   // half a step. Read both layouts even before the souvenir is known.
   int three=PipRow(cx,y,3,scale);
   if(three>0&&four>0)return -1;
   if(three>0||four>0)return Math.Max(three,four);
   return Math.Min(three,four);
 }
 internal int PipRow(int cx,int y,int count,double scale){
   int rank=0;
   int half=Math.Max(1,(int)Math.Round(2*scale));
   for(int i=0;i<count;i++){
     int x=cx+(int)Math.Round((i-(count-1)*.5)*17*scale);
     if(x-half<0||x+half>=W||y<0||y>=H)return -1;
     int solid=0,dark=0;
     for(int j=x-half;j<=x+half;j++){
       int p=pixels[y*W+j],r=(p>>16)&255,g=(p>>8)&255,b=p&255;
       if(r>145&&g>125&&b>65&&r>b*1.18&&g>b)solid++;
       if(r<130&&g<105&&b<75)dark++;
     }
     if(solid>half&&rank==i)rank++;
     else if(dark<=half)return -1;
   }
   return rank;
 }
}
}
