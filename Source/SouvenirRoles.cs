using System.Collections.Generic;

namespace Midway {
// Player-facing fits from the Midway effects. A trigger and its payoff
// can favor different builds, independent of the planner's primary stat.
internal sealed class SouvenirRoles {
 internal readonly string Full,Compact;
 static readonly Dictionary<string,SouvenirRoles> byId=new Dictionary<string,SouvenirRoles>();
 static readonly SouvenirRoles unknown=new SouvenirRoles("Unrated");
 SouvenirRoles(string full,string compact=null){Full=full;Compact=compact??full;}
 static void Group(string ids,string full,string compact=null){
    var roles=new SouvenirRoles(full,compact);
    foreach(string id in ids.Split(' '))byId.Add(id,roles);
 }
 internal static SouvenirRoles For(string id){
    SouvenirRoles roles;
    return id!=null&&byId.TryGetValue(id,out roles)?roles:unknown;
 }
 static SouvenirRoles(){
    Group("blade_dance claddish_cutlass conifer_caltrops dark_rift_scythe dimensional_blade drum_magazine "+
       "eldwurms_heart gatling_core hypnotic_salts juxtapose kazurai_katana mark moon_glaive napalm_array "+
       "rage_band resonant_uchigatana sawed_off_barrel scattering_prism seed_repeater sharp_shredders "+
       "side_gunner smoldering_soul spread_shooter springstep_boots tailwind tempest_wraps trick_hatchets "+
       "veilwalkers_shroud","Attack");
    Group("aether_echoes aggrons_lucky_tibia arcane_bolt arctic_coat autocannon aviators_radio bandits_net "+
       "behemoths_sinew bloated_bilesac bombastic_ordnance boomstick captains_wheel caustic_finale chilling_cane "+
       "cluster_charge curiosity dancing_dragon death_ward deploy_turrets dragon_shells engorgers_orb "+
       "executioners_whetstone fertile_wraps flak_bombs flux_repulsor frostbite_skull frostbound_compass "+
       "ishkafels_kaleidoscope meteoric_lodestone miasma_fang moonlit_fletching nesting_urn oblivion_pendant "+
       "restless_round revenant_charm rocket_rig solar_mirror spellslinger splintered_bolt squirrel_scope "+
       "starcallers_sight swan_song_score training_scope warped_saw wheel_of_fortune wingmans_badge","Spellcaster");
    Group("block_of_cheese bottomless_gullet bristleback charge_of_darkness clasureme_cloak fire_remnant "+
       "imperators_regalia kraken_shell oyo_malt_draught red_mist_war_drum supernova veil_of_avernus "+
       "wild_raptors","Frontline");
    Group("damathryx_belt dezun_charm false_prophets_manuscripts gravediggers_cloak healing_ward "+
       "prayer_beads shadow_wave tether","Support");

    // Attacks that scale with durability, or reward staying in melee.
    Group("adepts_talon admirals_cutlass berserkers_blood bronze_legion_emblem counter_helix gummy_vitamin "+
       "heavy_dice jaw_of_the_vile kraws_old_faithful legion_standard old_pebble planeshifting_gauntlets "+
       "reverberating_gloves sunward_armor tag_team total_rebuke trample_hooves","Frontline · Attack");
    // Spell procs from attacks and attacks enabled by casting.
    Group("attunement_core bear_scouts_sash berserkers_kit blastfire_wraith brightest_core deadeye_flintlocks "+
       "dirty_claws emberfall_gauntlets lightning_hands octarine_wand overload pocket_mirror qaldins_pincer "+
       "quantum_knuckles sunbreeze_twine","Attack · Spellcaster","Attack · Caster");
    Group("bladed_fletchettes commanders_warhorn double_bubble healing_hammer hexbloom_orchid nothl_sigil "+
       "serpent_locket shadowhawks_charm solar_battery spectral_prowlers stonehall_gauntlet sunburst_quiver",
       "Attack · Support");
    Group("barbed_plate colosseum frenzied_whistle frogling_flippers gorgons_gem nishai_totem raging_rotor "+
       "rampage_paws sea_legs spare_coil spiteblood_gland stormcrafters_armor strygwyrs_tooth whirling_death "+
       "whirlwind_rig wizards_staff","Frontline · Spellcaster","Front · Caster");
    Group("bloody_stew enchantress_wisps moonstrider_saddle porters_gauntlets purification pyrebrand "+
       "royal_escort_sash","Frontline · Support","Front · Support");
    Group("celestial_saddle curse_whistle fatal_bonds fatespinners_threads froglings frosty_locket gleaming_hammer "+
       "medic_spring miniature_igloo proximity_mine pulsar_explosion pyromancers_flint resounding_gong "+
       "rift_aid_kit sanctified_shroud stomping_metronome tiny_boat","Spellcaster · Support","Caster · Support");
    Group("lifeline_chain sugarsnaps sun_beam","Frontline · Spellcaster · Support","Tank · Cast · Sup");

    // General rewards, mobility and economy don't require a specific build.
    Group("bone_guard chaotic_sacrifice goblins_greed holy_persuasion monkeys_paw nivan_dice riftshadow_crystal "+
       "runic_infusion satchel shopkeeper_voucher shopkeepers_favor shukuchi unicycle wisp_spirits","Any role");
 }
}
}
