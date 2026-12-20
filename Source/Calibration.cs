using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Midway {
// Only allowlisted game facts. Do not serialize the profile, raw GSI, OCR
 // transcript, window title, or any application configuration.
internal sealed class CaptureRecord {
 public string At,Session,Reason,Advice,Hero,Mine;
 public string[] Recent,Items,Relics,Team,PriorItems,PriorMedals;
 public int Stage,Difficulty,Gold,Lives,Elapsed;
 public int[] Ranks;
 public bool Armed,Pinned;
 public VisionFacts Facts;
 public string Field,Expected;
 internal Run Before(){
    return new Run{Hero=Hero,Mine=Mine,Stage=Stage,Diff=Difficulty,Gold=Gold,Lives=Lives,
       Owned=Items.ToList(),Team=Team.ToList(),Relics=new HashSet<string>(Relics),Ranks=(int[])Ranks.Clone()};
 }
 internal string Summary(){
    var wallet=Facts.Get("Gold");var stage=Facts.Get("Stage");
    return At+"  "+Facts.Screen+"  "+(stage==null?"":stage.Value)+"  gold "+(wallet==null?"?":wallet.Value)+"  "+Advice;
 }
}
public partial class Vision {
 internal CaptureRecord Record(Run before,Reading read,string session,string reason,int elapsed,IEnumerable<string> recent){
    return new CaptureRecord{
       At=DateTime.UtcNow.ToString("o"),Session=session,Reason=reason,Elapsed=elapsed,
       Advice=read.Marks.Count==0?read.Mode:string.Join(" / ",read.Marks.Select(m=>m.Title+" · "+m.Why)),
       Hero=before.Hero,Mine=before.Mine,Armed=known,Pinned=pinned,Stage=before.Stage,Difficulty=before.Diff,
       Gold=before.Gold,Lives=before.Lives,Items=before.Owned.ToArray(),Team=before.Team.ToArray(),Ranks=(int[])before.Ranks.Clone(),
       Relics=before.Relics.ToArray(),PriorMedals=priorRelics.ToArray(),PriorItems=priorIcons,
       Facts=read.Facts,Recent=recent.ToArray()
    };
 }
 internal static VisionFacts Replay(CaptureRecord record,Bitmap image){
    var vision=new Vision{ObserveOnly=true,priorIcons=record.PriorItems,priorRelics=new HashSet<string>(record.PriorMedals)};
    if(record.Armed)vision.Arm(record.Hero,record.Pinned);
    return vision.Read(image,record.Before(),new Profile{LastHero=record.Hero}).Facts;
 }
}

internal static class Calibration {
 internal static string Root {get{return DB.FilePath("Diagnostics");}}
 internal static string Approved {get{return DB.FilePath("Approved");}}
 internal static string Session(){return Guid.NewGuid().ToString("N");}
 static bool OwnedFile(string path){
    return Regex.IsMatch(Path.GetFileName(path),@"^vision-\d{21}-[0-9a-f]{32}\.zip$")&&
      (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
 }
 internal static string[] Files(string root){
    if(!Directory.Exists(root))return new string[0];
    if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Use a local directory for diagnostics.");
    return Directory.GetFiles(root,"vision-*.zip").Where(OwnedFile).OrderBy(f=>f,StringComparer.Ordinal).ToArray();
 }
 internal static long Trim(string root,long limit){
    var files=Files(root).Select(f=>new FileInfo(f)).ToList();
    long size=files.Sum(f=>f.Length);
    foreach(var file in files){
       if(size<=limit)break;
       size-=file.Length;
       file.Delete();
    }
    return size;
 }
 static void Json(ZipArchive zip,CaptureRecord record){
    using(var stream=zip.CreateEntry("facts.json").Open())
    using(var writer=new StreamWriter(stream))writer.Write(new JavaScriptSerializer().Serialize(record));
 }
 static void Picture(ZipArchive zip,string name,Bitmap image){
    using(var data=new MemoryStream()){
       image.Save(data,ImageFormat.Png);data.Position=0;
       using(var stream=zip.CreateEntry(name,CompressionLevel.NoCompression).Open())data.CopyTo(stream);
    }
 }
 static string Write(string root,CaptureRecord record,Action<ZipArchive> images){
    Directory.CreateDirectory(root);
    if((File.GetAttributes(root)&FileAttributes.ReparsePoint)!=0)throw new IOException("Choose a local directory.");
    string name="vision-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfffffff")+"-"+Session()+".zip";
    string dest=Path.Combine(root,name);
    string temp=dest+".partial";
    try{
       using(var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
       using(var zip=new ZipArchive(output,ZipArchiveMode.Create)){Json(zip,record);images(zip);}
       File.Move(temp,dest);
       return dest;
    }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 internal static string Save(string root,CaptureRecord record,Bitmap clean,Bitmap marked,long limit){
    string path=Write(root,record,zip=>{Picture(zip,"clean.png",clean);Picture(zip,"marked.png",marked);});
    Trim(root,limit);
    return path;
 }
 internal static string Approve(string source,string root,string key,string expected){
    var entry=Load(source);
    if(entry.Facts.Get(key)==null||string.IsNullOrWhiteSpace(expected))throw new ArgumentException("Select a field and enter a value.");
    entry.Field=key;entry.Expected=expected.Trim();
    return Write(root,entry,zip=>{
       using(var stream=File.OpenRead(source))
       using(var old=new ZipArchive(stream,ZipArchiveMode.Read))
       foreach(string name in new[]{"clean.png","marked.png"})
       using(var input=old.GetEntry(name).Open())
       using(var output=zip.CreateEntry(name,CompressionLevel.NoCompression).Open())input.CopyTo(output);
    });
 }
 internal static CaptureRecord Load(string path){
    using(var stream=File.OpenRead(path))
    using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
    using(var reader=new StreamReader(zip.GetEntry("facts.json").Open()))
       return new JavaScriptSerializer().Deserialize<CaptureRecord>(reader.ReadToEnd());
 }
 internal static Bitmap Image(string path,bool marked=false){
    using(var stream=File.OpenRead(path))
    using(var zip=new ZipArchive(stream,ZipArchiveMode.Read))
    using(var src=zip.GetEntry(marked?"marked.png":"clean.png").Open())
    using(var image=new Bitmap(src))return new Bitmap(image);
 }
 internal static bool Matches(CaptureRecord expected,VisionFacts actual){
    var field=actual.Get(expected.Field);
    if(field==null)return false;
    if(expected.Expected=="?")return field.Confidence==VisionFacts.Missing;
    return field.Confidence!=VisionFacts.Previous&&String.Equals(expected.Expected,field.Value,StringComparison.OrdinalIgnoreCase);
 }
 internal static void CheckApproved(string root,Action<string> log){
    var files=Files(root);
    foreach(string path in files){
       var reference=Load(path);
       using(var image=Image(path)){
          var facts=Vision.Replay(reference,image);
          if(!Matches(reference,facts)){
             var value=facts.Get(reference.Field);
             throw new InvalidDataException(Path.GetFileName(path)+" · "+reference.Field+" expected "+reference.Expected+
                ", read "+(value==null?"missing":value.Value+" ("+value.Confidence+")"));
          }
       }
    }
    log("Approved local vision examples checked · "+files.Length);
 }
 internal static string ReplaySession(string root,string session,System.Threading.CancellationToken stop){
    int count=0,changed=0,compared=0;string first=null;
    foreach(var path in Files(root)){
       stop.ThrowIfCancellationRequested();
       var entry=Load(path);if(entry.Session!=session)continue;
       using(var image=Image(path)){
          var actual=Vision.Replay(entry,image);
          count++;
          foreach(var old in entry.Facts.Fields.Where(f=>f.Confidence==VisionFacts.Current)){
             compared++;
             var field=actual.Get(old.Key);
             if(field!=null&&field.Value==old.Value&&field.Confidence==old.Confidence)continue;
             changed++;if(first==null)first=entry.At.Substring(11,8)+" UTC · "+old.Key;
          }
       }
    }
    return count+(count==1?" image":" images")+" · "+changed+" of "+compared+" confirmed readings changed"+(first==null?"":" · first "+first);
 }
}
}
