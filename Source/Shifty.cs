using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Plane {
 // The HUD uses a small neutral gray hexagon with a white lower-right glint
 // for an empty socket. Filled sockets have colored centers. Count distinct
 // glints, even on items with more than one staggered column of sockets.
 internal int EmptySockets(Rectangle icon){
   double scale=H/1440.0;
   var hits=new List<Point>();
   int radius=Math.Max(1,(int)Math.Round(1.45*scale));
   int left=Math.Max(radius,icon.Left),right=Math.Min(W-radius,icon.Left+(int)Math.Round(32*scale));
   int bottom=Math.Min(H-radius,icon.Bottom);
   for(int y=Math.Max(radius,bottom-(int)Math.Round(46*scale));y<bottom;y++){
     for(int x=left;x<right;x++){
       int gray=0;
       for(int yy=y-radius;yy<=y+radius;yy++)for(int xx=x-radius;xx<=x+radius;xx++){
          int c=pixels[yy*W+xx],r=(c>>16)&255,g=(c>>8)&255,b=c&255;
          if(r>=34&&r<=51&&Math.Abs(r-g)<6&&Math.Abs(r-b)<6)gray++;
       }
       if(gray*5<(2*radius+1)*(2*radius+1)*4)continue;
       int bright=0;
       for(int yy=y;yy<=Math.Min(H-1,y+4*scale);yy++)for(int xx=x;xx<=Math.Min(W-1,x+4*scale);xx++){
         int c=pixels[yy*W+xx];
         if(((c>>16)&255)>158&&((c>>8)&255)>158&&(c&255)>158)bright++;
       }
       if(bright<Math.Max(1,(int)(2*scale*scale)))continue;
       if(!hits.Any(p=>Math.Abs(p.X-x)<6*scale&&Math.Abs(p.Y-y)<6*scale))hits.Add(new Point(x,y));
     }
   }
   return hits.Count;
 }
}
public partial class Vision {
 internal class Loan {
    internal string Id;internal int Empty;internal Rectangle Box;
 }
 string shiftyItem;
 DateTime shiftyUntil;
 static IEnumerable<Rectangle> InventorySlots(Plane screen,Func<int,int> z){
    for(int i=0;i<6;i++){
      int x=screen.W/2+z(191+66*(i%3)),y=screen.H-z(114-48*(i/3));
      yield return new Rectangle(x-z(31),y-z(23),z(62),z(46));
    }
 }
 static Found SlotItem(Plane screen,Pattern[] items,Rectangle box,Func<int,int> z,double threshold){
    var area=Rectangle.Inflate(box,z(4),z(4));
    return screen.Search(items,area,z(61),z(45),Math.Max(1,z(1)),false,threshold).FirstOrDefault();
 }
 internal static Loan ShiftyTarget(Plane screen,Func<int,int> z){
    var candidates=new List<Loan>();
    var items=EquipmentArt();
    int shift=InventoryOffset(screen,z);
    foreach(var slot in InventorySlots(screen,z)){
      var box=slot;box.Offset(shift,0);
      int empty=screen.EmptySockets(box);
      if(empty<2)continue;
      var item=SlotItem(screen,items,box,z,.86);
      if(item==null||FinalBoss.IsEscape(EquipmentId(item.Id)))continue;
      candidates.Add(new Loan{Id=item.Id,Empty=empty,Box=box});
    }
    // Prefer a cheap loan for equal socket counts. Keep movement, critical
    // damage and emergency sustain available during the next two stages.
    return candidates.OrderByDescending(c=>c.Empty)
       .ThenBy(c=>Regex.IsMatch(c.Id,"boots|treads|satanic|greater_crit|black_king_bar|lifesteal"))
       .ThenBy(c=>DB.Cost(c.Id)).FirstOrDefault();
 }
 bool ShiftyAdvice(Reading a,Plane screen,List<Readout> labels,int gold,Func<int,int> z){
   var fill=Find(labels.Where(l=>l.Y>screen.H*.35&&l.Y<screen.H*.50).ToList(),"Fill Augment Slots");
   var leave=Find(labels,"Leave");
   bool offer=fill!=null&&leave!=null&&Math.Abs(leave.Y-fill.Y)<z(18);
   if(!offer){
     if(shiftyItem==null||DateTime.UtcNow>shiftyUntil||
        !labels.Any(l=>Regex.IsMatch(l.Text,@"(?:choose|select|pick|give|leave|drag).{0,20}\bitem\b",RegexOptions.IgnoreCase)))return false;
     var target=ShiftyTarget(screen,z);
     if(target==null||target.Id!=shiftyItem)return false;
     a.Mode="Shifty";
     var label=Find(labels,DB.Name(target.Id));
     a.Marks.Add(new Mark(label==null?target.Box:label.Box,"GIVE · "+DB.Name(target.Id),target.Empty+" empty slots · away for 2 stages"));
     return true;
   }
   shiftyItem=null;
   a.Mode="Shifty";
   var price=labels.Where(l=>Math.Abs(l.X-fill.X)<z(62)&&l.Y>fill.Y+z(155)&&l.Y<fill.Y+z(270))
        .Select(l=>Price(l.Text)).FirstOrDefault(n=>n>0);
   var loan=ShiftyTarget(screen,z);
   string reason=gold<0||price==0?"Check gold and service cost":
          gold<price?"Need "+(price-gold).ToString("N0")+" more gold":
          loan==null?"No item confirmed with 2+ empty slots":BuildPlan.Delay(a.State,gold,price);
   var card=reason==null?fill:leave;
   var dest=new Rectangle(card.X-z(28),card.Y-z(86),z(56),z(56));
   if(reason!=null){a.Marks.Add(new Mark(dest,"LEAVE",reason));return true;}
   shiftyItem=loan.Id;shiftyUntil=DateTime.UtcNow.AddSeconds(25);
   a.Marks.Add(new Mark(dest,"FILL · "+DB.Name(loan.Id),loan.Empty+" empty slots · away for 2 stages"));
   a.Marks.Add(new Mark(loan.Box,DB.Name(loan.Id),"",false,false,true));
   return true;
 }
}
}
