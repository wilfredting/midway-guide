using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;

namespace Midway {
internal static class CombinationResults {
 struct Count {internal int Wins,Total;}
 static DateTimeOffset start,end;
 static readonly Dictionary<string,Count> Counts=Load();
 internal static string Caption{
    get{
       var period=start.ToString("MMM d")+"–"+end.ToString(start.Month==end.Month?"d, yyyy":"MMM d, yyyy");
       return "Round 13+ · final sets\n"+period+SouvenirEvidence.Caution(end);
    }
 }
 static Dictionary<string,Count> Load(){
    var map=new Dictionary<string,Count>();
    using(var reader=new StreamReader(DB.Res("combinations.tsv"))){
       string line;
       while((line=reader.ReadLine())!=null){
          if(line.StartsWith("# batches ")){
             var dates=System.Text.RegularExpressions.Regex.Matches(line,@"rows-(\d{8}-\d{6})");
             Func<int,DateTimeOffset> date=i=>DateTimeOffset.ParseExact(dates[i].Groups[1].Value,"yyyyMMdd-HHmmss",
                System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AssumeUniversal);
             start=date(0);end=date(1);
          }
          if(line.StartsWith("#"))continue;
          var f=line.Split('\t');
          int wins=int.Parse(f[2]);
          map[f[0]+"/"+f[1]]=new Count{Wins=wins,Total=wins+int.Parse(f[3])};
       }
    }
    return map;
 }
 internal static string Compare(Run run,string id){
    if(run.Relics.Count==0)return null;
    Func<IEnumerable<string>,string> key=ids=>run.Hero+"/"+string.Join(",",ids.OrderBy(x=>x,StringComparer.Ordinal));
    Count both,all;
    if(!Counts.TryGetValue(key(run.Relics),out all)||
       !Counts.TryGetValue(key(run.Relics.Concat(new[]{id})),out both)||
       both.Total<10||all.Total-both.Total<10)return "Combination · insufficient data";
    int other=all.Total-both.Total;
    return "Combination · "+SouvenirEvidence.Delta((double)both.Wins/both.Total,(double)(all.Wins-both.Wins)/other)+
       (Math.Min(other,both.Total)<100?" · limited":"");
 }
}
internal sealed class SouvenirEvidence {
 internal readonly string Id,Purchase,Rating,Reason;
 internal readonly Rate End;
 internal string Overall{get{return End.Text;}}
 internal readonly bool Key;
 internal readonly double Adjustment;
 internal string Fit{get{return Rating+" · "+Reason;}}
 internal static string Caution(DateTimeOffset sample){
    if(DB.UnverifiedBuild)return " · check build";
    return (DateTimeOffset.UtcNow-sample).TotalDays>14?" · old":"";
 }
 static string Warning{get{return Caution(DateTimeOffset.Parse(DB.Data.generated));}}
 internal static bool Outdated{get{return Warning.Length>0;}}
 internal static string Delta(double rate,double baseline){
    return (100*(rate-baseline)).ToString("+0.00;-0.00;0.00")+"%";
 }
 internal struct Rate {
    internal readonly string Value;
    internal readonly bool Known,Limited;
    internal Rate(Row row,double baseline,int count){
       Known=count>0&&row!=null&&row.wr.HasValue;
       Limited=Known&&count<100;
       Value=Known?Delta(row.wr.Value,baseline):"No data";
    }
    internal string Text{get{return Value+(Known?Limits(Limited):"");}}
    internal static string Limits(bool limited){return (limited?" · limited":"")+Warning;}
 }
 internal SouvenirEvidence(Coach coach,string id){
    Id=id;
    var r=coach.R;var stats=coach.S;
    var overall=stats.souvenirs.FirstOrDefault(x=>x.souvenir==id);
    var paid=(stats.lto??new Row[0]).FirstOrDefault(x=>x.item==Vision.RelicPrefix+id);
    int n=overall==null?0:overall.n,bought=paid==null?0:paid.bought;
    End=new Rate(overall,stats.wr,n);
    Purchase=new Rate(paid,stats.wr,bought).Text;
    Rating="Neutral";Reason=r.Relics.Count==0?"First souvenir":"No known interaction";
    var stat=SouvenirItems.Primary(id);
    foreach(string partner in r.Relics.OrderBy(k=>k,StringComparer.Ordinal)){
       Func<string,string,bool> pair=(x,y)=>id==x&&partner==y||id==y&&partner==x;
       string name=DB.Name(partner);
       var other=SouvenirItems.Primary(partner);
       if(id=="berserkers_blood"&&other=="mana"||partner=="berserkers_blood"&&stat=="mana"){
          Rating="Conflicting";Reason=name+" · no mana pool";Adjustment=-.22;break;
       }
       if(pair("autocannon","dragon_shells")){
          Rating="Conditional";Reason=name+" · nearby foes during Kisses";Adjustment=.01;continue;
       }
       if(pair("tether","berserkers_blood")){
          Rating="Exceptional";Reason=name+" · share health regeneration";Adjustment=.17;continue;
       }
       if(Rating=="Exceptional")continue;
       if(pair("tether","strygwyrs_tooth")||pair("tether","purification")){
          Rating="Strong";Reason=name+" · share healing";Adjustment=.11;continue;
       }
       if(Rating=="Strong")continue;
       if(stat!=null&&stat==other){
          Rating="Strong";Reason=name+" · both favor "+stat;Adjustment=.065;
       }else if(Rating=="Neutral"&&DB.Links.ContainsKey(id)&&DB.Links.ContainsKey(partner)){
          string skill=DB.Links[id].Intersect(DB.Links[partner]).FirstOrDefault();
          if(skill!=null){Rating="Conditional";Reason=name+" · shared "+DB.Name(skill);}
       }
    }
    var plan=new BuildPlan(r);
    if(plan.Opposes(id)&&Rating!="Exceptional"){
       Adjustment-=plan.Invested?.21:.08;
       if(Rating=="Neutral"&&plan.Invested)Reason="Off plan · "+stat;
    }
    Key=Rating=="Exceptional"||Rating!="Conflicting"&&overall!=null&&overall.n>=100&&
        !plan.Opposes(id)&&!Outdated&&Coach.Evidence(overall,stats.wr)>=(Rating=="Strong"?.018:.04);
 }
}
}
