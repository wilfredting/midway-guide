using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
public partial class Plane {
 // Empty active slots show the same warm, low-contrast fabric. A darkened
 // cooldown, a locked icon and an unknown item must not count as a sale.
 internal bool VacantItemSlot(Rectangle slot){
    if(slot.Left<0||slot.Top<0||slot.Right>W||slot.Bottom>H)return false;
    int cloth=0;
    for(int j=1;j<=4;j++)for(int i=1;i<=4;i++){
       int c=pixels[(slot.Y+slot.Height*j/5)*W+slot.X+slot.Width*i/5];
       int r=(c>>16)&255,g=(c>>8)&255,b=c&255;
       if(r>=39&&r<=110&&r-g>=4&&r-g<=19&&g-b>=0&&g-b<=7)cloth++;
    }
    return cloth>=15;
 }
}
public partial class Vision {
 // Ability bar widths differ across heroes. Locate the paired vertical
 // rails of the inventory, independently of whichever items are equipped.
 internal static int InventoryOffset(Plane screen,Func<int,int> z){
    int dx;FindInventory(screen,z,out dx);return dx;
 }
 static bool FindInventory(Plane screen,Func<int,int> z,out int shift){
    int left=screen.W/2+z(157),top=screen.H-z(132),height=z(79);
    int gap=Math.Max(1,z(2)),best=20;
    shift=0;
    if(height<1||top<0)return false;
    Func<int,int> edge=x=>2*screen.Mean(x,top,1,height)
       -screen.Mean(x-gap,top,1,height)-screen.Mean(x+gap,top,1,height);
    for(int dx=-z(66);dx<=z(66);dx++){
      int x=left+dx,end=x+z(199);
      if(x-gap<0||end+gap+1>=screen.W)continue;
      int a=edge(x),b=Math.Max(edge(end),Math.Max(edge(end-1),edge(end+1)));
      int score=Math.Min(a,b);
      if(score>best){best=score;shift=dx;}
    }
    return best>20;
 }
 // Ignore socket gems, the hotkey and the lower-right charge count. Both
 // the observed patch and its reference must be centered after masking.
 enum GearDetail { Normal,Charges,Header,Clipped }
 static float[] GearShape(float[] input,GearDetail detail=GearDetail.Normal){
    float sum=0,squares=0;var result=new float[34];int n=0;
    for(int i=0;i<48;i++){
       int x=i%6,y=i/6;
       if(detail==GearDetail.Header){
          if(y>=4)continue;
       }else if(detail==GearDetail.Clipped){
          if(y<3||x>=4&&y>=6)continue;
       }else{
          if(x<2&&(y<2||y>=4)||x>=4&&y>=7)continue;
          // The Alt label reaches one row below the key. Mask it on the
          // second pass along with the larger mana or charge counter.
          if(detail==GearDetail.Charges&&(x<2&&y==2||x>=3&&y>=4))continue;
       }
       float value=input[i];result[n++]=value;sum+=value;squares+=value*value;
    }
    float avg=sum/n;
    double spread=Math.Sqrt(Math.Max(0,squares-sum*avg));
    if(spread<.08)return null;
    for(int i=0;i<n;i++)result[i]=(float)((result[i]-avg)/spread);
    return result;
 }
 class GearIcon {
    internal string Id;internal float[] Shape,Masked,Clipped;
 }
 static string EquipmentId(string key){
    if(key.StartsWith("item_dc_vambrace_",StringComparison.Ordinal))return "item_dc_vambrace";
    // Some zero-cost neutral icons are reused by the priced Midway edition.
    if(DB.Cost(key)==0){
       string variant="item_dc_"+key.Substring(5);
       if(DB.Cost(variant)>0)return variant;
    }
    return key;
 }
 // The matcher retains the first template on an exact tie. Ofrenda,
 // Trident and other Midway recipes reuse icons from standard Dota.
 static Pattern[] EquipmentArt(){
    // Obsolete Wraith Pact duplicates Ristul’s Devotion. Tango and Egg
    // matched empty and locked slots. Manual corrections remain available.
    return Art.Items.Values.Where(t=>t.Id!="item_tango_single"&&t.Id!="item_precious_egg"&&t.Id!="item_wraith_pact"&&
        !t.Id.StartsWith("item_dark_carnival_relic_",StringComparison.Ordinal))
      .OrderByDescending(t=>t.Id.StartsWith("item_dc_",StringComparison.Ordinal))
      .ThenByDescending(t=>DB.Cost(t.Id)>0)
      .ThenByDescending(t=>t.Id.StartsWith("item_dark_carnival_",StringComparison.Ordinal))
      .ThenBy(t=>t.Id.EndsWith("_roshan",StringComparison.Ordinal)).ToArray();
 }
 static Found GearMatch(Plane p,Rectangle slot,GearIcon[] art,Func<int,int> z,int extra=0,GearDetail detail=GearDetail.Normal){
    var input=new float[48];
    int width=detail==GearDetail.Header?z(66):z(61)+extra,height=detail==GearDetail.Header?z(48):z(45);
    int d=Math.Max(1,z(1)),radius=Math.Max(2,d);
    Found match=null;
    for(int y=slot.Top-radius;y<=slot.Top+radius;y+=d)for(int x=slot.Left-radius;x<=slot.Left+radius;x+=d){
       if(x<0||x+width>p.W||y<0||y+height>p.H||!p.Sample(x,y,width,height,false,input))continue;
       var shape=GearShape(input,detail);if(shape==null)continue;
       foreach(var refIcon in art){
          var other=detail==GearDetail.Charges?refIcon.Masked:detail==GearDetail.Clipped?refIcon.Clipped:refIcon.Shape;
          if(other==null)continue;
          float fit=0;
          for(int i=0;i<shape.Length;i++)fit+=shape[i]*other[i];
          if(match==null||fit>match.Fit)match=new Found(refIcon.Id,new Rectangle(x,y,width,height),fit);
       }
    }
    return match;
 }
 // Backpack artwork is clipped and desaturated. Compare local edges in
 // the visible middle two thirds so the slot's glow and socket decorations
 // cannot dominate a whole-icon brightness comparison.
 static float[] PackEdges(Plane p,int cx,int cy,int w,int h){
    const int cols=20,rows=12;
    if(w<cols||h<18||cx-(w+1)/2<0||cx+(w+1)/2>p.W||cy-(h+2)/3<0||cy+(h+2)/3>p.H)return null;
    var cells=new int[cols*rows];
    for(int row=0;row<rows;row++){
       int y1=cy+(int)Math.Round(h*(row-6)/18.0),y2=cy+(int)Math.Round(h*(row-5)/18.0);
       for(int col=0;col<cols;col++){
          int x1=cx+(int)Math.Round(w*(col-10)/20.0),x2=cx+(int)Math.Round(w*(col-9)/20.0);
          cells[row*cols+col]=p.Mean(x1,y1,x2-x1,y2-y1);
       }
    }
    var pattern=new float[(cols-2)*(rows-2)];
    double squares=0;int n=0;
    for(int row=1;row<rows-1;row++)for(int col=1;col<cols-1;col++){
       int i=row*cols+col;
       float edge=cells[i]-.25f*(cells[i-1]+cells[i+1]+cells[i-cols]+cells[i+cols]);
       squares+=edge*edge;pattern[n++]=edge;
    }
    if(squares<pattern.Length*4)return null;
    float scale=1f/(float)Math.Sqrt(squares);
    for(int i=0;i<n;i++)pattern[i]*=scale;
    return pattern;
 }
 // A charge disk and socket gems can cover both bottom corners of
 // the icon. Recheck the best match on just the remaining detail.
 static float[] PackDetail(float[] edges){
    if(edges==null)return null;
    var result=new float[75];int n=0;
    float sum=0,squares=0;
    for(int i=0;i<edges.Length;i++){
       int x=i%18,y=i/18;
       if(x>=10||x<5&&y>=5)continue;
       float val=edges[i];result[n++]=val;sum+=val;squares+=val*val;
    }
    float avg=sum/n;
    double spread=Math.Sqrt(Math.Max(0,squares-sum*avg));
    if(spread<.15)return null;
    for(int i=0;i<n;i++)result[i]=(float)((result[i]-avg)/spread);
    return result;
 }
 GearIcon[] PackTemplates(){
    var result=new List<GearIcon>();
    foreach(var icon in equipment){
       Bitmap bitmap;if(!Art.Icons.TryGetValue(icon.Id,out bitmap))continue;
       // The UI can draw the public image while scanning. Lock only a copy.
       using(var copy=(Bitmap)bitmap.Clone()){
          var shape=PackEdges(new Plane(copy),copy.Width/2,copy.Height/2,copy.Width,copy.Height);
          // Reused artwork is one candidate. Keep the first, mode-specific
          // ID so an identical alias cannot erase its confidence margin.
          if(shape!=null&&!result.Any(v=>v.Shape[0]==shape[0]&&v.Shape.SequenceEqual(shape)))
             result.Add(new GearIcon{Id=EquipmentId(icon.Id),Shape=shape,Masked=PackDetail(shape)});
       }
    }
    return result.ToArray();
 }
 Found PackedItem(Plane p,int cx,int cy,Rectangle box,bool masked=false){
    if(packTemplates==null)packTemplates=PackTemplates();
    int w=(int)Math.Round(p.H*70/1440.0),h=(int)Math.Round(p.H*50/1440.0);
    Found best=null;double second=0;
    for(int y=cy-2;y<=cy+2;y++)for(int x=cx-3;x<=cx+3;x++){
       var observed=PackEdges(p,x,y,w,h);if(observed==null)continue;
       if(masked){observed=PackDetail(observed);if(observed==null)continue;}
       foreach(var icon in packTemplates){
          var expected=masked?icon.Masked:icon.Shape;
          if(expected==null)continue;float fit=0;
          for(int i=0;i<observed.Length;i++)fit+=observed[i]*expected[i];
          if(best==null||fit>best.Fit){
             if(best!=null&&icon.Id!=best.Id)second=best.Fit;
             best=new Found(icon.Id,box,fit);
          }else if(icon.Id!=best.Id&&fit>second)second=fit;
       }
    }
    if(masked)return best!=null&&best.Fit>=.78&&best.Fit-second>=.18?best:null;
    if(best==null||best.Fit<.32)return null;
    if(best.Fit>=.55&&best.Fit-second>=.10)return best;
    var detail=PackedItem(p,cx,cy,box,true);
    return detail!=null&&detail.Id==best.Id?detail:null;
 }
 // The short third row holds desaturated backpack items. The dark empty
 // backing has a strong center gradient that can resemble a circular icon.
 void Backpack(Plane p,int dx,Func<int,int> z,List<Found> bag,Rectangle[] occupied){
    int index=5;
    foreach(var slot in InventorySlots(p,z).Take(3)){
       int cx=slot.Left+slot.Width/2+dx,cy=p.H-z(24);
       index++;
       var box=new Rectangle(cx-z(29),cy-z(20),z(58),z(40));
       if(box.Left<0||box.Right>p.W||box.Top<0||box.Bottom>p.H){occupied[index]=box;continue;}
       int bright=0;
       for(int j=-1;j<=1;j++)for(int i=-2;i<=2;i++)
          bright=Math.Max(bright,p.Mean(cx+z(10*i)-z(3),cy+z(9*j)-z(3),z(6),z(6)));
       if(bright<34)continue;
       occupied[index]=box;
       var item=PackedItem(p,cx,cy,box);
       if(item==null)continue;
       bag.Add(item);
    }
 }
 // Treat these snapshots as immutable so a discarded background scan cannot
 // alter the accepted frame's item history.
 class InventoryHistory {
    internal string[] Managed=new string[0],Confirmed=new string[0];
    internal Rectangle[] Slots;
    internal string[] Contents;
    internal bool Complete;
    internal int Active,Pack;
    internal string Layout;
 }
 InventoryHistory seenInventory;
 // A lower-row tooltip can hide the top of an equipped item. Match the
 // exposed portion for display only, never as evidence of ownership.
 List<Found> VisibleGear(Plane screen,Func<int,int> z,List<Found> bag,ItemPopup popup){
    if(popup==null||seenInventory==null||seenInventory.Slots==null)return bag;
    var items=new List<Found>(bag);
    for(int i=0;i<3;i++){
       var slot=seenInventory.Slots[i];
       if(seenInventory.Contents[i]!=null||!popup.Box.IntersectsWith(slot)||
          popup.Box.Bottom>slot.Top+slot.Height/3)continue;
       var hit=GearMatch(screen,slot,gearTemplates,z,0,GearDetail.Clipped);
       // As with full HUD icons, one rounded pixel matters at 720p.
       if(z(61)<50&&hit!=null&&hit.Fit>=.90&&hit.Fit<.94){
          string candidate=hit.Id;
          hit=GearMatch(screen,slot,gearTemplates.Where(t=>t.Id==candidate).ToArray(),z,1,GearDetail.Clipped);
       }
       if(hit!=null&&hit.Fit>=.94)items.Add(hit);
    }
    return items;
 }
 // Inspect the current slot, never the order of the saved inventory. The
 // latter can include manual items and cannot locate duplicate copies.
 Found InventoryHover(List<Found> bag,Point cursor){
    if(seenInventory!=null&&seenInventory.Slots!=null){
       for(int i=0;i<seenInventory.Slots.Length;i++){
          var slot=seenInventory.Slots[i];
          if(!slot.Contains(cursor))continue;
          string id=seenInventory.Contents[i];
          // An obscured icon (null) may still have a verified native
          // tooltip. A visibly empty slot ("") is never inspectable.
          return id==""?null:new Found(id,slot,1);
       }
       return null;
    }
    return bag.FirstOrDefault(t=>t.Box.Contains(cursor));
 }
 Pattern[] equipment;
 GearIcon[] gearTemplates,packTemplates;
 internal List<Found> ReadInventory(Run r,Plane screen,Func<int,int> z){
    int dx;bool framed=FindInventory(screen,z,out dx);
    var bag=new List<Found>();
    if(Art.Items.Count==0)return bag;
    if(gearTemplates==null){
       equipment=EquipmentArt();
       gearTemplates=equipment.Select(t=>new GearIcon{Id=EquipmentId(t.Id),Shape=GearShape(t.Mat),
          Masked=GearShape(t.Mat,GearDetail.Charges),Clipped=GearShape(t.Mat,GearDetail.Clipped)})
          .Where(t=>t.Shape!=null).ToArray();
    }
    var occupied=new Rectangle[9];int index=-1;
    bool complete=framed;
    if(framed){
      foreach(var slot in InventorySlots(screen,z)){
       index++;
       var rect=slot;rect.Offset(dx,0);
       if(screen.VacantItemSlot(rect))continue;
       occupied[index]=rect;
       var hit=GearMatch(screen,rect,gearTemplates,z);
       // At small HUD sizes a single rounded pixel moves a sample into
       // the next column. Recheck only the leading icon at the wider size.
       if(z(61)<50&&hit!=null&&hit.Fit>=.86&&hit.Fit<.91){
          string candidate=hit.Id;
          hit=GearMatch(screen,rect,gearTemplates.Where(a=>a.Id==candidate).ToArray(),z,1);
       }
       if(hit!=null&&hit.Fit>=.81&&hit.Fit<.91){
          var visible=GearMatch(screen,rect,gearTemplates,z,0,GearDetail.Charges);
          if(visible!=null&&visible.Id==hit.Id&&visible.Fit>=.94)hit=visible;
       }
       if(hit!=null&&hit.Fit>=.91)bag.Add(hit);
      }
      Backpack(screen,dx,z,bag,occupied);
      SupplementGear(r,bag,occupied);
      complete=occupied.Count(slot=>!slot.IsEmpty)==bag.Count;
    }else{
       // A different HUD skin may lack the frame. Trust only strong,
       // unmasked artwork in that case and never infer missing items.
       var area=new Rectangle(screen.W/2+z(86),screen.H-z(169),z(355),z(167));
       bag=screen.Search(equipment,area,z(58),z(42),Math.Max(1,z(4)),false,.955);
       foreach(var hit in bag)hit.Id=EquipmentId(hit.Id);
    }
    var cells=InventorySlots(screen,z).Select(slot=>{slot.Offset(dx,0);return slot;}).ToList();
    foreach(var slot in cells.Take(3).ToArray())
       cells.Add(new Rectangle(slot.X,screen.H-z(44),slot.Width,z(40)));
    var contents=occupied.Select(slot=>{
       if(slot.IsEmpty)return "";
       var item=bag.FirstOrDefault(t=>slot.Contains(t.Box.Left+t.Box.Width/2,t.Box.Top+t.Box.Height/2));
       return item==null?null:item.Id;
    }).ToArray();
    complete=complete&&contents.All(id=>id!=null);
    var old=seenInventory??new InventoryHistory();
    var managed=old.Managed.ToList();
    var ids=bag.Select(item=>item.Id).OrderBy(id=>id).ToArray();
    // A pair of Hammers is two separate purchases. Confirm the count in
    // both frames, keeping entries the user explicitly removed suppressed.
    if(priorIcons!=null)foreach(var group in ids.GroupBy(k=>k)){
       string id=group.Key;
       int matched=Math.Min(group.Count(),priorIcons.Count(k=>k==id));
       int already=Math.Max(r.Owned.Count(k=>k==id),managed.Count(k=>k==id));
       for(int i=already;i<matched;i++){r.Owned.Add(id);managed.Add(id);}
    }
    var confirmed=old.Confirmed;
    if(complete&&old.Complete&&priorIcons!=null&&priorIcons.SequenceEqual(ids)){
       // A partial or changing board never implies a sale.
       foreach(string id in managed.Distinct().ToArray()){
          int tracked=managed.Count(k=>k==id),held=r.Owned.Count(k=>k==id);
          int excess=Math.Max(tracked,held)-ids.Count(k=>k==id);
          for(int i=0;i<Math.Min(tracked,excess);i++){managed.Remove(id);r.Owned.Remove(id);}
       }
       foreach(string id in ids.Except(confirmed)){
          string[] parts;
          if(DB.Parts.TryGetValue(id,out parts))foreach(var part in parts.Where(k=>!ids.Contains(k)))r.Owned.Remove(part);
       }
       confirmed=ids;
    }
    seenInventory=new InventoryHistory{Managed=managed.ToArray(),Confirmed=confirmed,Complete=complete,
       Slots=framed?cells.ToArray():null,Contents=contents,Layout=complete?string.Join(",",contents):null,
       Active=occupied.Take(6).Count(t=>!t.IsEmpty),Pack=occupied.Skip(6).Count(t=>!t.IsEmpty)};
    priorIcons=ids;
    return bag;
 }
}
public static partial class Program {
 static void CheckInventory(Action<string> log){
    if(!new[]{"item_boots","item_belt_of_strength","item_point_booster","item_power_treads"}.All(Art.Items.ContainsKey))return;
    using(var frame=new Bitmap(2560,1440))
    using(var cloth=new SolidBrush(Color.FromArgb(89,77,74))){
       Func<int,int> z=n=>(int)Math.Round(n*4.0/3);
       var reader=new Vision();var run=new Run();
       run.Owned.Add("item_heart");
       Action<string,string> paint=(boots,belt)=>{
          using(var g=Graphics.FromImage(frame)){
             g.Clear(Color.Black);
             g.FillRectangle(Brushes.Gray,1471,1248,1,135);
             g.FillRectangle(Brushes.Gray,1736,1248,1,135);
             for(int i=0;i<6;i++){
                var slot=new Rectangle(1477+88*(i%3),1257+64*(i/3),81,60);
                var id=i==2?boots:i==0?belt:i==3?"item_point_booster":null;
                if(id==null){g.FillRectangle(cloth,slot);continue;}
                if(id=="covered")continue;
                g.DrawImage(Art.Icons[id],slot);
                g.FillRectangle(Brushes.Lime,slot.Left+5,slot.Bottom-14,9,9);
             }
          }
       };
       paint("item_boots","item_belt_of_strength");
       var first=new Plane(frame);
       Check(Math.Abs(Vision.InventoryOffset(first,z)+18)<=1,"Shifted inventory frame");
       reader.ReadInventory(run,first,z);
       Check(run.Owned.Count==1,"Wait for confirmation before recording items");
       reader.ReadInventory(run,first,z);
       Check(run.Owned.Count==4&&run.Owned.Contains("item_boots")&&run.Owned.Contains("item_point_booster"),"First and second inventory rows");
       paint("covered",null);
       var obscured=new Plane(frame);
       for(int i=0;i<2;i++)reader.ReadInventory(run,obscured,z);
       Check(run.Owned.Count==4,"Obscured inventory cannot imply a sale");
       paint("item_power_treads","item_belt_of_strength");
       var upgrade=new Plane(frame);
       reader.ForFrame().ReadInventory(run.Clone(),upgrade,z);
       reader.ReadInventory(run,upgrade,z);
       Check(!run.Owned.Contains("item_power_treads"),"Discarded frame cannot confirm a purchase");
       reader.ReadInventory(run,upgrade,z);
       Check(run.Owned.Contains("item_power_treads")&&run.Owned.Contains("item_belt_of_strength")&&!run.Owned.Contains("item_boots"),"Spare component survives an upgrade");
       reader.Arm(run.Hero,true); // Follow must keep the same automatic history.
       paint("item_power_treads",null);
       using(var g=Graphics.FromImage(frame))g.DrawImage(Art.Icons["item_belt_of_strength"],1483,1386,68,44);
       var packed=new Plane(frame);
       for(int i=0;i<2;i++){
          var items=reader.ReadInventory(run,packed,z);
          Check(items.Any(b=>b.Id=="item_belt_of_strength"&&b.Box.Top>1380),"Read a component in the short backpack row");
       }
       reader.Arm(run.Hero,true); // Follow must keep the same automatic history.
       paint("item_power_treads",null);
       var sale=new Plane(frame);
       for(int i=0;i<2;i++)reader.ReadInventory(run,sale,z);
       Check(!run.Owned.Contains("item_belt_of_strength")&&run.Owned.Contains("item_heart"),"Remove sold gear while preserving a manual entry");
       if(Art.Items.ContainsKey("item_ring_of_protection")&&Art.Items.ContainsKey("item_orb_of_frost")){
          using(var g=Graphics.FromImage(frame)){
             g.SetClip(new Rectangle(1477,1392,170,32));
             g.DrawImage(Art.Icons["item_ring_of_protection"],1482,1386,71,44);
             g.DrawImage(Art.Icons["item_orb_of_frost"],1570,1386,71,44);
          }
          var prior=new Plane(frame);
          var clipped=reader.ReadInventory(run,prior,z);
          reader.ReadInventory(run,prior,z);
          Check(clipped.Any(v=>v.Id=="item_ring_of_protection")&&clipped.Any(v=>v.Id=="item_orb_of_frost"),"Distinguish a clipped backpack ring and orb");
          if(Art.Items.ContainsKey("item_quarterstaff")&&Art.Items.ContainsKey("item_kaya")){
             Check(run.Owned.Contains("item_orb_of_frost"),"Record a confirmed backpack component");
             using(var g=Graphics.FromImage(frame)){
                g.SetClip(new Rectangle(1565,1392,170,32));
                g.DrawImage(Art.Icons["item_quarterstaff"],1570,1382,70,50);
                g.DrawImage(Art.Icons["item_kaya"],1656,1382,70,50);
             }
             var full=new Plane(frame);
             reader.ReadInventory(run,full,z);
             Check(run.Owned.Contains("item_orb_of_frost"),"Wait for a stable backpack change");
             reader.ReadInventory(run,full,z);
             Check(!run.Owned.Contains("item_orb_of_frost")&&run.Owned.Contains("item_ring_of_protection")&&
                run.Owned.Contains("item_quarterstaff")&&run.Owned.Contains("item_kaya"),"Three backpack slots replace an old component");
          }
          paint("item_power_treads",null);
       }
       var excluded=new[]{"item_tango_single","item_precious_egg"};
       if(excluded.All(Art.Items.ContainsKey)){
          var manual=new Run();var scan=new Vision();
          paint(excluded[0],excluded[1]);
          using(var g=Graphics.FromImage(frame)){
             for(int i=0;i<excluded.Length;i++)g.DrawImage(Art.Icons[excluded[i]],1482+88*i,1382,70,50);
          }
          var active=new Plane(frame);
          for(int i=0;i<2;i++)Check(!scan.ReadInventory(manual,active,z).Any(b=>excluded.Contains(b.Id)),
             "Do not infer a shared Tango or Precious Egg in the active slots or backpack");
          using(var g=Graphics.FromImage(frame)){
             g.Clear(Color.Black);
             for(int i=0;i<excluded.Length;i++)g.DrawImage(Art.Icons[excluded[i]],1535+85*i,1290,77,56);
          }
          var fallback=new Plane(frame);
          for(int i=0;i<2;i++)Check(!scan.ReadInventory(manual,fallback,z).Any(b=>excluded.Contains(b.Id)),
             "Exclude unsupported automatic matches in unframed searches");
          manual.Owned.AddRange(excluded);
          for(int i=0;i<2;i++)scan.ReadInventory(manual,sale,z);
          Check(excluded.All(manual.Owned.Contains),"Allow explicit manual inventory corrections");
       }
       paint("item_mithril_hammer","item_mithril_hammer");
       var pair=new Plane(frame);
       reader.ReadInventory(run,pair,z);reader.ReadInventory(run,pair,z);
       Check(run.Owned.Count(item=>item=="item_mithril_hammer")==2,"Two matching copies occupy separate slots");
       paint("item_mithril_hammer",null);
       var one=new Plane(frame);
       reader.ReadInventory(run,one,z);
       Check(run.Owned.Count(item=>item=="item_mithril_hammer")==2,"Wait for a repeated quantity change");
       reader.ReadInventory(run,one,z);
       Check(run.Owned.Count(item=>item=="item_mithril_hammer")==1,"One copy remains after a sale");
       if(Art.Items.ContainsKey("item_force_staff")){
          paint("item_boots","item_force_staff");
          using(var g=Graphics.FromImage(frame)){
             // The second hotkey line (Alt) and mana cost cover opposite corners.
             g.FillRectangle(Brushes.Black,1477,1257,16,23);
             g.FillRectangle(Brushes.Gray,1477,1257,13,22);
             g.FillRectangle(Brushes.Black,1524,1300,34,17);
             g.FillRectangle(Brushes.DeepSkyBlue,1531,1305,24,6);
          }
          var staff=new Plane(frame);
          reader.ReadInventory(run,staff,z);
          reader.ReadInventory(run,staff,z);
          Check(run.Owned.Contains("item_force_staff"),"Recognize Force Staff under a two-line hotkey and mana cost");
       }
       paint("item_power_treads",null);
       var aliases=new[]{"item_dc_ofrenda","item_dc_trident","item_dc_fairy_trinket","item_necronomicon_4"};
       if(aliases.All(Art.Items.ContainsKey)){
          using(var g=Graphics.FromImage(frame)){
             for(int i=0;i<aliases.Length;i++)
                g.DrawImage(Art.Icons[aliases[i]],1477+88*(i%3),1257+64*(i/3),81,60);
          }
          var found=reader.ReadInventory(run,new Plane(frame),z);
          Check(aliases.SequenceEqual(found.Select(item=>item.Id)),"Shared icons resolve to the Midway recipes");
       }
       log("Shifted inventory, socketed icons, blocked slots, component upgrades, backpack, sales and manual entries");
    }
 }
}
}
