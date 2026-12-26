using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Threading.Tasks;
namespace Midway {
public static partial class Ink {
 public static Color C(string h){return ColorTranslator.FromHtml("#"+h);}
 public static readonly Color CourierRed=C("FF545B");
 public static Color Bg=C("0D131F"),Layer=C("151F30"),Raised=C("202F43"),Line=C("2A394F"),Mint=C("5DE7B6"),Gold=C("FFCE6B"),Paper=C("F2F6FF"),Dim=C("ABBCD0"),Faint=C("859BB5"),Dark=C("0C1B22"),Red=C("FF9487");
 static Dictionary<string,Font> fonts=new Dictionary<string,Font>();
 public static Font Face(float size,bool strong=false,string name="Segoe UI"){
    string k=name+size+strong;if(!fonts.ContainsKey(k))fonts[k]=new Font(name,size,strong?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);return fonts[k];
 }
 public static void Text(Graphics g,string s,float x,float y,float w,float h,float size,Color c,bool strong=false,int align=0,string font="Segoe UI"){
    using(var f=new StringFormat()){f.LineAlignment=StringAlignment.Center;f.Alignment=(StringAlignment)align;f.Trimming=StringTrimming.EllipsisCharacter;f.FormatFlags=StringFormatFlags.NoWrap;
     using(var brush=new SolidBrush(c))g.DrawString(s??"",Face(size,strong,font),brush,new RectangleF(x,y,w,h),f);}
 }
 public static GraphicsPath Path(RectangleF r,float radius){
    float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));var p=new GraphicsPath();
    if(d<=1)p.AddRectangle(r);else{p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();}return p;
 }
 public static void Box(Graphics g,float x,float y,float w,float h,Color fill,float radius=8,Color? edge=null,float stroke=1){
    using(var shape=Path(new RectangleF(x,y,w,h),radius)){
      using(var brush=new SolidBrush(fill))g.FillPath(brush,shape);
      if(edge.HasValue)using(var pen=new Pen(edge.Value,stroke))g.DrawPath(pen,shape);
    }
 }
 public static void Crown(Graphics g,float x,float y,float size,Color color){
    var pts=new[]{new PointF(0,2),new PointF(5,6),new PointF(10,0),new PointF(15,6),new PointF(20,2),new PointF(17,14),new PointF(3,14)};
    using(var b=new SolidBrush(color))g.FillPolygon(b,pts.Select(t=>new PointF(x+t.X*size/20,y+t.Y*size/20)).ToArray());
 }
 public static void DrawMarks(Graphics g,List<Mark> marks,Size view,int dx,int dy){
    float s=Math.Max(.72f,view.Height/1080f);var used=new List<RectangleF>();
    g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
    foreach(var m in marks){
      if(m.CourierClear){
         var card=m.Box;card.Offset(dx,dy);
         using(var edge=new Pen(Bg,5*s))g.DrawRectangle(edge,card);
         using(var red=new Pen(m.Tint,3*s))g.DrawRectangle(red,card);
         continue;
      }
      if(m.Panel!=null){
         if(!m.HideSide)DrawBackstage(g,m,view,s);
         if(m.Diagram!=null)DrawRecipes(g,m,marks,used,view,s);
         continue;
      }
      if(m.Badge){
         Rectangle badge=m.Box;badge.Offset(dx,dy);
         if(m.Gear&&m.Gold){
            float d=badge.Width;
            Box(g,badge.X,badge.Y,d,d,Bg,d/2,Gold,s);
            Text(g,"★",badge.X-d*.1f,badge.Y-d*.15f,d*1.2f,d*1.2f,d*.82f,Gold,true,1,"Segoe UI Symbol");
            continue;
         }
         if(m.Upgrade!=null){
            Box(g,badge.X-s,badge.Y-s,badge.Width+2*s,badge.Height+2*s,
               m.NativeUpgrade?Color.Transparent:Bg,2*s,Dim,s);
            if(!m.NativeUpgrade)RecipeIcon(g,m.Upgrade,0,badge.X,badge.Y,badge.Width,badge.Height/23f);
            if(!m.UpgradeLink.IsEmpty){
               float x=badge.Right+3*s,y=m.UpgradeLink.Y+dy,end=m.UpgradeLink.X+dx-2*s;
               using(var shadow=new Pen(Bg,4*s))using(var pen=new Pen(Paper,1.4f*s)){
                  foreach(var stroke in new[]{shadow,pen}){
                     g.DrawLine(stroke,x,y,end,y);
                     g.DrawLines(stroke,new[]{new PointF(x+3*s,y-3*s),new PointF(x,y),new PointF(x+3*s,y+3*s)});
                  }
               }
            }
            continue;
         }
         if(m.Souvenir!=null){
            DrawSouvenir(g,m,badge,used,view,s);
            if(!m.Gold)continue;
         }
         if(m.Grade!=null){
            Color tint=m.Grade=="S"?Gold:m.Grade=="A"?Mint:m.Grade=="B"?C("81C8FF"):
               m.Grade=="D"||m.Grade=="SEVERE"?Red:m.Grade=="HIGH"?C("FFAB6B"):
               m.Grade=="MED"?Gold:m.Grade=="LOW"?Paper:Dim;
            Box(g,badge.X,badge.Y,badge.Width,badge.Height,Bg,5*s,tint,1.25f*s);
            float star=m.Gold?badge.Height:0;
            if(m.Gold)Text(g,"★",badge.X+2*s,badge.Y-s,star,star,.78f*star,Gold,true,1,"Segoe UI Symbol");
            float size=badge.Height*(m.Grade.Length>=3?.55f:m.Grade.Length>1?.61f:.70f);
            if(m.Grade.Length>=3)size=Math.Min(size,badge.Width/(m.Grade.Length*.72f+1));
            Text(g,m.Grade,badge.X+star,badge.Y,badge.Width-star,badge.Height,size,tint,true,1);
            continue;
         }
         if(m.Gold){
            Box(g,badge.Left-10*s,badge.Top-10*s,23*s,23*s,Bg,10*s,Gold,s);
            Text(g,"★",badge.Left-11*s,badge.Top-11*s,25*s,24*s,17*s,Gold,true,1,"Segoe UI Symbol");
         }
         continue;
      }
      if(m.Board!=null){DrawUpgradePlan(g,m.Board,view,dx,dy);continue;}
      Color color=m.Tint.IsEmpty?(m.Gold?Gold:Mint):m.Tint;
      var b=m.Box;float cx=b.IsEmpty?view.Width/2:b.X+b.Width/2+dx,cy=b.IsEmpty?view.Height*.21f:b.Y+b.Height/2+dy;
      float side=m.Quiet?b.Height+4*s:Math.Max(48*s,Math.Min(90*s,Math.Max(b.Height+8*s,b.Width+6*s)));
      if(m.ShopPin)side=Math.Max(b.Height,b.Width)+3*s;
      if((m.Title.StartsWith("BUY · ")||m.Title.StartsWith("CHECK · "))&&cy>view.Height*.16f&&
          cy<view.Height*.22f&&cx<view.Width*.74f)side=Math.Min(side,72*s);
      if(m.Title.StartsWith("SLOT NOW · "))side=Math.Max(b.Width,b.Height)+2*s;
      if(m.Gear)side=Math.Min(44*s,b.Height+5*s);
      if(!b.IsEmpty){
        var box=new RectangleF(cx-side/2,cy-side/2,side,side);
        using(var black=new Pen(Color.FromArgb(9,15,20),6*s))g.DrawRectangle(black,box.X,box.Y,box.Width,box.Height);
        using(var pen=new Pen(color,3*s)){
           if(m.Estimate)pen.DashStyle=DashStyle.Dash;
           g.DrawRectangle(pen,box.X,box.Y,box.Width,box.Height);
        }
        if(m.Crown){Box(g,cx-16*s,box.Y-13*s,32*s,23*s,Dark,3);Crown(g,cx-11*s,box.Y-9*s,22*s,Gold);}
      }
      if(m.Quiet){
        if(m.Title.StartsWith("Level ")){
           float width=g.MeasureString(m.Title,Face(13*s,true)).Width+20*s;
           float y=cy-side/2-30*s;
           Box(g,cx-width/2,y,width,23*s,Bg,5*s,color,s);
           Text(g,m.Title,cx-width/2,y,width,23*s,13*s,color,true,1);
        }
        continue;
      }
      // Adjacent shop pushpins are about 302 pixels apart at 1080p.
      float wide=Math.Min((m.ShopPin?282:380)*s,Math.Max(180*s,Math.Max(g.MeasureString(m.Title,Face(16*s,true)).Width,g.MeasureString(m.Why,Face(14*s)).Width)+30*s));
      float ht=(m.Why==""?32:54)*s;
      float left=Math.Max(4,Math.Min(view.Width-wide-4,cx-wide/2)),top=cy-side/2-ht-(m.Crown?18:9)*s;
      // Keep the crafting row and wallet free of floating messages and
      // reroll captions. The square still points at the actual control.
      bool wallet=b.IsEmpty&&(m.Title=="SAVE"||m.Title=="DONE"||m.Title=="ALT · Save");
      // A BUY caption above the lower limited offer would cover the
      // souvenir comparison and price in the row immediately above it.
      bool limited=m.PurchasePrice>0&&marks.Any(t=>t.Souvenir!=null&&t.Souvenir.Paid&&t.Souvenir.ShopRows.IntersectsWith(b));
      if(wallet||limited||m.RollQuote.HasValue||m.Title=="REROLL"||m.Title=="FREE REROLL"){
         top=16*s;
         float gap=Math.Min(view.Width*.14f,198*s);
         left=Math.Min(view.Width-wide-6*s,view.Width/2+gap);
         if(used.Any(r=>r.IntersectsWith(new RectangleF(left,top,wide,ht))))
            left=Math.Max(6*s,view.Width/2-gap-wide);
      }else{
         // A reward without an artwork match still has a verified title.
         // Keep its caption above the medal and the adjacent comparison.
         var reward=marks.FirstOrDefault(t=>t.Souvenir!=null&&!t.Souvenir.Paid&&t.ItemId==m.ItemId);
         if(reward!=null){
            float comparison=SouvenirBox(reward.Souvenir,reward.Box,s).Top;
            top=Math.Min(top,Math.Min(reward.Box.Top-14*s,comparison-4*s)+dy-ht);
         }
         if(m.ShopPin)top=cy-44*s-ht;
         if(m.Gear){top=view.Height*.737f;left=view.Width/2+24*s;}
         if(top<5)top=cy+side/2+8*s;
         if(used.Any(r=>r.IntersectsWith(new RectangleF(left,top,wide,ht))))top=Math.Max(5,top-ht-18*s);
      }
      used.Add(new RectangleF(left,top,wide,ht));
      Box(g,left,top,wide,ht,Bg,6*s,color,s);
      Text(g,m.Title,left+6,top+2*s,wide-12,26*s,16*s,color,true,1);
      if(m.Why!="")Text(g,m.Why,left+6,top+24*s,wide-12,24*s,14*s,Paper,false,1);
    }
 }
}
public class LayerWindow:Form {
 public List<Mark> Marks=new List<Mark>(); public int Dx,Dy;
 const int NoActivateLayer=0x08080088; // WS_EX_NOACTIVATE | LAYERED | TOOLWINDOW | TOPMOST
 PanelItems items;
 ItemStrip strip;
 internal Action<Reading> ItemsChanged;
 volatile IntPtr editing;
 internal bool Editing(IntPtr window){return window!=IntPtr.Zero&&window==editing;}
 // Keep the game-sized window click-through. Only painted panel controls
 // have a mouse surface, including when the panel is on another monitor.
 sealed class ItemStrip:Form {
    readonly LayerWindow layer;
    Rectangle[] tiles;
    IntPtr previous;
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")] static extern IntPtr SetFocus(IntPtr window);
    internal ItemStrip(LayerWindow owner){
       layer=owner;Owner=owner;
       ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.None;
       StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
       Cursor=Cursors.Hand;BackColor=Color.Black;
       SetStyle(ControlStyles.StandardDoubleClick,false);
       Opacity=.01; // At alpha zero layered windows pass all clicks through.
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=NoActivateLayer;return p;}}
    protected override void OnHandleCreated(EventArgs e){
       base.OnHandleCreated(e);SetWindowDisplayAffinity(Handle,0x11);
    }
    protected override void WndProc(ref Message m){
       if(m.Msg==0x21){m.Result=new IntPtr(3);return;} // WM_MOUSEACTIVATE, MA_NOACTIVATE
       base.WndProc(ref m);
    }
    protected override void OnMouseClick(MouseEventArgs e){
       base.OnMouseClick(e);
       if(e.Button!=MouseButtons.Left)return;
       var point=layer.PointToClient(PointToScreen(e.Location));
       layer.Update(); // Finish any pending scan repaint before using its tile bounds.
       var panel=layer.items;
       if(panel==null)return;
       var plan=panel.Read.Backstage;
       if(!panel.Click(point))return;
       // Only an explicit click on the search field can take keyboard
       // focus. No global key listener, shortcuts or forwarded keystrokes.
       if(panel.Editing&&layer.editing==IntPtr.Zero){
          previous=GetForegroundWindow();
          layer.editing=Handle;
          if(SetForegroundWindow(Handle))SetFocus(Handle);
          else layer.editing=IntPtr.Zero;
       }
       Redraw(panel,plan);
    }
    internal void EndSearch(){
       if(layer.editing==IntPtr.Zero)return;
       layer.editing=IntPtr.Zero;
       if(GetForegroundWindow()==Handle&&previous!=IntPtr.Zero)SetForegroundWindow(previous);
    }
    protected override void OnDeactivate(EventArgs e){
       base.OnDeactivate(e);
       layer.editing=IntPtr.Zero;
       if(layer.items==null||!layer.items.Editing)return;
       layer.items.Close();layer.Invalidate();
    }
    void Redraw(PanelItems panel,RunPlan prior){
       if(!panel.Editing)EndSearch();
       if(panel.Read.Backstage!=prior&&layer.ItemsChanged!=null)layer.ItemsChanged(panel.Read);
       layer.Invalidate();
    }
    protected override void OnMouseWheel(MouseEventArgs e){
       var panel=layer.items;
       if(panel==null||!panel.Open)return;
       panel.Scroll(-Math.Sign(e.Delta)*3);layer.Invalidate();
    }
    protected override bool IsInputKey(Keys keyData){
       return layer.editing!=IntPtr.Zero||base.IsInputKey(keyData);
    }
    protected override void OnKeyDown(KeyEventArgs e){
       var panel=layer.items;
       if(panel==null||!panel.Editing)return;
       var plan=panel.Read.Backstage;
       panel.Key(e.KeyCode);
       if(e.KeyCode==Keys.Enter||e.KeyCode==Keys.Escape||e.KeyCode==Keys.Back)e.SuppressKeyPress=true;
       Redraw(panel,plan);
    }
    protected override void OnKeyPress(KeyPressEventArgs e){
       var panel=layer.items;
       if(panel==null||!panel.Editing)return;
       panel.Type(e.KeyChar);layer.Invalidate();e.Handled=true;
    }
    internal void Align(Rectangle[] next){
       var bounds=next.Aggregate(Rectangle.Union);
       if(tiles==null||!tiles.SequenceEqual(next)){
          tiles=next.ToArray();
          var region=new Region();region.MakeEmpty();
          foreach(var tile in tiles)region.Union(new Rectangle(tile.X-bounds.X,tile.Y-bounds.Y,tile.Width,tile.Height));
          Region=region;
       }
       bounds.Offset(layer.PointToScreen(Point.Empty));
       if(Bounds!=bounds||!IsHandleCreated||!IsWindowVisible(Handle))
          SetWindowPos(Handle,new IntPtr(-1),bounds.X,bounds.Y,bounds.Width,bounds.Height,0x50);
    }
    internal void Dismiss(){
       EndSearch();
       if(IsHandleCreated&&IsWindowVisible(Handle))SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x97);
    }
 }
 [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h,uint flags);
 public LayerWindow(){
   BackColor=TransparencyKey=Color.FromArgb(1,2,3);DoubleBuffered=true;ShowInTaskbar=false;
   FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;AutoScaleMode=AutoScaleMode.None;
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=NoActivateLayer|0x20;return p;}}
 // Native positioning combines display, topmost placement and SWP_NOACTIVATE.
 // Form.Show can explicitly activate its first top-level window.
 [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int width,int height,uint flags);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 public bool ShownOnScreen {get{return IsHandleCreated&&IsWindowVisible(Handle);}}
 public void Dismiss(){
    if(strip!=null)strip.Dismiss();
    items=null;
    if(ShownOnScreen)SetWindowPos(Handle,IntPtr.Zero,0,0,0,0,0x97); // hide, no move/size/z-order/focus
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);SetWindowDisplayAffinity(Handle,0x11);}
 protected override void OnPaint(PaintEventArgs e){
    Ink.DrawMarks(e.Graphics,Marks,ClientSize,Dx,Dy);
    if(items!=null&&items.Tiles.Length>0&&ShownOnScreen){
       if(strip==null)strip=new ItemStrip(this);
       strip.Align(items.HitBoxes);
    }else if(strip!=null)strip.Dismiss();
    base.OnPaint(e);
 }
 public void Draw(Rectangle bounds,List<Mark> m,Profile p){
   if(m.Count==0){Dismiss();return;}Dx=p.OffsetX;Dy=p.OffsetY;Marks=m;
   var next=PanelItems.Visible(m);
   if(next!=null&&next!=items)next.Restore(items);
   items=next;
   if(strip!=null&&items!=null&&!items.Editing)strip.EndSearch();
   if(strip!=null&&(items==null||Bounds!=bounds))strip.Dismiss();
   if(Bounds!=bounds||!ShownOnScreen)
     SetWindowPos(Handle,new IntPtr(-1),bounds.Left,bounds.Top,bounds.Width,bounds.Height,0x50);
   Invalidate();
 }
}
public partial class Desk:Form {
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rect r);
 [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr h,ref Point p);
 [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int n,uint mods,uint key);
 [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int n);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [StructLayout(LayoutKind.Sequential)]struct Rect{public int L,T,R,B;}
 LayerWindow overlay=new LayerWindow();
 readonly GsiConnection gameData=new GsiConnection();
 string dataStatus="",lastFields="";
 Vision eyes=new Vision();
 Profile liveProfile;
 Run liveRun;
 Vision liveReader;
 bool ReplayTest {get{return liveProfile!=null;}}
 Timer clock=new Timer{Interval=100};
 DateTime next=DateTime.MinValue,stale=DateTime.MinValue;
 bool vendorFrame;
 bool busy,enabled=true,shortcut,planKey,review,cycleKey;
 string inspected;
 string[] cycleGoals=new string[0];
 void SetCycleGoals(Reading read){
    cycleGoals=read!=null&&read.Backstage!=null&&read.Shop!=null&&!P.HidePlan?
       read.Backstage.BuildGoals:new string[0];
    if(!cycleGoals.Contains(inspected))inspected=null;
    if(cycleGoals.Length>0&&!cycleKey)cycleKey=RegisterHotKey(Handle,92,0x4003,(uint)Keys.F5);
    else if(cycleGoals.Length==0&&cycleKey){UnregisterHotKey(Handle,92);cycleKey=false;inspected=null;}
 }
 int generation;IntPtr lastGame;
 public string Status="Waiting for Dota 2",LastScan="No Midway screen yet";
 Rectangle Located(IntPtr h){
    if(h==IntPtr.Zero||h==Handle)return Rectangle.Empty;
    var sb=new StringBuilder(200);GetWindowText(h,sb,200);if(!sb.ToString().StartsWith("Dota 2",StringComparison.OrdinalIgnoreCase))return Rectangle.Empty;
    try{
     if(h!=lastGame){
       uint id;GetWindowThreadProcessId(h,out id);using(var pr=Process.GetProcessById((int)id))if(!String.Equals(pr.ProcessName,"dota2",StringComparison.OrdinalIgnoreCase))return Rectangle.Empty;lastGame=h;
     }
     Rect r;Point p=new Point();if(!GetClientRect(h,out r)||!ClientToScreen(h,ref p)||r.R<800||r.B<500)return Rectangle.Empty;
     return new Rectangle(p.X,p.Y,r.R,r.B);
    }catch{return Rectangle.Empty;}
 }
 protected override void OnShown(EventArgs e){
    base.OnShown(e);shortcut=RegisterHotKey(Handle,88,0x4003,(uint)Keys.F8);
    overlay.ItemsChanged=RefreshItems;
    planKey=RegisterHotKey(Handle,90,0x4003,(uint)Keys.F6);
    gameData.Start();RegisterCapture();SetupVision();Invalidate();
    clock.Tick+=(s,ev)=>TickScreen();clock.Start();
    if(P.Network){RefreshData();CheckForUpdate(false);}
 }
 void RefreshData(){
    Task.Run((Action)DB.Refresh).ContinueWith(t=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>Invalidate()));});
 }
 protected override void OnFormClosed(FormClosedEventArgs e){
    clock.Stop();SetCycleGoals(null);if(shortcut)UnregisterHotKey(Handle,88);
    if(planKey)UnregisterHotKey(Handle,90);
    if(captureKey!=Keys.None)UnregisterHotKey(Handle,CaptureId);
    StopVision();gameData.Dispose();overlay.Dispose();base.OnFormClosed(e);
 }
 protected override void WndProc(ref Message m){
    if(m.Msg==0x0312&&m.WParam.ToInt32()==92&&cycleKey){
       int index=inspected==null?0:Array.IndexOf(cycleGoals,inspected)+1;
       inspected=index>=cycleGoals.Length?null:cycleGoals[index];
       next=DateTime.MinValue;return;
    }
    if(m.Msg==0x0312&&m.WParam.ToInt32()==90){TogglePlan();overlay.Dismiss();return;}
    if(m.Msg==0x0312&&m.WParam.ToInt32()==88){Toggle();return;}
    if(m.Msg==0x0312&&m.WParam.ToInt32()==CaptureId){CaptureShot();return;}
    if(m.Msg==0x0312&&m.WParam.ToInt32()==FailureId){ReportFailure();return;}
    base.WndProc(ref m);
 }
 void Toggle(){SetCycleGoals(null);generation++;eyes.ResetShopAdvice();enabled=!enabled;overlay.Dismiss();Status=enabled?"Waiting for Dota 2":"Paused";Invalidate();}
 void NewRun(bool manual){
    strategyReview=new StrategyReview();R.Review=null;
    BeginSession();
    preview=null;generation++;eyes=eyes.Restart(R);if(manual)eyes.Arm(R.Hero,true);review=false;
 }
 internal void ToggleReplay(){
    recording=false;BeginSession();
    preview=null;generation++;eyes.ResetShopAdvice();overlay.Dismiss();review=false;page=0;
    lastSample=null;sampleTime=DateTime.MinValue;lastFields="";
    if(!ReplayTest){
       liveProfile=P;liveRun=R;liveReader=eyes;
       P=new Profile{Clears=P.Clears.ToList(),Owned=P.Owned.ToList(),Cogs=P.Cogs,LastHero=P.LastHero,
          Difficulty=P.Difficulty,Network=P.Network,OffsetX=P.OffsetX,OffsetY=P.OffsetY,OutlineClears=P.OutlineClears};
       R=new Run{Hero=P.LastHero,Diff=P.Difficulty};eyes=new Vision(true);
       LastScan="Replay test · switch to Player Perspective in Dota";
    }else{
       P=liveProfile;R=liveRun;eyes=liveReader;
       liveProfile=null;liveRun=null;liveReader=null;
       LastScan="Live guide restored";
    }
    Invalidate();
 }
 void DisplayStatus(string msg){
    if(Status!=msg){Status=msg;Invalidate();}
 }
 void RefreshItems(Reading read){
    if(read.State!=R)return;
    // Discard any OCR result still based on the previous slot choices.
    generation++;eyes.ResetShopAdvice();inspected=null;next=DateTime.MinValue;
    SetCycleGoals(read);
    overlay.Draw(overlay.Bounds,read.Display(P.HidePlan,planKey,cycleKey),P);
    stale=DateTime.UtcNow.AddMilliseconds(820);
    Invalidate();
 }
 IntPtr GameForeground(){
    var foreground=GetForegroundWindow();
    return overlay.Editing(foreground)?lastGame:foreground;
 }
 async void TickScreen(){
   if(IsDisposed)return;
   gameData.Maintain(DateTime.UtcNow);
   string connection=gameData.Status;
   if(Tab==3&&showData&&DateTime.UtcNow>=refreshDataPanel){refreshDataPanel=DateTime.UtcNow.AddSeconds(1);Invalidate();}
   if(dataStatus!=connection){dataStatus=connection;if(connection!="Connected"&&sampleTime==DateTime.MinValue)lastFields="";Invalidate();}
   if(!enabled)return;
   var h=GameForeground();var rect=Located(h);
   if(rect.IsEmpty){SetCycleGoals(null);requestUntil=DateTime.MinValue;}
   if(rect.IsEmpty){if(busy)generation++;eyes.ResetShopAdvice();if(overlay.ShownOnScreen)overlay.Dismiss();DisplayStatus("Waiting for Dota 2");return;}
   // A slow OCR pass can outlast the normal expiry on the animated vendor.
   // The next accepted frame still replaces the advice immediately.
   if(DateTime.UtcNow>stale&&overlay.ShownOnScreen&&
      !(busy&&vendorFrame&&DateTime.UtcNow<stale.AddMilliseconds(1000)))overlay.Dismiss();
   if(busy||DateTime.UtcNow<next)return;
   busy=true;
   GameSample sample=null;
   int ver=generation;var snapshot=R.Clone();
   var reader=eyes.ForFrame();
   var watch=Stopwatch.StartNew();
   Bitmap clean=null;
   bool report=requestUntil>DateTime.UtcNow;
   bool captureFrame=!ReplayTest&&(recording||report);
   if(report)requestUntil=DateTime.MinValue;
   var local=new Profile{Clears=P.Clears.ToList(),Owned=P.Owned.ToList(),Cogs=P.Cogs,LastHero=P.LastHero,OutlineClears=P.OutlineClears};
   try{
     var result=await Task.Run(()=>{
       if(GameForeground()!=h)return null;
       using(var capture=new Bitmap(rect.Width,rect.Height)){
         using(var g=Graphics.FromImage(capture))g.CopyFromScreen(rect.Location,Point.Empty,capture.Size,CopyPixelOperation.SourceCopy);
         if(GameForeground()!=h)return null;
         if(captureFrame)clean=(Bitmap)capture.Clone();
         var pointer=System.Windows.Forms.Cursor.Position;
         reader.ShopCursor=new Point(pointer.X-rect.Left,pointer.Y-rect.Top);
         reader.LiveData=sample=ReplayTest?null:GameSample.Parse(gameData.Latest(),out reader.SpectatorData);
         var read=reader.Read(capture,snapshot,local);
         reader.LiveData=null;reader.SpectatorData=false;
         return read;
       }
     });
     if(IsDisposed||result==null||generation!=ver||!enabled||GameForeground()!=h||Located(h)!=rect){eyes.ResetShopAdvice();return;}
     if(!ReplayTest)ObserveFrame(result,clean,(int)watch.ElapsedMilliseconds,report);
     eyes=reader;
     if(!ReplayTest){
        lastSample=reader.cameraFrame?null:sample;sampleTime=DateTime.Now;
        if(lastFields!=reader.DataUsed){lastFields=reader.DataUsed;Invalidate();}
     }
     if(preview!=null){preview=null;Invalidate();}
     if(!R.Relics.SetEquals(result.State.Relics)||!R.Owned.SequenceEqual(result.State.Owned)||R.Stage!=result.State.Stage){page=0;Invalidate();}
     if(R.ManualTeam!=result.State.ManualTeam||R.Diff!=result.State.Diff||!R.Team.SequenceEqual(result.State.Team)||
        !R.DraftLocks.SequenceEqual(result.State.DraftLocks)||!R.AllyAuras.SetEquals(result.State.AllyAuras)||
        R.Mine!=result.State.Mine||R.Viewing!=result.State.Viewing||!R.Lineup.SequenceEqual(result.State.Lineup))Invalidate();
     if(Tab==1&&(R.Gold!=result.State.Gold||R.Lives!=result.State.Lives||R.TeamLives!=result.State.TeamLives||
        R.LevelButtons!=result.State.LevelButtons||!R.Ranks.SequenceEqual(result.State.Ranks)||PlanNote.Changed(R.Note,result.State.Note)))Invalidate();
     if(R.Stage>result.State.Stage||R.Hero!=result.State.Hero)strategyReview=new StrategyReview();
     R=result.State;
     if(P.AiReview&&!ReplayTest&&!reader.cameraFrame&&result.ShoppingBreak&&result.Backstage!=null){
        var prior=R.Review;string status=strategyReview.Status;
        strategyReview.Observe(R);
        if(prior!=R.Review){R.Note=null;eyes.ResetShopAdvice();result.RefreshPlan();}
        if(prior!=R.Review||status!=strategyReview.Status)Invalidate();
     }
     if(result.Clear!=null||result.CourierClears!=null)review=false;
     else if(result.Mode.StartsWith("Result"))review=true;
     if(!ReplayTest&&P.ApplyProgress(result)){Save();Invalidate();}
     LastScan=result.DisplaySummary;
     SetCycleGoals(result);
     vendorFrame=result.Facts.Screen=="Vendor";
     overlay.Draw(rect,result.Display(P.HidePlan,planKey,cycleKey,inspected),P);stale=DateTime.UtcNow.AddMilliseconds(820);
     DisplayStatus(result.DisplayMode);
   }catch(Exception ex){
     if(!IsDisposed){
       if(clean!=null&&generation==ver&&enabled&&GetForegroundWindow()==h&&Located(h)==rect){
          var failed=new Reading{State=R,Mode="Scan failed · "+ex.GetBaseException().GetType().Name};
          failed.Facts.Screen="Scan error";
          ObserveFrame(failed,clean,(int)watch.ElapsedMilliseconds,report);
       }
       eyes.ResetShopAdvice();overlay.Dismiss();LastScan=ex.GetBaseException().Message;DisplayStatus("Scan unavailable");
     }
   }
   finally{if(clean!=null)clean.Dispose();next=DateTime.UtcNow.AddMilliseconds(130);busy=false;}
 }
}
}
