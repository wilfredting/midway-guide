using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace Midway {
// Only explicit opt-in creates a configuration. Recovery can move an
// unchanged, enabled configuration to another exclusive loopback port.
internal sealed class GsiConnection : IDisposable {
 const int MaxBody=256*1024,MaxHeader=8192;
 static readonly string[] Sections={"provider","map","player","hero","abilities","items","draft"};
 readonly object gate=new object();
 readonly string game,config;
 readonly Stopwatch age=new Stopwatch();
 TcpListener listener;
 TcpClient current;
 Dictionary<string,object> latest;
 string status="Off",owned;
 int conflicts;
 DateTime retryAt=DateTime.MaxValue;
 bool disposed;

 internal GsiConnection():this(DB.Game){}
 internal GsiConnection(string root){
   game=root;
   config=Path.Combine(root,"cfg","gamestate_integration","gamestate_integration_midway_guide.cfg");
 }
 internal bool Enabled {get{lock(gate)return owned!=null;}}
 internal string Status {get{lock(gate)return Fresh()?"Connected":status;}}
 bool Fresh(){
   if(listener==null||age.ElapsedMilliseconds>=3000)latest=null;
   return latest!=null;
 }
 // Never expose the shared object graph to the UI or the OCR worker.
 static object Copy(object value){
   var fields=value as Dictionary<string,object>;
   if(fields!=null){
      var result=new Dictionary<string,object>();
      foreach(var item in fields)result[item.Key]=Copy(item.Value);
      return result;
   }
   var list=value as object[];
   return list==null?value:Array.ConvertAll(list,Copy);
 }
 internal Dictionary<string,object> Latest(){
   lock(gate)return Fresh()?(Dictionary<string,object>)Copy(latest):null;
 }

 static string Configuration(int port,string token){
   var text=new StringBuilder();
   text.AppendLine("\"Midway Guide GSI v1\"").AppendLine("{");
   text.AppendLine("  \"uri\" \"http://127.0.0.1:"+port.ToString(CultureInfo.InvariantCulture)+"/\"");
   text.AppendLine("  \"timeout\" \"5.0\"").AppendLine("  \"buffer\" \"0.1\"");
   text.AppendLine("  \"throttle\" \"0.25\"").AppendLine("  \"heartbeat\" \"1.0\"");
   text.AppendLine("  \"data\"").AppendLine("  {");
   foreach(var name in Sections)text.AppendLine("    \""+name+"\" \"1\"");
   text.AppendLine("  }").AppendLine("  \"auth\"").AppendLine("  {");
   text.AppendLine("    \"token\" \""+token+"\"").AppendLine("  }").AppendLine("}");
   return text.ToString();
 }
 static string Token(){
   var bytes=new byte[24];
   using(var rng=RandomNumberGenerator.Create())rng.GetBytes(bytes);
   return BitConverter.ToString(bytes).Replace("-","");
 }
 // Require the complete canonical file, including the unique token and
 // local URI. Never interpret a user-edited file as permission to bind.
 bool ReadConfig(out int port,out string token){
   port=0;token=null;
   var info=new FileInfo(config);
   if(info.Length>4096||(info.Attributes&FileAttributes.ReparsePoint)!=0)return false;
   var text=Encoding.ASCII.GetString(File.ReadAllBytes(config));
   var address=Regex.Match(text,@"http://127\.0\.0\.1:([0-9]{1,5})/");
   token=Regex.Match(text,"\"token\" \"([0-9A-F]{48})\"").Groups[1].Value;
   return token.Length==48&&int.TryParse(address.Groups[1].Value,out port)&&port>=1024&&port<=65535&&
          text==Configuration(port,token)&&(owned==null||owned==text);
 }
 void Install(string text,bool repair){
   Directory.CreateDirectory(Path.GetDirectoryName(config));
   string temp=config+"."+Guid.NewGuid().ToString("N")+".tmp";
   var bytes=Encoding.ASCII.GetBytes(text);
   var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None);
   try{
     using(stream)stream.Write(bytes,0,bytes.Length);
     if(repair){
        // Recheck ownership after binding and writing the replacement.
        int port;string token;
        if(owned==null||!ReadConfig(out port,out token))throw new IOException("Config changed");
        File.Replace(temp,config,null);
     }else File.Move(temp,config);
   }finally{if(File.Exists(temp))File.Delete(temp);}
 }
 internal void Start(){Open(false);}
 internal void Enable(){Open(true);}
 // The overlay timer runs even when Dota is in the background. A silent
 // sender is normal outside a game and never triggers a port change.
 internal void Maintain(DateTime now){
   lock(gate){
     if(disposed||listener!=null||owned==null||now<retryAt||retryAt==DateTime.MaxValue)return;
     Open(false);
   }
 }
 void Retry(string message){
   Stop();
   status=message;
   if(owned!=null)retryAt=DateTime.UtcNow.AddSeconds(conflicts>=3?15:2);
 }
 TcpListener Bind(int port){
   var server=new TcpListener(IPAddress.Loopback,port);
   server.ExclusiveAddressUse=true;
   try{server.Start(4);return server;}
   catch{server.Stop();throw;}
 }
 void Open(bool install){
   lock(gate){
     if(disposed||listener!=null)return;
     retryAt=DateTime.MaxValue;
     try{
       int port=0;string token;
       if(File.Exists(config)){
          if(!ReadConfig(out port,out token)){owned=null;status="Config conflict";return;}
          owned=Configuration(port,token);
       }else{
          owned=null;
          if(!install){status="Off";return;}
          if(!Directory.Exists(game)){status="Dota not found";return;}
          token=Token();
       }
       bool repair=false;
       try{listener=Bind(port);}
       catch(SocketException e){
          // Windows can report an exclusive bind conflict as AccessDenied.
          if(port==0||e.SocketErrorCode!=SocketError.AddressAlreadyInUse&&e.SocketErrorCode!=SocketError.AccessDenied)throw;
          if(++conflicts<3){Retry("Port busy");return;}
          // Bind first. If Windows won't grant a replacement, leave the
          // original URI intact and retry it later.
          listener=Bind(0);
          token=Token();
          repair=true;
       }
       var server=listener;
       if(owned==null||repair){
          string text=Configuration(((IPEndPoint)server.LocalEndpoint).Port,token);
          Install(text,repair);
          owned=text;
       }
       conflicts=0;
       status=repair?"Port changed":"Waiting for Dota";
       var thread=new Thread(()=>Listen(server,token)){IsBackground=true,Name="Midway GSI"};
       thread.Start();
     }catch(SocketException){Retry("Listener blocked");}
      catch(Exception){Retry("Setup failed");}
   }
 }
 void Stop(){
   retryAt=DateTime.MaxValue;
   var server=listener;listener=null;
   var client=current;current=null;
   latest=null;age.Reset();
   if(client!=null)client.Close();
   if(server!=null)server.Stop();
 }
 internal void Disable(){
   lock(gate){
     conflicts=0;
     Stop();
     try{
        if(File.Exists(config)){
           int port;string token;
           if(!ReadConfig(out port,out token)){owned=null;status="Config conflict";return;}
           File.Delete(config);
        }
        owned=null;status="Off";
     }catch(Exception){status="Removal failed";}
   }
 }
 public void Dispose(){
   lock(gate){disposed=true;Stop();status="Off";}
 }
 void Listen(TcpListener server,string token){
   try{
     while(true){
       using(var client=server.AcceptTcpClient()){
         lock(gate){if(server!=listener)return;current=client;}
         try{
           client.ReceiveTimeout=1500;client.SendTimeout=1000;
           using(var stream=new BufferedStream(client.GetStream(),4096)){
             string response;
             try{response=Receive(stream,server,token);}
             catch(Exception){response="400 Bad Request";}
             Write(stream,"HTTP/1.1 "+response+"\r\nConnection: close\r\nContent-Length: 0\r\n\r\n");
           }
         }catch(Exception){/* A disconnected sender must not end the listener. */}
         finally{lock(gate){if(current==client)current=null;}}
       }
     }
   }catch(Exception){
     lock(gate){if(listener==server)Retry("Listener stopped");}
   }
 }
 static void Write(Stream stream,string text){
   var bytes=Encoding.ASCII.GetBytes(text);
   stream.Write(bytes,0,bytes.Length);
   stream.Flush();
 }
 static bool Authorized(Dictionary<string,object> data,string token){
   object field;
   if(data==null||!data.TryGetValue("auth",out field))return false;
   var auth=field as Dictionary<string,object>;
   if(auth==null||!auth.TryGetValue("token",out field))return false;
   string supplied=field as string;
   if(supplied==null||supplied.Length!=token.Length)return false;
   int different=0;
   for(int i=0;i<token.Length;i++)different|=token[i]^supplied[i];
   return different==0;
 }
 // A single bounded, length-delimited POST on each loopback connection.
 // The total deadline also covers a sender trickling bytes before timeout.
 string Receive(Stream stream,TcpListener server,string token){
   var elapsed=Stopwatch.StartNew();
   var header=new byte[MaxHeader];
   int n=0;
   while(true){
     if(n==header.Length||elapsed.ElapsedMilliseconds>2000)return "400 Bad Request";
     int c=stream.ReadByte();if(c<0)return "400 Bad Request";
     header[n++]=(byte)c;
     if(n>=4&&header[n-4]==13&&header[n-3]==10&&header[n-2]==13&&c==10)break;
   }
   var lines=Encoding.ASCII.GetString(header,0,n-4).Split(new[]{"\r\n"},StringSplitOptions.None);
   if(lines[0]!="POST / HTTP/1.1"&&lines[0]!="POST / HTTP/1.0")return "405 Method Not Allowed";
   int length=-1;bool expect=false;
   for(int i=1;i<lines.Length;i++){
      int split=lines[i].IndexOf(':');if(split<=0)return "400 Bad Request";
      string name=lines[i].Substring(0,split).Trim().ToLowerInvariant(),value=lines[i].Substring(split+1).Trim();
      if(name=="transfer-encoding")return "400 Bad Request";
      if(name=="content-length"&&(length!=-1||!int.TryParse(value,NumberStyles.None,CultureInfo.InvariantCulture,out length)))
        return "400 Bad Request";
      if(name=="expect"&&value.Equals("100-continue",StringComparison.OrdinalIgnoreCase))expect=true;
   }
   if(length<1)return "411 Length Required";
   if(length>MaxBody)return "413 Payload Too Large";
   if(expect)Write(stream,"HTTP/1.1 100 Continue\r\n\r\n");
   var body=new byte[length];int offset=0;
   while(offset<length){
      int read=stream.Read(body,offset,length-offset);
      if(read==0||elapsed.ElapsedMilliseconds>2000)return "400 Bad Request";
      offset+=read;
   }
   var json=new JavaScriptSerializer{MaxJsonLength=MaxBody,RecursionLimit=32};
   var data=json.DeserializeObject(new UTF8Encoding(false,true).GetString(body)) as Dictionary<string,object>;
   if(!Authorized(data,token))return "403 Forbidden";
   var snapshot=new Dictionary<string,object>();
   foreach(var key in Sections){object value;if(data.TryGetValue(key,out value))snapshot[key]=value;}
   lock(gate){
     if(server!=listener)return "503 Service Unavailable";
     latest=snapshot;age.Restart();status="Waiting for Dota";
   }
   return "200 OK";
 }
}
}
