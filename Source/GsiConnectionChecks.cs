using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Midway {
public static partial class Program {
 static string GsiRequest(int port,string method,string json,int declared=-1,bool expect=false){
   using(var client=new TcpClient(AddressFamily.InterNetwork)){
     client.ReceiveTimeout=3000;client.SendTimeout=3000;
     client.Connect(IPAddress.Loopback,port);
     using(var stream=client.GetStream())using(var reader=new StreamReader(stream,Encoding.ASCII)){
       var payload=Encoding.UTF8.GetBytes(json);
       int length=declared>=0?declared:payload.Length;
       var head=Encoding.ASCII.GetBytes(method+" / HTTP/1.1\r\nHost: 127.0.0.1\r\nContent-Type: application/json\r\n"+
          (expect?"Expect: 100-continue\r\n":"")+"Content-Length: "+length+"\r\n\r\n");
       stream.Write(head,0,head.Length);
       if(expect)Check(reader.ReadLine()=="HTTP/1.1 100 Continue"&&reader.ReadLine()=="","GSI 100 Continue");
       if(payload.Length>0)stream.Write(payload,0,payload.Length);
       return reader.ReadLine()??"";
     }
   }
 }
 // The check uses a unique simulated game installation below the test
 // output folder. Never read or modify the user's actual GSI settings.
 static void CheckGsiConnection(Action<string> log){
   var root=Path.Combine(DB.Root,"MockDota-"+Guid.NewGuid().ToString("N"));
   var folder=Path.Combine(root,"cfg","gamestate_integration");
   var file=Path.Combine(folder,"gamestate_integration_midway_guide.cfg");
   Directory.CreateDirectory(root);
   try{
     string token,body,original;
     int port;
     using(var gsi=new GsiConnection(root)){
       gsi.Start();
       Check(!gsi.Enabled&&!Directory.Exists(folder)&&gsi.Latest()==null,"GSI is opt-in");
       gsi.Enable();
       Check(gsi.Enabled&&File.Exists(file),"GSI mock configuration created "+gsi.Status);
       original=File.ReadAllText(file);
       port=int.Parse(Regex.Match(original,@"http://127\.0\.0\.1:(\d+)/").Groups[1].Value);
       token=Regex.Match(original,"\"token\" \"([0-9A-F]{48})\"").Groups[1].Value;
       Check(token.Length==48&&port>1023&&Regex.Matches(original,"\"[a-z]+\" \"1\"").Count==7,"GSI loopback and data scope");
       body="{\"auth\":{\"token\":\""+token+"\"},\"hero\":{\"name\":\"npc_dota_hero_mars\"},\"player\":{\"gold\":123},\"extra\":\"ignored\"}";
       Check(GsiRequest(port,"GET","").Contains("405")&&GsiRequest(port,"POST",body.Replace(token,new string('X',48))).Contains("403"),
         "GSI checks method and auth");
       Check(GsiRequest(port,"POST","",300000).Contains("413")&&GsiRequest(port,"POST","{").Contains("400")&&
         gsi.Latest()==null,"GSI rejects oversized and malformed requests");
       var large=body.Replace("ignored",new string('\u03A9',5000));
       Check(GsiRequest(port,"POST",large,-1,true).Contains("200")&&gsi.Status=="Connected","GSI accepts authenticated UTF-8 data");
       var state=gsi.Latest();
       var sample=GameSample.Parse(state);
       Check(sample!=null&&sample.Hero=="npc_dota_hero_mars"&&sample.Gold==123,"Decode the authenticated player payload");
       Check(state!=null&&state.Count==2&&state.ContainsKey("hero")&&state.ContainsKey("player"),"GSI strips token and unrequested fields");
       ((Dictionary<string,object>)state["player"])["gold"]=0;
       Check((int)((Dictionary<string,object>)gsi.Latest()["player"])["gold"]==123,"GSI snapshots are detached");
       using(var other=new GsiConnection(root)){
          other.Start();
          Check(other.Enabled&&other.Status!="Waiting for Dota"&&other.Latest()==null&&File.ReadAllText(file)==original,
             "A busy loopback port leaves the saved configuration intact");
       }
       Thread.Sleep(3050);
       Check(gsi.Latest()==null&&gsi.Status!="Connected","GSI expires stale updates");
     }
     using(var again=new GsiConnection(root)){
       again.Start();
       Check(again.Enabled&&again.Latest()==null&&again.Status=="Waiting for Dota","Resume existing GSI configuration "+again.Status);
       Check(GsiRequest(port,"POST",body).Contains("200")&&again.Latest()!=null,"GSI receives data after restart");
       again.Maintain(DateTime.UtcNow.AddMinutes(1));
       Check(File.ReadAllText(file)==original,"A healthy listener keeps its configuration");
     }
     var busy=new TcpListener(IPAddress.Loopback,port);
     busy.ExclusiveAddressUse=true;
     try{
       busy.Start();
       using(var transient=new GsiConnection(root)){
          transient.Start();
          Check(transient.Status=="Port busy","Recognize a busy port");
          busy.Stop();
          transient.Maintain(DateTime.UtcNow.AddMinutes(1));
          Check(File.ReadAllText(file)==original&&GsiRequest(port,"POST",body).Contains("200"),
             "Reclaim the original port without a Dota restart");
       }
       busy.Start();
       using(var changed=new GsiConnection(root)){
          changed.Start();
          File.AppendAllText(file,"// User annotation");
          changed.Maintain(DateTime.UtcNow.AddMinutes(1));
          Check(changed.Status=="Config conflict"&&File.ReadAllText(file)==original+"// User annotation",
             "Cancel automatic repair after a manual edit");
          File.WriteAllText(file,original);
       }
       using(var recover=new GsiConnection(root)){
          recover.Start();
          recover.Maintain(DateTime.UtcNow.AddMinutes(1));
          Check(File.ReadAllText(file)==original,"Retry before moving an occupied port");
          recover.Maintain(DateTime.UtcNow.AddMinutes(2));
          string fresh=File.ReadAllText(file);
          int next=int.Parse(Regex.Match(fresh,@"http://127\.0\.0\.1:(\d+)/").Groups[1].Value);
          string replacement=Regex.Match(fresh,"\"token\" \"([0-9A-F]{48})\"").Groups[1].Value;
          Check(next!=port&&replacement.Length==48&&replacement!=token&&recover.Status=="Port changed",
             "Persistent conflict chooses a free port and fresh token");
          body=body.Replace(token,replacement);port=next;token=replacement;
          Check(GsiRequest(port,"POST",body).Contains("200")&&recover.Status=="Connected",
             "Receive authenticated events after repair");
       }
     }finally{busy.Stop();}
     using(var again=new GsiConnection(root)){
       again.Start();
       Check(GsiRequest(port,"POST",body).Contains("200")&&again.Latest()!=null,"Repaired port survives a guide restart");
       again.Disable();
       again.Maintain(DateTime.UtcNow.AddMinutes(1));
       Check(!again.Enabled&&again.Latest()==null&&!File.Exists(file),"Disabling clears the connection and cancels recovery");
       again.Enable();
       Check(again.Enabled&&!File.ReadAllText(file).Contains(token),"Reinstalling generates a fresh token");
       File.AppendAllText(file,"// User annotation");
       string edited=File.ReadAllText(file);
       again.Disable();
       again.Start();
       again.Enable();
       Check(!again.Enabled&&again.Status=="Config conflict"&&File.ReadAllText(file)==edited,
          "Never replace, load or remove a modified config");
     }
     log("GSI · opt-in, loopback POST, auth, limits, expiry, retry, port recovery, restart and edited config protection");
   }finally{
     // Only clean up the named fake config and empty test directories.
     if(File.Exists(file))File.Delete(file);
     foreach(string dir in new[]{folder,Path.Combine(root,"cfg"),root})
       if(Directory.Exists(dir))Directory.Delete(dir);
   }
 }
}
}
