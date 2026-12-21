using System;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
namespace Midway {
public static partial class Program {
 [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
 [STAThread] public static void Main(string[] args){
   bool test=args.Contains("--test");
   string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"report.txt");
   try{
     SetProcessDpiAwarenessContext(new IntPtr(-4));
     CultureInfo.DefaultThreadCurrentCulture=CultureInfo.InvariantCulture;
     if(test){DB.Root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"check");File.WriteAllText(file,"Tests started\n");}
     if(test&&args.Length==3&&args[1]=="--pool-feed"){
       DB.Init(true);
       var feed=Feed.Read(File.OpenRead(args[2]));
       using(var output=File.Create(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"tier4.gz")))feed.ExportSummary(output);
       File.AppendAllText(file,"Exported "+feed.Guides.matches+" Tier 4+ runs.\n");return;
     }
     var timer=Stopwatch.StartNew();DB.Init();
     if(test){
       Action<string> log=s=>File.AppendAllText(file,timer.ElapsedMilliseconds+" ms    "+s+"\n");
       if(args.Contains("--strategy")){
          CheckStrategy(log);CheckStrategies(log);CheckBuildSpending(log);log("PASS");return;
       }
       if(args.Contains("--planner-only")){
          Art.Load(true);CheckSouvenirItems(log);CheckPlanning(log);CheckPlanPage(log);CheckVendorDialog(log);
          string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,@"..\..\outputs\Guide data");
          Task.Run(()=>{
             CheckHearts(Directory.GetFiles(Path.Combine(root,"Regression")),log);
             Calibration.CheckApproved(Path.Combine(root,"Approved"),log);
          }).Wait();
          log("PASS");return;
       }
       int regions=Array.IndexOf(args,"--screen-regions");
       if(regions>=0&&!args.Contains("--regression-root")){
          Art.Load(true);
          CheckWatchedDraft(log);
          CheckCourierTooltip(log);
          CheckVendorDialog(log);CheckVendorChoices(log);
          CheckBarLayouts(log);
          CheckGameSample(log);
          if(args.Contains("--gsi-test"))CheckGsiConnection(log);
          Task.Run(()=>CheckPublicScreens(args[regions+1],log)).Wait();
          log("PASS");return;
       }
       var references=VerifyScreenshots(args,log);
       if(args.Contains("--refresh")){DB.Refresh();log(DB.Update);}
       CheckGuidePool(log);
       Task.Run(()=>{using(var b=new Bitmap(820,250)){
        using(var g=Graphics.FromImage(b)){g.Clear(Color.FromArgb(24,25,30));g.DrawString("Training Scope",new Font("Segoe UI",32),Brushes.White,40,70);}
        var result=new Reader().Scan(b);log("OCR "+string.Join(" ",result.Select(r=>r.Text)));if(!result.Any(t=>t.Text.Contains("Training")))throw new Exception("OCR failed");
       }}).Wait();
       Art.Load(true);log(Art.Status);CheckCourierDraft(log);Verify(log);
       CheckGameSample(log);
       CheckBarLayouts(log);
       if(regions>=0)Task.Run(()=>CheckPublicScreens(args[regions+1],log)).Wait();
       Task.Run(()=>RunScreenshots(references,log)).Wait();
       Task.Run(()=>Calibration.CheckApproved(Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(references[0])),"Approved"),log)).Wait();
       if(args.Contains("--gsi-test"))CheckGsiConnection(log);
       int lineup=Array.IndexOf(args,"--full-draft");
       if(lineup>=0)Task.Run(()=>CheckFullDraft(args[lineup+1],log)).Wait();
       int reward=Array.IndexOf(args,"--crumpy");
       if(reward>=0)Task.Run(()=>CheckCrumpy(args[reward+1],log)).Wait();
       int draft=Array.IndexOf(args,"--draft-fixture");
       if(draft>=0)Task.Run(()=>CheckDraftFrame(args[draft+1],log)).Wait();
       int mars=Array.IndexOf(args,"--mars-clips");
       if(mars>=0)Task.Run(()=>CheckMarsFrames(draft<0?null:args[draft+1],args.Skip(mars+1).Take(11).ToArray(),log)).Wait();
       int board=Array.IndexOf(args,"--board-fixture");
       if(board>=0)Task.Run(()=>CheckBoardFrame(args[board+1],log)).Wait();
       int wind=Array.IndexOf(args,"--wind-fixtures");
       if(wind>=0)Task.Run(()=>CheckWindFrames(args[wind+1],log)).Wait();
       int clips=Array.IndexOf(args,"--wind-clips");
       if(clips>=0)Task.Run(()=>CheckWindFrames(null,log,args.Skip(clips+1).Take(7).ToArray())).Wait();
       if(args.Contains("--hotkey-test"))Desk.CaptureKeyCheck(log);
       if(args.Contains("--window-test"))Desk.WindowCheck(log);
       log("PASS");return;
     }
     Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Art.Load();Start();
   }catch(Exception e){if(test)File.AppendAllText(file,e.ToString());else MessageBox.Show(e.GetBaseException().Message,"Midway Guide");Environment.ExitCode=1;}
 }
 static partial void Verify(Action<string> log);
 static partial void Start();
}
}
