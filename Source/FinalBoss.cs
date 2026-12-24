using System;
using System.Collections.Generic;
using System.Linq;
using System.Drawing;

namespace Midway {
// Personal equipment goal, independent of the hero's offensive build.
internal sealed class FinalBoss {
 internal const string Euls="item_cyclone",Wind="item_wind_waker";
 internal const int StartStage=9; // 3-1, after two sets of four rounds
 internal static bool IsEscape(string id){return id==Euls||id==Wind;}
 internal readonly bool HasEuls,Done,Active;
 readonly bool stopAtEuls,hasWind,early,finalShop;
 internal bool Skip(string id){
    return id==Wind&&(early||stopAtEuls)||id==Euls&&(early||hasWind);
 }
 internal readonly string Target;
 internal readonly int Estimate;
 internal FinalBoss(Run r){
    stopAtEuls=r.EndgamePins.Escape==Euls;
    hasWind=r.Owned.Contains(Wind);
    HasEuls=hasWind||r.Owned.Contains(Euls);
    Done=hasWind||stopAtEuls&&HasEuls;
    early=r.Stage<StartStage;
    finalShop=r.FinalShop;
    Active=!Done&&!early;
    Target=Done?null:HasEuls?Wind:Euls;
    if(!Done)Estimate=Math.Max(0,DB.Cost(Target)-DB.Parts[Target].Where(r.Owned.Contains).Sum(k=>Math.Max(0,DB.Cost(k))));
 }
 internal string Summary {get{
    if(finalShop&&Done)return (hasWind?"Wind Waker":"Eul's")+" owned · dodge Encore wheels";
    if(hasWind)return "Final boss · Wind Waker owned";
    if(stopAtEuls)return Done?"Final boss · Eul's owned":Active?"Final boss · secure Eul's":"Stage 3 · Eul's";
    if(!Active)return HasEuls?"Stage 3 · upgrade Eul's to Wind Waker":"Stage 3 · Eul's → Wind Waker";
    if(HasEuls)return "Final boss · Eul's owned → Wind Waker";
    return "Final boss · Eul's first → Wind Waker";
 }}
 internal void Prioritize(Dictionary<string,Pick> map){
    if(HasEuls)map.Remove(Euls);
    if(Done||stopAtEuls)map.Remove(Wind);
    if(!Active)return;
    if(!HasEuls)map[Euls]=new Pick(Euls,1.46,"Final boss · secure Eul's"){Goal=Euls};
    if(stopAtEuls)return;
    Pick prior;
    string source=map.TryGetValue(Wind,out prior)?prior.Source:null;
    var why=HasEuls?"Final boss · upgrade Eul's":"Final boss · includes Eul's";
    map[Wind]=new Pick(Wind,1.57,source==null?why:why+" · "+DB.Name(source)){Goal=Wind,Source=source};
 }
}

public partial class Vision {
 // An estimate only reserves funds. A BUY always requires a current shop quote.
 static int EscapeBudget(FinalBoss plan,Run run,List<ShopRoute> routes){
    if(!plan.Active||run.FinalShop)return 0;
    var offer=routes.FirstOrDefault(t=>t.Id==plan.Target&&t.Release==null&&t.Cost>0);
    if(offer!=null)return offer.Cost;
    return run.Stage>=11&&!plan.HasEuls&&run.Gold>=plan.Estimate?plan.Estimate:0;
 }
 static Mark EscapeSwap(string incoming,List<Found> equipped){
    if(!FinalBoss.IsEscape(incoming))return null;
    var old=equipped.Where(t=>!FinalBoss.IsEscape(t.Id)&&DB.Cost(t.Id)>0&&DB.Cost(t.Id)<DB.Cost(incoming))
        .OrderBy(t=>DB.Cost(t.Id)).FirstOrDefault();
    return old==null?null:new Mark(old.Box,"EQUIP · "+DB.Name(incoming),"Backpack "+DB.Name(old.Id)+" for the final boss"){Gear=true};
 }
}
}
