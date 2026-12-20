using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Plane {
 // A colored socket at the lower left distinguishes a recoverable augment
 // from an empty gear. Require the same color in both views of the item.
 internal int ScrapSocket(int x,int y,int radius){
   if(x-radius<0||x+radius>=W||y-radius<0||y+radius>=H)return 0;
   int green=0,blue=0;
   for(int j=y-radius;j<=y+radius;j++)for(int i=x-radius;i<=x+radius;i++){
     int pixel=pixels[j*W+i],r=(pixel>>16)&255,g=(pixel>>8)&255,b=pixel&255;
     if(r<65&&g>135&&b<90)green++;
     if(r<65&&b>135&&g>65&&b>g+36)blue++;
   }
   int half=(2*radius+1)*(2*radius+1)/2;
   return green>half?1:blue>half?2:0;
 }
}
public partial class Vision {
 // Recycleseus extracts the augments and destroys their host. Restrict
 // recommendations to inexpensive loose parts in the short backpack row.
 internal static bool RecycleAdvice(Reading a,Plane screen,List<Readout> lines,List<Found> bag,Func<int,int> z){
   int center=screen.W/2;
   if(!lines.Any(t=>Math.Abs(t.X-center+z(257))<z(100)&&Math.Abs(t.Y-z(370))<z(45)&&
       (DB.Key(t.Text)=="recycleseus"||DB.Key(t.Text).Contains("forthescrapheap"))))return false;
   var chooser=lines.FirstOrDefault(t=>DB.Key(t.Text)=="chooseanitem"&&
       Math.Abs(t.X-center-z(30))<z(12)&&Math.Abs(t.Y-z(420))<z(12));
   a.Mode="Recycleseus";
   int shift=InventoryOffset(screen,z),radius=Math.Max(1,z(1));
   var slots=InventorySlots(screen,z).Take(3).ToArray();
   var candidates=new List<Found>();
   for(int col=0;col<slots.Length;col++){
     int x=slots[col].Left+slots[col].Width/2+shift;
     var pack=bag.FirstOrDefault(b=>b.Box.Contains(x,screen.H-z(24)));
     if(pack==null||pack.Fit<.70||DB.Cost(pack.Id)<=0||DB.Cost(pack.Id)>300||
        DB.Parts.ContainsKey(pack.Id)||!DB.Parts.Values.Any(parts=>parts.Contains(pack.Id)))continue;
     // Small HUDs round the frame and icon positions independently. Search
     // only within two pixels of the backpack socket, retaining a majority
     // of colored pixels and the independent picker check below.
     int socket=0;
     for(int dx=-2;dx<=2&&socket==0;dx++)
        socket=screen.ScrapSocket(x-z(23)+dx,screen.H-z(14),radius);
     if(socket==0)continue;
     if(chooser==null){candidates.Add(pack);continue;}
     // Only match the last row of the centered three-column picker. Its
     // first six slots are equipped items, even if one is inexpensive.
     var box=new Rectangle(center+z(31+78*(col-1))-z(36),z(597)-z(26),z(72),z(52));
     if(screen.ScrapSocket(box.Left+z(8),box.Bottom-z(7),radius)!=socket)continue;
     var match=screen.Search(EquipmentArt(),Rectangle.Inflate(box,z(2),z(2)),
         box.Width,box.Height,1,false,.91).FirstOrDefault();
     if(match!=null&&match.Id==pack.Id)candidates.Add(new Found(pack.Id,box,match.Fit));
   }
   var best=candidates.OrderBy(c=>DB.Cost(c.Id)).ThenByDescending(c=>c.Fit).FirstOrDefault();
   if(best==null){
     a.Marks.Add(new Mark(Rectangle.Empty,"KEEP ITEMS","No spare socketed part confirmed"));
   }else if(chooser!=null){
     a.Marks.Add(new Mark(best.Box,"SCRAP · "+DB.Name(best.Id),"Destroys item · returns its augment"));
   }else{
     var offer=Find(lines,"Scrap Item");
     if(offer!=null)a.Marks.Add(new Mark(offer.Box,"SCRAP ITEM","Check "+DB.Name(best.Id)+" in the picker"));
   }
   return true;
 }
}

public static partial class Program {
 static void CheckRecycle(Action<string> log){
   if(!Art.Items.ContainsKey("item_ring_of_protection")||!Art.Items.ContainsKey("item_orb_of_frost"))return;
   using(var image=new Bitmap(2560,1440)){
     Func<int,int> z=n=>(int)Math.Round(n*4/3.0);
     var run=new Run{Hero="npc_dota_hero_windrunner"};
     string ring="item_ring_of_protection",orb="item_orb_of_frost";
     var lines=new List<Readout>{Line("RECYCLESEUS",838,459),Line("CHOOSEAN ITEM",1219,544),Line("LEAVE",1565,585)};
     var bag=new List<Found>{new Found(ring,new Rectangle(1478,1381,77,53),.93),
                            new Found(orb,new Rectangle(1566,1381,77,53),.80)};
     using(var g=Graphics.FromImage(image)){
       g.Clear(Color.Black);
       g.FillRectangle(Brushes.Gray,1471,1248,1,135);
       g.FillRectangle(Brushes.Gray,1736,1248,1,135);
       g.DrawImage(Art.Icons[ring],1169,761,96,69);
       g.DrawImage(Art.Icons[orb],1273,761,96,69);
       g.FillRectangle(Brushes.Lime,1177,818,7,7);
       g.FillRectangle(Brushes.Lime,1483,1418,7,7);
       g.FillRectangle(Brushes.DeepSkyBlue,1281,818,7,7);
       g.FillRectangle(Brushes.DeepSkyBlue,1571,1418,7,7);
     }
     var view=new Plane(image);
     Func<Reading> read=()=>{
       var a=new Reading{State=run};
       Vision.RecycleAdvice(a,view,lines,bag,z);
       return a;
     };
     var mark=read().Marks.Single();
     Check(mark.Box.Contains(1217,796)&&mark.Title=="SCRAP · Ring of Protection"&&mark.Why.Contains("Destroys"),
       "Recycleseus selects the inexpensive socketed backpack ring in the chooser");
     bag.RemoveAt(1);bag[0].Id=orb;
     Check(read().Marks.Single().Box.IsEmpty,"A different item in the same backpack slot must block destruction");
     bag[0].Id=ring;bag[0].Box=new Rectangle(1478,1257,81,60);
     Check(read().Marks.Single().Box.IsEmpty,"Equipped gear is protected");
     bag[0].Box=new Rectangle(1478,1381,77,53);
     if(Art.Items.ContainsKey("item_demon_edge")){
       bag[0].Id="item_demon_edge";
       using(var g=Graphics.FromImage(image)){
         g.DrawImage(Art.Icons[bag[0].Id],1169,761,96,69);
         g.FillRectangle(Brushes.Lime,1177,818,7,7);
       }
       view=new Plane(image);
       Check(read().Marks.Single().Box.IsEmpty,"Expensive components stay protected even in the backpack");
       bag[0].Id=ring;
       using(var g=Graphics.FromImage(image))g.DrawImage(Art.Icons[ring],1169,761,96,69);
     }
     using(var g=Graphics.FromImage(image))g.FillRectangle(Brushes.Gray,1177,818,7,7);
     view=new Plane(image);
     Check(read().Marks.Single().Box.IsEmpty,"A component without a confirmed filled socket stays in the backpack");
     lines[0].Text="Shifty";
     Check(read().Marks.Count==0&&run.Owned.Count==0,"Other vendors and actual inventory remain unchanged");
     log("Recycleseus · chooser identity, equipped gear, empty sockets and backpack cross-check");
   }
 }
}
}
