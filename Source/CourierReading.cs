using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 string[] previousCourier;
 void ConfirmCourier(Reading read){
    var seen=read.CourierClears;
    if(seen!=null){
       if(previousCourier==null||!seen.SequenceEqual(previousCourier)){
          read.CourierClears=null;
          read.Mode="Upgrades · checking Courier progress";
       }else read.Mode="Upgrades · Courier "+seen.Length+"/31";
    }
    previousCourier=seen;
 }

 // The achievement tooltip uses the small minimap portraits. Its colored
 // heroes move to the front, so neither position nor the count identifies one.
 static string[] ReadCourier(Plane screen,List<Readout> lines){
    if(Art.ViewArt.Count==0)return null;
    double scale=screen.H/1440.0;
    Func<int,int> px=n=>(int)Math.Round(n*scale);
    var title=lines.FirstOrDefault(l=>l.Box.Left>px(400)&&
       Regex.IsMatch(DB.Key(l.Text),"^defeatcogliaccion.*puppetking.*witheveryhero$"));
    if(title==null)return null;
    int left=title.Box.Left,top=title.Y;
    var counts=lines.Where(l=>Math.Abs(l.Box.Left-left)<px(14)&&Math.Abs(l.Y-top-px(32))<px(10))
       .Select(l=>Number(l.Text,@"^\s*progress\s*(\d{1,2})\s*/\s*31\s*$",-1))
       .Where(n=>n>=0).Distinct().ToArray();
    if(counts.Length!=1||counts[0]>DB.Heroes.Count)return null;
    // A blank or obscured grid is not proof of zero clears. For 0/31,
    // require every hero to be recognizable in gray before resetting.
    bool empty=counts[0]==0;
    var portraits=new List<string>();
    int margin=px(5);
    for(int i=0;i<DB.Heroes.Count;i++){
       int x=left+px(28+59*(i%15)),y=top+px(94+59*(i/15));
       bool colored=screen.ColoredPortrait(x,y,px(18));
       if(empty&&colored)return null;
       if(!empty&&!colored)continue;
       var hits=new List<Found>();
       foreach(int side in new[]{px(52),px(56)}){
          var box=new Rectangle(x-side/2-margin,y-side/2-margin,side+2*margin,side+2*margin);
          hits.AddRange(screen.Search(Art.ViewArt,box,side,side,1,false,.88));
       }
       var best=hits.OrderByDescending(t=>t.Fit).FirstOrDefault();
       if(best==null||best.Fit<.93||portraits.Contains(best.Id)||
          hits.Any(t=>t.Id!=best.Id&&t.Fit>best.Fit-.035))return null;
       portraits.Add(best.Id);
    }
    if(empty)return new string[0];
    return portraits.Count==counts[0]?portraits.ToArray():null;
 }
}
public partial class Plane {
 internal bool ColoredPortrait(int x,int y,int radius){
    if(x-radius<0||x+radius>=W||y-radius<0||y+radius>=H)return false;
    int vivid=0;
    for(int j=-radius;j<=radius;j+=2)for(int i=-radius;i<=radius;i+=2){
       int p=pixels[(y+j)*W+x+i],r=p>>16&255,g=p>>8&255,b=p&255;
       // Mirana's silver portrait has little saturation even when cleared.
       int high=Math.Max(r,Math.Max(g,b));
       if(high>60&&high-Math.Min(r,Math.Min(g,b))>=22)vivid++;
    }
    return vivid*8>=(radius+1)*(radius+1);
 }
}
}
