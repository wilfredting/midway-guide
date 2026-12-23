using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace Midway {
// The model sees only a whitelist of strategic facts. Its whole vocabulary
// for responses consists of eligible equipment IDs and three reason codes.
internal sealed class StrategyReview {
 internal sealed class Ticket {
    internal string Body,Stamp,Event;
 }
 internal sealed class Decision {
    public string[] core {get;set;}
    public string[] alternatives {get;set;}
    public string reason {get;set;}
    internal string Stamp,Event;
    internal Decision WithChoice(Run run,int slot,string id){
       var revised=(Decision)MemberwiseClone();
       revised.core=core.ToArray();revised.core[slot]=id;
       revised.alternatives=alternatives.Except(revised.core).ToArray();
       revised.Stamp=StrategyReview.Stamp(run);
       return revised;
    }
 }
 internal static string Stamp(Run r){
    return string.Join("|",r.Hero,r.EndgamePins.Stamp,(r.Stage-1)/4,new BuildPlan(r).Direction,
       string.Join(",",r.Owned.OrderBy(x=>x)),string.Join(",",r.Relics.OrderBy(x=>x)),
       string.Join(",",r.AllyAuras.OrderBy(x=>x)),string.Join(",",r.Ranks),
       string.Join(",",r.Sockets.Select(s=>s.Signature).OrderBy(x=>x)));
 }
 readonly Func<bool> configured;
 readonly Func<string,Task<string>> dispatch;
 internal StrategyReview():this(()=>Configured,body=>Task.Run(()=>Send(body))){}
 internal StrategyReview(Func<bool> configured,Func<string,Task<string>> dispatch){
    this.configured=configured;this.dispatch=dispatch;
 }
 string lastHero;
 int lastStage=-1;
 string[] lastGear=new string[0],lastRelics=new string[0];
 Ticket latest;
 Task<string> pending;
 Ticket sent;
 internal string Status="Ready";
 internal Ticket Request(Run r,bool enabled){
    if(!enabled||!DB.Heroes.Contains(r.Hero))return null;
    var gear=r.Owned.Where(id=>DB.Cost(id)>=1800&&DB.Parts.ContainsKey(id)).ToArray();
    var relics=r.Relics.Where(id=>DB.Names.ContainsKey(Vision.RelicPrefix+id)).ToArray();
    int stage=(r.Stage-1)/4;
    string change=r.Hero!=lastHero?null:relics.Except(lastRelics).Any()?"New souvenir":
       gear.Except(lastGear).Any()?"New equipment":stage>lastStage?"New stage":null;
    lastStage=stage;lastGear=gear;lastRelics=relics;lastHero=r.Hero;
    if(change==null)return null;
    r.Review=null;
    var plan=new Coach(r).Forecast();
    var candidates=plan.Loadout.Ranked.Concat(new[]{r.EndgamePins.Escape}).ToArray();
    var facts=new {
       hero=r.Hero,stage=stage+1,direction=plan.Direction,
       equipment=r.Owned.Where(id=>DB.Names.ContainsKey(id)).ToArray(),
       souvenirs=relics.Select(id=>new {id,scaling=SouvenirItems.Primary(id)}).ToArray(),
       core=plan.Loadout.EndgameItems,alternatives=plan.Loadout.Alternates,
       required=r.EndgamePins.Escape,boots=plan.Loadout.Boots,keep=plan.Loadout.Required,
       locked=Enumerable.Range(0,ItemPins.Count).Select(i=>r.EndgamePins[i]).ToArray(),
       candidates=candidates.Select(id=>new {id,parts=RecipePaths.Best(id,r.Owned,r.Hero)}).ToArray()
    };
    var format=new {type="array",items=new {type="string",@enum=candidates}};
    var schema=new {type="object",additionalProperties=false,required=new[]{"core","alternatives","reason"},
       properties=new {core=format,alternatives=format,reason=new {type="string",@enum=new[]{"fit","investment","stage"}}}};
    var json=new JavaScriptSerializer();
    var payload=new {
       model="gpt-6-luna",reasoning=new {effort="none"},store=false,max_output_tokens=400,
       instructions="Review this Midway of Madness equipment plan. Use the supplied mechanics and locally ranked candidates only. Choose six distinct items with boots first and required last. Include every item in keep among the six. Keep each non-null locked entry in its exact position. Rank unlocked items in priority order. Return zero to two distinct additional alternatives. Keep completed goals and respect invested components. No overlapping boot upgrades or parent with ingredient. Keep the original when uncertain. Give the main verified reason for any change, fit for build scaling, investment for equipment progress or stage for boss preparation.",
       input=json.Serialize(facts),text=new {format=new {type="json_schema",name="build_review",strict=true,schema}}
    };
    return latest=new Ticket{Body=json.Serialize(payload),Stamp=Stamp(r),Event=change};
 }
 internal bool Accept(Run run,Ticket ticket,string answer){
    if(ticket==null||ticket!=latest||ticket.Stamp!=Stamp(run)||string.IsNullOrEmpty(answer)||answer.Length>4096)return false;
    Decision proposal;
    try{proposal=new JavaScriptSerializer().Deserialize<Decision>(answer);}
    catch(Exception){return false;}
    if(proposal==null||proposal.core==null||proposal.alternatives==null||proposal.core.Length!=ItemPins.Count||
       proposal.core.Last()!=run.EndgamePins.Escape||proposal.alternatives.Length>2||
       !new[]{"fit","investment","stage"}.Contains(proposal.reason))return false;
    proposal.Stamp=ticket.Stamp;proposal.Event=ticket.Event;
    var copy=run.Clone();copy.Review=proposal;
    var checkedPlan=new Coach(copy).Forecast().Loadout;
    if(!checkedPlan.EndgameItems.SequenceEqual(proposal.core)||!checkedPlan.Alternates.SequenceEqual(proposal.alternatives))return false;
    run.Review=proposal;return true;
 }
 internal static bool Configured{get{return ReviewKey.Local.Exists||ReviewKey.HasEnvironmentKey;}}
 // Only the live UI thread observes runs and applies answers. The worker
 // cannot access a profile, game frame, wallet, marks or mutable run.
 internal void Observe(Run r){
    if(!configured()){Status="Key missing";return;}
    var ticket=Request(r,true);
    if(ticket!=null)Status="Reviewing";
    if(pending!=null&&pending.IsCompleted){
       Status=pending.Status==TaskStatus.RanToCompletion&&Accept(r,sent,pending.Result)?"Reviewed":"Local plan";
       pending=null;
    }
    if(pending==null&&latest!=null&&latest!=sent&&latest.Stamp==Stamp(r)){
       sent=latest;Status="Reviewing";
       pending=dispatch(sent.Body);
    }
 }
 sealed class Response {
    public string status {get;set;}
    public Message[] output {get;set;}
 }
 sealed class Message {public Content[] content {get;set;}}
 sealed class Content {public string type {get;set;} public string text {get;set;}}
 internal static string Extract(string raw){
    var response=new JavaScriptSerializer().Deserialize<Response>(raw);
    if(response==null||response.status!="completed"||response.output==null)return null;
    var texts=response.output.Where(m=>m.content!=null).SelectMany(m=>m.content).Where(t=>t.type=="output_text").ToArray();
    return texts.Length==1?texts[0].text:null;
 }
 static string Send(string body){
    try{
       var web=(HttpWebRequest)WebRequest.Create("https://api.openai.com/v1/responses");
       web.Method="POST";web.AllowAutoRedirect=false;web.Timeout=web.ReadWriteTimeout=12000;
       web.ContentType="application/json";
       string key=ReviewKey.Local.Read()??Environment.GetEnvironmentVariable("OPENAI_API_KEY");
       if(string.IsNullOrWhiteSpace(key))return null;
       web.Headers["Authorization"]="Bearer "+key;
       var bytes=Encoding.UTF8.GetBytes(body);
       using(var stream=web.GetRequestStream())stream.Write(bytes,0,bytes.Length);
       using(var response=web.GetResponse())
       using(var input=new StreamReader(response.GetResponseStream()))return Extract(input.ReadToEnd());
    }catch(Exception){return null;}
 }
}
}
