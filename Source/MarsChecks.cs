using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;

namespace Midway {
public static partial class Program {
 // Supply personal screenshots at test time. No captures are distributed.
 static void CheckMarsFrames(string draft,string[] paths,Action<string> log){
    const string mars="npc_dota_hero_mars",wraps="item_consecrated_wraps";
    var team=new[]{"npc_dota_hero_lina","npc_dota_hero_muerta","npc_dota_hero_crystal_maiden"};
    var prices=new[]{104,309,187,-1,236,1297,569,1444,5355,1260,760};
    var stages=new[]{1,2,3,5,6,7,8,9,10,10,10};
    var actions=new[]{"HOLD","SAVE","SAVE","SLOT NOW · Phase Boots","SLOT NOW · Phase Boots","SLOT NOW · Aghanim's Scepter",
       "SAVE","SLOT NOW · Aghanim's Scepter","CHECK · Pipe of Insight","BUY · Extra Life","SAVE"};
    Check(paths.Length==actions.Length,"Supply eleven Mars screenshots");
    var profile=new Profile();var eye=new Vision();var run=new Run{Diff=1};
    var reader=new Reader();
    if(draft==null){eye.Arm(mars);run.Hero=mars;run.Diff=5;}
    else using(var shot=new Bitmap(draft)){
       var lines=reader.Scan(shot);var screen=new Plane(shot);
       run=eye.Evaluate(lines,screen,run,profile).State;
       var connected=new Vision{LiveData=new GameSample{Hero=mars}};
       connected.LiveData.Picks.AddRange(new[]{team[0],mars,team[1]});
       // Test the original replay and a live draft separately, as in CheckFullDraft.
       var liveLines=lines.Where(l=>!Vision.SpectatorControl(screen,l)).ToList();
       if(liveLines.Count!=lines.Count){
          var directed=connected.Evaluate(lines,screen,new Run(),profile);
          Check(directed.State.Team.Contains(mars)&&directed.State.Mine==null&&connected.DataUsed==""&&
             directed.Unlocked.Count==0&&directed.Balance<0,"Directed Camera ignores live data and leaves progress alone");
       }
       var picked=connected.Evaluate(liveLines,screen,new Run(),profile);
       Check(picked.State.Team.Count==2&&team.Take(2).All(picked.State.Team.Contains)&&connected.DataUsed=="Draft",
          "A corroborated GSI pick removes our own hero");
       var manual=run.Clone();manual.ManualTeam=true;manual.Team=new List<string>{DB.Sniper};
       Check(connected.Evaluate(liveLines,screen,manual,profile).State.Team.SequenceEqual(new[]{DB.Sniper}),"Respect manual lineup");
       var replay=new Vision(true){LiveData=connected.LiveData};
       Check(replay.Evaluate(liveLines,screen,new Run(),profile).State.Team.Contains(mars)&&replay.DataUsed=="","Replay ignores live data");
    }
    for(int i=0;i<paths.Length;i++)using(var shot=new Bitmap(paths[i])){
       var lines=reader.Scan(shot);var screen=new Plane(shot);Reading result=null;
       for(int scan=0;scan<3;scan++){
          var copy=eye.ForFrame();result=copy.Evaluate(lines,screen,run.Clone(),profile);
          eye=copy;run=result.State;
       }
       string at="Mars "+(i+1)+" · ";
       log(at+result.Summary+" · "+string.Join(" / ",result.Marks.Select(m=>m.Why)));
       Check(run.Hero==mars&&run.Diff==5&&run.Stage==stages[i],at+"hero, difficulty and stage");
       Check(run.Team.Count==3&&team.All(run.Team.Contains),at+"in-game allies, including Crystal Maiden");
       if(prices[i]>=0)Check(prices[i]==run.Gold,at+"balance");
       Check(result.Marks.Count>0&&result.Marks[0].Title==actions[i],at+"action");
       var action=result.Marks[0];
       if(i==0){
          Check(action.Box.IsEmpty&&action.Why.Contains("active item"),"No active item on basic boots");
          var data=new GameSample{Hero=mars,Gold=104};
          data.Slots[2]="item_boots";data.Ranks["mars_gods_rebuke_dc"]=1;
          var live=eye.ForFrame();live.LiveData=data;
          live.Evaluate(lines,screen,run.Clone(),profile);
          Check(live.DataUsed=="Hero · skills · gold · gear","Local data and screen agree on the player's HUD");
          data.Hero=DB.Sniper;
          Check(live.Evaluate(lines,screen,run.Clone(),profile).Marks.Count==0&&live.DataUsed=="","Skip another selected hero");
       }
       if(i==2){
          Check(action.Why.Contains("Vladmir"),"Keep the existing pin, no 148-gold Shard");
          var band=result.Shop.Specials.Single(t=>t.Id=="item_wraith_band");
          Check(!result.Display(false,true).Any(m=>m.Upgrade!=null&&(m.ItemId==band.Id||m.ItemId=="item_vladmir")),
             "Skip off-plan Vambrace and Ristul's Devotion on the Sabatons path");
          var treads=run.Clone();
          treads.Owned.Remove("item_phase_boots");treads.Owned.Add("item_power_treads");
          treads.Owned.Add(band.Id);
          var other=new Reading{State=treads,Shop=result.Shop,Backstage=new Coach(treads).Forecast()};
          Check(other.Display(false,true).Any(m=>m.ItemId==band.Id&&m.Upgrade=="item_treads_of_ermacor"&&m.Box.Right<band.Area.Left),
             "The second Wraith Band points past Vambrace to Treads of Ermacor");
       }
       if(i==3||i==4)Check(action.Box.Contains(2184,995),"Second Phase Boots socket");
       if(i==5||i==7)Check(action.Box.Contains(1821,994),"Scepter socket after occupied slots");
       if(i==6){
          Check(action.Why.Contains("Wraps"),"Reserve the six slots and keep the Wraps pin");
          var hidden=result.Shop.Recipes.Single(t=>t.Id==wraps).Antique;
          var marks=result.Display(false,true);
          var build=result.Backstage.Loadout;
          Check(hidden!=null&&hidden.Id=="item_dc_arcanists_armor"&&build.EndgameItems.Contains(hidden.Id)&&
             marks.Any(m=>m.ItemId==wraps&&m.Upgrade==hidden.Id)&&!marks.Any(m=>build.Alternates.Contains(m.Upgrade)),
             "Mars · show the Armor route on pinned Wraps without highlighting backup items");
          var invested=run.Clone();invested.Owned.Add(wraps);
          var updated=new Reading{State=invested,Shop=result.Shop,Backstage=new Coach(invested).Forecast()};
          updated.Facts.Screen="Shop";
          updated.Inventory.Add(new Found(wraps,new Rectangle(1477,1257,81,60),1));
          Check(updated.Backstage.Loadout.EndgameItems.Contains(hidden.Id)&&
             updated.Display(false,true).Single(m=>m.ItemId==wraps&&m.Upgrade==hidden.Id).Gear,
             "Show the armor on owned Wraps and skip the spare shop copy");
       }
       if(i==8){
          Check(run.Owned.Contains(wraps)&&!run.Owned.Contains("item_shawl"),"Charge disk on equipped Wraps");
          // The old guide frame crosses the digits on this capture. Verify the
          // purchase separately with just the legible total restored.
          var price=lines.Single(l=>l.X>805&&l.X<955&&l.Y>330&&l.Y<363&&l.Text.Contains(":"));
          price.Text="TOTAL: 4,095";
          var clear=eye.ForFrame().Evaluate(lines,screen,run.Clone(),profile);
          Check(clear.Marks[0].Title=="BUY · Pipe of Insight"&&clear.Marks[0].Why.StartsWith("4,095")&&
             clear.Marks.Any(m=>m.Gear&&m.Title=="EQUIP · Pipe of Insight"&&m.Box.Contains(1695,1351)&&m.Why.Contains("Consecrated Wraps")),
             "Pipe replaces Wraps with a legible price");
       }
       if(i>=9){
          Check(run.Owned.Count==7&&run.Owned.Contains(wraps)&&run.Owned.Contains("item_pipe"),"Seven items including the two Armor components");
          Check(!result.Marks.Any(m=>m.Title.StartsWith("PIN"))&&
             result.Marks.Any(m=>m.Gear&&m.Title=="HOLD · Consecrated Wraps"&&m.Box.Contains(1517,1407)&&m.Why.Contains("Pipe of Insight")),
             "Keep both Armor parts without a speculative pin");
          if(i==9){
             foreach(var l in lines.Where(l=>l.Y>1150&&DB.Key(l.Text).EndsWith("1260")))l.Text="2,498";
             var funded=eye.ForFrame().Evaluate(lines,screen,run.Clone(),profile);
             Check(funded.Marks[0].Title=="BUY · Arcanist's Armor"&&funded.Marks.All(m=>!m.Gear),"Combine immediately at exact cost");
          }
       }
    }
 }
}
}
