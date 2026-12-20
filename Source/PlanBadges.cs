using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
namespace Midway {
internal static class PlanBadges {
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
    if(shop==null)return notes;
    if(read.SocketNote!=null)notes.Add(read.SocketNote);
    if(shop.Cards.Any(c=>c.Rarity=="eldritch"))notes.Add("Eldritch · #1 worst, #11 mildest");
    var coach=new Coach(r);
    foreach(var card in shop.Cards){
       var grade=Vision.Grade(coach,card);
       if(card.Standalone&&card.Rarity!="eldritch"&&read.SocketNote!=null&&grade!="?")grade+="?";
       marks.Add(new Mark(card.Box,"",gold:Vision.IsAugmentTarget(card,panel)){Badge=true,Grade=grade});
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
