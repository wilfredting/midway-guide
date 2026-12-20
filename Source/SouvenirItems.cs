using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
// The installed relic descriptions specify scaling. The relative weights
// below are guide preferences, not measured win rates or video claims.
internal static class SouvenirItems {
 sealed class Rule {
    internal readonly string Stat;
    internal readonly string[] Relics,Items;
    internal readonly double Weight;
    internal Rule(string stat,string relics,string items,double weight=.20){
       Stat=stat;Relics=relics.Split(' ');Items=items.Split(' ').Select(id=>"item_"+id).ToArray();
       Weight=weight;
    }
 }
 const string Attack="napalm_array trample_hooves healing_hammer counter_helix bladed_fletchettes emberfall_gauntlets "+
    "moon_glaive side_gunner kazurai_katana dark_rift_scythe claddish_cutlass stonehall_gauntlet brightest_core smoldering_soul "+
    "drum_magazine sawed_off_barrel dimensional_blade reverberating_gloves quantum_knuckles scattering_prism sharp_shredders "+
    "springstep_boots berserkers_kit rage_band hypnotic_salts legion_standard total_rebuke sunward_armor solar_battery "+
    "resonant_uchigatana nothl_sigil spread_shooter double_bubble trick_hatchets royal_escort_sash "+
    "gatling_core mark jaw_of_the_vile eldwurms_heart";
 static readonly Rule[] Rules={
    // Napalm's fire is magical but its base is attack damage. No assumption
    // that critical strikes, armor reduction or extra attacks multiply it.
    new Rule("attack damage",Attack,
       "greater_crit hydras_breath monkey_king_bar dc_ballista desolator butterfly satanic dc_trident",.26),
    new Rule("attack damage",Attack,
       "lesser_crit mage_slayer mask_of_madness phase_boots specialists_array",.10),
    new Rule("Strength","gummy_vitamin admirals_cutlass nishai_totem supernova sun_beam wild_raptors sugarsnaps bottomless_gullet frogling_flippers berserkers_blood",
       "heart sange satanic sange_and_yasha kaya_and_sange dc_trident basher black_king_bar"),
    new Rule("Intelligence","stormcrafters_armor frostbite_skull arcane_bolt deploy_turrets lightning_hands wizards_staff",
       "kaya kaya_and_sange bloodstone yasha_and_kaya veil_of_discord dc_trident wind_waker"),
    new Rule("Agility","spectral_prowlers blade_dance","butterfly yasha yasha_and_kaya sange_and_yasha dragon_lance dc_ballista"),
    new Rule("health","strygwyrs_tooth block_of_cheese veil_of_avernus riftshadow_crystal pyrebrand enchantress_wisps gravediggers_cloak oyo_malt_draught bristleback",
       "bloodstone octarine_core crimson_guard heart consecrated_wraps solar_crest dc_arcanists_armor"),
    new Rule("mana","overload gorgons_gem frenzied_whistle chilling_cane oblivion_pendant raging_rotor",
       "bloodstone octarine_core solar_crest aether_lens guardian_greaves"),
    new Rule("armor","whirling_death red_mist_war_drum","shivas_guard assault crimson_guard guardian_greaves solar_crest"),
    new Rule("attributes","caustic_finale fire_remnant wisp_spirits","ultimate_scepter skadi dc_spell_prism treads_of_ermacor"),
    new Rule("attack speed","gummy_vitamin tailwind lightning_hands counter_helix healing_hammer blade_dance tag_team berserkers_blood "+
       "juxtapose old_pebble seed_repeater octarine_wand deadeye_flintlocks veilwalkers_shroud sunburst_quiver serpent_locket "+
       "tempest_wraps blastfire_wraith hexbloom_orchid heavy_dice planeshifting_gauntlets shadowhawks_charm adepts_talon",
       "monkey_king_bar butterfly mjollnir treads_of_ermacor dc_trident assault power_treads",.19),
    new Rule("movement speed","conifer_caltrops sea_legs trample_hooves charge_of_darkness proximity_mine imperators_regalia damathryx_belt",
       "phase_boots treads_of_ermacor sange_and_yasha yasha_and_kaya dc_trident wind_waker",.16),
    new Rule("regeneration","tether purification bloody_stew pyrebrand",
       "heart guardian_greaves crimson_guard dc_spell_prism dc_arcanists_armor",.16),
    new Rule("spell amp","dancing_dragon splintered_bolt behemoths_sinew meteoric_lodestone solar_mirror resounding_gong frostbound_compass "+
       "cluster_charge flak_bombs flux_repulsor wheel_of_fortune swan_song_score starcallers_sight spare_coil miasma_fang "+
       "spiteblood_gland boomstick arctic_coat curse_whistle barbed_plate warped_saw stomping_metronome",
       "kaya kaya_and_sange yasha_and_kaya dc_trident veil_of_discord",.16),
    new Rule("more casts","rocket_rig aviators_radio wingmans_badge pyromancers_flint sunbreeze_twine deploy_turrets boomstick "+
       "bandits_net squirrel_scope captains_wheel tiny_boat bronze_legion_emblem commanders_warhorn frosty_locket miniature_igloo "+
       "ishkafels_kaleidoscope pocket_mirror lifeline_chain kraws_old_faithful whirlwind_rig revenant_charm restless_round "+
       "medic_spring bombastic_ordnance training_scope autocannon dragon_shells rift_aid_kit aether_echoes moonlit_fletching "+
       "moonstrider_saddle nesting_urn executioners_whetstone porters_gauntlets attunement_core fatespinners_threads "+
       "false_prophets_manuscripts celestial_saddle sanctified_shroud prayer_beads dezun_charm rampage_paws bear_scouts_sash "+
       "dirty_claws colosseum gleaming_hammer pulsar_explosion bloated_bilesac fertile_wraps engorgers_orb death_ward froglings curiosity aggrons_lucky_tibia",
       "dc_spell_prism octarine_core dc_quickening_charm",.12)
 };
 internal static string[] Matches(Run run,string item,string stat){
    return Rules.Where(rule=>rule.Stat==stat&&rule.Items.Contains(item)).SelectMany(rule=>rule.Relics)
       .Where(run.Relics.Contains).Distinct().OrderBy(x=>x,StringComparer.Ordinal).ToArray();
 }
 internal static string Primary(string id){
    return Rules.Where(t=>t.Relics.Contains(id)).OrderByDescending(t=>t.Weight).Select(t=>t.Stat).FirstOrDefault();
 }
 static string Source(Run run,string stat){
    if(run.Relics.Count==0||stat=="mana"&&run.Relics.Contains("berserkers_blood"))return null;
    foreach(var rule in Rules.Where(rule=>rule.Stat==stat)){
       var id=rule.Relics.FirstOrDefault(run.Relics.Contains);
       if(id!=null)return id;
    }
    return null;
 }
 internal static bool Values(Run run,string stat){return Source(run,stat)!=null;}
 // These trades offer a known stat. Do not infer Splashy's randomized
 // attributes from the title or override the chapter's preferred card.
 internal static string VendorSource(Run run,string id){
    switch(id){
       case "tonko.cooldown_reduction":return Source(run,"more casts");
       case "zappy.spell_amp":return run.Lives==0?null:Source(run,"spell amp");
       case "tubby.grow":return Values(run,"movement speed")?null:Source(run,"health");
       case "tubby.shrink":return run.Lives==0||Values(run,"health")?null:Source(run,"movement speed");
       default:return null;
    }
 }
 internal static void Prioritize(Run run,HeroStrategy strategy,Dictionary<string,Pick> map){
    if(run.Relics.Count==0)return;
    var adjusted=new HashSet<string>();
    foreach(var rule in Rules.OrderByDescending(t=>t.Weight)){
       string source=rule.Relics.FirstOrDefault(run.Relics.Contains);
       if(source==null)continue;
       if(rule.Stat=="mana"&&run.Relics.Contains("berserkers_blood"))continue;
       foreach(string id in rule.Items){
          Pick p;
          if(!map.TryGetValue(id,out p)||run.Covered(id)||strategy.Discouraged(id,run.Stage)||
             !adjusted.Add(id))continue;
          // Keep the opening plan intact. After Stage 1 a strong match
          // can compete directly with a chapter goal, along with its parts.
          bool chapter=p.Goal!=null;
          double bonus=chapter?Math.Min(.10,rule.Weight):rule.Weight;
          p.Score+=run.Stage<=4?bonus*.5:bonus;
          if(!chapter&&run.Stage>=5&&p.Score>=.60&&rule.Weight>=.14)p.Goal=id;
          p.Source=source;
          p.Why=(chapter?"Video "+strategy.Chapter+" · ":"")+DB.Name(source)+" · "+rule.Stat;
       }
    }
 }
}
}
