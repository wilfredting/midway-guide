using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Plane {
 // The picker and HUD draw the same pair of staggered hexagon columns.
 // Count bright gem centers only. Empty gray, red and disabled gems do
 // not establish a benefit. Rounding can shift a center by one pixel.
 internal int TuningGem(Rectangle icon,int index,Func<int,int> z){
    int x=icon.Left+z(8+7*(index%2));
    int y=icon.Bottom-z(6)-(int)Math.Round(index*5*H/1440.0);
    int radius=Math.Max(1,z(1));
    if(x-radius<0||x+radius>=W||y-radius<0||y+radius>=H)return 0;
    var counts=new int[5];
    for(int j=y-radius;j<=y+radius;j++)for(int i=x-radius;i<=x+radius;i++){
       int p=pixels[j*W+i],r=p>>16&255,g=p>>8&255,b=p&255;
       int tier=r<55&&g>=160&&b<70?1:
          r<55&&b>=165&&g>75&&g<b-40?2:
          r>=160&&b>=160&&g<55?3:
          r>=190&&g>=165&&b<55?4:0;
       counts[tier]++;
    }
    int threshold=Math.Max(3,(2*radius+1)*(2*radius+1)/3);
    for(int tier=4;tier>=1;tier--)if(counts[tier]>=threshold)return tier;
    return 0;
 }
}
public partial class Vision {
 internal static bool SmittyAdvice(Reading a,Plane screen,List<Readout> lines,List<Found> bag,Func<int,int> z,bool observeOnly=false){
    int center=screen.W/2;
    // The same item picker also appears at Recycleseus. Neither the
    // objective list nor chat saying Smitty identifies the current NPC.
    if(!lines.Any(t=>Math.Abs(t.X-center+z(257))<z(100)&&Math.Abs(t.Y-z(370))<z(45)&&
        (DB.Key(t.Text)=="smitty"||DB.Key(t.Text)=="augmentarchitect")))return false;
    if(!lines.Any(t=>DB.Key(t.Text)=="chooseanitem"&&Math.Abs(t.X-center-z(30))<z(12)&&
        Math.Abs(t.Y-z(420))<z(12)))return false;
    a.Facts.Screen=a.Mode="Smitty";
    int gold=Balance(lines,screen.W,screen.H,false);
    var costs=lines.Where(t=>Math.Abs(t.X-center-z(31))<z(62)&&Math.Abs(t.Y-z(673))<z(20))
       .Select(t=>ShopAmount(t.Text)).Where(n=>n>0).Distinct().ToArray();
    a.Facts.Put("Tuning cost",costs.Length==1?costs[0].ToString():null,new Rectangle(center-z(31),z(653),z(124),z(40)),"Vendor price");
    int shift=InventoryOffset(screen,z);
    var slots=InventorySlots(screen,z).ToArray();
    var art=EquipmentArt();
    Mark best=null;int top=0;
    for(int i=0;i<9;i++){
       var slot=slots[i%6];
       int hudX=slot.Left+slot.Width/2+shift,hudY=i>=6?screen.H-z(24):slot.Top+slot.Height/2;
       var held=bag.FirstOrDefault(b=>b.Box.Contains(hudX,hudY));
       if(held==null)continue;
       int x=center+z(31+78*(i%3-1)),y=z(i<3?468:i<6?526:597);
       var box=new Rectangle(x-z(36),y-z(26),z(72),z(52));
       // Confirm identity and each matched gem independently in both
       // views. A backpack icon has a cropped lower section.
       var match=screen.Search(art,Rectangle.Inflate(box,z(2),z(2)),box.Width,box.Height,1,false,.90).FirstOrDefault();
       if(match==null||EquipmentId(match.Id)!=held.Id)continue;
       var hud=held.Box;
       if(i>=6)hud.Y=screen.H-z(8)-hud.Height;
       int count=0,score=0;
       for(int socket=0;socket<6;socket++){
          int tier=screen.TuningGem(match.Box,socket,z);
          if(tier==0||tier!=screen.TuningGem(hud,socket,z))continue;
          count++;score+=tier;
       }
       a.Facts.Put("Tuning item "+(i+1),DB.Name(held.Id),box,"Picker and HUD match");
       a.Facts.Put("Positive gems "+(i+1),count==0?null:count.ToString(),box,"Matching gem markers in both views");
       // Rarities are kept but the ability or souvenir is random. The
       // picker cannot tell us whether the old effects were already good.
       if(count<2||score<=top)continue;
       top=score;
       best=new Mark(box,"TUNE · "+DB.Name(held.Id),count+" augments · random target · keeps rarity");
    }
    if(observeOnly)return true;
    if(costs.Length!=1||gold<0||costs[0]>gold){
       string reason=costs.Length!=1||gold<0?"Check gold and tuning cost":"Need "+(costs[0]-gold).ToString("N0")+" more gold";
       a.Marks.Add(new Mark(Rectangle.Empty,"HOLD",reason));return true;
    }
    var hold=BuildPlan.Delay(a.State,gold,costs[0]);
    if(hold!=null){a.Marks.Add(new Mark(Rectangle.Empty,"HOLD",hold));return true;}
    a.Marks.Add(best??new Mark(Rectangle.Empty,"HOLD","No item with 2+ confirmed positive augments"));
    return true;
 }
}
public static partial class Program {
 static void CheckSmitty(string file,Action<string> log){
    var reader=new Reader();
    using(var original=new Bitmap(file))
    foreach(int height in new[]{1440,1080,900,720})
    using(var image=new Bitmap(original,height*16/9,height)){
       var eye=new Vision();var run=new Run{Hero="npc_dota_hero_gyrocopter"};
       eye.Arm(run.Hero);
       var screen=new Plane(image);var lines=reader.Scan(image);
       var first=eye.Evaluate(lines,screen,run,new Profile());
       var next=eye.ForFrame().Evaluate(lines,screen,first.State.Clone(),new Profile());
       foreach(var a in new[]{first,next}){
          var mark=a.Marks.FirstOrDefault();
          Check(a.Mode=="Smitty"&&a.Marks.Count==1&&mark.Title=="TUNE · Aghanim's Scepter"&&
             mark.Box.Contains(1217*height/1440,701*height/1440)&&mark.Why.Contains("4 augments")&&mark.Why.Contains("random"),
             "Smitty "+height+"p · four positive gems in the middle left picker cell · "+a.Summary);
       }
       if(height!=1440)continue;
       Func<int,int> z=n=>(int)Math.Round(n*4.0/3);
       var bag=eye.ReadInventory(next.State.Clone(),screen,z);
       Func<List<Readout>,List<Found>,Reading> inspect=(captions,items)=>{
          var a=new Reading{State=next.State.Clone()};
          Vision.SmittyAdvice(a,screen,captions,items,z);return a;
       };
       var wallet=lines.Where(t=>t.X<screen.W*.918||t.Y<screen.H*.936).ToList();
       Check(inspect(wallet,bag).Marks.Single().Title=="HOLD","Smitty ignores stale gold");
       wallet.Add(Line("1,199",2350,1380));
       Check(inspect(wallet,bag).Marks.Single().Why.StartsWith("Need 1 more"),"Smitty requires the full 1,200 gold");
       var other=lines.Where(t=>t.X<800||t.X>1100||t.Y<430||t.Y>550).ToList();
       Check(inspect(other,bag).Marks.Count==0,"Smitty in chat or objectives cannot identify the item picker");
       var boots=bag.Where(b=>b.Id=="item_phase_boots").ToList();
       Check(inspect(lines,boots).Marks.Single().Why.StartsWith("2 augments"),"Smitty skips the red gem on Phase Boots");
       var mismatch=new Found("item_ultimate_scepter",boots.Single().Box,1);
       Check(inspect(lines,new List<Found>{mismatch}).Marks.Single().Title=="HOLD","Smitty requires matching HUD and picker items");
    }
    log("Smitty · Scepter, four gems, random result, red exclusion, wallet and matching item at 1440/1080/900/720p");
 }
}
}
