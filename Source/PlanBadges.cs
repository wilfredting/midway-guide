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
    Action<string,Rectangle,bool> relic=(id,box,paid)=>{
       var evidence=new SouvenirEvidence(new Coach(r),id);
       if(evidence.Key)badge(id,box,true);
       notes.Add((evidence.Key?"★ ":"")+DB.Name(id)+" · "+evidence.Overall);
       notes.Add(evidence.Fit);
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
    var coach=new Coach(r);
    Action<Vision.AugmentCard> gradeCard=card=>{
       var grade=Vision.Grade(coach,card);
       if(card.Standalone&&card.Rarity!="eldritch"&&read.SocketNote!=null&&grade!="?")grade+="?";
       bool target=Vision.IsAugmentTarget(card,panel);
       var box=card.Box;
       if(target)box=Rectangle.FromLTRB(box.Left-box.Height,box.Top,box.Right,box.Bottom);
       if(read.Popup==null||!read.Popup.Box.IntersectsWith(box))
          marks.Add(new Mark(box,"",gold:target){Badge=true,Grade=grade});
    };
    if(read.SocketHover!=null)gradeCard(read.SocketHover);
    if(shop==null)return notes;
    if(read.SocketNote!=null)notes.Add(read.SocketNote);
    if(shop.Cards.Any(c=>c.Rarity=="eldritch"))notes.Add("Eldritch · S least harm, D most");
    foreach(var card in shop.Cards)gradeCard(card);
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
