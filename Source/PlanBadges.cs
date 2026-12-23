using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
namespace Midway {
internal static class PlanBadges {
 static void AddUpgrades(Reading read,List<Mark> marks,Vision.Shelf offer,string[] next,Requirements needs){
    var icon=offer.Icon;
    if(offer.Relic||offer.Disabled&&!offer.Owned||icon.IsEmpty||read.Popup!=null&&read.Popup.Box.IntersectsWith(icon))return;
    var shop=read.Shop;
    bool limited=shop.Specials.Contains(offer);
    float s=icon.Width/(shop.Recipes.Contains(offer)?79f:limited?50f:63f);
    var link=Point.Empty;
    Action<string,Rectangle,bool> show=(id,box,native)=>{
       if(box.Left<0||read.Popup!=null&&read.Popup.Box.IntersectsWith(Rectangle.Inflate(box,2,2)))return;
       marks.Add(new Mark(box,"",quiet:offer.Owned){
          Badge=true,ItemId=offer.Id,Upgrade=id,NativeUpgrade=native,UpgradeLink=link});
    };
    var draw=new List<string>();
    var column=shop.Recipes.FirstOrDefault(recipe=>recipe.Parts.Contains(offer));
    string header=column==null?offer.InspectHeader:column.Id;
    foreach(string id in next){
       if(id==header)continue;
       // The game's upgrade strip identifies a planned outcome even when
       // we already have the input. Only draw arrows for missing copies.
       var seen=offer.Revealed==null?null:offer.Revealed.FirstOrDefault(hit=>hit.Id==id);
       if(seen!=null)show(id,seen.Box,true);
       else if(offer.Antique!=null&&offer.Antique.Id==id)show(id,offer.Antique.Box,false);
       else if(needs.NeedsIngredient(offer.Id,id))draw.Add(id);
    }
    if(draw.Count==0)return;
    // Use the gutter left of the artwork, clear of the name, price
    // and any augment below it. Keep the whole group within one row.
    int cols=draw.Count>3?2:1,rows=(draw.Count+cols-1)/cols;
    float gap=5*s,height=Math.Min((cols==1?22:10)*s,(54*s-(rows-1)*gap)/rows);
    float width=height*1.35f;
    float right=icon.Left-(limited?20:12)*s,top=icon.Top+(icon.Height-rows*height-(rows-1)*gap)/2;
    link=new Point(icon.Left,icon.Top+icon.Height/2);
    if(read.Popup!=null&&read.Popup.Box.IntersectsWith(Rectangle.FromLTRB(
       (int)(right-cols*(width+gap)),(int)top,icon.Left,(int)(top+rows*(height+gap)))))return;
    for(int i=0;i<draw.Count;i++){
       float x=right-width-(i%cols)*(width+gap),y=top+(i/cols)*(height+gap);
       show(draw[i],Rectangle.Round(new RectangleF(x,y,width,height)),false);
       link=Point.Empty;
    }
 }
 static void Inventory(Reading read,List<Mark> marks){
    if(read.Facts.Screen!="HUD"&&read.Facts.Screen!="Shop"&&read.Facts.Screen!="Backstage")return;
    var hovered=read.HoverGear;
    // A verified tooltip can identify an otherwise unreadable locked slot.
    // Use that evidence only for this frame and never mark the same slot twice.
    var gear=read.Inventory.AsEnumerable();
    if(hovered!=null&&hovered.Id==read.HoverItem)
       gear=gear.Where(item=>!item.Box.IntersectsWith(hovered.Box)).Concat(new[]{hovered});
    foreach(var item in gear){
       if(!read.Backstage.CoreParts.Contains(item.Id)&&!read.Backstage.GoalParts.Contains(item.Id))continue;
       var box=item.Box;
       if(read.Popup!=null&&read.Popup.Box.IntersectsWith(box)){
          // Keep the outline just below a tooltip clipping the slot's top edge.
          int top=read.Popup.Box.Bottom;
          if(top>box.Top+box.Height/3)continue;
          box=Rectangle.FromLTRB(box.Left,top+box.Height/4,box.Right,box.Bottom);
       }
       marks.Add(new Mark(box,""){Badge=true,ItemId=item.Id});
    }
 }
 internal static List<string> Add(Reading read,List<Mark> marks){
    var notes=new List<string>();
    var panel=read.Backstage;
    var shop=read.Shop;
    var r=read.State;
    Action<string,Rectangle> badge=(id,box)=>{
       if(box.IsEmpty||read.Popup!=null&&read.Popup.Box.IntersectsWith(box))return;
       if(marks.Any(m=>!m.Badge&&m.Box.IntersectsWith(box)))return;
       marks.Add(new Mark(box,""){Badge=true,ItemId=id});
    };
    var coach=new Coach(r);
    Action<string,Rectangle,Vision.Shelf> relic=(id,box,offer)=>{
       if(box.IsEmpty||read.Popup!=null&&read.Popup.Box.IntersectsWith(box))return;
       var label=new SouvenirLabel(coach,id,read,offer);
       marks.Add(new Mark(box,"",gold:label.Evidence.Key){Badge=true,ItemId=id,Souvenir=label});
    };
    foreach(var entry in read.RewardCards.OrderBy(x=>x.Value.Left))relic(entry.Key,entry.Value,null);
    Inventory(read,marks);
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
    // Visible gear can suppress a redundant hint before the second scan
    // confirms it for the run. Leave the saved inventory untouched.
    var needs=new Requirements(panel.Loadout,r,read.OriginalShop??shop,includeAlternates:false,
       visible:read.Inventory.Select(item=>item.Id));
    var all=shop.Recipes.Where(s=>!s.Conflict).SelectMany(s=>new[]{s}.Concat(s.Parts))
       .Concat(shop.Singles).Concat(shop.Specials).Concat(shop.InspectOnly).Where(s=>!s.Conflict);
    foreach(var group in all.GroupBy(s=>s.Id)){
       var next=RecipePaths.Parents(group.Key,panel.Hero).Where(needs.Missing.ContainsKey)
          .OrderByDescending(panel.CoreParts.Contains).ToArray();
       if(next.Length>0)foreach(var offer in group)AddUpgrades(read,marks,offer,next,needs);
       List<string> goals;
       if(!needs.Missing.TryGetValue(group.Key,out goals))continue;
       foreach(var offer in group.Where(t=>!t.Owned).OrderBy(t=>t.Disabled).ThenBy(t=>t.Price>0?t.Price:int.MaxValue).Take(goals.Count)){
          badge(offer.Id,offer.Icon);
       }
    }
    foreach(var offer in shop.Specials.Where(t=>t.Relic&&!t.Conflict&&!t.Disabled&&!t.Owned))
       relic(offer.Id,offer.Icon,offer);
    return notes;
 }
}
}
