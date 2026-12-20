using System;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
internal sealed class PinnedOffer {
 internal readonly string Id;
 internal readonly int Stage,Price;
 internal PinnedOffer(string id,int stage,int price){Id=id;Stage=stage;Price=price;}
 internal bool Matches(Run r,string id){return Stage==r.Stage&&Id==id;}
}
// Recompute from this run's evidence on each decision. Never commit a plan
// as equipment, a purchase, a learned rank or an expected income.
internal sealed class BuildPlan {
 internal const string Attack="Attack damage",Cast="Spellcasting",Guard="Frontline",Aid="Team sustain";
 internal readonly string Direction,Reason,TeamNeed,NextBoss;
 internal readonly bool Invested;
 readonly bool caster;
 // A chapter or a popular parent recipe can suggest an attack item even
 // when the equipped build already scales spells. Apply the same constraint
 // to the build, its ingredients, and the shop's independent offer paths.
 internal bool Excludes(string id){
    if(!caster)return false;
    if(Kind(id)==Attack)return true;
    switch(id){
       case "item_yasha":case "item_sange_and_yasha":
       case "item_phase_boots":case "item_power_treads":case "item_treads_of_ermacor":
       case "item_lifesteal":case "item_blades_of_attack":case "item_mithril_hammer":
       case "item_claymore":case "item_broadsword":case "item_blade_of_alacrity":
       case "item_quarterstaff":case "item_demon_edge":case "item_javelin":
          return true;
       default:return false;
    }
 }
 internal bool Casting{get{return caster;}}
 internal bool Committed{get{return Invested||run.Relics.Any(Matches);}}
 // Individual damage sources matter even on heroes that the broad
 // roster groups as supports or casters. A matching souvenir takes priority.
 static readonly HashSet<string> attackSkills=new HashSet<string>((
    "snapfire_lil_shredder windrunner_focusfire_dc gyrocopter_flak_cannon sniper_headshot_dc sniper_take_aim_dc "+
    "muerta_gunslinger muerta_pierce_the_veil troll_warlord_fervor troll_warlord_battle_trance marci_unleash "+
    "legion_commander_moment_of_courage_dc legion_commander_gladiators_unite ursa_fury_swipes_dc ursa_overpower kez_kazurai_katana kez_echo_slash "+
    "arc_warden_magnetic_field_dc hoodwink_acorn_shot kunkka_tidebringer mars_gods_rebuke_dc lina_fiery_soul").Split(' '));
 internal bool AttackSkill(string skill){return Direction==Attack&&attackSkills.Contains(Coach.AugmentSlot(skill));}
 internal bool Secondary(string skill){
    if(skill==null||Links().Contains(Coach.AugmentSlot(skill)))return false;
    // Before committing to damage gear, Windrun is still an early survival option.
    if(skill=="windrunner_windrun_dc"&&!Committed)return false;
    if(Casting)return attackSkills.Contains(Coach.AugmentSlot(skill));
    return Direction==Attack&&DB.Skills[run.Hero].Any(attackSkills.Contains)&&!AttackSkill(skill);
 }
 readonly Run run;
 static string Kind(string id){
    if(Coach.DamageItem(id)||id=="item_satanic"||id=="item_mask_of_madness")return Attack;
    switch(id){
       case "item_slippers_of_the_abyss":case "item_specialists_array":
       case "item_dc_tomokan_ballista":case "item_dc_enchanted_quiver":return Attack;
       case "item_dc_force_boots":case "item_kaya":case "item_kaya_and_sange":case "item_yasha_and_kaya":
       case "item_octarine_core":case "item_aether_lens":case "item_dc_spell_prism":
       case "item_bloodstone":case "item_veil_of_discord":return Cast;
       case "item_heart":case "item_shivas_guard":case "item_crimson_guard":
       case "item_assault":case "item_vanguard":return Guard;
       case "item_guardian_greaves":case "item_pipe":case "item_vladmir":return Aid;
       default:return Coach.UtilityItem(id)?Aid:null;
    }
 }
 internal static int LifeReserve(Run r){
    return r.Lives==0||!r.FinalShop&&(r.Lives==1&&r.Stage>=9||r.NeedsTeamLife&&r.Lives<3)?800:0;
 }
 internal static string Delay(Run r,int gold,int cost){
    int reserve=LifeReserve(r);
    if(reserve>0&&r.Budget!=null&&r.Budget.Stage==r.Stage&&r.Budget.Life>0)reserve=r.Budget.Life;
    int left=gold-cost-reserve;
    if(left<0)return reserve>0?"Keep "+reserve+" for a life":"Not enough gold";
    if(r.FinalShop)return null;
    if(r.Pin!=null&&r.Pin.Stage==r.Stage&&!r.Owned.Contains(r.Pin.Id)&&left<r.Pin.Price)
       return "Saving for "+DB.Name(r.Pin.Id);
    var escape=new FinalBoss(r);
    return r.Stage>=11&&!escape.HasEuls&&left<escape.Estimate?"Keep gold for Eul's":null;
 }
 internal bool TryApplyVideoException(Pick item){
    if(!Invested||run.Stage<5||run.Lives<2||run.Covered(item.Id)||Kind(item.Id)!=Direction)return false;
    foreach(string stat in new[]{"attack damage","attack speed","spell amp","more casts","health","armor"}){
       if(Axis(stat)!=Direction)continue;
       var sources=SouvenirItems.Matches(run,item.Id,stat);
       if(sources.Length<2)continue;
       item.Score=.78;item.Source=sources[0];item.Goal=item.Id;
       item.Why="Video exception · "+stat+" for "+string.Join(" + ",sources.Take(2).Select(DB.Name));
       return true;
    }
    return false;
 }
 internal static int Remaining(Run r,string id,Vision.ShopScan shop=null){
    var parts=RecipePaths.Best(id,r.Owned,r.Hero,shop);
    int cost=DB.Cost(id);
    return Math.Max(0,cost-parts.GroupBy(x=>x).Sum(g=>Math.Min(g.Count(),r.Owned.Count(i=>i==g.Key))*Math.Max(0,DB.Cost(g.Key))));
 }
 static string Axis(string stat){
    switch(stat){
       case "attack damage":case "attack speed":case "Agility":return Attack;
       case "spell amp":case "Intelligence":case "mana":case "more casts":return Cast;
       case "Strength":case "health":case "armor":case "regeneration":return Guard;
       default:return null;
    }
 }
 internal BuildPlan(Run r){
    run=r;
    NextBoss=r.FinalShop?"Grand Finale":"Stage "+((r.Stage-1)/4+1)+" finale";
    var roster=r.Team.Where(DB.Heroes.Contains).Concat(new[]{r.Hero}).Distinct().ToArray();
    TeamNeed=roster.Length<4?null:!roster.Any(Coach.Aid)?Aid:!roster.Any(Coach.Front)?Guard:
       !roster.Any(Coach.Carry)?Attack:null;
    string role=Coach.Aid(r.Hero)?Aid:Coach.Carry(r.Hero)?Attack:Coach.Front(r.Hero)?Guard:Cast;
    // Wave clear alone does not establish a spell build. Start from
    // the hero's actual progression until gear and souvenirs outweigh it.
    var targets=HeroStrategy.For(r.Hero).Targets;
    if(role==Cast&&targets.Count(Coach.DamageItem)>targets.Count(id=>Kind(id)==Cast))role=Attack;
    var axes=new[]{role,Attack,Cast,Guard,Aid}.Distinct().ToArray();
    var gear=r.Owned.Where(id=>DB.Cost(id)>=1200).ToArray();
    var owned=axes.ToDictionary(k=>k,k=>gear.Where(id=>Kind(id)==k)
       .Sum(id=>1+Math.Min(1,DB.Cost(id)/5000.0)));
    string established=axes.OrderByDescending(k=>owned[k]).First();
    var signals=axes.ToDictionary(k=>k,k=>0.0);
    foreach(var relic in r.Relics.OrderBy(t=>t,StringComparer.Ordinal)){
       string axis=Axis(SouvenirItems.Primary(relic));
       if(axis==null)continue;
       string[] spells;
       double learned=DB.Links.TryGetValue(relic,out spells)?spells.Where(r.Learned)
          .Select(t=>r.Ranks[Array.IndexOf(DB.Skills[r.Hero],t)]*.18).DefaultIfEmpty().Max():0;
       var effects=new HashSet<string>{DB.Name(relic)};
       if(spells!=null)effects.UnionWith(spells.Where(r.Learned).Select(DB.Name));
       double socketBonus=r.Sockets.Where(t=>effects.Contains(t.Effect)).Sum(t=>t.Weight*(t.Slot<=6?.16:.04));
       signals[axis]+=(2+learned+Math.Min(1.5,socketBonus))/(1+signals[axis]*.45);
    }
    var strength=axes.ToDictionary(k=>k,k=>owned[k]+signals[k]+(k==role?1.1:0)+(TeamNeed==k?.45:0));
    string leading=axes.OrderByDescending(k=>strength[k]).First();
    // Later replacements have fewer fights to repay their cost.
    double margin=.35+.11*r.Stage;
    if(leading!=established&&owned[established]>=2.4){
       int price=HeroStrategy.For(r.Hero).Targets.Where(id=>Kind(id)==leading&&!r.Owned.Contains(id))
          .Select(id=>Remaining(r,id)).Where(cost=>cost>0).DefaultIfEmpty().Min();
       if(r.Gold>=0)margin+=Math.Min(1,Math.Max(0,price-r.Gold)/3500.0);
       if(r.Owned.Count>=6)margin+=.25+Math.Min(.8,r.Sockets.Where(t=>t.Slot<=6).Sum(t=>t.Weight)*.04);
    }
    Direction=owned[established]>=2.4&&strength[leading]-strength[established]<margin?established:leading;
    Invested=owned[Direction]>=2.4;
    var link=r.Relics.OrderBy(x=>x,StringComparer.Ordinal).FirstOrDefault(id=>Axis(SouvenirItems.Primary(id))==Direction);
    caster=Direction==Cast;
    Reason=Invested?"Keep "+string.Join(" + ",gear.Where(id=>Kind(id)==Direction).Take(2).Select(DB.Name)):
       link!=null?DB.Name(link)+" · "+SouvenirItems.Primary(link):"Video "+HeroStrategy.For(r.Hero).Chapter+" · "+Coach.Role(r.Hero);
 }
 internal bool Opposes(string relic){
    var axis=Axis(SouvenirItems.Primary(relic));
    return Direction==Cast&&axis==Attack||Direction==Attack&&axis==Cast;
 }
 internal bool Matches(string relic){
    return Axis(SouvenirItems.Primary(relic))==Direction;
 }
 internal IEnumerable<string> Links(){
    return run.Relics.Where(DB.Links.ContainsKey).Where(Matches).SelectMany(id=>DB.Links[id]).Distinct();
 }
 void Upgrade(Dictionary<string,Pick> map,string id){
    var parts=DB.Parts[id];
    var held=parts.Where(run.Owned.Contains).ToArray();
    if(held.Length==0||run.Owned.Contains(id)||Coach.BuiltInto(run.Owned).Contains(id)||
       HeroStrategy.For(run.Hero).Discouraged(id,run.Stage))return;
    double score=.60+.10*held.Length;
    Pick existing;
    if(map.TryGetValue(id,out existing)&&existing.Score>=score&&existing.Goal==id)return;
    map[id]=new Pick(id,score,"Build on "+string.Join(" + ",held.Select(DB.Name))){Goal=id};
 }
 internal void Adapt(Dictionary<string,Pick> map){
    var strategy=HeroStrategy.For(run.Hero);
    if(caster){
       foreach(var key in map.Keys.Where(Excludes).ToArray())map.Remove(key);
       if(run.Owned.Contains("item_sange"))Upgrade(map,"item_kaya_and_sange");
       if(run.Owned.Contains("item_boots"))Upgrade(map,"item_dc_force_boots");
    }
    if(run.Stage<=4)return;
    foreach(var p in map.Values){
       string kind=Kind(p.Id);
       if(kind==null||run.Covered(p.Id)||strategy.Discouraged(p.Id,run.Stage))continue;
       if(kind==TeamNeed&&p.Goal==null&&p.Score>=.2){p.Score+=.08;p.Why="Team needs "+TeamNeed.ToLowerInvariant();}
       if(!Invested)continue;
       if(kind==Direction&&p.Score>=.28&&DB.Cost(p.Id)>=2000){
          p.Score+=.13;
          if(p.Source==null&&p.Goal==null){
             p.Why="Keep "+(Direction==Attack?"attack":Direction.ToLowerInvariant())+" build";
             if(p.Score>=.5)p.Goal=p.Id;
          }
       }
       if(kind==Cast&&Direction==Attack||kind==Attack&&Direction==Cast){
          p.Score*=run.Stage>=9?.58:.82;
          if(p.Score<.53)p.Goal=null;
       }
    }
 }
}
}
