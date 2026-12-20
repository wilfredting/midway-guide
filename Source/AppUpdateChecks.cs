using System;
using System.IO;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace Midway {
public static partial class Program {
 static void CheckAppUpdate(Action<string> log){
    var number=GuideVersion.Number;
    var bytes=File.ReadAllBytes(typeof(Program).Assembly.Location);
    string digest;
    using(var sha=SHA256.Create())digest="sha256:"+BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    var name="Midway-Guide-"+number+"-win-x64.exe";
    var release=new AppUpdate.Release{
       draft=false,prerelease=false,tag_name="v"+number,
       assets=new[]{new AppUpdate.Asset{
          name=name,state="uploaded",size=bytes.Length,digest=digest,
          browser_download_url="https://github.com/wilfredting/midway-guide/releases/download/v"+number+"/"+name
       }}
    };
    var json=new JavaScriptSerializer().Serialize(release);
    var update=AppUpdate.Parse(json,"0.0.1");
    Check(update!=null&&update.Number==number&&AppUpdate.Parse(json,number)==null&&AppUpdate.Parse(json,"99.0.0")==null,
       "Only update to a newer version");
    Check(AppUpdate.Parse(json.Replace(number,"4.10.0"),"4.9.0")!=null,"Compare version numbers numerically");
    foreach(var invalid in new[]{json.Replace("wilfredting/","another/"),json.Replace("false","true"),
        json.Replace("v"+number,"v"+number+"-rc"),json.Replace(digest,""),json.Replace("uploaded","pending"),
        json.Replace("win-x64.exe","win-x64.zip")}){
       bool rejected=false;
       try{AppUpdate.Parse(invalid,"0.0.1");}catch(InvalidDataException){rejected=true;}
       Check(rejected,"Reject untrusted or incomplete release");
    }
    Check(AppUpdate.AssetHost(new Uri("https://release-assets.githubusercontent.com/file"))&&
       !AppUpdate.AssetHost(new Uri("http://release-assets.githubusercontent.com/file"))&&
       !AppUpdate.AssetHost(new Uri("https://release-assets.githubusercontent.com.example.com/file")),
       "Restrict redirects to GitHub asset hosts");
    string folder=Path.Combine(DB.Root,"update-"+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(folder);
    string target=Path.Combine(folder,"Midway Guide "+number+".exe");
    try{
       bytes[0]^=1;
       bool rejected=false;
       try{update.Stage(folder,bytes);}catch(InvalidDataException){rejected=true;}
       Check(rejected&&Directory.GetFiles(folder).Length==0,"Reject corrupt downloads before writing");
       bytes[0]^=1;
       var mismatch=AppUpdate.Parse(json.Replace(number,"99.1.1"),"0.0.1");
       rejected=false;
       try{mismatch.Stage(folder,bytes);}catch(InvalidDataException){rejected=true;}
       Check(rejected&&Directory.GetFiles(folder).Length==0,"Verify product version before install");
       Check(update.Stage(folder,bytes)==target&&update.Stage(folder,bytes)==target,"Reuse a verified download");
       File.WriteAllText(target,"existing file");
       rejected=false;
       try{update.Stage(folder,bytes);}catch(InvalidDataException){rejected=true;}
       Check(rejected&&File.ReadAllText(target)=="existing file","Never replace an unrelated local file");
    }finally{
       if(File.Exists(target))File.Delete(target);
       Directory.Delete(folder);
    }
    log("App updates · stable versions, GitHub origin, SHA-256, product version and file preservation");
 }
}
}
