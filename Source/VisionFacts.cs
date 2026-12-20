using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
// Serializable values only. Images and strategy output live outside this type.
internal sealed class Observation {
 public string Key,Value,Confidence,Source;
 public int X,Y,W,H;
 internal Rectangle Area {get{return new Rectangle(X,Y,W,H);}}
}
internal sealed class VisionFacts {
 internal const string Current="Confirmed",Previous="Previously confirmed",Unsure="Uncertain",Missing="Unknown";
 public string Screen="Unclassified";
 public List<Observation> Fields=new List<Observation>();
 internal void Put(string key,string value,Rectangle box,string source,string confidence=Current){
    Fields.Add(new Observation{Key=key,Value=value??"",Confidence=value==null&&confidence!=Unsure?Missing:confidence,
        Source=source,X=box.X,Y=box.Y,W=box.Width,H=box.Height});
 }
 internal Observation Get(string key){return Fields.FirstOrDefault(f=>f.Key==key);}
 internal string Signature(){
    return Screen+"|"+string.Join("|",Fields.Select(f=>f.Key+"="+f.Value+"/"+f.Confidence));
 }
 internal void ShelfRow(string key,Vision.Shelf row,int gold){
    string id=row.Id;
    Put(key,id==null?null:id.StartsWith("item_")||row.Relic?DB.Name(id):id,row.Area,"Shop row");
    bool blocked=row.Disabled||row.Owned;
    Put(key+" price",row.Price>0&&!blocked?row.Price.ToString():null,row.Area,row.Conflict?"Totals disagree":blocked?"Unavailable":"Current price strip",row.Conflict?Unsure:Current);
    string status=row.Owned?"Owned":row.Disabled?"Disabled":gold<0||row.Price<=0?null:row.Price>gold?"Unaffordable":"Affordable";
    Put(key+" status",status,row.Area,"Row brightness, ownership and wallet");
    if(!row.Pin.IsEmpty)Put(key+" pin",row.Pinned?"Pinned":"Unpinned",row.Pin,"Pin color");
    if(row.Details.Count>0){
       string text=string.Join("  ",row.Details.OrderBy(t=>t.Y).ThenBy(t=>t.X).Select(t=>t.Text));
       Put(key+" details",text,row.Area,"Printed effects and penalties · OCR",Unsure);
    }
 }
 internal void Shop(Vision.ShopScan scan,int gold){
    Screen="Shop";
    int index=0;
    foreach(var recipe in scan.Recipes.Concat(scan.Singles).OrderBy(row=>row.Icon.Left)){
       string key="Column "+(++index);
       ShelfRow(key,recipe,gold);
       int part=0;
       foreach(var row in recipe.Parts.OrderBy(row=>row.Icon.Y))ShelfRow(key+" part "+(++part),row,gold);
    }
    if(scan.Augment!=null)ShelfRow("Augment",scan.Augment,gold);
    index=0;
    foreach(var row in scan.Specials.OrderBy(t=>t.Icon.Y))ShelfRow("Limited "+(++index),row,gold);
    if(scan.Life!=null)ShelfRow("Extra life",scan.Life,gold);
    if(scan.Footer!=null){
       var match=Regex.Match(DB.Key(scan.Footer.Text),@"shop(free)?(\d+)$");
       Put("Reroll",match.Success?(match.Groups[1].Success?"Free × ":"")+match.Groups[2].Value:null,
           scan.Footer.Box,"Shop footer");
    }else Put("Reroll",null,Rectangle.Empty,"Footer obscured");
 }
}

// Physical location and rarity are independent of identifying the effect.
// Only an unambiguous icon can contribute to a particular build direction.
internal sealed class SocketInvestment {
 internal readonly int Slot,Socket,Weight;
 internal readonly string Id,Effect;
 internal static int Power(string rarity){
    return rarity=="High tier"?4:rarity=="Rare"?3:rarity=="Uncommon"?2:rarity=="Common"?1:0;
 }
 internal SocketInvestment(string id,int slot,int socket,string rarity,string effect){
    Id=id;Slot=slot;Socket=socket;Effect=effect;
    Weight=Power(rarity);
 }
 internal string Signature {get{return string.Join("/",Slot,Socket,Id,Weight,Effect);}}
}

public partial class Vision {
 internal bool ObserveOnly;
 int observedStage;
 // Never infer that a different copy inherited an item's sockets. Carry
 // previous readings only while the item remains in the same visible slot.
 Observation[] lastSockets;
 void RememberInvestment(Reading read){
    var r=read.State;
    if(read.Facts.Get("Item 1")==null)return;
    var investments=new List<SocketInvestment>();
    if(lastSockets!=null)for(int i=1;i<=9;i++){
       var slot=read.Facts.Get("Item "+i);
       if(slot==null||slot.Confidence!=VisionFacts.Current||slot.Value=="Empty")continue;
       string key="Host "+i;
       if(!lastSockets.Any(f=>f.Key==key&&f.Value==slot.Value&&f.Confidence==VisionFacts.Current))continue;
       var hosts=r.Owned.Where(t=>DB.Name(t)==slot.Value).Distinct().ToArray();
       if(hosts.Length!=1)continue;
       for(int n=1;n<=6;n++){
          string socket=key+" socket "+n;
          var tier=lastSockets.FirstOrDefault(f=>f.Key==socket&&f.Confidence==VisionFacts.Current);
          if(tier==null||tier.Value=="Empty"||tier.Value=="")continue;
          var effect=lastSockets.FirstOrDefault(f=>f.Key==socket+" effect"&&f.Confidence==VisionFacts.Current);
          investments.Add(new SocketInvestment(hosts[0],i,n,tier.Value,effect==null?null:effect.Value));
       }
    }
    r.Sockets=investments.ToArray();
 }
 void RememberSockets(Reading read){
    var facts=read.Facts;
    bool panel=facts.Screen=="Sockets"||facts.Screen=="Augment Upgrader";
    if(panel){
       lastSockets=facts.Fields.Where(f=>f.Key.StartsWith("Host ")).ToArray();
       return;
    }
    if(lastSockets==null||facts.Get("Item 1")==null)return;
    var keep=new List<Observation>();
    for(int i=1;i<=9;i++){
       var slot=facts.Get("Item "+i);
       string key="Host "+i;
       var host=lastSockets.FirstOrDefault(f=>f.Key==key);
       if(slot==null||host==null||slot.Value!=host.Value||slot.Value==""||slot.Confidence!=VisionFacts.Current)continue;
       // Drop the whole group if a duplicate moved or became obscured.
       var copies=Enumerable.Range(1,9).Where(n=>lastSockets.Any(f=>f.Key=="Host "+n&&f.Value==host.Value));
       var now=Enumerable.Range(1,9).Where(n=>facts.Fields.Any(f=>f.Key=="Item "+n&&f.Value==host.Value&&f.Confidence==VisionFacts.Current));
       if(!copies.SequenceEqual(now))continue;
       keep.Add(host);
       foreach(var socket in lastSockets.Where(f=>f.Key.StartsWith(key+" socket ")&&f.Value!="")){
          keep.Add(socket);
          if(socket.Confidence==VisionFacts.Current)
             facts.Put(socket.Key,socket.Value,slot.Area,"Last socket panel · "+host.Value,VisionFacts.Previous);
       }
    }
    lastSockets=keep.Count==0?null:keep.ToArray();
 }
 static string StageName(int n){
    if(n==13)return "Grand Finale";
    return n<=0?null:((n-1)/4+1)+"-"+(n%4==0?"Finale":(n%4).ToString());
 }
 Rectangle[] ObserveHud(Reading a,Plane screen,Func<int,int> z,bool identified,bool shopping,bool stageNow,
     int gold,int lives,int[] ranks,List<Found> bag,List<Found> skills,ShopScan scan,List<Readout> lines){
    var r=a.State;var facts=a.Facts;
    int w=screen.W,h=screen.H;
    Rectangle hud=new Rectangle(w/2-z(430),h-z(178),z(870),z(178));
    var heroBox=new Rectangle(hud.X,hud.Y,z(205),hud.Height);
    facts.Put("Hero",identified||known?DB.Name(r.Hero):null,heroBox,identified?"Nameplate or ability bar":"Waiting for player HUD",identified?VisionFacts.Current:VisionFacts.Previous);
    if(stageNow)observedStage=r.Stage;
    facts.Put("Stage",StageName(observedStage),new Rectangle(w/2-z(206),0,z(412),z(100)),"Stage caption",stageNow?VisionFacts.Current:VisionFacts.Previous);
    var wallet=new Rectangle(w-z(178),h-z(80),z(178),z(80));
    var panel=new Rectangle(w/2-z(211),z(855),z(174),z(65));
    var nums=lines.Where(t=>wallet.Contains(t.X,t.Y)||shopping&&panel.Contains(t.X,t.Y))
        .Select(t=>WalletAmount(t.Text)).Where(amount=>amount>=0).Distinct().ToArray();
    bool conflict=gold<0&&nums.Length>1;
    facts.Put("Gold",gold<0?null:gold.ToString(),shopping?panel:wallet,conflict?"Wallet readings disagree":DataUsed.Contains("gold")?"Local game data and wallet":"Wallet",
        conflict?VisionFacts.Unsure:VisionFacts.Current);
    if(shopping)facts.Put("HUD gold",Balance(lines,w,h,false)<0?null:Balance(lines,w,h,false).ToString(),wallet,"Bottom right counter");
    var lifeBox=scan!=null&&scan.Life!=null?scan.Life.Area:new Rectangle(0,0,z(490),z(104));
    facts.Put("Lives",r.Lives<0?null:r.Lives.ToString(),lifeBox,lives>=0?"Hearts or printed lives":"Last reading",lives>=0?VisionFacts.Current:VisionFacts.Previous);
    var ids=DB.Skills[r.Hero];
    var buttons=new Rectangle[ids.Length];
    for(int i=0;i<ids.Length;i++){
       var skill=skills.FirstOrDefault(t=>t.Id==ids[i]);
       bool seen=identified&&ranks!=null&&i<ranks.Length&&ranks[i]>=0;
       var box=skill==null?hud:Rectangle.Inflate(skill.Box,z(4),z(14));
       facts.Put("Rank · "+DB.Name(ids[i]),seen?ranks[i].ToString():r.Learned(ids[i])?r.Ranks[i].ToString():null,
          box,seen?"Ability pips":"Run history",seen?VisionFacts.Current:VisionFacts.Previous);
       if(identified&&skill!=null)buttons[i]=screen.Plus(skill.Box);
       if(!buttons[i].IsEmpty)facts.Put("Level button "+(i+1),DB.Name(ids[i]),buttons[i],"Gold level button");
    }
    var gear=new Rectangle(w/2+z(86),h-z(169),z(355),z(167));
    if(identified&&seenInventory!=null&&seenInventory.Slots!=null){
       var slots=seenInventory.Slots;
       var layout=seenInventory.Contents;
       var counts=new Dictionary<string,int>();
       for(int i=0;i<Math.Min(slots.Length,layout.Length);i++){
          var rect=slots[i];
          string id=layout[i];
          if(id==null){facts.Put("Item "+(i+1),null,rect,"Occupied · artwork obscured");continue;}
          counts[id]=counts.ContainsKey(id)?counts[id]+1:1;
          bool sure=id==""||r.Owned.Count(k=>k==id)>=counts[id];
          facts.Put("Item "+(i+1),id==""?"Empty":DB.Name(id),rect,i>=6?"Backpack":"HUD inventory slot",sure?VisionFacts.Current:VisionFacts.Unsure);
       }
    }else{
       int i=0;
       foreach(var hit in bag)facts.Put("Visible item "+(++i),DB.Name(hit.Id),hit.Box,"Partial inventory",VisionFacts.Unsure);
       facts.Put("Inventory",r.Owned.Count==0?null:string.Join(", ",r.Owned.Select(DB.Name)),gear,"Last known gear",VisionFacts.Previous);
    }
    var strip=new Rectangle(w-z(479),h-z(155),z(258),z(154));
    int n=0;
    foreach(var id in (identified?priorRelics.AsEnumerable():Enumerable.Empty<string>()).Union(r.Relics).OrderBy(t=>t)){
       bool current=identified&&priorRelics.Contains(id);
       facts.Put("Souvenir "+(++n),DB.Name(id),strip,current?"Medal strip":"Run history",
           !current?VisionFacts.Previous:r.Relics.Contains(id)?VisionFacts.Current:VisionFacts.Unsure);
    }
    if(n==0)facts.Put("Souvenirs",null,strip,"No verified medals");
    if(scan!=null)facts.Shop(scan,gold);
    return buttons;
 }
}
}
