using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace Midway {
public static partial class Program {
 static void CheckItemChoices(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_lina",Stage=9,Lives=3,Owned={"item_boots"},Relics={"splintered_bolt"}};
    var plan=new Coach(run).Forecast().Loadout;
    var boots=plan.Options(0,"");
    Check(boots.Where(x=>x.Enabled).Select(x=>x.Id).SequenceEqual(new[]{"item_treads_of_ermacor","item_slippers_of_the_abyss","item_guardian_greaves"})&&
       boots.Where(x=>x.Enabled).Select(x=>x.Grade).SequenceEqual(new[]{"S","A","B"})&&
       plan.Options(0,"greav").Single().Grade=="B","Rank all finished boots before filtering");
    Check(plan.Options(0,"force").Single().Status=="IN PLAN"&&plan.Options(0,"bearing").Single().Status=="UNAVAILABLE"&&
       plan.Options(1,"trident").Single().Status=="UNAVAILABLE"&&plan.Options(1,"manta").Single().Status=="UNAVAILABLE"&&
       plan.Options(1,"euls").Length==0&&plan.Options(1,"force staff").Length==0&&plan.Options(0,"daed").Length==0&&
       plan.Options(5,"euls").Single().Id==FinalBoss.Euls,"Show disabled results and respect slot restrictions even when searching");
    log("Final item choices · ranked results, boots, escape and hero eligibility");
    var original=plan.EndgameItems.ToArray();
    var defaultPins=run.Clone();
    for(int i=0;i<original.Length;i++){
       var current=new Coach(defaultPins).Forecast().Loadout;
       Check(current.TogglePin(defaultPins,i)&&defaultPins.EndgamePins[i]==original[i]&&
          !current.TogglePin(defaultPins,i),"Pin the displayed suggestion once, including boots and escape");
    }
    defaultPins.Relics.Clear();defaultPins.AddRelic("smoldering_soul");
    var locked=new Coach(defaultPins).Forecast().Loadout;
    Check(locked.EndgameItems.SequenceEqual(original)&&defaultPins.Owned.SequenceEqual(run.Owned)&&defaultPins.Pin==null,
       "A souvenir change keeps all six starting suggestions without creating purchases or shop pins");
    Check(locked.TogglePin(defaultPins,0)&&new Coach(defaultPins).Forecast().Loadout.Boots=="item_treads_of_ermacor",
       "Releasing the starting boots follows the current build");
    var scan=run.Clone();
    Check(!plan.Choose(run,1,"item_manta")&&!plan.Choose(run,0,FinalBoss.Euls)&&
       plan.Choose(run,0,"item_guardian_greaves"),"Accept only eligible choices");
    var custom=new Coach(run).Forecast().Loadout;
    Check(custom.Options(0,"").First().Id==original[0]&&custom.Options(0,"force").Single().Grade=="S",
       "Keep the guide's boots first among alternatives after pinning a different pair");
    Check(custom.EndgameItems.Skip(1).SequenceEqual(original.Skip(1))&&custom.Boots=="item_guardian_greaves"&&
       custom.Choose(run,1,"item_black_king_bar"),"A boots pin changes only one slot");
    Check(new Coach(scan).Forecast().Loadout.EndgameItems.SequenceEqual(original),"A pending scan has its own plan");
    var next=run.Clone();next.Relics.Clear();next.AddRelic("smoldering_soul");
    var revised=new Coach(next).Forecast().Loadout;
    Check(revised.EndgameItems[0]=="item_guardian_greaves"&&revised.EndgameItems[1]=="item_black_king_bar"&&
       revised.EndgameItems[2]=="item_satanic"&&!revised.EndgameItems.Contains("item_hydras_breath")&&
       revised.EndgameItems.Distinct().Count()==6&&
       next.Owned.SequenceEqual(new[]{"item_boots"})&&next.Pin==null,"Replan around fixed positions without purchases or shop pins · "+
       string.Join(", ",revised.EndgameItems));
    next.ResetItems(0);
    var reset=new Coach(next).Forecast().Loadout;
    Check(reset.Boots=="item_treads_of_ermacor"&&reset.EndgameItems[1]=="item_black_king_bar","Reset boots to the new souvenir's pick");
    next.ResetItems();
    Check(new Coach(next).Forecast().Loadout.EndgameItems.SequenceEqual(new Coach(new Run{Hero=run.Hero,
       Stage=9,Lives=3,Owned={"item_boots"},Relics={"smoldering_soul"}}).Forecast().Loadout.EndgameItems),
       "Reset all against the latest plan");
    next.Stage=10;
    Check(new Coach(next).Forecast().Loadout.EndgameItems.Contains("item_hydras_breath"),
       "Lina · the attack build can add Hydra's Breath after the 3-1 delay");
    run.Hero=DB.Sniper;
    Check(!run.EndgamePins.Any,"Pins end with the hero");
    log("Endgame pins · slot stability, scan isolation and resets");
    CheckEulsChoice(log);
    // Oracle's default build reserves Mystic Staff only for Wind Waker.
    var staff=new Run{Hero="npc_dota_hero_oracle",Stage=9,Lives=3,Owned={"item_mystic_staff"}};
    var withWind=new Coach(staff).Forecast().Loadout;
    Check(withWind.Options(1,"arcane blink").Length==0&&withWind.Choose(staff,5,FinalBoss.Euls)&&
       new Coach(staff).Forecast().Loadout.Options(1,"arcane blink").Single().Enabled,
       "Hide a swap that consumes the staff reserved for Wind Waker until Eul's releases it");
    CheckPinnedReview(log);
    CheckReplacementAdvice(log);
    CheckPanelChoices(log);
 }
 static void CheckReplacementAdvice(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_lina",Stage=9,Lives=3,Gold=7000,Owned={FinalBoss.Wind}};
    var plan=new Coach(run).Forecast().Loadout;
    string old=plan.EndgameItems[1],bkb="item_black_king_bar";
    Check(old=="item_dc_spell_prism"&&plan.Choose(run,1,bkb),"Replace Spell Prism with BKB");
    var shop=new Vision.ShopScan{Recipes={Quote(old,5100),Quote(bkb,4050)}};
    Check(new Coach(run).Forecast().FocusId!=old&&Decide(run,shop).ItemId==bkb,
       "Supersede the replaced item's video priority in the plan and purchase decision");
    run.AddRelic("splintered_bolt");
    plan=new Coach(run).Forecast().Loadout;
    Check(plan.Choose(run,1,"item_greater_crit"),"Allow a manual damage choice on a caster");
    var damage=Quote("item_greater_crit",4000);
    var offer=new Vision.ShopScan{Recipes={damage}};
    var read=new Reading{State=run,Backstage=new Coach(run).Forecast(),Shop=offer};
    Check(read.Display(false,true).Any(m=>m.ItemId==damage.Id&&m.Badge)&&Decide(run,offer).PurchasePrice==0,
       "Pinning preserves the route without inventing a spellcasting benefit");
    log("Replaced item · refresh plan and offers while keeping caster checks");
 }
 static void CheckPanelChoices(Action<string> log){
    foreach(int height in new[]{720,1080,1440})foreach(bool wide in new[]{false,true}){
       var run=new Run{Hero="npc_dota_hero_lina",Stage=9,Lives=2,Relics={"splintered_bolt"}};
       var shop=new Vision.ShopScan{WideGrid=wide};
       var bkb=new Vision.Shelf("item_black_king_bar",1800,new Rectangle(500,150,60,40),Rectangle.Empty);
       shop.Singles.Add(bkb);
       var read=new Reading{State=run,ShoppingBreak=true,Shop=shop,Backstage=new Coach(run).Forecast()};
       using(var image=new Bitmap(height*16/9,height)){
          PanelItems panel=null;
          Action paint=()=>{
             var marks=read.Display(false,true,true);
             var fresh=PanelItems.Visible(marks);fresh.Restore(panel);panel=fresh;
             Desk.Stamp(image,marks,0,0);
          };
          paint();
          var tiles=panel.Tiles.ToArray();
          panel.Click(tiles[5].Location);paint();
          Check(!panel.Open&&panel.Search.Top>tiles[5].Bottom&&panel.HitBoxes.Contains(panel.Search),
             "Recipe opens with a closed search field");
          Check(!panel.Pin.IsEmpty&&panel.HitBoxes.Contains(panel.Pin)&&panel.Pin.Top>=tiles[5].Bottom&&
             panel.Pin.Bottom<panel.Search.Top,"Show a separate pin control on a suggested item");
          panel.Click(panel.Pin.Location);paint();
          Check(run.EndgamePins[5]==FinalBoss.Wind&&panel.Selected==FinalBoss.Wind&&!panel.ResetAll.IsEmpty,
             "Pin the guide's Wind Waker without a replacement");
          panel.Click(panel.Pin.Location);paint();
          Check(!run.EndgamePins.Any&&panel.ResetAll.IsEmpty,"Release an unchanged guide pick");
          panel.Click(panel.Search.Location);paint();
          Check(panel.Open&&panel.Rows.Length==2&&panel.Rows.First().Top>=panel.Search.Bottom,"Open the escape list below search");
          panel.Click(new Point(panel.Search.Right-4,panel.Search.Top+4));paint();
          Check(!panel.Open,"Fold results while keeping focus in search");
          panel.Type('e');paint();
          Check(panel.Open&&panel.Query=="e","Typing reopens focused search");
          panel.Click(tiles[1].Location);paint();
          Check(!panel.Open&&panel.Selected==panel.Ids[1],"Switching recipes closes results");
          panel.Type('e');Check(!panel.Open,"Switching recipes releases search focus");
          panel.Click(panel.Search.Location);panel.Key(Keys.End);paint();
          Check(panel.Cursor==Array.FindLastIndex(panel.Options,o=>o.Enabled)&&panel.First>0&&
             panel.Rows.All(r=>r.Bottom<=height*.778),"Scroll to the last eligible item above the minimap");
          panel.Key(Keys.Escape);paint();
          Check(!panel.Open&&!run.EndgamePins.Any&&panel.Slot==1,"Escape dismisses only the dropdown");
          panel.Click(panel.Search.Location);panel.Filter("manta");paint();
          panel.Click(panel.Rows.Single().Location);panel.Key(Keys.Enter);
          Check(!run.EndgamePins.Any&&panel.Open,"Unavailable rows cannot be selected");
          panel.Key(Keys.Delete);panel.Type('b');paint();panel.Type('k');panel.Type('b');paint();panel.Key(Keys.Enter);paint();
          Check(!panel.Open&&panel.Selected==bkb.Id&&run.EndgamePins[1]==bkb.Id&&!panel.Pin.IsEmpty&&
             read.Display(false,true).Any(m=>m.ItemId==bkb.Id&&m.Upgrade==bkb.Id&&m.Box.Right<bkb.Icon.Left),
             "Pinning a whole item adds its final icon beside the offer");
          panel.Click(tiles[5].Location);paint();panel.Click(panel.Search.Location);paint();
          panel.Click(panel.Rows.First().Location);paint();
          Check(run.EndgamePins.Escape==FinalBoss.Euls&&panel.Selected==FinalBoss.Euls&&!panel.Open,"Mouse selection pins and closes");
          panel.Click(panel.Pin.Location);paint();
          Check(run.EndgamePins.Escape==FinalBoss.Wind&&run.EndgamePins[1]==bkb.Id&&!panel.ResetAll.IsEmpty,"Reset beside the selected pin");
          panel.Click(panel.ResetAll.Location);paint();
          Check(!run.EndgamePins.Any&&panel.Tiles.SequenceEqual(tiles)&&panel.ResetAll.IsEmpty&&
             !read.Display(false,true).Any(m=>m.Badge&&m.ItemId==bkb.Id),"Reset all restores highlights without moving tiles");
          int before=panel.Augments.Top;
          panel.Click(panel.Wishlist.Location);paint();
          Check(panel.HideWishlist&&panel.Augments.Top<before&&panel.Tiles.SequenceEqual(tiles),"Compact Wishlist without moving the six");
          panel.Click(panel.Augments.Location);paint();
          Check(panel.HideAugments&&panel.Slot==5,"Collapse Augment targets while inspecting an item");
       }
    }
    log("Backstage choices · search, keyboard, mouse, shop, reset at 720p to 1440p");
 }
 static void CheckPinnedReview(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_lina",Stage=6,Lives=3};
    var session=new StrategyReview();
    session.Request(run,true);
    new Coach(run).Forecast().Loadout.Choose(run,5,FinalBoss.Euls);
    var loadout=new Coach(run).Forecast().Loadout;
    string pick=loadout.Options(2,"").Last(o=>o.Enabled).Id;
    Check(loadout.Choose(run,2,pick),"Pin a finish outside the shortlist");
    run.Stage=9;
    var request=session.Request(run,true);
    var plan=new Coach(run).Forecast();
    var slots=plan.Loadout.EndgameItems;
    Check(request.Body.Contains(pick)&&request.Body.Contains(FinalBoss.Euls)&&plan.BuildGoals.Contains(pick),
       "Shop and automatic review include the manual finish and escape");
    var json=new System.Web.Script.Serialization.JavaScriptSerializer();
    Func<int,string> move=index=>json.Serialize(new {core=slots.Select((id,i)=>i==1?slots[index]:i==index?slots[1]:id),
       alternatives=plan.Loadout.Alternates,reason="fit"});
    Check(!session.Accept(run,request,move(2))&&session.Accept(run,request,move(3))&&
       new Coach(run).Forecast().Loadout.EndgameItems[2]==pick,"Reviews can only reorder unlocked positions");
    var reviewed=new Coach(run).Forecast().Loadout;
    Check(reviewed.Choose(run,5,FinalBoss.Wind)&&new Coach(run).Forecast().Loadout.EndgameItems.Take(5)
       .SequenceEqual(reviewed.EndgameItems.Take(5)),"A swap after an accepted review changes only the selected slot");
    log("Automatic review · respect pins and recompute other slots");
 }
 static void CheckEulsChoice(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_lina",Stage=9,Lives=2,Gold=8000,Relics={"splintered_bolt"}};
    Check(new Coach(run).Forecast().Loadout.Choose(run,5,FinalBoss.Euls),"Choose Eul's instead of Wind Waker");
    var plan=new Coach(run).Forecast();
    var stock=new Coach(run).Items();
    Check(plan.Loadout.EndgameItems.Last()==FinalBoss.Euls&&plan.BuildGoals.Contains(FinalBoss.Euls)&&
       !plan.Escape.Contains("Wind Waker")&&!stock.Any(p=>p.Id==FinalBoss.Wind||p.Goal==FinalBoss.Wind),
       "Pinning Eul's ends the upgrade path and its shopping advice");
    var read=new Reading{State=run,Backstage=plan,ShoppingBreak=true,Shop=new Vision.ShopScan()};
    foreach(string id in new[]{FinalBoss.Euls,FinalBoss.Wind,"item_mystic_staff","item_wind_lace"})
       read.Shop.Singles.Add(new Vision.Shelf(id,1000,new Rectangle(500+90*read.Shop.Singles.Count,100,60,40),Rectangle.Empty));
    var badges=read.Display(false,true).Where(m=>m.Badge).ToArray();
    var needed=badges.Select(m=>m.ItemId).ToArray();
    Check(needed.Contains(FinalBoss.Euls)&&needed.Contains("item_wind_lace")&&!needed.Contains(FinalBoss.Wind)&&
       badges.Single(m=>m.ItemId=="item_mystic_staff").Upgrade=="item_wand_of_the_brine",
       "The pinned escape stops at Eul's. Mystic Staff still builds Lina's Wand of the Brine");
    run.Owned.Add(FinalBoss.Euls);
    Check(!new FinalBoss(run).Active&&!new Coach(run).Forecast().Escape.Contains("Wind Waker"),"An owned pinned Eul's completes the escape");
    var last=run.Clone();
    Check(!new FinalBoss(last).Summary.Contains("wheels"),"Keep the wheels reminder for the final shop");
    last.Stage=13;
    Check(new FinalBoss(last).Summary.Contains("Eul's owned · dodge Encore wheels"),"The last shop respects the pinned escape");
    last.ResetItems(5);
    Check(!new FinalBoss(last).Summary.Contains("wheels"),"Keep the unfinished Wind Waker goal visible");
    last.Owned.Add(FinalBoss.Wind);
    Check(new FinalBoss(last).Summary.Contains("Wind Waker owned · dodge Encore wheels"),"Encore reminder after Wind Waker");
    run.ResetItems(5);
    Check(new FinalBoss(run).Target==FinalBoss.Wind,"Reset resumes Wind Waker");
    run.Owned.Clear();run.Owned.Add(FinalBoss.Wind);
    Check(new Coach(run).Forecast().Loadout.Choose(run,5,FinalBoss.Euls),"Select Eul's after completing Wind Waker");
    read.Backstage=new Coach(run).Forecast();
    Check(!read.Backstage.BuildGoals.Contains(FinalBoss.Euls)&&
       !read.Display(false,true).Any(m=>m.Badge&&(FinalBoss.IsEscape(m.ItemId)||m.ItemId=="item_wind_lace"))&&
       !new Coach(run).Items().Any(p=>p.Goal==FinalBoss.Euls)&&run.Owned.SequenceEqual(new[]{FinalBoss.Wind}),
       "Wind Waker already supplies Eul's without requiring a second purchase");
    log("Personal escape · Eul's stops shop upgrades until reset");
 }
}
}
