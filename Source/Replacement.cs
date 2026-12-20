using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 // A quote must belong to a unique, visible item. Never infer a resale
 // percentage from its list price or from another price in the shop.
 void ObserveSale(ShopScan scan,VisionFacts facts,Plane plane,List<Readout> lines,List<Found> bag,Func<int,int> z){
    if(scan==null||seenInventory==null||!seenInventory.Complete||bag.Count==0)return;
    foreach(var item in bag.Where(t=>bag.Count(k=>k.Id==t.Id)==1)){
       int weight=Enumerable.Range(0,6).Sum(i=>plane.TuningGem(item.Box,i,z));
       scan.Gems[item.Id]=weight;
    }
    var quotes=lines.Where(t=>t.Y>plane.H*.32&&t.Y<plane.H*.95&&t.X>plane.W*.34)
       .Select(t=>new{Line=t,Price=Regex.Match(t.Text,@"^\s*(?:sell(?: price| value| for)?|resale)\s*[:(]?\s*([\d,]+)\s*(?:gold)?\s*\)?\s*$",RegexOptions.IgnoreCase)})
       .Where(q=>q.Price.Success).ToArray();
    if(quotes.Length!=1)return;
    var quote=quotes[0];int amount=ShopAmount(quote.Price.Groups[1].Value);
    var tip=lines.Where(t=>Math.Abs(t.X-quote.Line.X)<z(164)&&t.Y<quote.Line.Y&&t.Y>quote.Line.Y-z(240)).ToArray();
    var headers=tip.Where(t=>bag.Any(item=>DB.Key(t.Text)==DB.Key(DB.Name(item.Id)))).ToArray();
    if(headers.Length!=1)return;
    var items=bag.Where(t=>DB.Key(headers[0].Text)==DB.Key(DB.Name(t.Id))).ToArray();
    if(items.Length!=1||amount<=0||amount>DB.Cost(items[0].Id))return;
    scan.SaleItem=items[0].Id;scan.Resale=amount;
    // No visible marker could also mean a covered icon. Require an
    // explicit empty count between this item's title and resale price.
    scan.SaleSocketsClear=tip.Any(t=>t.Y>headers[0].Y&&Regex.IsMatch(t.Text.Trim(),
       @"^(?:no augments|empty sockets\s*:?\s*([1-9])\s*/\s*\1|augments\s*:?\s*0\s*/\s*[1-9]|0\s*/\s*[1-9] sockets used)$",RegexOptions.IgnoreCase));
    facts.Put("Sale quote",DB.Name(scan.SaleItem)+" · "+amount,quote.Line.Box,"Inventory tooltip");
 }
 static bool Preserve(Run r,string id,Dictionary<string,Pick> stock){
    return FinalBoss.IsEscape(id)||r.SocketWeight(id)>0||r.Owned.Count(k=>k==id)!=1||
       stock.Values.Any(p=>p.Goal==p.Id&&p.Score>=.45&&DB.Parts.ContainsKey(p.Id)&&DB.Parts[p.Id].Contains(id));
 }
 static Found Replaceable(Run r,ShopScan scan,List<Found> equipped,Dictionary<string,Pick> stock){
    // A cheap opening piece without a useful socket or a planned upgrade
    // is the first candidate. Never evict a core just to open a slot.
    return equipped.Where(p=>scan.Gems.ContainsKey(p.Id)&&scan.Gems[p.Id]==0&&
       (Coach.Starter(p.Id)||DB.Cost(p.Id)>0&&DB.Cost(p.Id)<=500)&&
       !Preserve(r,p.Id,stock)&&!HeroStrategy.For(r.Hero).Targets.Contains(p.Id))
       .OrderBy(p=>DB.Cost(p.Id)).FirstOrDefault();
 }
 static Mark Replacement(Run r,ShopScan scan,List<ShopRoute> routes,Dictionary<string,Pick> stock,Found old,bool full){
    if(old==null||r.Lives<1||r.Stage<9||r.NeedsTeamLife||DB.Cost(old.Id)<=0)return null;
    var best=routes.Where(p=>!p.Side&&stock.ContainsKey(p.Id)&&stock[p.Id].Goal==p.Id&&p.Parts==0&&
       p.Value>=.63&&p.Cost>0&&(full||p.Cost>r.Gold)&&p.Cost-r.Gold<=DB.Cost(old.Id)&&
       (p.Release==null||p.Release=="No equipment slot or swap"||p.Release.StartsWith("Last shop"))&&
       (r.FinalShop||FinalBoss.IsEscape(p.Id))&&
       !scan.Recipes.Any(t=>t.Id==p.Id&&t.Parts.Any(part=>part.Details.Any(l=>Drawback.Parse(l.Text)!=null))))
       .OrderByDescending(p=>p.Value).FirstOrDefault();
    if(best==null)return null;
    string label=DB.Name(old.Id),goal=DB.Name(best.Id);
    int quote=scan.SaleItem==old.Id?scan.Resale:-1;
    if(quote>0&&(r.Gold+quote<best.Cost||DB.Cost(old.Id)-quote>best.Cost*.30))return null;
    bool verified=quote>0&&r.Budget.ConfirmedSale;
    string reason=verified?"Lose "+label+" · +"+quote+" toward "+goal:"Hover for resale and check gems · "+goal;
    return new Mark(old.Box,(verified?"SELL · ":"CHECK · ")+label,reason){
       Gear=true,PlanTarget=goal,PlanCost=best.Cost
    };
 }
}
}
