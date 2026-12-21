using System;
using System.Linq;
using System.Drawing;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using Fields=System.Collections.Generic.Dictionary<string,object>;

namespace Midway {
// Decode only local-player fields. Team-wide spectator payloads have
// different owners and are intentionally never flattened into this model.
internal sealed class GameSample {
 internal string Hero;
 internal int Gold=-1;
 internal readonly string[] Slots=new string[9];
 internal readonly List<string> Picks=new List<string>();
 internal readonly Dictionary<string,int> Ranks=new Dictionary<string,int>();
 static object Field(Fields obj,string name){
    object v;return obj!=null&&obj.TryGetValue(name,out v)?v:null;
 }
 static Fields Section(Fields obj,string name){return Field(obj,name) as Fields;}
 static string Text(Fields obj,string name){return Field(obj,name) as string??"";}
 static int Number(Fields obj,string name){
    object v=Field(obj,name);int n;
    return v is int?(int)v:int.TryParse(v as string,out n)?n:-1;
 }
 static string KnownHero(string id){
    if(id.EndsWith("_dc"))id=id.Substring(0,id.Length-3);
    return DB.Heroes.Contains(id)?id:null;
 }
 internal static GameSample Parse(Fields raw){
    bool spectator;
    return Parse(raw,out spectator);
 }
 internal static GameSample Parse(Fields raw,out bool spectator){
    spectator=false;
    if(raw==null)return null;
    var provider=Section(raw,"provider");var map=Section(raw,"map");
    if(Field(provider,"appid")!=null&&Number(provider,"appid")!=570)return null;
    var mode=DB.Key(Text(map,"customgamename"));
    if(mode!=""&&!mode.Contains("darkcarnival")&&!mode.Contains("midway"))return null;
    var player=Section(raw,"player");var hero=Section(raw,"hero");
    var team=Text(player,"team_name").ToLowerInvariant();
    // Keep the spectator signal even though the team snapshots themselves
    // cannot supply a local hero. A normal draft also contains team keys.
    spectator=team=="spectator"||team=="spectators"||object.Equals(Field(map,"is_replay"),true)||
       new[]{player,hero}.Any(section=>section!=null&&section.Keys.Any(k=>k.StartsWith("team")&&k.Length>4&&char.IsDigit(k[4])));
    if(player==null||spectator)return null;
    var data=new GameSample{Hero=KnownHero(Text(hero,"name"))};
    var draft=Section(Section(raw,"draft"),team=="radiant"?"team2":team=="dire"?"team3":"");
    if(draft!=null)for(int i=0;i<5;i++){
       var pick=KnownHero(Text(draft,"pick"+i+"_class"));
       if(pick!=null&&!data.Picks.Contains(pick))data.Picks.Add(pick);
    }
    if(data.Picks.Count>4)data.Picks.Clear();
    if(data.Hero==null)return data.Picks.Count>0?data:null;
    int gold=Number(player,"gold");
    if(gold>=0&&gold<100000)data.Gold=gold;
    var items=Section(raw,"items");
    for(int i=0;i<9;i++){
       var key=Text(Section(items,"slot"+i),"name");
       if(key=="empty")data.Slots[i]="";
       else if(key.StartsWith("item_")&&(DB.Names.ContainsKey(key)||DB.Cost(key)>0)&&!key.StartsWith("item_recipe_")&&
               !key.StartsWith("item_dark_carnival_relic_"))data.Slots[i]=key;
    }
    var abilities=Section(raw,"abilities");
    var ids=DB.Skills[data.Hero];
    if(abilities!=null)foreach(var pair in abilities.Where(x=>x.Key.StartsWith("ability"))){
       var skill=pair.Value as Fields;
       var name=Text(skill,"name");int rank=Number(skill,"level");
       var id=ids.FirstOrDefault(x=>x==name||x==name+"_dc");
       if(id==null||rank<0||rank>Run.VisibleRankLimit(data.Hero,Array.IndexOf(ids,id)))continue;
       data.Ranks[id]=rank;
    }
    return data;
 }
 internal bool ApplyRanks(Run r,int[] hud=null){
    if(Hero!=r.Hero||Ranks.Count==0)return false;
    var ids=DB.Skills[Hero];
    var seen=Enumerable.Repeat(-1,ids.Length).ToArray();
    for(int i=0;i<ids.Length;i++){
       int rank;if(!Ranks.TryGetValue(ids[i],out rank))continue;
       // A delayed packet must not undo a clear HUD reading, including zero.
       if(hud!=null&&hud[i]>=0&&hud[i]!=rank)continue;
       seen[i]=rank;
    }
    if(!seen.Any(n=>n>=0))return false;
    r.ObserveRanks(seen);
    return true;
 }
}
public partial class Vision {
 internal GameSample LiveData;
 internal bool cameraFrame,SpectatorData;
 GameSample Local {get{return replay||cameraFrame?null:LiveData;}}
 bool walletMatched;
 internal string DataUsed="";
 // Don't substitute a delayed balance for a purchase. A screen mismatch
 // cancels calibration until a subsequent frame agrees again.
 internal int LiveBalance(int shown,GameSample data,List<Readout> lines,int w,int h,bool shop){
    if(data==null||data.Gold<0){walletMatched=false;return shown;}
    if(shown>=0){
       walletMatched=shown==data.Gold;
       if(walletMatched)DataUsed+=" · gold";
       return shown;
    }
    if(!walletMatched||lines.Any(l=>(l.X>w*.918&&l.Y>h*.936||
       shop&&l.X>w*.395&&l.X<w*.484&&l.Y>h*.799&&l.Y<h*.852)&&l.Text.Any(char.IsDigit)))return shown;
    DataUsed+=" · gold";
    return data.Gold;
 }
 // Only fill occupied, unreadable slots. Disagreement about any visible
 // item or vacancy means the feed may still describe the previous shop.
 internal bool SupplementGear(Run r,List<Found> bag,Rectangle[] occupied){
    var data=Local;
    if(data==null||data.Hero!=r.Hero)return false;
    var added=new List<Found>();bool matched=false;
    for(int i=0;i<9;i++){
       string id=data.Slots[i];if(id==null)continue;
       if(occupied[i].IsEmpty!=(id==""))return false;
       if(id=="")continue;
       var visible=bag.FirstOrDefault(v=>v.Box.IntersectsWith(occupied[i]));
       if(visible!=null){
          if(visible.Id!=id&&visible.Id!=EquipmentId(id))return false;
          matched=true;
       }else if(Art.Items.ContainsKey(id)||DB.Cost(id)>0)added.Add(new Found(EquipmentId(id),occupied[i],1));
    }
    if(!matched&&!(data.Slots.All(s=>s!=null)&&added.Count>0))return false;
    bag.AddRange(added);
    DataUsed+=" · gear";
    return true;
 }
}
public static partial class Program {
 static void CheckGameSample(Action<string> log){
    var json=new JavaScriptSerializer();
    Func<string,GameSample> parse=s=>GameSample.Parse(json.DeserializeObject(s.Replace('\'','"')) as Fields);
    const string raw="{'provider':{'appid':570},'map':{'customgamename':'dark_carnival'},'player':{'team_name':'radiant','gold':187},"+
       "'hero':{'name':'npc_dota_hero_mars'},'draft':{'team2':{'pick0_class':'npc_dota_hero_mars','pick1_class':'npc_dota_hero_lina'},'team3':{'pick0_class':'npc_dota_hero_axe'}},"+
       "'items':{'slot0':{'name':'item_boots'},'slot6':{'name':'item_consecrated_wraps'},'slot8':{'name':'empty'},'stash0':{'name':'item_pipe'}},"+
       "'abilities':{'ability0':{'name':'mars_spear','level':2},'ability1':{'name':'mars_arena_of_blood_dc','level':4}}}";
    var sample=parse(raw);
    bool watching;
    Check(GameSample.Parse(json.DeserializeObject(raw.Replace('\'','"')) as Fields,out watching)!=null&&!watching,
       "Local draft lists are not spectator evidence");
    Check(GameSample.Parse(json.DeserializeObject("{\"player\":{\"team2\":{}}}") as Fields,out watching)==null&&watching,
       "Retain spectator evidence without importing other players' data");
    Check(sample.Hero=="npc_dota_hero_mars"&&sample.Gold==187&&sample.Picks.Count==2&&sample.Picks.Last()=="npc_dota_hero_lina","Local GSI identity and draft");
    Check(sample.Slots[0]=="item_boots"&&sample.Slots[6]=="item_consecrated_wraps"&&sample.Slots[8]==""&&!sample.Slots.Contains("item_pipe"),"GSI inventory and backpack only");
    var run=new Run{Hero=sample.Hero};sample.ApplyRanks(run);
    Check(run.Spent==6&&run.Ranks[0]==2&&run.Ranks[3]==4,"An extra ultimate rank is valid");
    parse(raw.Replace("'level':2","'level':5").Replace("'level':4","'level':6")).ApplyRanks(run);
    Check(run.Spent==8&&run.Ranks[0]==5&&run.Ranks[3]==4,"Preserve a fifth pip, reject impossible ultimate ranks");
    Check(parse(raw.Replace("570","730"))==null&&parse(raw.Replace("dark_carnival","another_mode"))==null&&
       parse("{'player':{'team2':{}},'hero':{'team2':{}}}")==null,"Reject other games, modes and spectator data");
    var reader=new Vision();var lines=new List<Readout>();
    Func<int,int> balance=n=>reader.LiveBalance(n,sample,lines,2560,1440,true);
    Check(balance(-1)==-1&&balance(187)==187&&balance(-1)==187&&balance(28)==28&&balance(-1)==-1,"GSI requires calibration and yields to a fresher visible wallet");
    lines.Add(Line("30",1027,1173));
    Check(balance(187)==187&&balance(-1)==-1,"Ambiguous visible gold blocks stale GSI");
    reader.LiveData=sample;
    var occupied=new Rectangle[9];
    occupied[0]=new Rectangle(100,400,60,45);occupied[6]=new Rectangle(100,500,60,30);
    var slots=new List<Found>{new Found("item_boots",occupied[0],.96)};
    Check(reader.SupplementGear(run,slots,occupied)&&slots.Count==2&&slots[1].Id=="item_consecrated_wraps"&&
       slots[1].Box==occupied[6],"Fill an unreadable occupied backpack slot when the equipped gear agrees");
    slots.RemoveAt(1);occupied[6]=Rectangle.Empty;
    Check(!reader.SupplementGear(run,slots,occupied)&&slots.Count==1,"Never put a stale item into an empty slot");
    occupied[6]=new Rectangle(100,500,60,30);slots[0].Id="item_phase_boots";
    Check(!reader.SupplementGear(run,slots,occupied)&&slots.Count==1,"Ignore previous inventory after an upgrade");
    log("Local Dota data · identity, draft, slots, ranks, wallet calibration and spectator isolation");
 }
}
}
