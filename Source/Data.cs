using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Globalization;
namespace Midway {
public class Row {
 public string item,ability,hero,souvenir,augment,option;
 public double? wr;
 public double rate,take_rate,share,pick_rate;
 public int n,offered,picked,bought;
 public double round;
 public string[] hosts,order;
}
public class Checkpoint {public int players; public Row[] items;}
public class Stats {
 public double wr; public int games,wins;
 public Row[] teammates,items,build_path,skill_order,skill_builds,augments,souvenirs,shop,scrolls,lto;
 public Dictionary<string,Row[]> dialogs;
 public Dictionary<string,Checkpoint> checkpoints;
}
public class Level { public int matches; public double wr; }
public class Feed {
 public string generated;
 public int matches;
 public Dictionary<string,Level> difficulties;
 public Dictionary<string,Dictionary<string,Stats>> heroes;
 // Build the snapshot before publishing a feed so a refresh cannot mix datasets.
 internal GuidePool Guides {get; private set;}
 // The bundled summary contains our pooled recommendations and the counts
 // used to check them. Raw feed tables are only used locally during refresh.
 public sealed class Summary {
    public Feed counts;
    public Dictionary<string,Stats> pooled;
 }
 static DataContractJsonSerializer SummaryFormat(){
    return new DataContractJsonSerializer(typeof(Summary),new DataContractJsonSerializerSettings{
       UseSimpleDictionaryFormat=true,MaxItemsInObjectGraph=6000000});
 }
 internal void ExportSummary(Stream output){
    var levels=difficulties.Where(p=>GuidePool.Included(p.Key)).ToDictionary(p=>p.Key,p=>p.Value);
    var totals=new Feed{generated=generated,matches=Guides.matches,difficulties=levels,
       heroes=DB.Heroes.ToDictionary(id=>id,id=>heroes[id].Where(p=>levels.ContainsKey(p.Key))
          .ToDictionary(p=>p.Key,p=>new Stats{games=p.Value.games,wins=p.Value.wins}))};
    using(var zip=new GZipStream(output,CompressionMode.Compress))
       SummaryFormat().WriteObject(zip,new Summary{counts=totals,pooled=DB.Heroes.ToDictionary(id=>id,id=>Guides.heroes[id])});
 }
 internal static Feed ReadSummary(Stream input){
    using(var zip=new GZipStream(input,CompressionMode.Decompress)){
       var data=(Summary)SummaryFormat().ReadObject(zip);
       var feed=data.counts;
       feed.Guides=new GuidePool(feed,data.pooled);
       if(feed.Guides.matches!=feed.matches||DB.Heroes.Any(id=>!feed.Guides.heroes.ContainsKey(id)))throw new InvalidDataException();
       return feed;
    }
 }
 public static Feed Read(Stream stream){
   using(stream){
    var jd=new DataContractJsonSerializer(typeof(Feed),new DataContractJsonSerializerSettings{UseSimpleDictionaryFormat=true,MaxItemsInObjectGraph=6000000});
    var src=(Feed)jd.ReadObject(stream);
    DateTime stamp;
    if(src==null||String.IsNullOrEmpty(src.generated)||src.generated.Length<10||!DateTime.TryParse(src.generated,out stamp)||src.heroes==null||src.difficulties==null)throw new InvalidDataException();
    for(int i=4;i<=6;i++){
      string n=i.ToString();
      if(!src.difficulties.ContainsKey(n)||src.difficulties[n].matches<10)throw new InvalidDataException();
      foreach(string h in DB.Heroes){
         var s=src.heroes[h][n];
         if(s.games<=0||s.wr<0||s.wr>1||s.shop==null||s.skill_order==null||s.teammates==null||s.dialogs==null||s.augments==null||s.souvenirs==null||s.items==null||s.build_path==null)throw new InvalidDataException();
      }
    }
    src.Guides=new GuidePool(src);
    return src;
   }
 }
}
public class Profile {
 public List<string> Clears=new List<string>{"npc_dota_hero_sniper"};
 public List<string> Owned=new List<string>{DB.Sniper};
 public int Cogs=0,Difficulty=5,OffsetX=0,OffsetY=0;
 public string LastHero="npc_dota_hero_sniper";
 public bool Network=true,HidePlan,AiReview,OutlineClears=true;
 public void Save(){DB.SafeWrite(DB.FilePath("profile.json"),Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(this)));}
 public bool Credit(string id,int diff,bool complete){
    if(!complete||diff<5||!DB.Heroes.Contains(id)||Clears.Contains(id))return false;
    Clears.Add(id);return true;
 }
 internal bool ApplyProgress(Reading read){
    bool changed=false;
    if(read.Balance>=0&&read.Balance!=Cogs){Cogs=read.Balance;changed=true;}
    if(read.Facts.Screen=="Draft"||read.Facts.Screen=="Locked in")
      foreach(string id in read.Unlocked)if(!Owned.Contains(id)){Owned.Add(id);changed=true;}
    // A confirmed achievement tooltip lists every clear. A victory only proves one.
    if(read.CourierClears!=null){
       if(!new HashSet<string>(Clears).SetEquals(read.CourierClears)){
          Clears=read.CourierClears.ToList();
          changed=true;
       }
    }else if(read.Clear!=null)changed|=Credit(read.Clear,read.State.Diff,true);
    return changed;
 }
 public static Profile Load(){
    var p=new Profile();
    if(File.Exists(DB.FilePath("profile.json")))try{p=new JavaScriptSerializer().Deserialize<Profile>(File.ReadAllText(DB.FilePath("profile.json")));if(p==null||p.Clears==null||p.Owned==null)throw new Exception();}
    catch{p=new Profile();DB.Warning="Unreadable profile. Check the saved backup.";File.Copy(DB.FilePath("profile.json"),DB.FilePath("profile-error-"+DateTime.Now.Ticks+".json"));}
    p.Clears=p.Clears.Intersect(DB.Heroes).ToList();
    p.Owned=p.Owned.Union(DB.Free).Intersect(DB.Heroes).ToList();
    if(!DB.Heroes.Contains(p.LastHero))p.LastHero=DB.Sniper;
    if(p.Difficulty<1||p.Difficulty>6)p.Difficulty=5;
    return p;
 }
}
public static class DB {
 public const string Sniper="npc_dota_hero_sniper";
 public static string Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Guide data");
 public static string Game=@"D:\SteamLibrary\steamapps\common\dota 2 beta\game\dota";
 public static string Version="7045",Warning="",Update="Using offline data";
 internal static bool UnverifiedBuild{get{return Version!="7044"&&Version!="7045";}}
 public static volatile Feed Data;
 public static Dictionary<string,string> Names=new Dictionary<string,string>(),NPC=new Dictionary<string,string>(),Recipe=new Dictionary<string,string>();
 public static Dictionary<string,string[]> Skills=new Dictionary<string,string[]>(),Parts=new Dictionary<string,string[]>(),Links=new Dictionary<string,string[]>();
 public static Dictionary<string,int> Costs=new Dictionary<string,int>();
 public static List<string> Heroes=new List<string>();
 public static HashSet<string> Early=new HashSet<string>();
 public static string[] Free="bex crystal_maiden dark_seer gyrocopter hoodwink kunkka legion_commander lina shredder".Split(' ').Select(s=>"npc_dota_hero_"+s).ToArray();
 public static string FilePath(string k){return Path.Combine(Root,k);}
 public static void SafeWrite(string path,byte[] content){
    Directory.CreateDirectory(Root);var tmp=path+".new";File.WriteAllBytes(tmp,content);
    if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
 }
 public static Stream Res(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 public static string Key(string s){return Regex.Replace((s??"").ToLowerInvariant(),"[^a-z0-9]","");}
 public static string Name(string id){
   if(String.IsNullOrEmpty(id))return "—";
   string s;if(Names.TryGetValue(id,out s)||Names.TryGetValue("item_dark_carnival_relic_"+id,out s)||NPC.TryGetValue(id,out s))return s;
   if(id=="special_bonus_attributes")return "Attributes";
   s=Regex.Replace(id,@"^(item_dark_carnival_|item_dc_|item_|npc_dota_hero_|relic_|bex_|dawnbreaker_)|_dc$","").Replace('_',' ');
   return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s);
 }
 public static int Cost(string k){return Costs.ContainsKey(k)?Costs[k]:-1;}
 public static void Init(bool tablesOnly=false){
    using(var reader=new StreamReader(Res("facts.tsv"))){
     string line;while((line=reader.ReadLine())!=null){
       var a=line.Split('\t');if(a.Length<3)continue;
       switch(a[0]){
        case "hero":Heroes.Add(a[1]);Names[a[1]]=a[2];Skills[a[1]]=a[3].Split(';');break;
        case "make":
          // These are purchased whole. The client still ships their obsolete
          // single-ingredient scrolls alongside the active Midway recipes.
          if(a[1]=="item_buckler"||a[1]=="item_headdress"||a[1]=="item_ring_of_basilius")break;
          Parts[a[1]]=a[2].Split(new[]{';'},StringSplitOptions.RemoveEmptyEntries);Recipe[a[1]]=a[3];break;
        case "cost":int v;if(int.TryParse(a[2],out v))Costs[a[1]]=v;break;
        case "name":Names[a[1]]=a[2];break;
        case "npc":NPC[a[1]]=a[2];break;
        case "link":Links[a[1]]=a[2].Split(';');if(a[3]=="1")Early.Add(a[1]);break;
       }
     }
    }
    Heroes=Heroes.OrderBy(Name).ToList();
    if(tablesOnly)return;
    if(!Directory.Exists(Game))Game=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Steam\steamapps\common\dota 2 beta\game\dota");
    try{Version=Regex.Match(File.ReadAllText(Path.Combine(Game,"steam.inf")),@"ClientVersion=(\d+)").Groups[1].Value;if(UnverifiedBuild)Warning="New Dota build. Check changed items and screen alignment.";}catch{Warning="Dota installation unavailable. Using text only.";}
    var saved=FilePath("stats.json");
    if(File.Exists(saved))try{Data=Feed.Read(File.OpenRead(saved));}catch{Update="Invalid update. Using bundled data.";}
    if(Data==null)Data=Feed.ReadSummary(Res("tier4.gz"));
 }
 static byte[] Fetch(string name,int max){
    var req=(HttpWebRequest)WebRequest.Create("https://raw.githubusercontent.com/madonchik123/dc-build-brain/dc-brain-data/"+name);
    req.Timeout=16000;req.ReadWriteTimeout=16000;req.AllowAutoRedirect=false;
    using(var response=req.GetResponse())using(var s=response.GetResponseStream())using(var dst=new MemoryStream()){
     byte[] b=new byte[32768];int n;
     while((n=s.Read(b,0,b.Length))>0){if(dst.Length+n>max)throw new InvalidDataException();dst.Write(b,0,n);}
     return dst.ToArray();
    }
 }
 public static void Refresh(){
    try{
     Update="Checking for new replays…";
     ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
     var date=DateTimeOffset.Parse(Encoding.UTF8.GetString(Fetch("version.txt",128)).Trim());
     if(date>DateTimeOffset.Parse(Data.generated).AddMinutes(1)){
       var raw=Fetch("meta.json",48000000);var next=Feed.Read(new MemoryStream(raw));
       if(DateTimeOffset.Parse(next.generated)>DateTimeOffset.Parse(Data.generated)){
         SafeWrite(FilePath("stats.json"),raw);Data=next;Update="New replay data loaded";return;
       }
     }
     Update="Replay data up to date";
    }catch{Update="Update unavailable · local data active";}
 }
}
}
