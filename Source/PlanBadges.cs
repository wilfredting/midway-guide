using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
namespace Midway {
internal static class PlanBadges {
 static void AddUpgrades(Reading read,List<Mark> marks,Vision.Shelf offer,string[] targets){
    var icon=offer.Icon;
    var shop=read.Shop;
    bool limited=shop.Specials.Contains(offer),header=shop.Recipes.Contains(offer);
    float s=icon.Width/(header?79f:limited?50f:63f);
    Action<string,Rectangle,bool,Point> show=(id,box,native,link)=>{
       if(box.Left<0||read.Popup!=null&&read.Popup.Box.IntersectsWith(Rectangle.Inflate(box,2,2)))return;
       marks.Add(new Mark(box,""){
          Badge=true,ItemId=offer.Id,Upgrade=id,NativeUpgrade=native,UpgradeLink=link});
    };
    // Reuse a lone final item shown by the game. Keep shared destinations
    // together so they read in the same order as the six slots.
    if(targets.Length==1){
       var id=targets[0];
       var seen=offer.Revealed==null?null:offer.Revealed.FirstOrDefault(hit=>hit.Id==id);
       if(seen!=null){show(id,seen.Box,true,Point.Empty);return;}
       if(offer.Antique!=null&&offer.Antique.Id==id){show(id,offer.Antique.Box,false,Point.Empty);return;}
    }
    // Recipe headers have room for two full-size icons side by side.
    // The narrow gutters beside ingredient rows and sales need a stack.
    int cols=targets.Length>3||header&&targets.Length>1?2:1,rows=(targets.Length+cols-1)/cols;
    float gap=5*s,height=Math.Min((cols==2&&!header?10:22)*s,(54*s-(rows-1)*gap)/rows);
    float width=height*1.35f;
    float right=icon.Left-(limited?20:12)*s,top=icon.Top+(icon.Height-rows*height-(rows-1)*gap)/2;
    var arrow=new Point(icon.Left,icon.Top+icon.Height/2);
    if(read.Popup!=null&&read.Popup.Box.IntersectsWith(Rectangle.FromLTRB(
       (int)(right-cols*(width+gap)),(int)top,icon.Left,(int)(top+rows*(height+gap)))))return;
    for(int i=0;i<targets.Length;i++){
       float x=right-width-(cols-1-i%cols)*(width+gap),y=top+(i/cols)*(height+gap);
       show(targets[i],Rectangle.Round(new RectangleF(x,y,width,height)),false,i==cols-1?arrow:Point.Empty);
    }
 }
 static IEnumerable<Found> VisibleGear(Reading read){
    var hovered=read.HoverGear;
    // A verified tooltip can identify an otherwise unreadable locked slot.
    // Use that evidence only for this frame and never count the slot twice.
    if(hovered==null||hovered.Id==null||hovered.Id!=read.HoverItem)return read.Inventory;
    return read.Inventory.Where(item=>!item.Box.IntersectsWith(hovered.Box)).Concat(new[]{hovered});
 }
 static void Inventory(Reading read,List<Mark> marks,Found[] gear,Requirements needs){
    if(read.Facts.Screen!="HUD"&&read.Facts.Screen!="Shop"&&read.Facts.Screen!="Backstage")return;
    foreach(var group in gear.GroupBy(item=>item.Id)){
       bool done=read.Backstage.Loadout.EndgameItems.Contains(group.Key);
       List<string> goals;
       if(!needs.Assigned.TryGetValue(group.Key,out goals)&&!done)continue;
       // Matches in one row can differ by a few pixels. Sort by row and
       // then left to right, including copies hidden behind a tooltip.
       int top=group.Min(t=>t.Box.Top),height=Math.Max(1,group.Max(t=>t.Box.Height));
       var slots=group.OrderBy(t=>(t.Box.Top-top+height/2)/height).ThenBy(t=>t.Box.Left);
       int copy=0;
       foreach(var item in slots.Take(done?1:goals.Count)){
          string goal=done?null:goals[copy++];
          var box=item.Box;
          int w=done?Math.Max(14,box.Width*3/10):Math.Max(21,box.Width*43/100);
          int h=done?w:w*23/31;
          int offset=Math.Max(1,box.Width/25);
          var corner=new Rectangle(Math.Max(0,box.Left-offset),Math.Max(0,box.Top-offset),w,h);
          if(read.Popup!=null&&read.Popup.Box.IntersectsWith(Rectangle.Inflate(corner,2,2))){
             int bottom=read.Popup.Box.Bottom;
             if(bottom>box.Top+box.Height/3)continue;
             corner.Y=bottom+3;
          }
          marks.Add(new Mark(corner,"",gold:done){Badge=true,Gear=true,ItemId=item.Id,Upgrade=goal});
       }
    }
 }
 internal static List<string> Add(Reading read,List<Mark> marks){
    var notes=new List<string>();
    var panel=read.Backstage;
    var shop=read.Shop;
    var r=read.State;
    var coach=new Coach(r);
    Action<string,Rectangle,Vision.Shelf> relic=(id,box,offer)=>{
       if(box.IsEmpty||read.Popup!=null&&read.Popup.Box.IntersectsWith(box))return;
       var label=new SouvenirLabel(coach,id,read,offer);
       marks.Add(new Mark(box,"",gold:label.Evidence.Key){Badge=true,ItemId=id,Souvenir=label});
    };
    foreach(var entry in read.RewardCards.OrderBy(x=>x.Value.Left))relic(entry.Key,entry.Value,null);
    // Visible gear can suppress a redundant hint before the second scan
    // confirms it for the run. Leave the saved inventory untouched.
    var gear=VisibleGear(read).ToArray();
    var visible=gear.Select(item=>item.Id).ToList();
    // A covered total can leave readable OWNED rows. Use those copies for
    // badges only and count repeated sightings in different columns once.
    if(shop!=null)foreach(var column in shop.InspectOnly.Where(s=>s.Owned).GroupBy(s=>s.ColumnX))
       Requirements.IncludeCopies(visible,column.Select(s=>s.Id));
    var needs=new Requirements(panel.Loadout,r,read.OriginalShop??shop,includeAlternates:false,visible:visible);
    Inventory(read,marks,gear,needs);
    if(shop==null&&read.SocketHover==null&&read.Popup==null)return notes;
    Action<Vision.AugmentCard,bool> gradeCard=(card,tooltip)=>{
       var grade=Vision.Grade(coach,card);
       if(card.Standalone&&card.Rarity!="eldritch"&&read.SocketNote!=null&&grade!="?")grade+="?";
       bool target=Vision.IsAugmentTarget(card,panel);
       var box=card.Box;
       if(card.Rarity=="eldritch"){
          int width=grade=="?"?box.Height*3/2:grade=="SEVERE"?box.Height*3:box.Height*5/2;
          box=Rectangle.FromLTRB(Math.Max(box.Left,box.Right-width),box.Top,box.Right,box.Bottom);
       }
       if(target)box=Rectangle.FromLTRB(box.Left-box.Height,box.Top,box.Right,box.Bottom);
       if(read.Popup==null||(tooltip?read.Popup.Box.Contains(box):!read.Popup.Box.IntersectsWith(box)))
          marks.Add(new Mark(box,"",gold:target){Badge=true,Grade=grade});
    };
    if(read.Popup!=null)foreach(var row in read.Popup.Cards.SelectMany(c=>c.GradeRows()))gradeCard(row,true);
    if(read.SocketHover!=null)foreach(var row in read.SocketHover.GradeRows())gradeCard(row,false);
    if(shop==null)return notes;
    if(read.SocketNote!=null)notes.Add(read.SocketNote);
    var rows=shop.Cards.SelectMany(card=>card.GradeRows()).ToArray();
    var penalties=rows.Where(c=>c.Rarity=="eldritch").ToArray();
    if(penalties.Length>0)notes.Add("Eldritch · est. win rate change");
    foreach(var row in penalties){
       var loss=Drawback.Read(row.Lines);
       if(loss==null)continue;
       double points=loss.Points(r,row.PairedPenalty);
       string label=row.PairedPenalty&&points>0?"With a bonus":loss.Stat;
       string sign=points==0?"":!row.PairedPenalty&&points<Drawback.FullAverage?"≈−":"−";
       string note=label+" · "+sign+points.ToString("0.00")+" pp";
       if(!notes.Contains(note))notes.Add(note);
    }
    foreach(var row in rows)gradeCard(row,false);
    foreach(var shard in shop.Specials.Concat(shop.Singles).Where(t=>t.Id=="item_aghanims_shard"&&
       !t.Conflict&&!t.Disabled&&!t.Owned&&!t.Area.IsEmpty)){
       int h=shard.Area.Width*3/40;
       var tag=new Rectangle(shard.Area.Right-2*h,shard.Icon.Top+(shard.Icon.Height-h)/2,h*3/2,h);
       if(h>0&&shard.Area.Contains(tag)&&(read.Popup==null||!read.Popup.Box.IntersectsWith(tag)))
          marks.Add(new Mark(tag,""){Badge=true,Grade=panel.ShardGrade,ItemId=shard.Id});
    }
    var all=shop.Recipes.Where(s=>!s.Conflict).SelectMany(s=>new[]{s}.Concat(s.Parts))
       .Concat(shop.Singles).Concat(shop.Specials).Concat(shop.InspectOnly)
       .Where(s=>!s.Conflict&&!s.Owned&&!s.Disabled&&!s.Relic&&!s.Icon.IsEmpty&&
          (read.Popup==null||!read.Popup.Box.IntersectsWith(s.Icon))&&
          !marks.Any(m=>!m.Badge&&m.Box.IntersectsWith(s.Icon)));
    foreach(var group in all.GroupBy(s=>s.Id)){
       List<string> goals;
       if(!needs.Missing.TryGetValue(group.Key,out goals))continue;
       // Repeated ingredients need multiple offers but only one icon per destination.
       var targets=panel.Loadout.EndgameItems.Where(goals.Contains).ToArray();
       foreach(var offer in group.OrderBy(t=>t.Price>0?t.Price:int.MaxValue).Take(goals.Count))
          AddUpgrades(read,marks,offer,targets);
    }
    foreach(var offer in shop.Specials.Where(t=>t.Relic&&!t.Conflict&&!t.Disabled&&!t.Owned))
       relic(offer.Id,offer.Icon,offer);
    return notes;
 }
}
}
