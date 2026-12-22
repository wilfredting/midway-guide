using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Imaging;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public class Readout {
    public string Text;
    public Rectangle Box;
    public int X {get{return Box.Left + Box.Width/2;}}
    public int Y {get{return Box.Top + Box.Height/2;}}
    public Readout(string s,Rectangle b){Text=s; Box=b;}
}
public sealed class Reader {
    OcrEngine engine;
    public Reader(){ engine=OcrEngine.TryCreateFromLanguage(new Language("en-US")); if(engine==null)throw new Exception("Install English OCR in Windows Language settings.");}
    public List<Readout> Scan(Bitmap image){
        var lines=ScanText(image);
        // Combat captions are only 13 pixels tall at native 1440p. Whole
        // image OCR often returns "TAGE&" or just the clock.
        double s=image.Height/1440.0;
        // At low resolutions the camera header often splits into two
        // fragments. Only retry a likely header, and keep camera labels only.
        if(image.Height<=900&&lines.Any(t=>t.X>image.Width-346*s&&t.Y<200*s&&
            Regex.IsMatch(DB.Key(t.Text),"^(player|.*view|.*camera)$"))){
            var camera=new List<Readout>();
            ReadDetail(image,camera,s,(int)Math.Round(image.Width/2/s)-350,60,318,140,2);
            lines.AddRange(camera.Where(t=>Vision.CameraLabel(DB.Key(t.Text))));
        }
        if(Vision.StageSummary(lines,image.Width,image.Height)){
            // The decorative title and tiny difficulty caption frequently
            // disappear at different scales. Read each independently.
            ReadDetail(image,lines,s,-1004,516,394,96,3);
            ReadDetail(image,lines,s,-588,578,162,36,3);
            return lines;
        }
        if(lines.Any(t=>Vision.LifeTrade(t.Text))&&!lines.Any(t=>DB.Key(t.Text)=="leave"&&t.Y>490*s&&t.Y<725*s))
            ReadDetail(image,lines,s,250,570,270,60,3);
        if(image.Height<=720&&lines.Count(l=>Vision.GridTotal(l,image.Height))>=2){
            // Small print on the grid can lose a complete price row.
            // Keep the original counters and replace only the panel.
            var panel=new List<Readout>();
            ReadDetail(image,panel,s,-1060,140,2120,1004,1);
            if(panel.Count(l=>Vision.GridTotal(l,image.Height))>=2){
                lines.RemoveAll(t=>t.Y>140*s&&t.Y<1144*s&&Math.Abs(t.X-image.Width/2)<1060*s);
                lines.AddRange(panel);
            }
        }
        // Small print can lose the rarity or merge letters in a tall
        // standalone card's title. Retry the card without its price.
        if(image.Height<=1080){
            ReadTooltipAugments(image,lines,s);
            var aug=lines.FirstOrDefault(t=>t.X>image.Width*.72&&Math.Abs(t.Y-173*s)<20*s&&DB.Key(t.Text)=="augments");
            var band=aug==null?null:lines.FirstOrDefault(t=>Math.Abs(t.X-aug.X)<60*s&&t.Y>200*s&&t.Y<448*s&&
               Vision.IsRarity(t.Text));
            bool tall=band!=null?band.Y>360*s:aug!=null&&lines.Any(t=>Math.Abs(t.X-aug.X)<60*s&&
                t.Y>450*s&&t.Y<540*s&&DB.Key(t.Text)=="limitedtimeoffer");
            if(aug!=null&&(tall||band==null)){
                var detail=new List<Readout>();
                int center=(int)Math.Round((aug.X-image.Width/2)/s)+12;
                // A purchased card is shaded. Recover its text from the
                // red channel when the ordinary read lost the rarity.
                if(tall)ReadDetail(image,detail,s,center-170,207,332,211,2);
                else ReadDetail(image,detail,s,center-168,205,335,161,3);
                if(!detail.Any(t=>Vision.IsRarity(t.Text))){
                    detail.Clear();
                    ReadDetail(image,detail,s,center-168,208,322,tall?210:156,3,true);
                }
                foreach(var row in detail.Where(t=>Vision.IsRarity(t.Text)||Drawback.Parse(t.Text)!=null||
                    t.Y<245*s&&DB.Heroes.Any(hero=>Coach.AugmentSpells(hero).Any(skill=>DB.Key(DB.Name(skill))==DB.Key(t.Text)))||
                    Regex.IsMatch(t.Text,@"^[a-zA-Z][a-zA-Z ]+:\s*[-+−]?\s*\d"))){
                    row.Text=Regex.Replace(row.Text,@"^DAMACE:","DAMAGE:");
                    lines.RemoveAll(t=>Math.Abs(t.X-row.X)<110*s&&Math.Abs(t.Y-row.Y)<9*s);
                    lines.Add(row);
                }
            }
        }
        // The small tray card can lose the first letters of its effect or
        // the rarity. Retry just this card, keeping unrelated HUD text out.
        var tray=lines.FirstOrDefault(t=>t.X>image.Width/2+320*s&&t.Y>image.Height-440*s&&
            DB.Key(t.Text).Contains("cktosock"));
        if(tray!=null){
            int x=(int)Math.Round((tray.X-image.Width/2)/s)-200;
            int y=(int)Math.Round(tray.Y/s)-20;
            var detail=new List<Readout>();
            ReadDetail(image,detail,s,x,y,400,Math.Min(238,1440-y),image.Height<=900?3:2);
            if(detail.Any(t=>DB.Key(t.Text)=="clicktosocket")&&detail.Any(t=>Vision.IsRarity(t.Text))){
                lines.RemoveAll(t=>Math.Abs(t.X-tray.X)<200*s&&t.Y>=y*s&&t.Y<(y+238)*s);
                lines.AddRange(detail);
            }
        }
        // On a door prize the amount can disappear between LOSE and the
        // stat. Re-read just that footer and require a complete penalty.
        foreach(var loss in lines.Where(t=>Math.Abs(t.Y-957*s)<20*s&&DB.Key(t.Text)=="lose")){
            var row=new List<Readout>();
            ReadDetail(image,row,s,(int)Math.Round((loss.Box.Left-image.Width/2)/s)-12,
                (int)Math.Round(loss.Y/s)-16,320,32,2);
            var full=row.FirstOrDefault(t=>Math.Abs(t.Box.Left-loss.Box.Left)<10*s&&Drawback.Parse(t.Text)!=null);
            if(full!=null){loss.Text=full.Text;loss.Box=full.Box;}
        }
        // OCR can split a negative amount from its label or miss the
        // percentage after SHOP ITEM COST. Require an exact signed value.
        foreach(var label in lines.Where(t=>t.Text.EndsWith(":")&&t.Y>200*s).ToList()){
            var amount=lines.FirstOrDefault(t=>t.Box.Left>=label.Box.Right-2*s&&t.Box.Left<label.Box.Right+18*s&&
                Math.Abs(t.Y-label.Y)<6*s&&Regex.IsMatch(t.Text,@"^[+−–-]\d{1,3}%?$"));
            if(amount!=null&&Drawback.Parse(label.Text+" "+amount.Text)!=null){
                label.Text+=" "+amount.Text;
                label.Box=Rectangle.Union(label.Box,amount.Box);
                lines.Remove(amount);
            }else if(DB.Key(label.Text)=="shopitemcost"){
                var row=new List<Readout>();
                ReadDetail(image,row,s,(int)Math.Round((label.Box.Left-image.Width/2)/s)-10,
                   (int)Math.Round(label.Y/s)-16,248,32,2);
                var price=row.FirstOrDefault(t=>Regex.IsMatch(t.Text,@"^shop item cost:\s*\+\d{1,2}%$",RegexOptions.IgnoreCase));
                if(price!=null){label.Text=price.Text;label.Box=price.Box;}
            }
        }
        // A tilted background can make full-frame OCR split or rotate the
        // socket prompt, losing the selected augment. Isolate the card and
        // its instruction before deciding which kind of gear is eligible.
        var socketText=lines.Where(l=>l.X>image.Width/2+180*s&&l.Y>660*s&&l.Y<1160*s).Select(l=>DB.Key(l.Text)).ToList();
        if((image.Height<1080||!socketText.Any(t=>t.Contains("chooseasockettoapplythisaugmentto")))&&
            (socketText.Any(t=>t.Contains("oseasock")||t.Contains("augmentto")||t.Contains("ettoapplyth"))||
             SocketDividers(image,s)))
            ReadDetail(image,lines,s,300,695,450,263,2);
        var header=lines.Where(l=>l.Y<125*s&&Math.Abs(l.X-image.Width/2)<240*s).ToList();
        if(header.Count==0&&image.Height<=900){
            ReadDetail(image,lines,s,-170,0,340,33,4);
            ReadDetail(image,lines,s,55-(int)Math.Round(image.Width/(2*s)),78,130,37,4);
            header=lines.Where(l=>l.Y<125*s&&Math.Abs(l.X-image.Width/2)<240*s).ToList();
        }
        if(header.Any(l=>Regex.IsMatch(l.Text,@"^\d{1,2}:\d{2}$|ta[gc]e|up next",RegexOptions.IgnoreCase))&&
            !header.Any(l=>Vision.StageCaption.IsMatch(l.Text))){
            bool backstage=header.Any(l=>Regex.IsMatch(l.Text,"acksta[gc]e|up next",RegexOptions.IgnoreCase));
            if(backstage){
                int start=lines.Count;
                if(image.Height<=1080&&image.Height>900)ReadDetail(image,lines,s,-140,84,280,34,3);
                else ReadDetail(image,lines,s,-170,85,340,32,4);
                if(image.Height<=1080&&!lines.Skip(start).Any(t=>Vision.StageCaption.IsMatch(t.Text)))
                    ReadSmallStage(image,lines,s);
                // On small headers Windows OCR often closes the gap in C/G.
                // Only repair the isolated caption, never free-form game text.
                foreach(var line in lines.Skip(start)){
                    line.Text=Regex.Replace(line.Text,@"\bSTACE(?=\s+[1-3]\b)","STAGE",RegexOptions.IgnoreCase);
                    line.Text=Regex.Replace(line.Text,@"\bCRAND FINALE\b","GRAND FINALE",RegexOptions.IgnoreCase);
                }
            }
            else ReadDetail(image,lines,s,-170,0,340,33,4);
        }
        if(!lines.Any(l=>l.X>image.Width*.918&&l.Y>image.Height*.936&&Vision.WalletAmount(l.Text)>=0))
            ReadWallet(image,lines,s);
        // The small progress fraction often loses its slash. Anchor the
        // retry to the tooltip title, which moves when achievements scroll.
        if(image.Height<=1080){
            var title=lines.FirstOrDefault(l=>l.Box.Left>400*s&&DB.Key(l.Text).StartsWith("defeatcogliaccion"));
            if(title!=null)ReadDetail(image,lines,s,(int)((title.Box.Left-image.Width/2)/s)-10,
                (int)(title.Y/s)-17,700,68,3);
        }
        // The small purple price and Cog balance can vanish in full-frame OCR.
        if(!lines.Any(l=>l.Text.IndexOf("upgrade points remaining",StringComparison.OrdinalIgnoreCase)>=0))return lines;
        ReadDetail(image,lines,s,10,1181,436,66,3);
        if(!lines.Any(l=>l.X>image.Width/2+235*s&&Math.Abs(l.Y-1215*s)<24*s&&
            System.Text.RegularExpressions.Regex.IsMatch(l.Text,@"[xX×*]\s*[\d,]+\s*available\b"))){
           // At small HUD sizes the word "available" can survive without
           // its digits. Retry just that counter without the neighboring coin.
           ReadDetail(image,lines,s,260,1194,187,43,image.Height<=720?4:3);
        }
        return lines;
    }
    // Inventory tooltips move with the item. The AUGMENTS heading sits
    // below and to the right of the title, unlike the shop's centered label.
    void ReadTooltipAugments(Bitmap image,List<Readout> lines,double s){
        var header=lines.FirstOrDefault(t=>t.Y<image.Height-100*s&&Regex.IsMatch(DB.Key(t.Text),"^au[a-z]{2,5}nts$")&&
            lines.Any(l=>Math.Abs(l.Box.Left-t.X+405*s)<22*s&&Math.Abs(l.Y-t.Y+72*s)<16*s));
        if(header==null)return;
        int x=(int)Math.Round((header.X-image.Width/2)/s),y=(int)Math.Round(header.Y/s);
        var detail=new List<Readout>();
        ReadDetail(image,detail,s,x-55,y+12,330,Math.Min(1020,1440-y-12),2);
        var bands=detail.Where(t=>Math.Abs(t.X-header.X-110*s)<25*s&&Vision.IsRarity(t.Text)).ToList();
        if(bands.Count==0)return;
        // Leave the HUD and any visible shop rows below the item alone.
        int last=bands.Max(t=>t.Y);
        detail.RemoveAll(t=>t.Y>last+8*s&&!(t.Y<last+48*s&&Drawback.PenaltyRow(t.Text)));
        if(image.Height<=900)ReadDetail(image,detail,s,x-430,y-100,375,60,3);
        foreach(var row in detail){
            // Windows OCR can join the adjacent LI glyphs on the small card.
            if(DB.Key(row.Text)=="thehowungmass")row.Text="THE HOWLING MASS";
            lines.RemoveAll(t=>Math.Abs(t.X-row.X)<80*s&&Math.Abs(t.Y-row.Y)<9*s);
            lines.Add(row);
        }
    }
    // At 720p these beige glyphs are about five pixels high. Use the
    // brightest channel and enlarge the caption independently of the HUD.
    void ReadSmallStage(Bitmap image,List<Readout> lines,double s){
        int w=(int)(244*s),h=(int)(26*s);
        if(w<1||h<1||image.Width<w)return;
        // With enough resolution, favor the right end where the numbers
        // remain visible even behind an overlapping hero health bar.
        int offset=image.Height<=720?0:(int)(60*s);
        if(w+2*offset>image.Width)return;
        var rect=new Rectangle(image.Width/2-w/2+offset,(int)(89*s),w,h);
        using(var strip=new Bitmap(w,h)){
            for(int x=0;x<w;x++)for(int y=0;y<h;y++){
                int v=Math.Max(0,Math.Min(255,(int)((image.GetPixel(rect.X+x,rect.Y+y).R-10)*1.7)));
                strip.SetPixel(x,y,Color.FromArgb(v,v,v));
            }
            using(var detail=new Bitmap(strip,244*4,26*4)){
                foreach(var line in ScanText(detail))lines.Add(new Readout(line.Text,rect));
            }
        }
    }
    // Find the broad gold coin before the balance. A fixed left edge can
    // slice the first digit off a five-digit amount or include part of the
    // coin as an extra digit on a three-digit amount.
    void ReadWallet(Bitmap image,List<Readout> lines,double s){
        int start=-1;
        for(int x=Math.Max(0,image.Width-(int)(220*s));x<image.Width-(int)(60*s);x++){
            bool ink=false;
            for(int y=(int)(1381*s);y<(int)(1413*s);y++){
                var c=image.GetPixel(x,y);
                if(c.R>=140&&c.G>105&&c.R>c.G*1.12&&c.G>c.B*1.6){ink=true;break;}
            }
            if(ink){if(start<0)start=x;continue;}
            if(start<0)continue;
            if(x-start>=38*s&&x-start<=51*s){
                int width=Math.Min(image.Height<=720?126:124,(int)Math.Round((image.Width-x)/s)-15);
                ReadDetail(image,lines,s,(int)Math.Round(image.Width/(2*s))-12-width,1371,width,53,3);
                return;
            }
            start=-1;
        }
    }
    // Full-frame OCR can also return no text. The two narrow blue
    // dividers between the three rows justify a retry, never a mark.
    static bool SocketDividers(Bitmap image,double s){
        int count=0;
        foreach(int x in new[]{160,570,1050})foreach(int y in new[]{1040,1124}){
            int cx=image.Width/2+(int)Math.Round(x*s),cy=(int)Math.Round(y*s);
            if(cx>=image.Width||cy>=image.Height)continue;
            var c=image.GetPixel(cx,cy);
            if(c.R>=20&&c.R<=46&&Math.Abs(c.R-c.G)<=5&&c.B>=c.G+14&&c.B<=c.G+36)count++;
        }
        return count>=5;
    }
    void ReadDetail(Bitmap image,List<Readout> lines,double s,int x,int y,int w,int h,int magnify,bool faded=false){
        var source=new Rectangle(image.Width/2+(int)(x*s),(int)(y*s),(int)(w*s),(int)(h*s));
        if(source.Left<0||source.Top<0||source.Right>image.Width||source.Bottom>image.Height||source.Width==0||source.Height==0)return;
        using(var detail=new Bitmap(w*magnify,h*magnify)){
            using(var g=Graphics.FromImage(detail)){
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                if(faded)using(var color=new ImageAttributes()){
                    color.SetColorMatrix(new ColorMatrix{Matrix00=4,Matrix01=4,Matrix02=4,Matrix11=0,Matrix22=0,
                        Matrix40=-.19f,Matrix41=-.19f,Matrix42=-.19f});
                    g.DrawImage(image,new Rectangle(Point.Empty,detail.Size),source.X,source.Y,source.Width,source.Height,GraphicsUnit.Pixel,color);
                }else g.DrawImage(image,new Rectangle(Point.Empty,detail.Size),source,GraphicsUnit.Pixel);
            }
            foreach(var part in ScanText(detail)){
                var b=part.Box;
                var pos=new Rectangle(source.Left+b.X*source.Width/detail.Width,source.Top+b.Y*source.Height/detail.Height,
                    b.Width*source.Width/detail.Width,b.Height*source.Height/detail.Height);
                lines.Add(new Readout(part.Text,pos));
            }
        }
    }
    unsafe List<Readout> ScanText(Bitmap image){
        var list=new List<Readout>();
        int w=image.Width,h=image.Height;
        var data=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
        try{
            using(var bits=new SoftwareBitmap(BitmapPixelFormat.Bgra8,w,h,BitmapAlphaMode.Ignore)){
                var buf=new byte[w*h*4];
                System.Runtime.InteropServices.Marshal.Copy(data.Scan0,buf,0,buf.Length);
                var fn=typeof(WindowsRuntimeBufferExtensions).GetMethod("AsBuffer",new Type[]{typeof(byte[])});
                bits.CopyFromBuffer((Windows.Storage.Streams.IBuffer)fn.Invoke(null,new object[]{buf}));
                var op=engine.RecognizeAsync(bits);
                while(op.Status==Windows.Foundation.AsyncStatus.Started)System.Threading.Thread.Sleep(4);
                var result=op.GetResults();
                foreach(var line in result.Lines){
                    string s="";Rectangle box=Rectangle.Empty;
                    foreach(var word in line.Words){
                        var r=word.BoundingRect;
                        var next=new Rectangle((int)r.X,(int)r.Y,(int)r.Width,(int)r.Height);
                        if(s!=""&&next.Left-box.Right>Math.Max(17,box.Height*1.65)){list.Add(new Readout(s,box));s="";box=Rectangle.Empty;}
                        box=s==""?next:Rectangle.Union(box,next);s=(s+" "+word.Text).Trim();
                    }
                    if(s!="")list.Add(new Readout(s,box));
                }
            }
        }finally{image.UnlockBits(data);}
        return list;
    }
}
}
