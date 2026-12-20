using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Midway {
// Only the public, stable Windows executable from this repository can be installed.
// Never use a response field as a local path, command line or arbitrary download URL.
internal sealed class AppUpdate {
 const string Latest="https://api.github.com/repos/wilfredting/midway-guide/releases/latest";
 const int MaxBytes=64*1024*1024;
 public sealed class Release {
    public string tag_name {get;set;}
    public bool? draft {get;set;}
    public bool? prerelease {get;set;}
    public Asset[] assets {get;set;}
 }
 public sealed class Asset {
    public string name {get;set;}
    public string state {get;set;}
    public string digest {get;set;}
    public int size {get;set;}
    public string browser_download_url {get;set;}
 }
 internal readonly string Number,Url;
 readonly string hash;
 readonly int size;
 AppUpdate(string number,Asset file){
    Number=number;Url=file.browser_download_url;hash=file.digest;size=file.size;
 }
 internal static AppUpdate Parse(string json,string installed){
    var info=new JavaScriptSerializer().Deserialize<Release>(json);
    Version next;
    if(info==null||info.draft!=false||info.prerelease!=false||
       !Regex.IsMatch(info.tag_name??"",@"\Av[0-9]+\.[0-9]+\.[0-9]+\z")||
       !Version.TryParse(info.tag_name.Substring(1),out next)||"v"+next!=info.tag_name)
       throw new InvalidDataException("Expected a stable release.");
    if(next<=new Version(installed))return null;
    string name="Midway-Guide-"+next+"-win-x64.exe";
    string url="https://github.com/wilfredting/midway-guide/releases/download/"+info.tag_name+"/"+name;
    var files=(info.assets??new Asset[0]).Where(a=>a!=null&&a.name==name).ToArray();
    if(files.Length!=1||files[0].state!="uploaded"||files[0].browser_download_url!=url||
       files[0].size<=0||files[0].size>MaxBytes||!Regex.IsMatch(files[0].digest??"",@"\Asha256:[a-f0-9]{64}\z"))
       throw new InvalidDataException("No verifiable Windows executable in this release.");
    return new AppUpdate(next.ToString(),files[0]);
 }
 internal static bool AssetHost(Uri uri){
    return uri.Scheme=="https"&&uri.IsDefaultPort&&uri.UserInfo.Length==0&&
       (uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com");
 }
 static byte[] Read(string url,int limit,bool asset){
    ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
    var uri=new Uri(url);
    for(int redirects=0;redirects<=2;redirects++){
       var request=(HttpWebRequest)WebRequest.Create(uri);
       request.UserAgent="Midway-Guide/"+GuideVersion.Number;
       request.Timeout=20000;request.ReadWriteTimeout=20000;request.AllowAutoRedirect=false;
       using(var response=(HttpWebResponse)request.GetResponse()){
          if(asset&&((int)response.StatusCode==302||(int)response.StatusCode==307)){
             uri=new Uri(uri,response.Headers["Location"]);
             if(!AssetHost(uri))throw new InvalidDataException("Unexpected release host.");
             continue;
          }
          if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException();
          using(var input=response.GetResponseStream())using(var bytes=new MemoryStream()){
             byte[] block=new byte[65536];int n;
             while((n=input.Read(block,0,block.Length))>0){
                if(bytes.Length+n>limit)throw new InvalidDataException();
                bytes.Write(block,0,n);
             }
             return bytes.ToArray();
          }
       }
    }
    throw new InvalidDataException("Too many redirects.");
 }
 internal static AppUpdate Check(){
    return Parse(Encoding.UTF8.GetString(Read(Latest,512*1024,false)),GuideVersion.Number);
 }
 void Verify(Stream stream){
    if(stream.Length!=size)throw new InvalidDataException("Wrong size.");
    using(var sha=SHA256.Create()){
       string actual=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
       if("sha256:"+actual!=hash)throw new InvalidDataException("Wrong SHA-256.");
    }
 }
 internal string Stage(string folder,byte[] bytes){
    using(var input=new MemoryStream(bytes))Verify(input);
    string path=Path.Combine(folder,"Midway Guide "+Number+".exe");
    if(!File.Exists(path)){
       string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
       var output=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
       try{
          using(output)output.Write(bytes,0,bytes.Length);
          if(FileVersionInfo.GetVersionInfo(temp).ProductVersion!=Number)throw new InvalidDataException("Wrong version.");
          File.Move(temp,path);
       }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    using(var existing=File.OpenRead(path))Verify(existing);
    if(FileVersionInfo.GetVersionInfo(path).ProductVersion!=Number)throw new InvalidDataException("Wrong version.");
    return path;
 }
 internal string Download(){
    return Stage(AppDomain.CurrentDomain.BaseDirectory,Read(Url,size,true));
 }
 internal void Launch(string path){
    using(var locked=File.OpenRead(path)){
       Verify(locked);
       using(var process=Process.Start(new ProcessStartInfo(path,"--after-update"){
          UseShellExecute=false,WorkingDirectory=AppDomain.CurrentDomain.BaseDirectory
       })){
          if(process==null)throw new IOException();
       }
    }
 }
}

public partial class Desk {
 AppUpdate update;
 string readyPath;
 string updateStatus="Check for updates";
 bool updateBusy;
 async void CheckForUpdate(bool manual){
    if(updateBusy)return;
    updateBusy=true;updateStatus="Checking…";Invalidate();
    try{
       update=await Task.Run(()=>AppUpdate.Check());
       updateStatus=update!=null?"Update to "+update.Number:manual?"Up to date":"Check for updates";
    }catch{
       updateStatus=manual?"Retry update check":"Check for updates";
       if(manual&&!IsDisposed)MessageBox.Show(this,"Couldn’t check the latest stable Windows release on GitHub. Try again later.",GuideVersion.Label);
    }finally{updateBusy=false;if(!IsDisposed)Invalidate();}
 }
 async void UpdateClick(){
    if(updateBusy)return;
    if(update==null){CheckForUpdate(true);return;}
    if(readyPath==null&&MessageBox.Show(this,"Download Midway Guide "+update.Number+" from wilfredting/midway-guide on GitHub?"+
       "\n\nThe new version will be saved beside this one and use the same Guide data folder. You can restart after the download.",
       GuideVersion.Label,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
    updateBusy=true;updateStatus="Downloading…";Invalidate();
    try{
       if(readyPath==null)readyPath=await Task.Run(()=>update.Download());
       if(IsDisposed)return;
       if(MessageBox.Show(this,"Verified "+Path.GetFileName(readyPath)+". Restart the guide now?"+
          "\n\nRestarting clears the current run from memory. To keep playing, choose No and open the new file later.",
          GuideVersion.Label,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes){
          update.Launch(readyPath);Close();
       }
    }catch{
       update=null;readyPath=null;updateStatus="Retry update check";
       if(!IsDisposed)MessageBox.Show(this,"Couldn’t download, verify or open the update. Check your connection and folder permissions. This version and your profile are unchanged.",GuideVersion.Label);
    }finally{updateBusy=false;if(!IsDisposed)Invalidate();}
 }
}
}
