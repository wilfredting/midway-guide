using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Midway {
// Immutable across a frame clone. Only an observed spend advances the cap.
internal sealed class ShopBudget {
 internal readonly int Stage,Gold,Price,Used,Life;
 readonly string offers,content;
 static string Snapshot(Vision.Shelf item,bool prices){
    if(item==null)return "-";
    var detail=string.Join(",",item.Details.OrderBy(d=>d.Y).ThenBy(d=>d.X)
       .Select(d=>d.Text.Trim().ToLowerInvariant()));
    var status=prices?string.Join("/",item.Price,item.Disabled,item.Owned,item.Pinned,item.Conflict):"";
    return item.Id+"["+detail+"]"+status+"("+string.Join(",",item.Parts.OrderBy(t=>t.Icon.Y).Select(t=>Snapshot(t,prices)))+")";
 }
 internal readonly bool Stable,ConfirmedSale;
 readonly string sale;
 internal ShopBudget(Run r,Vision.ShopScan scan){
    Stage=r.Stage;Gold=r.Gold;Price=scan.RollPrice;
    Life=BuildPlan.LifeReserve(r)>0&&scan.Life!=null&&scan.Life.Price>0?scan.Life.Price:BuildPlan.LifeReserve(r);
    var all=scan.Recipes.Concat(scan.Singles).Concat(scan.Specials).OrderBy(p=>p.Icon.X).ThenBy(p=>p.Icon.Y)
       .Concat(new[]{scan.Augment,scan.Life}).ToArray();
    offers=string.Join("|",all.Select(p=>Snapshot(p,true)));
    content=string.Join("|",all.Select(p=>Snapshot(p,false)));
    sale=scan.SaleItem==null||!scan.SaleSocketsClear?null:scan.SaleItem+"|"+scan.Resale;
    var prior=r.Budget;
    if(prior==null||prior.Stage!=Stage)return;
    Used=prior.Used;
    // Price and pin changes invalidate advice. Count a paid roll only
    // when both the offer set and the wallet change, in either order.
    bool changed=prior.content!=content;
    bool spent=prior.Price>0&&prior.Gold-Gold==prior.Price;
    if(spent&&(changed||prior.refreshed)||prior.pending&&changed&&Gold==prior.Gold)Used++;
    else if(spent||prior.pending&&prior.Gold==Gold)pending=true;
    else if(changed&&prior.Gold==Gold)refreshed=true;
    Stable=!pending&&prior.offers==offers&&prior.Price==Price&&prior.Gold==Gold;
    ConfirmedSale=Stable&&sale!=null&&sale==prior.sale;
 }
 readonly bool pending,refreshed;
 internal int Spare(int target){return Math.Max(0,Gold-Life-target);}
}
public partial class Vision {
 static Rectangle RollButton(Readout roll,Func<int,int> z){
    int arrow=Math.Min(roll.Box.Left-z(6),roll.Box.Right-z(171));
    return new Rectangle(arrow-z(10),roll.Y-z(10),z(20),z(20));
 }
 // Show a choice, never a second instruction or an assumed follow-up spend.
 // The primary remains the only input to purchase tracking and plan progress.
 static Mark ShopAlternative(Run r,ShopScan scan,Offer[] ranked,bool six,FinalBoss boss,Func<int,int> z){
    var first=ranked[0];
    var budget=r.Budget;
    if(first.Pick.Id=="Extra life"&&(r.NeedsTeamLife||r.Lives<=1))return null;
    bool openSlot=!six&&r.Owned.Count<6;
    bool canSearch=r.Stage>=9&&!r.FinalShop&&openSlot&&budget.Stable&&scan.Footer!=null&&
       scan.PinCount==0&&!r.NeedsTeamLife&&(!boss.Active||boss.HasEuls);
    bool free=scan.FreeRoll!=null&&r.CanUseFreeRoll;
    int price=free?0:budget.Price;
    // Keep enough to afford the primary and a life even if the search fails.
    bool roll=canSearch&&(free||price>0&&budget.Used<2)&&budget.Spare(first.Cost)>=price;
    string goal=first.Pick.Goal??first.Toward??first.Pick.Id;
    var other=ranked.Skip(1).FirstOrDefault(o=>o.Pick.Id!=first.Pick.Id&&o.Equip==null&&
       !o.Icon.IsEmpty&&!o.Icon.IntersectsWith(first.Icon)&&o.Cost>0&&o.Pick.Score>=(r.FinalShop?.18:.23)&&
       (o.Pick.Goal??o.Toward??o.Pick.Id)!=goal&&
       (o.Pick.Id=="Extra life"||BuildPlan.Delay(r,r.Gold,o.Cost)==null));
    if(roll&&(first.Pick.Id==FinalBoss.Wind||other==null)){
       string cost=free?"Free":price.ToString("N0")+" gold";
       return new Mark(RollButton(scan.Footer,z),"ALT · Reroll for gear",cost+" · risk losing "+first.Pick.Label){RollQuote=price};
    }
    if(other!=null)return new Mark(other.Icon,"ALT · "+other.Pick.Label,other.Cost.ToString("N0")+" gold · "+other.Pick.Why){
       ItemId=other.Pick.Id,PurchaseName=other.Pick.Label,PurchasePrice=other.Cost};
    if(!r.FinalShop&&!FinalBoss.IsEscape(first.Pick.Id)&&scan.PinCount==0)
       return new Mark(Rectangle.Empty,"ALT · Save",r.Gold.ToString("N0")+" gold · wait for the next shop");
    return null;
 }
 static Mark PaidSearch(Run r,ShopScan scan,Dictionary<string,Pick> stock,FinalBoss boss,bool six,Func<int,int> z){
    var b=r.Budget;
    if(!b.Stable||b.Price<=0||b.Used>=2||r.Lives<1||six||scan.Footer==null||
       r.Stage%4!=0&&!r.FinalShop||scan.Recipes.Count<2||scan.Recipes.Any(t=>t.Price<=0||t.Conflict))return null;
    var visible=scan.Recipes.Concat(scan.Singles).Concat(scan.Specials).ToArray();
    if(visible.Any(t=>t.Pinned)||scan.Augment!=null&&scan.Augment.Pinned)return null;
    var target=stock.Values.Where(p=>p.Goal==p.Id&&p.Score>=.55&&DB.Cost(p.Id)>0&&
       !visible.Any(t=>t.Id==p.Id)&&!r.AvoidDuplicate(p.Id)&&(!FinalBoss.IsEscape(p.Id)||p.Id==boss.Target))
       .OrderByDescending(p=>p.Score).FirstOrDefault();
    if(target==null)return null;
    int cost=target.Id==boss.Target?boss.Estimate:BuildPlan.Remaining(r,target.Id);
    if(cost<=0||b.Spare(cost)<b.Price)return null;
    return new Mark(RollButton(scan.Footer,z),"REROLL",b.Price+" gold · look for "+target.Label){
       PlanTarget=target.Label,PlanCost=cost,PlanEstimate=true
    };
 }
}
}
