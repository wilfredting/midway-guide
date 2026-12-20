using System;
using System.Linq;
using System.Collections.Generic;

namespace Midway {
public partial class Plane {
 // Use only the interior of the round icon. Neither the frame, its shadow
 // nor a neighboring medal is part of the souvenir's artwork.
 internal int[] MedalColors(int cx,int cy,int width){
    const int grid=11;
    int left=cx-width/2,top=cy-width/2;
    if(width<grid||left<0||top<0||left+width>W||top+width>H)return null;
    // 69 grid cells lie within the circular mask (squared radius 20).
    var result=new int[69*3];int i=0;
    for(int y=1;y<grid-1;y++)for(int x=1;x<grid-1;x++){
       if((x-5)*(x-5)+(y-5)*(y-5)>20)continue;
       int r=0,g=0,b=0,n=0;
       for(int j=y*width/grid;j<(y+1)*width/grid;j++)for(int k=x*width/grid;k<(x+1)*width/grid;k++){
          int c=pixels[(top+j)*W+left+k];
          r+=(c>>16)&255;g+=(c>>8)&255;b+=c&255;n++;
       }
       result[i++]=r/n;result[i++]=g/n;result[i++]=b/n;
    }
    return result;
 }
 // The medallion has a narrow black ring with a lighter rim at both
 // poles. These remain visible even if the interior is obscured.
 internal bool MedalRim(int cx,int cy,Func<int,int> z){
    int r=z(3);
    if(cx-r<0||cx+r>=W||cy-z(26)<0||cy+z(26)>=H)return false;
    for(int side=-1;side<=1;side+=2){
       int dark=255,rim=0;
       for(int d=z(22);d<=z(23);d++)dark=Math.Min(dark,Mean(cx-r,cy+side*d,2*r+1,1));
       for(int d=z(24);d<=z(26);d++)rim=Math.Max(rim,Mean(cx-r,cy+side*d,2*r+1,1));
       if(dark>25||rim-dark<(side<0?36:18))return false;
    }
    return true;
 }
}
public partial class Vision {
 internal const string RelicPrefix="item_dark_carnival_relic_";
 // Measure detail within each channel. Pooling RGB before subtracting
 // the mean lets a solid amber background correlate with amber artwork.
 static bool SameMedalDetail(int[] a,int[] b){
    double aa=0,bb=0,ab=0;
    for(int channel=0;channel<3;channel++){
       double sa=0,sb=0;
       for(int i=channel;i<a.Length;i+=3){
          sa+=a[i];sb+=b[i];aa+=a[i]*a[i];bb+=b[i]*b[i];ab+=a[i]*b[i];
       }
       aa-=sa*sa/(a.Length/3);bb-=sb*sb/(a.Length/3);ab-=sa*sb/(a.Length/3);
    }
    return bb>0&&aa>=.16*bb&&ab>=.80*Math.Sqrt(aa*bb);
 }
 // Hero-specific souvenirs and two pairs of shared textures must be
 // resolved before the best and second-best artwork comparison.
 static bool EligibleMedal(Pattern art,string hero){
    if(art.RelicHero!=null)return art.RelicHero==hero;
    if(art.RelicId=="shadow_wave"&&hero=="npc_dota_hero_dazzle")return false;
    if(art.RelicId=="proximity_mine"&&hero=="npc_dota_hero_techies")return false;
    return true;
 }
 internal static string MedalAt(Plane screen,int x,int y,int diameter,string hero,bool framed=true){
    var actual=screen.MedalColors(x,y,diameter);
    if(actual==null)return null;
    string id=null;int best=int.MaxValue,second=int.MaxValue;
    foreach(var art in Art.Items.Values){
       // Some old texture names duplicate an active souvenir. For
       // example, Nivan Dice would tie with Shopkeeper's Favor.
       if(art.Medal==null||!DB.Costs.ContainsKey(art.Id)||!EligibleMedal(art,hero))continue;
       int diff=0;
       for(int j=0;j<actual.Length;j++)diff+=Math.Abs(art.Medal[j]-actual[j]);
       if(diff<best){second=best;best=diff;id=art.Id;}
       else if(diff<second)second=diff;
    }
    // Without the frame require a close match to the original artwork.
    if(best>(framed?26:12)*actual.Length||second-best<7*actual.Length||!SameMedalDetail(actual,Art.Items[id].Medal))return null;
    return Art.Items[id].RelicId;
 }
 internal void ReadSouvenirs(Run r,Plane screen,Func<int,int> z){
    // Midway HUD layout units at 1080p: 220-wide strip inset 240 from
    // the right. A 64-wide medal with -10 margins advances by 44.
    // Odd and even rows have different centers. A fifth icon wraps.
    var found=new HashSet<string>();
    bool complete=true,framed=true;
    for(int row=0;row<2;row++){
       int y=screen.H-z(46+72*row);
       var offsets=new List<int>();
       var medals=new List<string>();
       for(int offset=-3;offset<=3;offset++){
          int x=screen.W-z(350+offset*22);
          bool rim=screen.MedalRim(x,y,z);
          string id=MedalAt(screen,x,y,z(44),r.Hero,rim);
          if(id==null){if(rim)complete=false;continue;}
          offsets.Add(offset);medals.Add(id);
          if(!rim)framed=false;
       }
       // Even and odd layouts cannot overlap. A single floating match
       // away from the center does not establish ownership.
       if(offsets.Count==0)break;
       if(offsets.Count==1&&offsets[0]!=0||offsets.Any(o=>(o-offsets[0])%2!=0)||
          medals.Distinct().Count()!=medals.Count){complete=false;break;}
       found.UnionWith(medals);
       for(int i=0;i<offsets.Count;i++)
          if(offsets[i]!=2*i+1-offsets.Count)complete=false;
       // Only four medals on the first row can cause a second row.
       if(offsets.Count<4)break;
    }
    if(found.Count>0&&priorRelics.SetEquals(found)){
       var managed=new HashSet<string>(seenRelics??new string[0]);
       managed.ExceptWith(r.IgnoredRelics);
       foreach(string id in found)
          if(!r.IgnoredRelics.Contains(id)&&!r.Relics.Contains(id)&&managed.Add(id))r.Relics.Add(id);
       // A repeated full strip can correct stale automatic additions.
       // A covered or missing strip never evicts a longer known row.
       if(complete&&(framed||found.Count>=managed.Count)){
          foreach(string id in managed.Except(found))r.Relics.Remove(id);
          managed.IntersectWith(found);
       }
       seenRelics=managed.ToArray();
    }
    priorRelics=found;
 }
}
}
