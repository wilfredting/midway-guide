using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
namespace Midway {
public class Pick {
 public string Id,Why;public double Score;
 internal Row Dialog;
 internal bool VendorSkip;
 internal string Goal,Source; // A stage or souvenir goal, also carried by a direct ingredient.
 public Pick(string id,double value,string why){Id=id;Why=why;Score=value;}
 public string Label{get{return DB.Name(Id);}}
}
public class Run {
 internal readonly object Session=new object(); // Shared by frame clones only.
 internal StrategyReview.Decision Review;
 string hero=DB.Sniper;
 public string Hero{get{return hero;}set{if(hero!=value){hero=value;ResetItems();}}}
 internal ItemPins EndgamePins=ItemPins.Empty;
 internal void SetEndgamePins(ItemPins pins){
    EndgamePins=pins;Note=null;Review=null;
 }
 internal void ResetItems(int slot=-1){SetEndgamePins(slot<0?ItemPins.Empty:EndgamePins.With(slot,null));}
 public int Diff=5,Stage=1,Gold=-1,Lives=-1,Spent=0;
 public bool FinalShop{get{return Stage>=13;}}
 public bool CanUseFreeRoll{get{return Stage>=9&&Gold>=(FinalShop?500:900);}}
 public List<string> Owned=new List<string>(),Team=new List<string>();
 internal bool ManualTeam;
 // A lineup contains every confirmed pick. Team remains the other players
 // relative to a known player or, for replay guidance, the current view.
 internal string[] Lineup=new string[0];
 internal string[] DraftLocks=new string[0];
 internal string Mine,Viewing;
 internal void SetLineup(IEnumerable<string> ids,string mine,string view){
    Lineup=ids.Distinct().ToArray();
    Mine=Lineup.Contains(mine)?mine:null;
    Viewing=Lineup.Contains(view)?view:null;
    string focus=Mine??Viewing;
    if(!ManualTeam)Team=focus==null&&Lineup.Length==4?new List<string>():Lineup.Where(h=>h!=focus).ToList();
 }
 internal int[] AllyLives={-1,-1,-1};
 internal int TeamLives{get{return Lives<0||AllyLives.Any(n=>n<0)?-1:Lives+AllyLives.Sum();}}
 internal bool NeedsTeamLife {get{return (Stage%4==0||FinalShop)&&TeamLives>=0&&TeamLives<(Stage>=12?5:3);}}
 internal PlanNote Note;
 internal PinnedOffer Pin;
 internal ShopBudget Budget;
 public HashSet<string> Relics=new HashSet<string>(),Passed=new HashSet<string>();
 internal HashSet<string> IgnoredRelics=new HashSet<string>();
 internal void AddRelic(string id){IgnoredRelics.Remove(id);Relics.Add(id);}
 internal void RemoveGear(string id){if(Relics.Remove(id))IgnoredRelics.Add(id);else if(Owned.Remove(id))Sockets=Sockets.Where(t=>t.Id!=id).ToArray();}
 public HashSet<string> AllyAuras=new HashSet<string>(),AddedAuras=new HashSet<string>(),IgnoredAuras=new HashSet<string>();
 internal Dictionary<string,string> AuraOwners=new Dictionary<string,string>();
 internal string AuraLabel(string id){
    string owner;
    return (Covered(id)?"✓  ":"")+DB.Name(id)+(AuraOwners.TryGetValue(id,out owner)?"  ·  "+owner:AddedAuras.Contains(id)?"  ·  Manual":"");
 }
 public bool Covered(string id){
    if(id=="item_dc_boots_of_bearing")id="item_boots_of_bearing"; // Midway uses the base texture.
    return AddedAuras.Contains(id)||AllyAuras.Contains(id)&&!IgnoredAuras.Contains(id);
 }
 // A shared aura does not remove the value of a stackable active or personal spell sustain.
 public bool AvoidDuplicate(string id){
   return Covered(id)&&id!="item_bloodstone"&&id!="item_boots_of_bearing"&&id!="item_dc_boots_of_bearing"&&
       id!="item_mekansm"&&id!="item_guardian_greaves"&&id!="item_crimson_guard"&&
       id!="item_dc_vermillion_robe"&&id!="item_dc_ofrenda";
 }
 internal SocketInvestment[] Sockets=new SocketInvestment[0];
 internal int SocketWeight(string id){return Sockets.Where(t=>t.Id==id).Sum(t=>t.Weight);}
 public int[] Ranks=new int[7];
 internal int LevelButtons; // Bit per skill, valid only for the current HUD.
 internal int BasicCap{get{return Hero.EndsWith("_invoker")?7:4;}}
 internal static int VisibleRankLimit(string hero,int slot){
    return hero.EndsWith("_invoker")?7:slot>=3?4:5;
 }
 int RankedPoints(){
    // Keep the full bonus for augment advice, but a fifth basic pip
    // didn't cost a point and cannot unlock the next ultimate rank.
    return Ranks.Take(3).Sum(n=>Math.Min(n,BasicCap))+Ranks.Skip(3).Sum();
 }
 // Manually entering a point total projects a build. It cannot confirm
 // which of those spells the player actually learned.
 internal int Projected;
 internal bool Learned(string skill){
    int i=Array.IndexOf(DB.Skills[Hero],skill);
    return i>=0&&Ranks[i]>0&&(Projected&(1<<i))==0;
 }
 internal void ObserveRanks(int[] seen){
    // Preserve points spent on attributes, which have no visible pips.
    int attributes=Math.Max(0,Spent-RankedPoints());
    for(int i=0;i<seen.Length;i++)if(seen[i]>=0){
       Ranks[i]=seen[i];
       Projected&=~(1<<i);
    }
    Spent=attributes+RankedPoints();
 }
 public Run Clone(){var r=(Run)MemberwiseClone();r.AllyLives=(int[])AllyLives.Clone();r.Owned=Owned.ToList();r.Team=Team.ToList();r.Relics=new HashSet<string>(Relics);r.IgnoredRelics=new HashSet<string>(IgnoredRelics);r.Passed=new HashSet<string>(Passed);r.Ranks=(int[])Ranks.Clone();r.AllyAuras=new HashSet<string>(AllyAuras);r.AuraOwners=new Dictionary<string,string>(AuraOwners);r.AddedAuras=new HashSet<string>(AddedAuras);r.IgnoredAuras=new HashSet<string>(IgnoredAuras);return r;}
}
public class Coach {
 public readonly Feed F;public readonly Stats S;public readonly Run R;
 public static string[] Levels={"","Clown","Joker","Jester","Harlequin","Puppet King","Insanity"};
 static bool In(string h,string set){return (" "+set+" ").Contains(" "+h.Substring(14)+" ");}
 public static bool Front(string h){return In(h,"axe legion_commander kunkka shredder spirit_breaker mars dawnbreaker largo ursa");}
 public static bool Carry(string h){return In(h,"sniper muerta troll_warlord marci legion_commander ursa kez windrunner gyrocopter arc_warden mirana");}
 public static bool Aid(string h){return In(h,"oracle dazzle largo dawnbreaker keeper_of_the_light bex");}
 public static string Role(string h){return Front(h)?"Frontline":Carry(h)?"Boss damage":Aid(h)?"Sustain":"Wave clear";}
 public Coach(Run r){R=r;F=DB.Data;S=F.Guides.heroes[r.Hero];}
 public List<Pick> Rank(IEnumerable<string> heroes,bool favorHarderClear,List<string> cleared){
   var pool=F.Guides;var picks=new List<Pick>();double avg=pool.wr;
   var team=R.Team.Distinct().Where(DB.Heroes.Contains).Take(3).ToArray();
   foreach(string h in heroes.Distinct()){
     // Both team fit and courier priority must start with uncleared heroes.
     if(cleared.Contains(h)||team.Contains(h)||!pool.heroes.ContainsKey(h))continue;
     var stat=pool.heroes[h]; double score=stat.wr,synergy=0,best=0;
     string reason=Role(h)+" · strong Tier 4+ record";
     foreach(var mate in team){
       var pair=stat.teammates.FirstOrDefault(x=>x.hero==mate); if(pair==null||!pair.wr.HasValue)continue;
       double delta=(pair.wr.Value-stat.wr-(pool.heroes[mate].wr-avg))*pair.n/(pair.n+140.0);
       synergy+=delta;
       if(delta>best){reason="Pairs well with "+DB.Name(mate);best=delta;}
     }
     score+=synergy/Math.Max(1,Math.Sqrt(team.Length));
     if(team.Length>=2){
       if(!team.Any(Carry)&&Carry(h)){score+=.036;reason="Adds boss damage";}
       if(!team.Any(Front)&&Front(h)){score+=.039;reason="Adds a front line";}
       if(!team.Any(Aid)&&Aid(h)){score+=.019;reason="Adds team sustain";}
       if(team.Count(Carry)>=2&&Carry(h)&&!Front(h))score-=.019;
     }
     if(favorHarderClear&&team.Length>=2&&team.Average(t=>pool.heroes[t].wr)>avg+.03 && stat.wr<avg){
        score+=.009;reason="Strong team for a harder clear";
     }
     picks.Add(new Pick(h,score,reason));
   }
   return picks.OrderByDescending(x=>x.Score).ThenBy(x=>x.Label).ToList();
 }
 public static double Evidence(Row x,double baseline){
    if(x==null||!x.wr.HasValue)return 0;
    int n=Math.Max(x.n,Math.Max(x.picked,x.bought));
    return Math.Max(-.17,Math.Min(.17,x.wr.Value-baseline))*n/(n+150.0);
 }
 bool HasLink(string relic,string skill){return DB.Links.ContainsKey(relic)&&DB.Links[relic].Contains(skill);}
 internal HeroStrategy Strategy{get{return HeroStrategy.For(R.Hero);}}
 // These early-unlock tooltips omit the fourth rank granted by the others.
 static readonly HashSet<string> EarlyOnly=new HashSet<string>(
   "tiny_boat aviators_radio kraws_old_faithful barbed_plate dragon_shells aether_echoes springstep_boots false_prophets_manuscripts gleaming_hammer".Split(' '));
 internal bool CanLearn(int k){
   if(k<0)return false;
   // A visible button is stronger evidence than inferred hero level or caps.
   if(R.LevelButtons!=0)return (R.LevelButtons&(1<<k))!=0;
   if(k<3)return R.Ranks[k]<Math.Min(R.BasicCap,R.Spent/2+1);
   string spell=DB.Skills[R.Hero][k];
   bool early=R.Relics.Any(id=>DB.Early.Contains(id)&&HasLink(id,spell));
   bool extra=early&&R.Relics.Any(id=>DB.Early.Contains(id)&&!EarlyOnly.Contains(id)&&HasLink(id,spell));
   return R.Ranks[k]<Math.Min(extra?4:3,(R.Spent+1)/6+(early?1:0));
 }
 public string NextSkill(){
   var skills=DB.Skills[R.Hero];
   return Strategy.SkillPriority(R).FirstOrDefault(id=>CanLearn(Array.IndexOf(skills,id)))
       ??(R.Spent>=14?"special_bonus_attributes":null);
 }
 internal void Advance(string id){
   R.LevelButtons=0;
   int k=Array.IndexOf(DB.Skills[R.Hero],id);if(k>=0)R.Ranks[k]++;
   R.Spent++;
 }
 internal void SetPoints(int points){
    R.LevelButtons=0;R.Ranks=new int[7];R.Spent=0;
    while(R.Spent<points)Advance(NextSkill());
    R.Projected=(1<<DB.Skills[R.Hero].Length)-1;
 }
 internal List<Pick> Plan(){
   string next=NextSkill();
   return Strategy.SkillPriority(R).Select(id=>{
     int k=Array.IndexOf(DB.Skills[R.Hero],id);
     string rank=((R.Projected&(1<<k))!=0?"Estimated rank ":"Rank ")+R.Ranks[k];
     return new Pick(id,0,(id==next?"Next point   ·   ":"")+rank);
   }).ToList();
 }
 internal Row[] DoorPrizes{get{
    Row[] rows;
    return S.dialogs.TryGetValue("DoorPrize",out rows)?rows:new Row[0];
 }}
 internal bool AtDoor{get{return R.Stage==1&&R.Relics.Count==0;}}
 public List<Pick> Relics(){return Relics(AtDoor);}
 internal List<Pick> Relics(bool opening){
    var plan=new BuildPlan(R);
    var result=new List<Pick>();
    var openings=opening?DoorPrizes:new Row[0];
    var starters=opening?Strategy.Starters:new string[0];
    var extra=openings.Select(o=>o.option).Where(id=>id!=null).Concat(starters)
       .Except(S.souvenirs.Select(s=>s.souvenir)).Select(id=>new Row{souvenir=id});
    foreach(var x in S.souvenirs.Concat(extra)){
       string id=x.souvenir;if(R.Relics.Contains(id))continue;
       var op=openings.FirstOrDefault(o=>o.option==id);
       // A common opening is weak evidence. Keep its frequency out of
       // subsequent rewards and never substitute end results at the door.
       double frequency=opening?(op==null?0:op.pick_rate*.02):Math.Min(.15,x.rate);
       double value=.4+(SouvenirEvidence.Outdated?.35:1)*(Evidence(opening?op:x,S.wr)*2+frequency);
       // The sheet is an ordered preference, never a second replay sample.
       int rank=Array.IndexOf(starters,id);
       if(rank>=0)value+=.06-.02*rank;
       string why=opening?(op==null?"No opening sample":"Tier 4+ · door prize"):"Fits this hero’s clear history";
       var fit=new SouvenirEvidence(this,id);
       double affinity=0;
       for(int i=0;i<DB.Skills[R.Hero].Length;i++){
         var skill=DB.Skills[R.Hero][i];if(!HasLink(id,skill))continue;
         if(R.Ranks[i]>0||R.Relics.Any(z=>HasLink(z,skill))){
            double bonus=.022*R.Ranks[i]+.06;
            // Two shared ability names do not establish two interactions.
            affinity=fit.Rating=="Conditional"?Math.Max(affinity,bonus*.5):affinity+bonus;
            why="Boosts "+DB.Name(skill);
         }
         if(opening&&R.Spent==0&&DB.Early.Contains(id)){value+=.12;why="Early "+DB.Name(skill);}
       }
       if(plan.Invested&&plan.Matches(id)){value+=.065;why=plan.Direction+" · "+SouvenirItems.Primary(id);}
       value+=affinity;
       if(fit.Rating!="Neutral")why=fit.Fit;
       else if(rank>=0)why=Strategy.StarterNote(id);
       result.Add(new Pick(id,value+fit.Adjustment,why));
    }
    return result.OrderByDescending(x=>x.Score).ToList();
 }
 // The free reward pool includes drops and opening choices. A paid
 // souvenir needs its own evidence from actual limited shop offers.
 internal IEnumerable<Pick> PaidRelics(){
    var plan=new BuildPlan(R);

    foreach(var sale in S.lto??new Row[0]){
       if(sale.item==null||!sale.item.StartsWith(Vision.RelicPrefix)||sale.offered<=0||sale.bought<=0)continue;
       string id=sale.item.Substring(Vision.RelicPrefix.Length);
       if(R.Relics.Contains(id))continue;
       if(id=="goblins_greed"&&(Aid(R.Hero)||R.Stage>4))continue;
       if(id=="shopkeepers_favor"&&R.Stage>=9)continue;
       bool linked=DB.Skills[R.Hero].Any(k=>R.Learned(k)&&HasLink(id,k));
       double rate=sale.take_rate*sale.offered/(sale.offered+150.0);
       double score=.09+(SouvenirEvidence.Outdated?.35:1)*(rate*.52+.4*Evidence(sale,S.wr))+(linked?.07:0);
       var fit=new SouvenirEvidence(this,id);
       score+=fit.Adjustment;
       if(fit.Key&&fit.Rating!="Conflicting"&&(linked||plan.Matches(id)))score+=.10;
       if(score<.23)continue;
       yield return new Pick(id,score,fit.Rating!="Neutral"?fit.Fit:linked?"Boosts a learned skill":Math.Round(100*sale.take_rate)+"% bought · Tier 4+");
    }
 }
 public Pick SouvenirUpgrade(bool legendary){
    if(R.Relics.Count==0)return null;
    double bonus=0;
    foreach(var relic in R.Relics){
      var upgrades=S.augments.Where(x=>x.augment.StartsWith("relic_"+relic+"_")).ToList();
      if(upgrades.Count>0)bonus+=upgrades.Average(x=>Evidence(x,S.wr))*.7;
      if(DB.Links.ContainsKey(relic))foreach(var s in DB.Links[relic]){
        int k=Array.IndexOf(DB.Skills[R.Hero],s);if(k>=0)bonus+=.015*R.Ranks[k];
      }
    }
    string why=R.Relics.Count==1?"Upgrade "+DB.Name(R.Relics.First()):"Random upgrade across "+R.Relics.Count+" souvenirs";
    // The Gem has one augment. On a spell build its mana leech also
    // refills the damage barrier. Only credit that synergy for a sure target.
    if(legendary&&R.Relics.Count==1&&R.Relics.Contains("gorgons_gem")&&new BuildPlan(R).Casting){
       bonus+=.11;
       why=DB.Name("gorgons_gem")+" · +15% mana leech";
    }
    return new Pick(legendary?"legendary_souvenir_augment":"rare_souvenir_augment",(legendary?.62:.50)+bonus/R.Relics.Count,why);
 }
 // Invoked spells have no separate rank pips. Require each contributing
 // orb to be confirmed, even when a souvenir affects more than one spell.
 static readonly Dictionary<string,string[]> Invoked=new Dictionary<string,string[]>{
    {"invoker_cold_snap_dc",new[]{"invoker_quas"}},
    {"invoker_ice_wall",new[]{"invoker_quas","invoker_exort"}},
    {"invoker_alacrity",new[]{"invoker_wex","invoker_exort"}},
    {"invoker_chaos_meteor",new[]{"invoker_wex","invoker_exort"}},
    {"invoker_sun_strike_dc",new[]{"invoker_exort"}},
    {"invoker_deafening_blast",new[]{"invoker_quas","invoker_wex","invoker_exort"}}
 };
 // Kez's second stance has distinct modifier names but shares ranks
 // and souvenir links with the corresponding primary skills.
 static readonly Dictionary<string,string> StanceSkills=new Dictionary<string,string>{
    {"kez_shodo_sai","kez_kazurai_katana"},
    {"kez_falcon_rush","kez_echo_slash"},
    {"kez_talon_toss","kez_grappling_claw"}
 };
 internal static string AugmentSlot(string skill){
    string slot;
    return skill!=null&&StanceSkills.TryGetValue(skill,out slot)?slot:skill;
 }
 internal static IEnumerable<string> AugmentSpells(string hero){
    var skills=DB.Skills[hero];
    if(hero=="npc_dota_hero_kez")return skills.Concat(StanceSkills.Keys);
    return hero=="npc_dota_hero_invoker"?skills.Concat(Invoked.Keys):skills;
 }
 internal static int AugmentRank(Run run,string skill){
    if(skill==null)return 0;
    skill=AugmentSlot(skill);
    if(run.Learned(skill))return run.Ranks[Array.IndexOf(DB.Skills[run.Hero],skill)];
    string[] orbs;
    if(run.Hero!="npc_dota_hero_invoker"||!Invoked.TryGetValue(skill,out orbs)||!orbs.All(run.Learned))return 0;
    return orbs.Min(orb=>run.Ranks[Array.IndexOf(DB.Skills[run.Hero],orb)]);
 }
 // Only called for a confirmed skill. Multiple souvenirs can share it,
 // but their link is one reason to prefer the same augment.
 internal double AugmentAffinity(string skill,out string source){
    skill=AugmentSlot(skill);
    var links=R.Relics.Where(id=>HasLink(id,skill)).OrderBy(id=>id,StringComparer.Ordinal).ToArray();
    source=links.FirstOrDefault();
    if(source==null)return 0;
    var plan=new BuildPlan(R);
    source=links.FirstOrDefault(plan.Matches)??source;
    return (links.Length==1?.08:.10)+(plan.Invested&&plan.Matches(source)?.045:0);
 }
 public List<Pick> Augments(){
    var list=new List<Pick>();
    var build=new BuildPlan(R);
    var focus=new HashSet<string>(build.Links());
    foreach(var a in S.augments.Concat(S.scrolls??new Row[0]).GroupBy(a=>a.augment).Select(g=>g.First())){
       if(String.IsNullOrEmpty(a.augment)||a.augment.StartsWith("eldritch_",StringComparison.Ordinal))continue;
       var value=.22+Evidence(a,S.wr)*1.1+Math.Min(.3,a.rate*.55+a.take_rate*.28);
       string why="Fits "+DB.Name(R.Hero),source=null;
       if(a.augment.StartsWith("relic_",StringComparison.Ordinal)){
          source=R.Relics.FirstOrDefault(s=>a.augment.StartsWith("relic_"+s+"_",StringComparison.Ordinal));
          if(source==null)continue;
          value+=.28;why="Improves "+DB.Name(source);
       }
       string skill=AugmentSkill(a.augment,R.Hero);
       int rank=AugmentRank(R,skill);
       if(rank>0){
          value+=rank*.026+AugmentAffinity(skill,out source);
          if(focus.Contains(AugmentSlot(skill)))value+=.10;
          if(source!=null)why="Pairs with "+DB.Name(source);
       }
       if(a.augment=="support_all"||a.augment=="support_adjacent"){
          why=a.augment=="support_all"?"Choose gear with a positive augment":"Place beside a positive augment";
       }else if(a.augment=="item_active_bonus"||a.augment=="item_extra_charge"){
         var slot=(a.hosts??new string[0]).Where(R.Owned.Contains).Concat(R.Owned)
              .FirstOrDefault(id=>SocketRules.Supports(a.augment,id));
         if(slot==null){why="Hold for an eligible active item";value-=.2;}
         else{why="Socket in "+DB.Name(slot)+" if open";value+=.07;}
       }else if(a.hosts!=null&&a.hosts.Length>0){
        var slot=SocketRules.Preferred(S,a,R.Owned);if(slot!=null)value+=.07;
        var preferred=slot??a.hosts.FirstOrDefault(id=>SocketRules.Supports(a.augment,id));
        if(preferred!=null)why=source==null?"Socket in "+DB.Name(preferred)+" if open":DB.Name(source)+" · "+DB.Name(preferred);
       }
       if(skill!=null&&rank==0){
          why=Invoked.ContainsKey(skill)?"Hold until the required orbs are learned":"Hold until the skill is learned";
          if(R.Spent>0)value-=.20;
       }
       list.Add(new Pick(a.augment,value,why){Source=source});
    }
    return list.OrderByDescending(x=>x.Score).ToList();
 }
 static string AugmentStem(string skill){
    if(skill=="largo_dc_catchy_lick")return "largo_catchy_lick";
    if(skill=="largo_song_fight_song")return "largo_fight_song";
    if(skill=="troll_warlord_whirling_axes_ranged")return "troll_warlord_whirling_axes";
    return skill.EndsWith("_dc",StringComparison.Ordinal)?skill.Substring(0,skill.Length-3):skill;
 }
 internal static string AugmentSkill(string id,string hero){
    if(string.IsNullOrEmpty(id))return null;
    id=id.Replace("_dc_","_").Replace("hoodwink_bushwack_","hoodwink_bushwhack_");
    return AugmentSpells(hero).Where(s=>{
       var stem=AugmentStem(s);
       return id==stem||id.StartsWith(stem+"_",StringComparison.Ordinal);
    }).OrderByDescending(s=>s.Length).FirstOrDefault();
 }
 public static string AugName(string id,string hero){
    string printed;
    if(DB.Names.TryGetValue("item_dark_carnival_affix_"+id,out printed))return printed;
    var k=id.Replace("_dc_","_").Replace("hoodwink_bushwack_","hoodwink_bushwhack_")
       .Replace("AbilityCooldown","cooldown").Replace("AbilityManaCost","mana_cost").Replace("AbilityCastRange","cast_range");
    var s=AugmentSkill(id,hero);
    if(s!=null){
       int offset=AugmentStem(s).Length;
       return k.Length==offset?DB.Name(s):DB.Name(s)+" · "+DB.Name(k.Substring(offset+1));
    }
    k=k.Replace(hero.Substring(14)+"_","");return DB.Name(k);
 }
 // A completed upgrade already supplies the earlier steps in its build.
 // Count actual loose components separately from parts consumed by a recipe.
 internal static HashSet<string> BuiltInto(IEnumerable<string> owned){
   var used=new HashSet<string>();
   var pending=new Queue<string>(owned);
   while(pending.Count>0){
     string[] parts;
     if(!DB.Parts.TryGetValue(pending.Dequeue(),out parts))continue;
     foreach(string part in parts)if(!string.IsNullOrEmpty(part)&&used.Add(part))pending.Enqueue(part);
   }
   return used;
 }
 internal static bool DamageItem(string id){
   return Regex.IsMatch(id,@"^item_(dragon_lance|hydras_breath|greater_crit|lesser_crit|monkey_king_bar|maelstrom|mjollnir|desolator|butterfly|dc_ballista|moon_shard|silver_edge|bloodthorn|daedalus)$");
 }
 internal static bool UtilityItem(string id){
   return Regex.IsMatch(id,@"^item_(pavise|solar_crest|force_staff|glimmer_cape|mekansm|holy_locket|arcane_boots)$");
 }
 internal static bool Starter(string id){
   return id=="item_bracer"||id=="item_null_talisman"||id=="item_wraith_band";
 }
 public RunPlan Forecast(){return new RunPlan(this,Items());}
 internal EndgamePlan Loadout;
 public List<Pick> Items(){return Items(null);}
 internal List<Pick> Items(Vision.ShopScan shop){
   var map=new Dictionary<string,Pick>();int rd=R.Stage;
   Action<string,double,string> add=(k,sc,why)=>{
      if(String.IsNullOrEmpty(k)||R.Owned.Contains(k)||!k.StartsWith("item_")||
         k.StartsWith("item_dark_carnival_")||!DB.Names.ContainsKey(k))return;
      if(!map.ContainsKey(k)||map[k].Score<sc)map[k]=new Pick(k,sc,why);
   };
   foreach(var r in S.shop.Concat(S.lto??new Row[0])){
     if(r.item==null||r.item.Contains("_relic_"))continue;
     add(r.item,.13+Math.Min(.26,r.take_rate*.65*r.offered/(r.offered+15.0))+Evidence(r,S.wr)*.75,"Often bought when offered");
   }
   // Holding an item at a checkpoint does not establish when to buy it.
   foreach(var a in S.items) add(a.item,.16+Math.Min(.3,a.rate*.48)+Evidence(a,S.wr)*.62,"Useful late in winning runs");
   foreach(var a in S.build_path) add(a.item,.36+Math.Min(.4,a.share*.54)-Math.Max(0,a.round-rd-1)*.026,"Core item for "+DB.Name(R.Hero));
   Strategy.Prioritize(R,map);
   var used=BuiltInto(R.Owned);
   foreach(var id in used)map.Remove(id);
   var plan=new BuildPlan(R);
   bool damage=Carry(R.Hero)&&!plan.Casting;
   foreach(var p in map.Values){
      if(damage&&DamageItem(p.Id)&&p.Goal==null){p.Score+=.14;p.Why="Boss damage · "+DB.Name(R.Hero);}
      if(damage&&UtilityItem(p.Id)&&p.Goal==null)p.Score-=.18;
      if(rd>=7&&Starter(p.Id))p.Score-=.34;
   }
   SouvenirItems.Prioritize(R,Strategy,map);
   plan.Adapt(map);
   // Defer the parent before scoring its components. Shared parts can still
   // earn priority from another recipe, such as Void Stone for Aether Lens.
   var boss=new FinalBoss(R);
   foreach(string key in map.Keys.Where(k=>boss.Skip(k)||boss.Skip(map[k].Goal)||!F.Guides.Equipment.Contains(k)||!RecipePaths.InPool(k,R.Hero,shop)&&
      !F.Guides.Obtainable(k,R.Hero)).ToArray())
      map.Remove(key);
   foreach(var p in map.Values.ToList()){
      if(!RecipePaths.InPool(p.Id,R.Hero,shop)){
         p.Goal=null;p.Why="Limited offer only";
         if(shop==null||!shop.Specials.Any(t=>!t.Conflict&&t.Id==p.Id))p.Score=Math.Min(.12,p.Score);
         continue;
      }
      if(p.Goal!=null&&!RecipePaths.InPool(p.Goal,R.Hero,shop)){p.Goal=null;p.Why="Available component";}
      if(R.AvoidDuplicate(p.Id)){p.Score*=.15;p.Why="Ally already has this aura";continue;}
      if(Strategy.Discouraged(p.Id,rd))continue;
      if(DB.Parts.ContainsKey(p.Id)){
        var components=RecipePaths.Best(p.Id,R.Owned,R.Hero,shop);
        if(components.Length==0)continue;
        int have=components.GroupBy(x=>x).Sum(g=>Math.Min(g.Count(),R.Owned.Count(k=>k==g.Key)));
        if(have>0){
           p.Score+=have*.125;
           string part=DB.Name(components.First(x=>R.Owned.Contains(x)));
           if(p.Source!=null)p.Why=(Strategy.Timing(p.Id,rd)!=null?"Video "+Strategy.Chapter+" · ":"")+DB.Name(p.Source)+" · "+part+" owned";
           else if(p.Goal==p.Id&&Strategy.Timing(p.Id,rd)==null)p.Why="Builds on "+part;
           else if(p.Goal!=null)p.Why="Video "+Strategy.Chapter+" · "+part+" owned";
           else p.Why=have==components.Length?"Components ready · check recipe":"Builds on "+part;
        }
        if(have==components.Length&&DB.Recipe.ContainsKey(p.Id)&&DB.Cost(DB.Recipe[p.Id])>0)
           add(DB.Recipe[p.Id],p.Score+.12,"Finish "+p.Label);
        // Shared parts can still be worth buying for a different recipe.
        foreach(var c in components)if(!R.Owned.Contains(c)&&(!used.Contains(c)||!DB.Parts.ContainsKey(c))){
           double score=p.Score*.74+.05;
           Pick old;map.TryGetValue(c,out old);
           if(old!=null&&old.Goal!=null&&(old.Goal==c||old.Score>=score||p.Goal==null))continue;
           if(p.Goal==p.Id&&!R.FinalShop&&!Strategy.Discouraged(c,rd)&&!R.AvoidDuplicate(c)){
              var timing=Strategy.Timing(p.Id,rd);
              string source=(timing==null?"":"Video "+Strategy.Chapter+" · ")+p.Label+" · "+(p.Source==null?timing:DB.Name(p.Source));
              if(timing==null&&p.Source==null)source="Builds toward "+p.Label;
              map[c]=new Pick(c,score,source){Goal=p.Id,Source=p.Source};
           }else add(c,score,"Builds toward "+p.Label);
        }
      }
      if(R.Lives==0&&Regex.IsMatch(p.Id,"heart|lifesteal|satanic|hood|vanguard|bloodstone")){p.Score+=.14;p.Why="Survival with no spare lives";}
      if(R.Passed.Contains(p.Id))p.Score+=.014;
   }
   // A compatible recipe can also include a basic attack component.
   // Only retain it when the plan actually calls for the finished item.
   foreach(var part in map.Values.Where(p=>plan.Excludes(p.Id)&&(p.Goal==null||p.Goal==p.Id)).ToArray())
      map.Remove(part.Id);
   // Weight equipment for the current shop. A finished inventory is a poor opening shopping list.
   foreach(var pair in map){
     var p=pair.Value;int cost=DB.Cost(pair.Key);
     if(DB.Parts.ContainsKey(pair.Key))cost=BuildPlan.Remaining(R,pair.Key,shop);
     if(rd<=4&&cost>0){
       int budget=new[]{1000,1000,1600,2400,3200}[Math.Max(0,rd)];
       if(cost>budget)p.Score-=Math.Min(.39,(cost-budget)*.000098);
       else if(cost<=1000&&rd<=2)p.Score+=.08;
     }
     if(R.Gold>=0&&R.Gold<cost&&rd<=5)p.Score-=.055;
     if(rd>=7&&Starter(p.Id))p.Score=Math.Min(.10,p.Score);
     if(damage&&UtilityItem(p.Id)&&p.Goal==null)p.Score=Math.Min(.18,p.Score);
     if(p.Goal==null&&R.Team.Count>=2&&!R.Team.Any(Aid)&&Regex.IsMatch(pair.Key,@"lifesteal|satanic|bloodstone|vladmir|mask_of_madness")){
       p.Score+=.065;p.Why="Sustain without a healer";
     }
     if(R.Covered(p.Id)){
        p.Score=R.AvoidDuplicate(p.Id)?Math.Min(.11,p.Score):p.Score*.80;
        p.Why=R.AvoidDuplicate(p.Id)?"Ally already has this aura":"Ally has aura · consider other benefits";
     }
     if(Strategy.Discouraged(p.Id,rd)&&!plan.TryApplyVideoException(p)){
        p.Score=Math.Min(.09,p.Score);
        p.Why="Video "+Strategy.Chapter+(Strategy.Avoid.Contains(p.Id)?" · avoid":" · delay");
     }
   }
   Loadout=new EndgamePlan(R,plan,map,shop,boss);
   Loadout.Needs.Rank(R,plan,map,used);
   boss.Prioritize(map);
   return map.Values.Where(p=>p.Id.StartsWith("item_recipe_")||F.Guides.Equipment.Contains(p.Id)&&
      (F.Guides.Obtainable(p.Id,R.Hero)||RecipePaths.InPool(p.Id,R.Hero,shop)))
      .OrderByDescending(p=>p.Goal!=null&&p.Score>=.23).ThenByDescending(p=>p.Score).ToList();
 }
 public Pick Shop(List<Pick> offers,Dictionary<string,int> prices,int roll,bool canLock){
   if(R.Gold<0)return null;
   var boss=new FinalBoss(R);
   offers=offers.Where(p=>!FinalBoss.IsEscape(p.Id)||boss.Active&&!boss.Skip(p.Id)&&!(boss.HasEuls&&p.Id==FinalBoss.Euls))
       .OrderByDescending(p=>boss.Active&&FinalBoss.IsEscape(p.Id)?p.Id==FinalBoss.Wind?3:2:p.Goal!=null&&p.Score>.24?1:0).ToList();
   var ready=offers.FirstOrDefault(o=>prices.ContainsKey(o.Id)&&prices[o.Id]>0&&prices[o.Id]<=R.Gold);
   var wish=offers.FirstOrDefault();
   if(wish==null)return null;
   if(R.Lives==0&&offers.Any(p=>p.Id=="life")&&R.Gold>=800)return new Pick("life",1,"Recover a spare life");
   if(canLock&&boss.Active&&!boss.HasEuls&&FinalBoss.IsEscape(wish.Id)&&R.Lives>=2&&!R.NeedsTeamLife&&
      !R.FinalShop&&prices.ContainsKey(wish.Id)&&prices[wish.Id]>R.Gold&&prices[wish.Id]-R.Gold<=900&&
      (ready==null||!FinalBoss.IsEscape(ready.Id)))return new Pick(wish.Id,wish.Score,"Pin · final boss escape");
   if(ready!=null&&ready.Id!="life"&&!FinalBoss.IsEscape(ready.Id)&&(R.Pin==null||!R.Pin.Matches(R,ready.Id))){
      string delay=BuildPlan.Delay(R,R.Gold,prices[ready.Id]);
      if(delay!=null)return new Pick("save",0,delay);
   }
   if(ready!=null&&(ready.Score>.24||R.FinalShop&&ready.Score>=.18||R.Stage<=3)){
     if(!R.FinalShop&&R.Gold>=0&&R.Lives==1&&R.Stage>=9&&prices.ContainsKey(ready.Id)&&R.Gold-prices[ready.Id]<800&&ready.Score<.43)return new Pick("save",0,"Reserve gold for a life");
     return ready;
   }
   if(R.FinalShop)return roll==0&&R.CanUseFreeRoll?new Pick("reroll",0,"Last shop · use a free reroll"):new Pick("done",0,"Last shop · no useful buy in reach");
   if(roll==0&&R.CanUseFreeRoll&&R.Stage==12){
     var target=Items().FirstOrDefault(p=>p.Score>=.23&&DB.Cost(p.Id)>0&&DB.Cost(p.Id)<=R.Gold&&
        (R.Owned.Count<6||p.Id=="item_aghanims_shard")&&!p.Id.StartsWith("item_recipe_")&&!prices.ContainsKey(p.Id));
     if(target!=null)return new Pick("reroll",0,"Before boss · look for "+target.Label);
   }
   return new Pick("save",0,"Keep gold for the next shop");
 }
 internal string[] AugmentTargets(BuildPlan plan){
    return Augments().Where(p=>AugmentSkill(p.Id,R.Hero)!=null||p.Id.StartsWith("relic_")||
       p.Id.StartsWith("item_")||p.Id.StartsWith("support_"))
       .OrderBy(p=>plan.Secondary(AugmentSkill(p.Id,R.Hero))).Take(8).Select(p=>p.Id).ToArray();
 }
 // Keeno trades one stat away for the other. Look for a specific target
 // on a learned ability backed by an equipped souvenir or socket.
 Pick KeenoTarget(BuildPlan plan){
    if(R.Relics.Count==0&&R.Sockets.Length==0)return null;
    foreach(var id in AugmentTargets(plan)){
       string skill=AugmentSkill(id,R.Hero);
       if(skill==null||AugmentRank(R,skill)==0||plan.Secondary(skill))continue;
       string source;
       AugmentAffinity(skill,out source);
       if(source==null&&!R.Sockets.Any(s=>s.Slot<=6&&s.Effect==DB.Name(skill)))continue;
       string stat=DB.Key(AugName(id,R.Hero).Split('·').Last());
       bool area=stat.Contains("aoe")||stat.Contains("radius")||stat.Contains("areaofeffect");
       bool cooldown=stat.Contains("cooldown");
       if(cooldown==area)continue;
       return new Pick(cooldown?"tonko.cooldown_reduction":"tonko.aoe_bonus",1,
          (cooldown?"More casts · ":"More area · ")+DB.Name(skill)){Source=source};
    }
    return null;
 }
 // Only comparable, free, single-outcome cards have a historical ALT.
 // Splashy's variants share titles and a paid choice needs a wallet check.
 internal Pick HistoricalAlternative(List<Pick> visible){
    if(visible.Count<2||visible.Any(p=>p.Dialog==null||p.Dialog.picked<150||!p.Dialog.wr.HasValue))return null;
    var ranked=visible.OrderByDescending(p=>Evidence(p.Dialog,S.wr)).ToArray();
    if(ranked[0]==visible[0]||Evidence(ranked[0].Dialog,S.wr)<=Evidence(ranked[1].Dialog,S.wr))return null;
    if(R.Lives==0&&(ranked[0].Id=="zappy.spell_amp"||ranked[0].Id=="tubby.shrink"))return null;
    return ranked[0];
 }
 public List<Pick> Vendors(){
   var plan=new BuildPlan(R);
   var list=new List<Pick>();foreach(var pair in S.dialogs){
      string group=pair.Key.ToLowerInvariant();
      var target=group=="tonko"?KeenoTarget(plan):null;
      bool comparable=group=="tonko"||group=="tubby"||group=="zappy"||group=="bashy"||group=="doozy";
      foreach(var o in pair.Value){
       string id=group+"."+o.option;
       if(id=="souvenirdealer.souvenir_augment")id="souvenirdealer.augment";
       else if(id=="souvenirdealer.buy")id="souvenirdealer.random";
       else if(id=="scrolldealer.buy_cleanse_tool")id="scrolldealer.cleanse_tool";
       else if(id=="scrolldealer.buy")id="scrolldealer.upgrade_tool";
       else if(id.StartsWith("splashy."))id=id.Split('_')[0];
       if(!DB.NPC.ContainsKey(id))continue;
       double score=.28+Evidence(o,S.wr)*1.4+o.pick_rate*.28;
       if(group=="lifebroker")continue; // The dedicated Asmodeal prompt preserves maximum lives.
       if(id=="zappy.magic_resistance"&&R.Lives==0)score+=.20;
       if(id=="souvenirdealer.augment"&&R.Relics.Count>0)score+=.1;
       if(id=="eggkeeper.take_egg"&&R.Lives==0||id=="souvenirdealer.augment"&&R.Relics.Count==0)continue;
       if(R.Lives==0&&(id=="bashy.glass_cannon"||id=="zappy.spell_amp"||id=="tubby.shrink"))continue;
       bool focus=target!=null&&target.Id==id;
       bool video=target==null&&Strategy.Favors(id,R);
       string source=focus?target.Source:SouvenirItems.VendorSource(R,id);
       string why=video?"Video "+Strategy.Chapter:"Tier 4+ · "+DB.Name(R.Hero);
       if(source!=null){
          score+=plan.Invested&&plan.Matches(source)?.16:.10;
          why=(video?why+" · ":"Pairs with ")+DB.Name(source);
       }
       if(focus)why=target.Why;
       // Keep a skipped card in the independent ALT comparison. Only a
       // confirmed Keeno target can promote it to the primary pick.
       list.Add(new Pick(id,score+(video||focus?1:0),why){Source=source,Dialog=comparable?o:null,
          VendorSkip=!focus&&Strategy.VendorSkips.Contains(id)});
      }
   }
   return list.OrderBy(p=>p.VendorSkip).ThenByDescending(p=>p.Score).GroupBy(p=>p.Id).Select(g=>g.First()).ToList();
 }
}
}
