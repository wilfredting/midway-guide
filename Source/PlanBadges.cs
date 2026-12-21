using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
namespace Midway {
internal static class PlanBadges {
 static void Inventory(Reading read,List<Mark> marks){
    if(read.Facts.Screen!="HUD"&&read.Facts.Screen!="Shop"&&read.Facts.Screen!="Backstage")return;
    var hovered=read.HoverGear;
    // A verified tooltip can identify an otherwise unreadable locked slot.
    // Use that evidence only for this frame and never mark the same slot twice.
    var gear=read.Inventory.AsEnumerable();
    if(hovered!=null&&hovered.Id==read.HoverItem)
       gear=gear.Where(item=>!item.Box.IntersectsWith(hovered.Box)).Concat(new[]{hovered});
    foreach(var item in gear){
       bool star=read.Backstage.CoreParts.Contains(item.Id);
       if(!star&&(item!=hovered||!read.Backstage.GoalParts.Contains(item.Id)))continue;
       var box=item.Box;
       if(read.Popup!=null&&read.Popup.Box.IntersectsWith(box)){
          // Keep the star just below a tooltip clipping the slot's top edge.
          int top=read.Popup.Box.Bottom;
          if(!star||top>box.Top+box.Height/3)continue;
          box=Rectangle.FromLTRB(box.Left,top+box.Height/4,box.Right,box.Bottom);
       }
       marks.Add(new Mark(box,"",gold:star){Badge=true,ItemId=item.Id});
    }
 }
 internal static List<string> Add(Reading read,List<Mark> marks){
    var notes=new List<string>();
    var panel=read.Backstage;
    var shop=read.Shop;
    var r=read.State;
    Action<string,Rectangle,bool> badge=(id,box,star)=>{
       if(box.IsEmpty||read.Popup!=null&&read.Popup.Box.IntersectsWith(box))return;
       if(!star&&!read.Obscured&&read.Primary!=null&&read.Primary.Box.IntersectsWith(box))return;
       if(!star&&marks.Any(m=>!m.Badge&&m.Box.IntersectsWith(box)))return;
       marks.Add(new Mark(box,"",gold:star){Badge=true,ItemId=id});
    };
    var coach=new Coach(r);
    Action<string,Rectangle,bool> relic=(id,box,paid)=>{
       var evidence=new SouvenirEvidence(coach,id);
       if(evidence.Key)badge(id,box,true);
       bool door=read.DoorPrize&&!paid;
       string outcome=door?"End "+evidence.Overall.Replace("%"," pp"):evidence.Overall;
       notes.Add((evidence.Key?"★ ":"")+DB.Name(id)+" · "+outcome);
       if(door){
          var opening=coach.DoorPrizes.FirstOrDefault(x=>x.option==id);
          notes.Add(SouvenirEvidence.Opening(opening,coach.S.wr));
          if(read.HoverItem==id&&opening!=null&&opening.offered>0)
             notes.Add(opening.picked.ToString("N0")+" picks in "+opening.offered.ToString("N0")+" offers");
       }
       if(!door||r.Relics.Count>0)notes.Add(evidence.Fit);
       if(paid&&read.HoverItem==id)notes.Add("Bought · "+evidence.Purchase);
       if(read.HoverItem!=id)return;
       string pair=CombinationResults.Compare(r,id);
       if(pair==null)return;
       notes.AddRange(CombinationResults.Caption.Split('\n'));
       notes.Add(pair);
    };
    foreach(var entry in read.RewardCards.OrderBy(x=>x.Value.Left))relic(entry.Key,entry.Value,false);
    Inventory(read,marks);
    if(shop==null&&read.SocketHover==null)return notes;
    Action<Vision.AugmentCard> gradeCard=card=>{
       var grade=Vision.Grade(coach,card);
       if(card.Standalone&&card.Rarity!="eldritch"&&read.SocketNote!=null&&grade!="?")grade+="?";
       bool target=Vision.IsAugmentTarget(card,panel);
       var box=card.Box;
       if(card.Rarity=="eldritch"){
          int width=grade=="?"?box.Height*3/2:grade=="SEVERE"?box.Height*3:box.Height*5/2;
          box=Rectangle.FromLTRB(Math.Max(box.Left,box.Right-width),box.Top,box.Right,box.Bottom);
       }
       if(target)box=Rectangle.FromLTRB(box.Left-box.Height,box.Top,box.Right,box.Bottom);
       if(read.Popup==null||!read.Popup.Box.IntersectsWith(box))
          marks.Add(new Mark(box,"",gold:target){Badge=true,Grade=grade});
    };
    if(read.SocketHover!=null)foreach(var row in read.SocketHover.GradeRows())gradeCard(row);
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
    foreach(var row in rows)gradeCard(row);
    foreach(var shard in shop.Specials.Concat(shop.Singles).Where(t=>t.Id=="item_aghanims_shard"&&
       !t.Conflict&&!t.Disabled&&!t.Owned&&!t.Area.IsEmpty)){
       int h=shard.Area.Width*3/40;
       var tag=new Rectangle(shard.Area.Right-2*h,shard.Icon.Top+(shard.Icon.Height-h)/2,h*3/2,h);
       if(h>0&&shard.Area.Contains(tag)&&(read.Popup==null||!read.Popup.Box.IntersectsWith(tag)))
          marks.Add(new Mark(tag,""){Badge=true,Grade=panel.ShardGrade,ItemId=shard.Id});
    }
    var needs=new Requirements(panel.Loadout,r,read.OriginalShop??shop);
    var all=shop.Recipes.Where(s=>!s.Conflict).SelectMany(s=>new[]{s}.Concat(s.Parts))
       .Concat(shop.Singles).Concat(shop.Specials).Concat(shop.InspectOnly).Where(s=>!s.Conflict&&!s.Owned).ToArray();
    foreach(var group in all.GroupBy(s=>s.Id)){
       List<string> goals;
       if(!needs.Missing.TryGetValue(group.Key,out goals))continue;
       int n=0;
       foreach(var offer in group.OrderBy(t=>t.Disabled).ThenBy(t=>t.Price>0?t.Price:int.MaxValue).Take(goals.Count)){
          badge(offer.Id,offer.Icon,panel.Loadout.CoreItems.Contains(goals[n++]));
       }
    }
    foreach(var offer in shop.Specials.Where(t=>t.Relic&&!t.Conflict))relic(offer.Id,offer.Icon,true);
    return notes;
 }
}
}
