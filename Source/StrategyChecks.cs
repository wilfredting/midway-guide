using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
namespace Midway {
public static partial class Program {
 static void CheckSnapfireEndgame(Action<string> log){
    const string hydra="item_hydras_breath",array="item_specialists_array";
    var run=new Run{Hero="npc_dota_hero_snapfire",Relics={"spread_shooter"},Owned={"item_broadsword"}};
    foreach(int stage in new[]{8,1}){
       run.Stage=stage;
       var plan=new Coach(run).Forecast();
       var read=new Reading{State=run,ShoppingBreak=true,Backstage=plan};
       var row=PanelItems.Visible(read.Display(false,true));
       Check(row.Ids.Length==6&&row.Ids.SequenceEqual(plan.Loadout.EndgameItems)&&!plan.Loadout.Ranked.Contains(array),
          "Snapfire · keep Specialist's Array out of endgame slots · "+string.Join(", ",row.Ids.Select(DB.Name)));
       Check(plan.Loadout.EndgameItems.Concat(plan.Loadout.Alternates).Contains(hydra)&&
          new Requirements(plan.Loadout,run).Missing[array].Contains(hydra),
          "Snapfire · Specialist's Array still advances Hydra's Breath");
    }
    run.Stage=8;
    run.Owned.Clear();
    run.Owned.Add(array);
    var upgraded=new Coach(run).Forecast();
    Check(upgraded.Loadout.CoreItems.Contains(hydra)&&!upgraded.Loadout.EndgameItems.Contains(array)&&
       !new Requirements(upgraded.Loadout,run).Missing.ContainsKey(array),
       "Owning Specialist's Array can move Hydra's Breath into the core without asking for a second Array");
    var caster=new Run{Hero=run.Hero,Stage=8,Relics={"dragon_shells"},Owned={"item_kaya","item_octarine_core"}};
    var spells=new Coach(caster).Forecast().Loadout;
    Check(spells.CoreItems.Contains("item_dc_spell_prism")&&!spells.EndgameItems.Contains(hydra),
       "Snapfire · switch final items and priorities with the build");
    log("Snapfire · six final items and adaptive priorities with Spread Shooter, Specialist's Array and Dragon Shells");
 }
 static void CheckPanelItems(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_lina",Stage=9,Owned={FinalBoss.Euls}};
    var read=new Reading{State=run,ShoppingBreak=true,Backstage=new Coach(run).Forecast(),Shop=new Vision.ShopScan()};
    read.Facts.Screen="Shop";
    foreach(int h in new[]{720,1080,1440})foreach(bool wide in new[]{false,true}){
       read.Shop.WideGrid=wide;
       var marks=read.Display(false,true,true);
       var items=PanelItems.Visible(marks);
       using(var image=new Bitmap(h*16/9,h)){
          Desk.Stamp(image,marks,18,12);
          var tiles=items.Tiles.ToArray();
          int wind=Array.IndexOf(items.Ids,FinalBoss.Wind);
          Check(tiles.Length==6&&wind==5&&items.Ids[0]==read.Backstage.Loadout.Boots&&items.Ids.SequenceEqual(read.Backstage.Loadout.EndgameItems)&&
             items.Ids.Count(EndgamePlan.IsFootwear)==1&&tiles.All(t=>t.Width>0&&t.Height>0),
             "Only six final items have click targets, including one boots upgrade and Wind Waker");
          Check(!items.Click(new Point(tiles[0].Right,tiles[0].Top))&&!items.Click(Point.Empty),"Pass through gaps and the rest of the panel");
          Check(items.Click(tiles[wind].Location)&&items.Selected==FinalBoss.Wind,"Inspect Wind Waker");
          var steps=items.Recipe.Steps;
          Check(steps.Count==2&&steps[0].Owned&&steps[0].Step.Output==FinalBoss.Euls&&
             steps[0].Step.Inputs.SequenceEqual(new[]{"item_staff_of_wizardry","item_void_stone","item_wind_lace"})&&
             steps[0].Step.Fee==675&&steps[1].Step.Inputs.SequenceEqual(new[]{FinalBoss.Euls,"item_mystic_staff"})&&
             steps[1].Step.Fee==1400&&steps[1].Have.SequenceEqual(new[]{true,false}),
             "Show the earlier Eul's ingredients and both scroll fees even with Eul's already owned");
          Desk.Stamp(image,marks,18,12);
          Check(items.Tiles.SequenceEqual(tiles),"Expanding the recipe leaves the targets in place");
          run.Owned.Add("item_mystic_staff");
          var fresh=PanelItems.Visible(read.Display(false,true));
          fresh.Restore(items);
          Check(fresh.Selected==FinalBoss.Wind&&fresh.Recipe.Steps.Last().Have.All(t=>t),"Keep the choice and refresh ownership");
          run.Owned.Remove("item_mystic_staff");
          for(int i=0;i<wind;i++)
             Check(items.Click(tiles[i].Location)&&items.Selected==items.Ids[i],"Switch to "+DB.Name(items.Ids[i]));
          Check(items.Click(tiles[wind-1].Location)&&items.Recipe==null,"Click again to close the recipe");
       }
    }
    Check(run.Owned.SequenceEqual(new[]{FinalBoss.Euls})&&read.HoverItem==null,"Inspecting items leaves the run and hover unchanged");
    Check(PanelItems.Visible(read.Display(true,true))==null,"No clicks on a collapsed panel");
    read.ShoppingBreak=false;
    Check(PanelItems.Visible(read.Display(false,true))==null,"No clicks outside shopping breaks");
    var parts=new[]{"item_boots","item_chainmail","item_blades_of_attack"};
    var boots=new PanelRecipe("item_berserkers_sabatons",parts,"npc_dota_hero_kunkka");
    Check(boots.Steps.Select(row=>row.Step.Output).SequenceEqual(new[]{"item_phase_boots","item_armlet","item_berserkers_sabatons"})&&
       boots.Steps[0].Have.All(t=>t)&&!boots.Steps[1].Have.Any(t=>t),"Both Sabatons branches share only one loose Blades of Attack");
    var partial=new PanelRecipe("item_berserkers_sabatons",new[]{"item_phase_boots","item_blades_of_attack"},"npc_dota_hero_kunkka");
    Check(partial.Steps[0].Owned&&!partial.Steps[0].Have.Any(t=>t)&&partial.Steps[1].Have.Last(),
       "Finished Phase Boots leave a spare blade for Armlet");
    var prism=new PanelRecipe("item_dc_spell_prism",new[]{"item_void_stone"},"npc_dota_hero_oracle");
    Check(prism.Steps.Select(row=>row.Step.Output).SequenceEqual(new[]{"item_pers","item_dc_quickening_charm","item_dc_spell_prism"})&&
       prism.Steps[0].Have.Last(),"Show the whole Spell Prism chain from a loose Void Stone");
    var levels=new PanelRecipe("item_dc_devils_will",new string[0],"npc_dota_hero_bex");
    Check(levels.Steps.Select(row=>row.Step.Output).SequenceEqual(new[]{
       "item_dagon","item_dagon_2","item_dagon_3","item_dagon_4","item_dagon_5","item_dc_devils_will"}),
       "Keep all five Dagon levels before Devil's Will");
    Check(new PanelRecipe("item_boots",parts,run.Hero).Steps.Count==0,"Base items have no crafting steps");
    log("Side panel · multi-step recipes, both branches, owned parts and refresh at 720p, 1080p and 1440p");
 }
 static void CheckGemReward(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_crystal_maiden",Stage=9,Spent=15,Ranks=new[]{4,4,4,3,0,0,0},
       Owned={"item_aether_lens","item_octarine_core"}};
    var coach=new Coach(run);
    Check(coach.SouvenirUpgrade(true)==null,"No souvenir to upgrade");
    run.AddRelic("gorgons_gem");
    var lines=new List<Readout>{Line("Crumpy",550,410),Line("Choose your reward!",550,455),
       Line("Frosty Locket",972,540),Line("Razzil's Midas Tonic",1395,540),Line("Legendary Souvenir Augment",1816,540),
       Line("Lose 6 Intelligence.",972,941),Line("Lose 6% base attack damage.",1395,941),Line("Mana: -30",1816,941)};
    using(var image=new Bitmap(2560,1440)){
       var screen=new Plane(image);
       var eye=new Vision();eye.Arm(run.Hero);
       foreach(string caption in new[]{"","Frosty Locket","Legendary Souvenir Augment"}){
          var input=new List<Readout>(lines);
          if(caption!="")input.Insert(0,Line(caption,caption=="Frosty Locket"?972:1816,355));
          var read=eye.Evaluate(input,screen,run.Clone(),new Profile());
          var mark=read.Primary;
          Check(mark!=null&&mark.ItemId=="legendary_souvenir_augment"&&mark.Box.Contains(1916,478)&&
             mark.Why.Contains("Gorgon's Gem")&&mark.Why.Contains("mana leech")&&mark.Why.Contains("−30 Max mana"),
             "Crumpy · target the Gem on the third card, caption '"+caption+"' · "+read.Summary);
       }
    }
    Check(!coach.SouvenirUpgrade(false).Why.Contains("+15%"),"Rare rolls cannot promise legendary mana leech");
    var attack=run.Clone();
    attack.Owned=new List<string>{"item_greater_crit","item_desolator","item_monkey_king_bar"};
    Check(new Coach(attack).SouvenirUpgrade(true).Why=="Upgrade Gorgon's Gem","Keep normal scoring on attack builds");
    run.AddRelic("arctic_coat");
    Check(coach.SouvenirUpgrade(true).Why.Contains("Random"),"A second souvenir makes the target uncertain");
    log("Crumpy · Crystal Maiden's lone Gorgon's Gem, card penalties and repeated captions");
 }
 static void CheckOwnedUpgrades(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_dark_seer",Stage=6,Lives=2,
       EndgamePins=ItemPins.Empty.With(0,"item_dc_force_boots").With(3,"item_dc_spell_prism"),
       Owned={"item_boots","item_force_staff","item_void_stone"}};
    var hat=new Vision.Shelf("item_fluffy_hat",250,new Rectangle(510,490,84,61),Rectangle.Empty);
    var boots=new Vision.Shelf("item_boots",500,new Rectangle(910,390,84,61),Rectangle.Empty);
    var stone=new Vision.Shelf("item_void_stone",700,new Rectangle(1310,490,84,61),Rectangle.Empty);
    var shop=new Vision.ShopScan{Singles={hat,boots,stone}};
    var read=new Reading{State=run,Shop=shop,ShoppingBreak=true,Backstage=new Coach(run).Forecast()};
    read.Inventory.Add(new Found(stone.Id,new Rectangle(1581,1257,81,60),1));
    var marks=read.Display(false,true);
    Check(!marks.Any(m=>m.ItemId==hat.Id||m.ItemId==boots.Id),"Owned Force Staff covers Fluffy Hat and owned boots need no arrow");
    Check(marks.Where(m=>m.ItemId==stone.Id).Select(m=>m.Upgrade).SequenceEqual(new[]{"item_dc_force_boots"})&&
       !marks.Any(m=>m.Box==stone.Icon),"One stone covers Spell Prism. Show only Force Boots beside the second stone");
    run.Owned.Add(stone.Id);
    run.Owned.Remove("item_force_staff");
    read.RefreshPlan();
    marks=read.Display(false,true);
    Check(!marks.Any(m=>m.ItemId==stone.Id)&&marks.Any(m=>m.ItemId==hat.Id&&m.Upgrade=="item_dc_force_boots"),
       "Two stones cover both goals. Without Force Staff the hat points straight to Force Boots");
    read.Inventory.Add(new Found("item_force_staff",new Rectangle(1493,1321,81,60),1));
    Check(!read.Display(false,true).Any(m=>m.ItemId==hat.Id)&&!run.Owned.Contains("item_force_staff"),
       "A visible Force Staff hides the hat hint immediately without committing the first scan");
    run.Stage=9;
    run.Owned.Remove(stone.Id);
    read.Facts.Screen="Shop";
    read.RefreshPlan();
    var sale=new Vision.Shelf(stone.Id,500,new Rectangle(1700,490,67,48),Rectangle.Empty);
    shop.Specials.Add(sale);
    read.HoverItem=stone.Id;
    read.HoverGear=new Found(stone.Id,read.Inventory[0].Box,1);
    Func<Mark[]> stones=()=>read.Display(false,true).Where(m=>m.ItemId==stone.Id).ToArray();
    var shared=stones();
    var targets=new[]{"item_dc_force_boots","item_dc_spell_prism"};
    Check(shared.Single(m=>m.Gear).Upgrade==FinalBoss.Wind&&
       shared.Where(m=>!m.Gear).Select(m=>m.Upgrade).SequenceEqual(targets.Concat(targets)),
       "Count the same stone once across the tooltip, inventory and saved run. Both offers show both remaining goals");
    read.Inventory.Add(new Found(stone.Id,new Rectangle(1669,1257,81,60),1));
    var last=stones().Single(m=>!m.Gear);
    Check(last.UpgradeLink.X==sale.Icon.Left&&targets.Contains(last.Upgrade)&&!stones().Any(m=>m.Gear&&m.Upgrade==last.Upgrade),
       "Show the last unassigned target only beside the cheaper Void Stone");
    read.Inventory.Add(new Found(stone.Id,new Rectangle(1581,1390,77,53),1));
    Check(stones().Length==3&&stones().All(m=>m.Gear)&&run.Owned.Count(id=>id==stone.Id)==1,
       "A backpack stone fills the final need without changing the saved run");
    var snap=new Run{Hero="npc_dota_hero_snapfire",Stage=4,Lives=2,Relics={"eldwurms_heart"},
       Owned={"item_power_treads","item_bracer"}};
    var bracer=Quote("item_bracer",727);
    var pair=new Reading{State=snap,Shop=new Vision.ShopScan{Singles={bracer}},Backstage=new Coach(snap).Forecast()};
    Check(pair.Display(false,true).Any(m=>m.ItemId==bracer.Id&&m.Upgrade=="item_treads_of_ermacor"),
       "The second Bracer points past Vambrace to Treads of Ermacor");
    snap.Owned.Add(bracer.Id);
    pair.RefreshPlan();
    Check(!pair.Display(false,true).Any(m=>m.ItemId==bracer.Id),"Two Bracers cover Vambrace");
    log("Shop upgrades · owned parts, completed intermediate items and shared copies");
 }
 static void CheckColumnUpgrades(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_dark_seer",Stage=7,Lives=2,
       EndgamePins=ItemPins.Empty.With(1,"item_black_king_bar").With(4,"item_kaya_and_sange")};
    var sange=Quote("item_sange",2000);
    var axe=new Vision.Shelf("item_ogre_axe",1000,new Rectangle(510,390,84,61),Rectangle.Empty);
    var belt=new Vision.Shelf("item_belt_of_strength",450,new Rectangle(510,490,84,61),Rectangle.Empty);
    sange.Parts.AddRange(new[]{axe,belt});
    var shop=new Vision.ShopScan{Recipes={sange}};
    var read=new Reading{State=run,Shop=shop,ShoppingBreak=true,Backstage=new Coach(run).Forecast()};
    var marks=read.Display(false,true);
    var both=new[]{"item_black_king_bar","item_kaya_and_sange"};
    Check(marks.Where(m=>m.ItemId==axe.Id).Select(m=>m.Upgrade).SequenceEqual(both)&&
       new[]{sange,belt}.All(row=>marks.Single(m=>m.ItemId==row.Id).Upgrade=="item_kaya_and_sange"),
       "Ogre Axe shows both missing targets in slot order. Sange and its Belt show Kaya and Sange");
    shop.Specials.Add(new Vision.Shelf(axe.Id,800,new Rectangle(1700,490,67,48),Rectangle.Empty));
    Func<bool> bothAxes=()=>read.Display(false,true).Where(m=>m.ItemId==axe.Id)
       .Select(m=>m.Upgrade).SequenceEqual(both.Concat(both));
    Check(bothAxes(),"Two missing axes mark both offers with both destinations");
    shop.Recipes.Clear();
    shop.InspectOnly.Add(new Vision.Shelf(axe.Id,-1,axe.Icon,axe.Area));
    Check(bothAxes(),"Include the visible axe even when its price is covered");
    const string prism="item_dc_spell_prism",slayer="item_mage_slayer";
    run.EndgamePins=ItemPins.Empty.With(1,prism).With(4,slayer);
    var pers=new Vision.Shelf("item_pers",1400,new Rectangle(465,184,79,58),new Rectangle(372,110,264,178));
    pers.Revealed=new List<Found>{new Found(slayer,new Rectangle(561,198,38,28),1)};
    read.Shop=new Vision.ShopScan{Recipes={pers}};
    read.RefreshPlan();
    var pair=read.Display(false,true).Where(m=>m.ItemId==pers.Id).ToArray();
    Check(pair.Select(m=>m.Upgrade).SequenceEqual(new[]{prism,slayer})&&pair[0].Box.Right<pair[1].Box.Left&&
       pair[1].Box.Right<pers.Icon.Left&&pair.Count(m=>!m.UpgradeLink.IsEmpty)==1,
       "Keep shared destinations together in six-slot order even when the game shows Mage Slayer separately");
    log("Shop destinations · shared components, limited offers and obscured prices");
 }
 static void CheckInventoryDestinations(Action<string> log){
    var run=new Run{Hero="npc_dota_hero_dark_seer",Stage=9,Lives=2,
       Owned={"item_boots","item_force_staff","item_void_stone"},
       EndgamePins=ItemPins.Empty.With(0,"item_dc_force_boots").With(3,"item_dc_spell_prism")};
    var read=new Reading{State=run,Backstage=new Coach(run).Forecast()};
    read.Facts.Screen="HUD";
    const string stone="item_void_stone",boots="item_dc_force_boots",prism="item_dc_spell_prism";
    string[] slots={stone,stone,stone,"item_force_staff","item_blink",stone};
    for(int i=0;i<slots.Length;i++)
       read.Inventory.Add(new Found(slots[i],new Rectangle(1120+i%3*66,944+i/3*48,61,45),1));
    Func<Mark[]> badges=()=>read.Display(false,true).Where(m=>m.Badge).ToArray();
    var marks=badges();
    Check(marks.Length==4&&marks.All(m=>!m.Gold)&&
       marks.Where(m=>m.ItemId==stone).OrderBy(m=>m.Box.Left).Select(m=>m.Upgrade)
          .SequenceEqual(new[]{FinalBoss.Wind,prism,boots})&&
       marks.Single(m=>m.ItemId=="item_force_staff").Upgrade==boots,
       "Assign stones in shopping priority order and skip the spare copy and Blink Dagger");
    // The visual matcher searches a few pixels either side of the slot.
    read.Inventory[0].Box.Offset(0,1);
    Check(badges().Where(m=>m.ItemId==stone).OrderBy(m=>m.Box.Left).Select(m=>m.Upgrade)
          .SequenceEqual(new[]{FinalBoss.Wind,prism,boots}),
       "A one-pixel shift in a recognized stone keeps destinations in slot order");
    read.Inventory[2].Id=prism;
    read.Inventory[4].Id=prism;
    read.Facts.Screen="Backstage";
    marks=badges();
    var star=marks.Single(m=>m.Gold);
    Check(star.ItemId==prism&&star.Upgrade==null&&marks.Length==4&&
       !marks.Any(m=>m.Upgrade==prism)&&!read.Display(true,true).Any(m=>m.Badge),
       "Only the first completed Prism gets a star. Its loose ingredients and duplicate stay unmarked");
    var slot=read.Inventory[2].Box;
    Check(star.Box.Contains(slot.Location)&&star.Box.Width==18&&star.Box.Height==18&&
       marks.All(m=>read.Inventory.Count(item=>item.Box.IntersectsWith(m.Box))==1),
       "Small star in the upper left and no badge overlapping a neighboring slot");
    using(var frame=new Bitmap(240,130))using(var canvas=Graphics.FromImage(frame)){
       Ink.DrawMarks(canvas,marks.ToList(),new Size(1920,1080),-1100,-920);
       var center=frame.GetPixel(star.Box.Left+9-1100,star.Box.Top+9-920);
       Check(center.R>220&&center.G>150&&center.B<140&&frame.GetPixel(slot.Left+30-1100,slot.Top+22-920).A==0,
          "Render a gold star and leave the center of the finished item untouched");
    }
    log("Inventory · one final item per component copy and one small star per completed target");
 }
 static void CheckShopUpgrades(Action<string> log){
    CheckInventoryDestinations(log);
    CheckOwnedUpgrades(log);
    CheckColumnUpgrades(log);
    var run=new Run{Hero="npc_dota_hero_void_spirit",Stage=9,Lives=2,Gold=100};
    var shop=new Vision.ShopScan();
    var euls=new Vision.Shelf(FinalBoss.Euls,2600,new Rectangle(465,184,79,58),Rectangle.Empty);
    var wind=new Found(FinalBoss.Wind,new Rectangle(561,198,38,28),1);
    euls.Revealed=new List<Found>{wind};
    shop.Recipes.Add(euls);
    var lace=new Vision.Shelf("item_wind_lace",225,new Rectangle(381,293,63,46),Rectangle.Empty);
    var drum=Quote("item_ancient_janggo",1650);
    drum.Parts.Add(lace);
    shop.Recipes.Add(drum);
    var sale=new Vision.Shelf(FinalBoss.Euls,-1,new Rectangle(1297,330,50,36),new Rectangle(1280,317,268,90));
    shop.Specials.Add(sale);
    shop.Specials.Add(new Vision.Shelf("item_vladmir",1716,new Rectangle(1297,434,50,36),Rectangle.Empty));
    var read=new Reading{State=run,Shop=shop,ShoppingBreak=true,Backstage=new Coach(run).Forecast()};
    Func<Mark[]> hints=()=>read.Display(false,true).Where(m=>m.Upgrade!=null).ToArray();
    var shown=hints();
    Check(shown.Single(m=>m.ItemId==sale.Id).NativeUpgrade&&shown.Single(m=>m.NativeUpgrade).Box==wind.Box&&
       shown.All(m=>m.ItemId!="item_vladmir"),"Prefer the known quote and reuse the game's Wind Waker icon");
    sale.Price=2200;
    var side=hints().Single(m=>m.ItemId==sale.Id);
    Check(side.Upgrade==FinalBoss.Wind&&side.Box.Right<sale.Area.Left&&side.Box.Top>=sale.Icon.Top&&
       side.Box.Bottom<=sale.Icon.Bottom&&side.UpgradeLink.X==sale.Icon.Left,
       "Only the cheaper limited Eul's gets the Wind Waker icon");
    var laceHint=shown.Single(m=>m.ItemId==lace.Id);
    Check(laceHint.Upgrade==FinalBoss.Wind&&laceHint.Box.Right<lace.Icon.Left&&
       read.Primary==null&&read.Display(true,true).Count==0,
       "Wind Lace points straight to Wind Waker with no purchase prompt or hidden-panel hints");
    read.Popup=new Vision.ItemPopup{Id=sale.Id,Box=side.Box};
    Check(!hints().Any(m=>m.Box==side.Box),"Keep previews off the tooltip even when the offer is visible");
    read.Popup=null;lace.Owned=lace.Disabled=true;
    Check(!read.Display(false,true).Any(m=>m.ItemId==lace.Id),"The shop's owned label covers the Wind Lace even before an inventory scan");
    sale.Disabled=true;euls.Conflict=true;
    Check(hints().Length==0,"Skip a sold offer and a conflicting recipe column");
    sale.Disabled=false;euls.Conflict=false;
    run.Stage=8;read.Backstage=new Coach(run).Forecast();
    Check(!hints().Any(m=>FinalBoss.IsEscape(m.Upgrade)),"Respect the stage gate on the escape recipe");
    run.Stage=9;run.Owned.Add(FinalBoss.Wind);read.Backstage=new Coach(run).Forecast();
    Check(!hints().Any(m=>FinalBoss.IsEscape(m.Upgrade)),"A completed target no longer needs upgrade previews");
    var bex=new Run{Hero="npc_dota_hero_bex",Stage=10,Gold=1114,Lives=2,Relics={"bloated_bilesac"},
       Ranks=new[]{4,4,4,3,0,0,0},Spent=15,Owned={"item_octarine_core","item_dc_quickening_charm"}};
    var staff=new Vision.Shelf("item_staff_of_wizardry",1020,new Rectangle(911,390,84,61),Rectangle.Empty);
    var axe=new Vision.Shelf("item_ogre_axe",800,new Rectangle(911,620,84,61),Rectangle.Empty);
    var aghs=new Vision.Shelf("item_ultimate_scepter",3444,new Rectangle(1730,520,67,48),Rectangle.Empty);
    var store=new Vision.ShopScan{Singles={staff,axe},Specials={aghs}};
    var visit=new Reading{State=bex,Shop=store,ShoppingBreak=true,Backstage=new Coach(bex).Forecast()};
    var plan=visit.Backstage;
    Check(plan.Loadout.Alternates.Contains(aghs.Id),"Bex · Scepter is a backup for this build · "+plan.FinalBuild);
    var badges=visit.Display(false,true);
    Check(!badges.Any(m=>m.ItemId==aghs.Id||m.Upgrade==aghs.Id||m.ItemId==axe.Id)&&
       badges.Any(m=>m.ItemId==staff.Id&&m.Upgrade==FinalBoss.Wind&&!m.Gold)&&
       !plan.GoalParts.Contains(aghs.Id)&&!plan.BuildGoals.Contains(aghs.Id),
       "Bex · show Wind Waker for Staff without showing a backup Scepter or its Ogre Axe");
    log("Shop destinations · native icons, limited offers, hidden, backup and completed goals");
 }
 static void CheckMuertaBallista(Action<string> log){
    const string quiver="item_dc_enchanted_quiver",ballista="item_dc_ballista";
    const string band="item_wraith_band",treads="item_treads_of_ermacor";
    var boots=new Run{Hero="npc_dota_hero_muerta",Stage=5,Lives=2,Owned={"item_power_treads",band},
       EndgamePins=ItemPins.Empty.With(0,treads)};
    var read=new Reading{State=boots,Backstage=new Coach(boots).Forecast()};
    read.Facts.Screen="HUD";
    read.Inventory.Add(new Found(band,new Rectangle(1565,1257,81,60),1));
    Func<int> bands=()=>read.Display(false,true).Count(m=>m.Gear&&m.ItemId==band&&m.Upgrade==treads);
    Check(bands()==1,"Muerta's first Wraith Band can still build Treads through a matching pair");
    read.Inventory.Add(new Found(band,new Rectangle(1565,1321,81,60),1));
    read.Inventory.Add(new Found(band,new Rectangle(1565,1390,77,53),1));
    Check(bands()==2,"Two Bands cover Vambrace and leave the spare bare");
    read.Inventory.Add(new Found("item_dc_vambrace",new Rectangle(1477,1257,81,60),1));
    Check(bands()==0&&read.Display(false,true).Any(m=>m.ItemId=="item_dc_vambrace"&&m.Upgrade==treads),
       "Finish Vambrace to clear both Band icons");
    var run=new Run{Hero="npc_dota_hero_muerta",Gold=50,Lives=2,Owned={"item_boots"}};
    foreach(bool heart in new[]{false,true}){
       var opening=run.Clone();
       if(heart)opening.AddRelic("eldwurms_heart");
       var plan=new Coach(opening).Forecast();
       Check(plan.Loadout.CoreItems.Contains(ballista)&&!plan.Loadout.EndgameItems.Contains(quiver)&&
          plan.CoreParts.Contains(quiver)&&plan.CoreParts.Contains("item_dragon_lance"),
          "Muerta · Ballista is core with or without Slyrak's Heart · "+plan.FinalBuild);
       Check(plan.FocusId==quiver&&plan.Focus=="Enchanted Quiver → Ballista"&&
          plan.Budget.Contains("2,700")&&plan.Budget.Contains("2,650 short"),
          "Muerta · keep the Quiver purchase and its own shortfall");
       opening.Owned.Add(quiver);
       var next=new Coach(opening).Forecast();
       Check(next.Loadout.CoreItems.Contains(ballista)&&!next.BuildGoals.Contains(quiver)&&
          new Requirements(next.Loadout,opening).Reserved[quiver].Contains(ballista),
          "Muerta · reserve the purchased Quiver for Ballista");
    }
    log("Muerta · Enchanted Quiver into Ballista before and after Slyrak's Heart");
 }
 static void CheckRistulsDevotion(Action<string> log){
    const string aura="item_ristuls_devotion",vlads="item_vladmir";
    var run=new Run{Hero="npc_dota_hero_largo",Stage=5,Gold=4000,Lives=2,Relics={"oyo_malt_draught"}};
    Func<RunPlan> plan=()=>new Coach(run).Forecast();
    var guard=plan();
    Check(guard.Direction==BuildPlan.Guard&&guard.Loadout.CoreItems.Contains(aura)&&guard.BuildGoals.Contains(aura),
       "Frontline Largo plans Ristul's Devotion · "+guard.FinalBuild);
    var shop=new Vision.ShopScan{Recipes={Quote(vlads,2200)}};
    var read=new Reading{State=run,Shop=shop,Backstage=guard};
    read.Facts.Screen="Shop";
    Check(read.Display(false,true).Any(m=>m.ItemId==vlads&&m.Upgrade==aura&&!m.Gear),
       "Vladmir's Offering points to Ristul's Devotion");
    run.Owned.Add(vlads);
    read.Inventory.Add(new Found(vlads,new Rectangle(1477,1257,81,60),1));
    read.RefreshPlan();
    Check(read.Display(false,true).Single(m=>m.ItemId==vlads&&m.Upgrade==aura).Gear,
       "Keep the owned Vladmir's and skip the spare shop copy");
    run.Owned.AddRange(new[]{"item_splintmail","item_voodoo_mask"});
    Check(Decide(run,new Vision.ShopScan{Recipes={Quote(aura,500)}}).ItemId==aura,"Finish the affordable team aura");
    run.Owned.Clear();run.Owned.Add(aura);
    Check(plan().Loadout.EndgameItems.Contains(aura)&&!plan().BuildGoals.Contains(aura)&&
       !new Coach(run).Items().Any(p=>p.Id==aura||p.Id==vlads),"Keep the completed aura without rebuilding it");
    run.Owned.Clear();run.Relics.Clear();
    Check(plan().Direction==BuildPlan.Aid&&plan().Loadout.CoreItems.Contains(aura),"Team sustain also plans Ristul's");
    run.AllyAuras.Add(aura);
    var covered=plan();
    Check(!covered.Loadout.EndgameItems.Contains(aura)&&!covered.BuildGoals.Contains(aura),"One Ristul's per team");
    run.IgnoredAuras.Add(aura);
    var original=plan().Loadout;
    Check(original.CoreItems.Contains(aura),"Restore the aura after correcting the scoreboard");
    run.Review=new StrategyReview.Decision{Stamp=StrategyReview.Stamp(run),core=covered.Loadout.EndgameItems,
       alternatives=new string[0],reason="fit"};
    Check(plan().Loadout.CoreItems.Contains(aura),"A review cannot remove the team's aura");
    run.Review=null;
    int slot=Array.IndexOf(original.EndgameItems,aura);
    string replacement=original.Options(slot,"").First(o=>o.Enabled).Id;
    Check(original.Choose(run,slot,replacement)&&plan().Loadout.EndgameItems[slot]==replacement&&
       plan().Loadout.CoreItems.Contains(aura),"Keep the manual choice and use another open slot for Ristul's");
    for(int i=1;i<ItemPins.EscapeSlot;i++)run.SetEndgamePins(run.EndgamePins.With(i,covered.Loadout.EndgameItems[i]));
    Check(plan().Loadout.EndgameItems.SequenceEqual(covered.Loadout.EndgameItems)&&!plan().BuildGoals.Contains(aura),
       "Four explicit item choices take priority over the automatic aura");
    log("Ristul's Devotion · frontline and sustain, owned components, team coverage and manual choices");
 }
 static void CheckHeroCore(Action<string> log){
    const string scepter="item_ultimate_scepter",aura="item_ristuls_devotion",booster="item_point_booster";
    var run=new Run{Hero="npc_dota_hero_largo",Stage=5,Gold=2273,Lives=0,Relics={"oyo_malt_draught"},
       Owned={"item_wizard_hat","item_fluffy_hat","item_boots","item_ring_of_protection","item_wind_lace"}};
    Func<RunPlan> plan=()=>new Coach(run).Forecast();
    var guard=plan();
    Check(guard.Direction==BuildPlan.Guard&&guard.Loadout.CoreItems.Take(2).SequenceEqual(new[]{aura,scepter})&&
       guard.BuildGoals.Contains(scepter)&&guard.CoreParts.Contains(booster),
       "Largo · keep Ristul's and Scepter core with Oyo Malt Draught · "+guard.FinalBuild);
    var read=new Reading{State=run,Backstage=guard,Shop=new Vision.ShopScan{Singles={Quote(booster,1200)}}};
    read.Facts.Screen="Shop";
    Check(read.Display(false,true).Any(m=>m.ItemId==booster&&m.Upgrade==scepter),"Point Booster leads to Largo's Scepter");
    run.Owned.Clear();run.Owned.Add(scepter);
    var done=plan();
    Check(done.Loadout.CoreItems.Contains(scepter)&&!done.BuildGoals.Contains(scepter)&&
       !done.Loadout.Needs.Missing.ContainsKey(scepter),"Keep a completed Scepter without buying it twice");
    run.Owned.Clear();run.Relics.Clear();
    var sustain=plan().Loadout;
    int slot=Array.IndexOf(sustain.EndgameItems,scepter);
    Check(slot>0&&sustain.CoreItems.Contains(scepter),"Team sustain Largo also builds Scepter");
    var swap=sustain.Alternates.First(id=>sustain.Options(slot,"").Any(o=>o.Id==id&&o.Enabled));
    var drop=sustain.EndgameItems.ToArray();drop[slot]=swap;
    run.Review=new StrategyReview.Decision{Stamp=StrategyReview.Stamp(run),core=drop,alternatives=new string[0],reason="fit"};
    Check(plan().Loadout.CoreItems.Contains(scepter),"A review cannot drop Largo's Scepter");
    var order=sustain.EndgameItems.ToArray();
    order[slot]=order[4];order[4]=scepter;
    run.Review.core=order;
    var reordered=plan().Loadout;
    Check(reordered.EndgameItems.SequenceEqual(order)&&reordered.CoreItems.Take(2).SequenceEqual(new[]{aura,scepter}),
       "Reordering the row keeps Largo's core priorities");
    run.Review=null;
    Check(sustain.Choose(run,slot,swap)&&plan().Loadout.EndgameItems[slot]==swap&&
       plan().Loadout.CoreItems.Contains(scepter)&&plan().Loadout.CoreItems.Contains(aura),
       "Move Scepter to an open slot around a manual choice");
    for(int i=1;i<ItemPins.EscapeSlot;i++)run.SetEndgamePins(run.EndgamePins.With(i,drop[i]));
    Check(plan().Loadout.EndgameItems.SequenceEqual(drop)&&!plan().BuildGoals.Contains(scepter),
       "Four explicit choices override the Scepter default");
    run.ResetItems();run.AllyAuras.Add(aura);
    Check(plan().Loadout.CoreItems.First()==scepter&&!plan().Loadout.EndgameItems.Contains(aura),
       "Ally coverage frees the aura slot without dropping Scepter");
    log("Largo · Scepter with and without the team aura, completed gear, review and manual choices");
    var attack=new Run{Hero="npc_dota_hero_muerta",Stage=5,Lives=2};
    var damage=new Coach(attack).Forecast().Loadout;
    Check(damage.CoreItems.Contains("item_mjollnir")&&damage.CoreItems.Contains("item_dc_ballista")&&
       !damage.EndgameItems.Contains("item_hydras_breath"),"Muerta · promote Mjollnir without taking Dragon Lance away from Ballista");
    attack.Hero="npc_dota_hero_hoodwink";
    Check(!new Coach(attack).Forecast().Loadout.EndgameItems.Contains("item_mjollnir"),
       "Hoodwink · respect the chapter exclusion for a frequent finish");
    log("Hero rankings · majority finishes outside the role pool, competing recipes and chapter exclusions");
 }
 static void CheckSouvenirRoles(Action<string> log){
    var ids=DB.Names.Keys.Where(k=>k.StartsWith(Vision.RelicPrefix)).Select(k=>k.Substring(Vision.RelicPrefix.Length))
       .Concat(DB.Data.Guides.heroes.Values.SelectMany(s=>s.souvenirs.Select(row=>row.souvenir))).Distinct().ToArray();
    foreach(var id in ids){
       var roles=SouvenirRoles.For(id);
       Check(roles.Full!="Unrated"&&roles.Full.Split('·').Length==roles.Compact.Split('·').Length,
          "Cover each souvenir and preserve all its roles in the overlay · "+id);
    }
    Check(SouvenirRoles.For("healing_hammer").Full=="Attack · Support"&&
       SouvenirRoles.For("gorgons_gem").Full=="Frontline · Spellcaster"&&
       SouvenirRoles.For("shopkeepers_favor").Full=="Any role","Show hybrid roles and flexible economy picks");
    var run=new Run{Hero="npc_dota_hero_lina"};
    var read=new Reading{State=run,HoverItem="gorgons_gem",Backstage=new Coach(run).Forecast()};
    var icon=new Rectangle(730,430,80,80);
    read.RewardCards.Add(read.HoverItem,icon);
    foreach(bool door in new[]{true,false}){
       read.DoorPrize=door;
       var label=read.Display(false,true).Single(m=>m.Souvenir!=null).Souvenir;
       Check(label.Details.Contains(label.Roles.Full)&&label.Roles.Full.Contains("Frontline · Spellcaster"),
          "Keep all roles visible on opening and later rewards");
    }
    read.RewardCards.Clear();
    read.Shop=new Vision.ShopScan();
    read.Shop.Specials.Add(new Vision.Shelf(read.HoverItem,900,icon,Rectangle.Empty){Relic=true});
    var paid=read.Display(false,true).Single(m=>m.Souvenir!=null).Souvenir;
    Check(paid.Paid&&paid.Details.Contains(paid.Roles.Full)&&paid.Details.Any(line=>line.StartsWith("Bought")),
       "Show roles alongside the paid offer evidence");
    log("Souvenir roles · "+ids.Length+" entries, hybrid effects, rewards and paid offers");
 }
 static void CheckStrategy(Action<string> log){
    CheckSouvenirRoles(log);
    CheckHeroCore(log);
    CheckRistulsDevotion(log);
    CheckItemChoices(log);
    CheckSnapfireEndgame(log);
    CheckMuertaBallista(log);
    CheckGemReward(log);
    CheckPanelItems(log);
    CheckShopUpgrades(log);
    CheckLinaPriority(log);
    CheckShardGrades(log);
    CheckShopHistory(log);
    var lina=new Run{Hero="npc_dota_hero_lina",Spent=8,Ranks=new[]{3,2,1,2,0,0,0}};
    var guide=new Coach(lina);
    Func<Pick> keeno=()=>guide.Vendors().First(p=>p.Id.StartsWith("tonko."));
    Check(keeno().Id=="tonko.cooldown_reduction"&&keeno().Why=="Video 13:12","Lina starts with the adjusted Keeno choice");
    Check(guide.NextSkill()=="lina_dragon_slave_dc","Lina 3/2/1/2 finishes Dragon Slave");
    lina.AddRelic("splintered_bolt");
    Check(keeno().Id=="tonko.cooldown_reduction"&&keeno().Why.Contains("Laguna Blade")&&keeno().Source=="splintered_bolt",
       "Keeno favors repeated Laguna Blade casts with Splintered Bolt");
    Check(guide.NextSkill()=="lina_dragon_slave_dc","Splintered Bolt keeps Dragon Slave first when Laguna is locked");
    lina.ObserveRanks(new[]{3,5,1,2});
    Check(guide.NextSkill()=="lina_dragon_slave_dc","A fifth Light Strike Array rank cannot unlock Laguna early");
    lina.ObserveRanks(new[]{4,2,1,2});
    Check(guide.NextSkill()=="lina_light_strike_array","Switch to Light Strike Array after Dragon Slave");
    lina.ObserveRanks(new[]{4,4,1,2});
    Check(guide.NextSkill()=="lina_laguna_blade","Prioritize the next available Laguna Blade rank");
    log("Lina · max priority with early Laguna Blade and bonus ranks");
    CheckAppUpdate(log);
    Check(ReviewKey.Valid("sk-proj-"+new string('x',40))&&!ReviewKey.Valid("sk-short")&&
       !ReviewKey.Valid("sk-proj-"+new string('x',40)+" bad")&&!ReviewKey.Valid(null),"Validate masked key input locally");
    foreach(string hero in DB.Heroes){
       var plan=new Coach(new Run{Hero=hero,Stage=1,Gold=900,Lives=2}).Forecast();
       Check(plan.AugmentTargets.Length>=6&&plan.AugmentTargets.Length<=8,hero+" · modifier goals");
       Check(plan.KeyAugments.SetEquals(plan.AugmentTargets.Take(3))&&plan.AugmentTargets.All(id=>
          plan.AugmentIcon(id)==Coach.AugmentSkill(id,hero)||DB.Names.ContainsKey(plan.AugmentIcon(id))),
          hero+" · key targets and icons");
       foreach(var target in plan.AugmentTargets){
          var words=Coach.AugName(target,hero).Split('·');
          var card=new Vision.AugmentCard{Rarity="rare",Lines=new List<Readout>{Line(words[0].Trim(),1730,220)}};
          if(words.Length>1){
             var stat=words.Last().Trim();
             if(stat=="Cooldown Mana Cost"){
                card.Lines.Add(Line("Cooldown: -16%",1730,256));card.Lines.Add(Line("Mana Cost: -8%",1730,276));
             }else card.Lines.Add(Line(stat+": +2",1730,256));
          }
          Check(Vision.IsAugmentTarget(card,plan),hero+" · star for "+target);
       }
       Check(plan.Loadout.Alternates.Length<=2&&plan.Loadout.EndgameItems.All(k=>DB.Names.ContainsKey(k)),hero+" · valid goals");
       Check(plan.FinalItems.Distinct().Count()==6&&plan.FinalItems.Contains("Wind Waker"),hero+" · six slots from the first shop · "+plan.FinalBuild);
       foreach(var relic in new[]{"dragon_shells","eldwurms_heart"}){
          var pivot=new Run{Hero=hero,Stage=8,Relics={relic}};
          var loadout=new Coach(pivot).Forecast().Loadout;
          Check(loadout.EndgameItems.Distinct().Count()==6&&loadout.EndgameItems.First()==loadout.Boots&&loadout.EndgameItems.Last()==FinalBoss.Wind&&
             loadout.EndgameItems.Count(EndgamePlan.IsFootwear)==1&&
             !loadout.EndgameItems.Any(id=>RecipePaths.Parents(id,hero).Any()),
             hero+" · six finished items after "+relic+" · "+string.Join(",",loadout.EndgameItems));
       }
       for(int stage=1;stage<=13;stage++){
          var model=new Coach(new Run{Hero=hero,Stage=stage,Gold=2000,Lives=2});
          var stock=model.Items();
          var goals=model.Loadout;
          var direction=new BuildPlan(model.R).Direction;
          if(direction==BuildPlan.Guard||direction==BuildPlan.Aid)
             Check(goals.CoreItems.Contains("item_ristuls_devotion"),hero+" · team aura at round "+stage);
          if(model.S.wins>=150&&model.S.build_path.Any(x=>x.item=="item_ultimate_scepter"&&x.share>.5))
             Check(goals.CoreItems.Contains("item_ultimate_scepter"),hero+" · Scepter in most winning builds at round "+stage);
          var needs=new Requirements(goals,model.R);
          Check(!goals.EndgameItems.Concat(goals.Alternates).Any(id=>RecipePaths.Parents(id,hero).Any()),
             hero+" · use finished items in final slots and alternatives · round "+stage);
          Check(goals.CoreItems.Contains(FinalBoss.Wind)==(stage>=9)&&
             needs.Missing.ContainsKey(FinalBoss.Wind)==(stage>=9)&&
             needs.Missing.ContainsKey(FinalBoss.Euls)==(stage>=9)&&
             (stage>=9||!stock.Any(p=>FinalBoss.IsEscape(p.Id)||FinalBoss.IsEscape(p.Goal))),
             hero+" · start the Wind Waker path at 3-1 · round "+stage);
          Check(goals.EndgameItems.Distinct().Count()==6&&goals.EndgameItems.Last()==FinalBoss.Wind&&
             goals.EndgameItems.Count(EndgamePlan.IsFootwear)==1&&RecipePaths.Craftable(goals.Boots,hero)&&
             !goals.Alternates.Any(EndgamePlan.IsFootwear),hero+" · round "+stage+" · "+string.Join(",",goals.EndgameItems));
       }
    }
    log("Six distinct slots including one boots path and Wind Waker · "+DB.Heroes.Count()+" heroes × 13 rounds");
    var snap=new Run{Hero="npc_dota_hero_snapfire",Stage=6,Gold=5300,Lives=2,Spent=9,Ranks=new[]{4,1,2,2,0,0,0}};
    snap.AddRelic("dragon_shells");
    snap.Owned.AddRange(new[]{"item_boots","item_aether_lens","item_kaya_and_sange","item_octarine_core","item_black_king_bar","item_void_stone"});
    var forecast=new Coach(snap).Forecast();
    Check(forecast.Loadout.CoreItems.Contains("item_dc_spell_prism")&&forecast.Loadout.CoreItems.Length==3,
       "Spell Prism is a caster goal · "+forecast.FinalBuild);
    var shopItems=new Coach(snap).Items();
    Check(shopItems.Any(p=>p.Id=="item_ring_of_health"&&p.Goal=="item_dc_spell_prism"),"Ring of Health advances Spell Prism");
    Check(!shopItems.Any(p=>p.Id=="item_void_stone"&&p.Goal==FinalBoss.Wind),"No second Void Stone for Wind Waker in stage 2");
    var late=snap.Clone();late.Stage=9;
    Check(new Coach(late).Items().Any(p=>p.Id=="item_void_stone"&&p.Goal!=null),"Second Void Stone needed in stage 3");
    snap.Owned.Add("item_void_stone");
    Check(!new Coach(snap).Items().Any(p=>p.Id=="item_void_stone"&&p.Goal!=null),"Stop at two Void Stones");
    log("Nested parts and independent allocation");
    var picks=new Coach(snap).Relics();
    Check(picks.First(p=>p.Id=="autocannon").Why.Contains("Dragon Shells")&&picks.First(p=>p.Id=="autocannon").Why.Contains("Conditional"),"Explain Autocannon without assuming the bonus stacks");
    Check(new Coach(snap).Forecast().FinalItems.Length==6,"Snapfire full build");
    var read=new Reading{State=snap,Backstage=new Coach(snap).Forecast(),Shop=new Vision.ShopScan()};
    read.Shop.Recipes.Add(new Vision.Shelf("item_dc_quickening_charm",2500,new Rectangle(632,249,88,68),Rectangle.Empty));
    read.Shop.Recipes[0].Parts.Add(new Vision.Shelf("item_ring_of_health",700,new Rectangle(518,390,80,60),Rectangle.Empty));
    var screen=read.Display(false,true);
    read.HoverItem="item_ring_of_health";
    Check(read.Display(false,true).Last().Parts.Id=="item_ring_of_health","Hover a leaf part to see its upgrades");
    Check(screen.Any(m=>m.ItemId=="item_ring_of_health"&&m.Upgrade=="item_dc_spell_prism"),"Show Spell Prism beside Ring of Health");
    var sniper=new Run();
    double before=new Coach(sniper).Items().First(x=>x.Id=="item_dc_ballista").Score;
    sniper.Owned.Add("item_dragon_lance");
    var changed=new Coach(sniper).Items();
    Check(changed.All(x=>x.Id!="item_dragon_lance")&&changed.First(x=>x.Id=="item_dc_ballista").Score>before,
       "Upgrade bonus "+before+" to "+changed.First(x=>x.Id=="item_dc_ballista").Score+" "+string.Join("/",changed.Where(p=>p.Id=="item_dragon_lance").Select(p=>p.Why)));
    var run=new Run{Hero=snap.Hero,Stage=6,Gold=3100,Lives=2};
    run.AddRelic("dragon_shells");
    var original=new Coach(run).Forecast().Loadout;
    var session=new StrategyReview();
    Check(session.Request(run,false)==null,"Private by default");
    var empty=run.Clone();empty.Relics.Clear();
    Check(session.Request(empty,true)==null,"Opening the guide never sends a paid review");
    var request=session.Request(run,true);
    var payload=new System.Web.Script.Serialization.JavaScriptSerializer().DeserializeObject(request.Body) as Dictionary<string,object>;
    Check((string)payload["model"]=="gpt-6-luna"&&!(bool)payload["store"]&&
       (string)((Dictionary<string,object>)payload["reasoning"])["effort"]=="none","GPT-6 Luna · fast structured review without response storage");
    Check(request!=null&&request.Body.Contains(run.Hero)&&!request.Body.Contains("Gold")&&!request.Body.Contains("cost")&&!request.Body.Contains("profile"),"Only strategic game facts");
    var noKey=new StrategyReview(()=>false,_=>{throw new Exception("Private mode cannot dispatch");});
    noKey.Observe(empty);noKey.Observe(run);
    var timeout=new System.Threading.Tasks.TaskCompletionSource<string>();
    var offline=new StrategyReview(()=>true,_=>timeout.Task);
    var localChoice=new Coach(run).Items().First().Id;
    offline.Observe(empty);offline.Observe(run);
    Check(offline.Status=="Reviewing"&&new Coach(run).Items().First().Id==localChoice,"Keep deciding while waiting");
    timeout.SetResult(null);offline.Observe(run);
    Check(noKey.Status=="Key missing"&&offline.Status=="Local plan"&&!session.Accept(run,request,"{bad")&&
       new Coach(run).Items().First().Id==localChoice&&run.Review==null,"No key, timeout or invalid reply keeps local choice");
    var proposed=new[]{original.Boots}.Concat(original.EndgameItems.Skip(1).Take(4).Reverse()).Concat(new[]{FinalBoss.Wind}).ToArray();
    var json=new System.Web.Script.Serialization.JavaScriptSerializer();
    string proposal=json.Serialize(new {core=proposed,alternatives=original.Alternates,reason="fit"});
    var response=json.Serialize(new {status="completed",output=new[]{new {content=new[]{new {type="output_text",text=proposal}}}}});
    Check(StrategyReview.Extract(response)==proposal&&StrategyReview.Extract(response.Replace("completed","incomplete"))==null,"Ignore incomplete responses");
    run.Gold+=90;
    Check(session.Request(run,true)==null,"Rerolls never request a review");
    Check(!session.Accept(run,request,proposal.Replace(FinalBoss.Wind,"item_lesser_crit")),"No removing escape");
    var noBoots=json.Serialize(new {core=proposed.Select(id=>id==original.Boots?original.Alternates.First():id),
       alternatives=new string[0],reason="fit"});
    Check(!session.Accept(run,request,noBoots),"A review cannot drop the only pair of boots");
    var skillChange=run.Clone();skillChange.Ranks[0]++;
    Check(!session.Accept(skillChange,request,proposal),"Ignore a reply after a skill change");
    var socketChange=run.Clone();socketChange.Sockets=new[]{new SocketInvestment("item_boots",1,0,"Rare","bonus")};
    Check(!session.Accept(socketChange,request,proposal),"Ignore a reply after a socket change");
    Check(session.Accept(run,request,proposal),"Local proposal passes");
    var reviewed=new Coach(run).Forecast().Loadout;
    Check(reviewed.Change!=null&&reviewed.EndgameItems[0]==original.Boots&&reviewed.EndgameItems[1]==original.EndgameItems[4],"Review changes priority between boots and escape");
    run.AddRelic("autocannon");
    Check(!session.Accept(run,request,proposal)&&new Coach(run).Forecast().Loadout.Change==null,"Stale proposal rejected");
    Check(session.Request(run,true)!=null&&session.Request(run,true)==null,"One review after souvenir");
    run.Owned.Add("item_boots");
    Check(session.Request(run,true)==null,"No review for starter");
    run.Owned.Add("item_octarine_core");
    Check(session.Request(run,true)!=null,"Review completed major item");
    run.Stage=9;
    Check(session.Request(run,true)!=null,"New stage review");
    var example=new Coach(snap);
    var wishlistRun=new Run{Hero=snap.Hero,Stage=2,Diff=5};wishlistRun.AddRelic("dragon_shells");
    var wishlist=new Coach(wishlistRun);
    Check(wishlist.Forecast().Wishlist.Contains("shopkeepers_favor")&&
       new SouvenirEvidence(wishlist,"shopkeepers_favor").End.Value=="+13.79%",
       "Only show the signed difference from the Tier 4+ hero baseline");
    var measured=CombinationResults.Compare(snap,"autocannon");
    Check(measured.Contains("-6.39%")&&measured.Contains("limited"),"Measured pair vs same hero and held set · "+measured);
    var evidence=new SouvenirEvidence(example,"autocannon");
    Check(!evidence.Key&&evidence.Overall.Count(c=>c=='%')==1&&evidence.Purchase.Count(c=>c=='%')==1,"Separate overall and paid differences");
    Check(evidence.Overall.StartsWith("-3.85%")&&evidence.Purchase.StartsWith("-2.34%"),
       "Measure against the same Tier 4+ Snapfire baseline before rounding · "+evidence.Overall+" · "+evidence.Purchase);
    var build=DB.Version;
    try{
       DB.Version="99999";
       Check(SouvenirEvidence.Outdated&&CombinationResults.Caption.Contains("build"),"Flag a new game build on both evidence sources");
    }finally{DB.Version=build;}
    Check(!forecast.KeySouvenirs.Contains("side_gunner"),"An attack scaling souvenir cannot get a win rate star for a confirmed caster");
    Check(forecast.AugmentTargets.Length>=6&&!forecast.AugmentTargets.Take(3).Any(id=>id.Contains("lil_shredder")),"Spell plan prioritizes spell modifiers");
    var one=snap.Clone();one.Owned.Remove("item_void_stone");
    var view=new Reading{State=one,Backstage=new Coach(one).Forecast(),Shop=new Vision.ShopScan(),HoverItem="item_pers"};
    Check(view.Display(false,true).Last().Parts.Rows.Any(t=>t.Id=="item_void_stone"&&t.Have),
       "The first Void Stone is available to Perseverance before stage 3");
    view.State=late;view.Backstage=new Coach(late).Forecast();
    var conflict=view.Display(false,true).Last().Parts;
    Check(conflict.Warning!=null&&conflict.Warning.Contains("Void Stone")&&conflict.Warning.Contains("Eul")&&
       !conflict.Rows.Any(t=>t.Id=="item_void_stone"&&t.Have),"Respect Eul's reservation while inspecting Perseverance");
    view.HoverItem=FinalBoss.Euls;
    Check(view.Display(false,true).Last().Parts.Rows.Any(t=>t.Id=="item_void_stone"&&t.Have),"Allocate the first stone once to Eul's");
    view.HoverItem="item_pers";view.State=late.Clone();view.State.Owned.Add("item_void_stone");
    Check(view.Display(false,true).Last().Parts.Warning==null,"A spare Void Stone is usable on the other path");
    var scan=new Vision.ShopScan();
    var first=new Vision.Shelf("item_bracer",150,new Rectangle(20,30,32,24),Rectangle.Empty);
    var second=new Vision.Shelf("item_bracer",850,new Rectangle(95,30,32,24),Rectangle.Empty);
    scan.Singles.AddRange(new[]{first,second,new Vision.Shelf("item_null_talisman",300,Rectangle.Empty,Rectangle.Empty),
       new Vision.Shelf("item_null_talisman",300,Rectangle.Empty,Rectangle.Empty)});
    Check(RecipePaths.Best("item_dc_vambrace",new string[0],snap.Hero,scan).SequenceEqual(new[]{"item_null_talisman","item_null_talisman"}),"Use each sale quote once");
    Check(RecipePaths.Best("item_dc_vambrace",new[]{"item_bracer"},"npc_dota_hero_sniper").SequenceEqual(
       new[]{"item_wraith_band","item_wraith_band"}),"Use the hero's starter without a confirmed second limited offer");
    view.HoverItem=second.Id;view.HoverSlot=second;view.Shop=scan;
    Check(view.Display(false,true).Last().Parts.Price==850,"Inspect the exact hovered copy");
    var buy=new Mark(second.Icon,"BUY"){PurchasePrice=850,ItemId=second.Id};
    Check(scan.Visible(buy),"The second copy is readable");
    scan.Singles.Remove(second);
    Check(!scan.Visible(buy),"Another copy cannot replace an obscured ingredient");
    Check(!scan.Visible(new Mark(first.Icon,"PIN"){ShopPin=true}),"Do not mark an obscured pin");
    var missing=DB.Names.Keys.Where(k=>k.StartsWith(Vision.RelicPrefix)).Select(k=>k.Substring(Vision.RelicPrefix.Length))
       .Except(picks.Select(p=>p.Id)).Except(snap.Relics).First();
    using(var frame=new Bitmap(2560,1440)){
       var eye=new Vision();eye.Arm(snap.Hero,true);
       var lines=new List<Readout>{Line("Choose your free souvenir",1180,270),Line(DB.Name(missing),730,560),
          Line(picks[0].Label,1180,560),Line(picks[1].Label,1630,560)};
       var cards=eye.Evaluate(lines,new Plane(frame),snap.Clone(),new Profile());
       var labels=cards.Display(false,true).Where(m=>m.Souvenir!=null).ToArray();
       Check(labels.Length==3&&labels.Single(m=>m.ItemId==missing).Souvenir.Evidence.End.Value=="No data"&&
          labels.All(m=>m.Box.Bottom<560)&&!cards.Display(true,true).Any(m=>m.Souvenir!=null),
          "A valid reward without a statistical row remains visible · "+cards.Summary);
    }
 }
 static void CheckShardGrades(Action<string> log){
    var shard=new Vision.Shelf("item_aghanims_shard",-1,new Rectangle(1730,615,67,48),new Rectangle(1708,587,357,151));
    var store=new Vision.ShopScan{Specials={shard}};
    foreach(var hero in DB.Heroes){
       var coach=new Coach(new Run{Hero=hero,Stage=4,Lives=2,Gold=407});
       var offers=coach.Items(store);
       var read=new Reading{State=coach.R,Shop=store,Backstage=new RunPlan(coach,offers)};
       var badge=read.Display(false,true).Single(m=>m.ItemId==shard.Id&&m.Grade!=null);
       var pick=offers.Single(p=>p.Id==shard.Id);
       Check(badge.Grade==Vision.ValueGrade(pick.Score),hero+" · Shard badge matches the current shop ranking");
    }
    var hood=new Run{Hero="npc_dota_hero_hoodwink",Stage=4};
    hood.AddRelic("bandits_net");
    var visit=new Reading{State=hood,Shop=store,Backstage=new Coach(hood).Forecast()};
    Func<Mark> rank=()=>visit.Display(false,true).SingleOrDefault(m=>m.Grade!=null);
    var grade=rank();
    Check(grade!=null&&grade.Grade=="D"&&grade.Box.Left>1998&&shard.Area.Contains(grade.Box)&&visit.Primary==null,
       "Hoodwink sees a low Shard grade clear of its name even if the price is unreadable");
    visit.State=new Run{Hero="npc_dota_hero_oracle",Stage=4};
    visit.Backstage=new Coach(visit.State).Forecast();
    Check(rank().Grade=="S","Oracle prioritizes the Shard");
    shard.Disabled=true;
    Check(rank()==null,"Do not grade a sold Shard");
    shard.Disabled=false;store.Specials.Clear();store.Singles.Add(shard);
    Check(rank().Grade=="S"&&!visit.Display(true,true).Any(m=>m.Grade!=null),"Grade a standalone Shard only when badges are visible");
    log("Shard · "+DB.Heroes.Count+" heroes, standalone and limited offers, unreadable price and sold card");
 }
 static void CheckShopHistory(Action<string> log){
    const string staff="item_force_staff",boots="item_dc_force_boots";
    var recipe=Quote(staff,1200);
    recipe.Pinned=true;recipe.Pin=new Rectangle(653,192,37,37);
    recipe.Parts.Add(new Vision.Shelf("item_staff_of_wizardry",-1,Rectangle.Empty,Rectangle.Empty){Owned=true,Disabled=true});
    recipe.Parts.Add(Quote("item_fluffy_hat",250));
    var shop=new Vision.ShopScan{Recipes={recipe}};
    Func<Run,string,Reading> visit=(state,item)=>{
       var read=new Reading{State=state.Clone()};
       var bag=new List<Found>();
       if(item!=null)bag.Add(new Found(item,new Rectangle(1500,1260,80,60),1));
       new Vision(true).Grid(read,shop,1440,new Coach(read.State),bag,n=>n);
       return read;
    };
    using(var image=new Bitmap(2560,1440)){
       var screen=new Plane(image);
       foreach(var hero in DB.Heroes){
          var run=new Run{Hero=hero,Stage=8,Gold=407,Lives=1,Owned={boots,"item_octarine_core"}};
          run.AddRelic("shopkeepers_favor");
          Check(!visit(run,"item_aether_lens").Marks.Any(m=>m.Title.StartsWith("UNPIN")),
             hero+" · remembered Force Boots alone cannot unpin Force Staff");
          Check(visit(run,boots).Marks.Any(m=>m.Title=="UNPIN · Force Staff"&&m.Why.Contains("Force Boots")),
             hero+" · identify the visible upgrade containing Force Staff");
          var eye=new Vision();eye.Arm(hero);
          var intro=new List<Readout>{Line(DB.Name(hero),773,1218),Line("INTRO",1180,0),Line("UP NEXT: STAGE 1-1",1180,84),
             Line("Claim your door prize",70,220),Line("Choose your free souvenir!",520,450)};
          var start=eye.Evaluate(intro,screen,run,new Profile()).State;
          Check(start.Hero==hero&&start.Owned.Count==0&&start.Relics.Count==0&&start.Stage==1,
             hero+" · a new intro drops the previous build");
          start.Owned.Add("item_boots");
          Check(eye.Evaluate(intro,screen,start,new Profile()).State.Owned.Contains("item_boots"),
             hero+" · repeat intro frames keep the new inventory");
          var coach=new Coach(start);
          var op=coach.DoorPrizes.FirstOrDefault(o=>o.picked>0&&o.wr.HasValue&&o.offered>0);
          if(op==null)continue;
          var reward=new Reading{State=start,DoorPrize=true,HoverItem=op.option,Backstage=coach.Forecast()};
          reward.RewardCards.Add(op.option,new Rectangle(730,430,80,80));
          var door=reward.Display(false,true).Single(m=>m.Souvenir!=null).Souvenir;
          var notes=door.Details;
          Check(door.DoorDelta!=null&&door.Picked!=null&&notes.Any(n=>n.Contains(" · End "))&&
             notes.Any(n=>n.StartsWith("Door ")&&n.Contains(" pp")&&n.Contains("% picked"))&&
             notes.Any(n=>n.Contains(" picks in ")),hero+" · distinguish opening results, popularity and final ownership");
          reward.DoorPrize=false;
          Check(reward.Display(false,true).Single(m=>m.Souvenir!=null).Souvenir.DoorDelta==null,
             hero+" · no opening stats on later choices");
       }
    }
    var hood=new Run{Hero="npc_dota_hero_hoodwink",Stage=8,Gold=407,Lives=1};
    hood.AddRelic("bandits_net");
    Check(!visit(hood,"item_aether_lens").Marks.Any(m=>m.Title.StartsWith("UNPIN")),
       "The shop's owned Staff of Wizardry counts toward the pinned recipe");
    log("Shop history · "+DB.Heroes.Count+" heroes, opening evidence and Force Staff pin with a visible component or upgrade");
 }
}
}
