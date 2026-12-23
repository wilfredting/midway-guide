using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
namespace Midway {
// Read the installed interface artwork once, from disk. Nothing is extracted to disk.
public class Art {
 public static Dictionary<string,Bitmap> Portrait=new Dictionary<string,Bitmap>(),Icons=new Dictionary<string,Bitmap>();
 public static Dictionary<string,Pattern> Cards=new Dictionary<string,Pattern>(),Items=new Dictionary<string,Pattern>(),Abilities=new Dictionary<string,Pattern>();
 public static readonly List<Pattern> ExtraCards=new List<Pattern>(),ExtraSkills=new List<Pattern>();
 public static readonly List<Pattern> TeamArt=new List<Pattern>(),ViewArt=new List<Pattern>();
 public static Pattern Socket;
 public static IEnumerable<Pattern> DraftArt {get{return Cards.Values.Concat(ExtraCards);}}
 public static IEnumerable<Pattern> SkillArt {get{return Abilities.Values.Concat(ExtraSkills);}}
 // Only the offline test harness keeps cosmetic bitmaps. The scanner uses the small patterns.
 internal static readonly Dictionary<string,Bitmap> Examples=new Dictionary<string,Bitmap>();
 public static string Status="Looking for local icons";
 class Entry{public int pack,start,len;}
 static string Z(byte[] data,ref int i){
    int j=i;while(data[i++]!=0){}return Encoding.UTF8.GetString(data,j,i-j-1);
 }
 static int Clip(int k){return k<0?0:k>255?255:k;}
 static Bitmap Decode(byte[] data){
    int p=BitConverter.ToInt32(data,0);
    if(data[p]==137&&data[p+1]==80||data[p]==255&&data[p+1]==216){
       using(var mem=new MemoryStream(data,p,data.Length-p))using(var image=Image.FromStream(mem))return new Bitmap(image);
    }
    int k=8+BitConverter.ToInt32(data,8);
    for(int n=0;n<BitConverter.ToInt32(data,12);n++,k+=12)if(Encoding.ASCII.GetString(data,k,4)=="DATA"){
       int b=k+4+BitConverter.ToInt32(data,k+4);
       int w=BitConverter.ToUInt16(data,b+20),h=BitConverter.ToUInt16(data,b+22);
       if(w<16||h<16||w>512||h>512)return null;
       if(data[b+26]==28&&data.Length-p==w*h*4){
         var raw=new Bitmap(w,h);
         for(int y=0;y<h;y++)for(int x=0;x<w;x++,p+=4)raw.SetPixel(x,y,Color.FromArgb(data[p+3],data[p+2],data[p+1],data[p]));
         return raw;
       }
       if(data[b+26]!=2)return null;
       int stride=(w+3)/4*16;p=data.Length-stride*((h+3)/4);if(p<0)return null;
       var pixels=new int[w*h];int[] palette=new int[4];
       bool ycocg=Encoding.ASCII.GetString(data,0,p).Contains("YCoCg");
       for(int y=0;y<h;y+=4)for(int x=0;x<w;x+=4,p+=16){
         int v=BitConverter.ToUInt16(data,p+8),u=BitConverter.ToUInt16(data,p+10);
         for(int a=0;a<4;a++){
            int t=a==0?3:a==1?0:a==2?2:1;
            int red=((v>>11)*t+(u>>11)*(3-t))*255/93;
            int green=(((v>>5)&63)*t+((u>>5)&63)*(3-t))*255/189;
            int blue=((v&31)*t+(u&31)*(3-t))*255/93;
            palette[a]=unchecked((int)0xff000000)|(red<<16)|(green<<8)|blue;
         }
         ulong indices=BitConverter.ToUInt64(data,p)>>16;int lo=data[p],hi=data[p+1];
         for(int j=0;j<4&&j+y<h;j++)for(int i=0;i<4&&i+x<w;i++){
           int col=palette[(data[p+12+j]>>(i*2))&3];
           if(ycocg){
             int ix=(int)((indices>>((j*4+i)*3))&7);
             int lum=ix==0?lo:ix==1?hi:lo>hi?((8-ix)*lo+(ix-1)*hi)/7:ix<6?((6-ix)*lo+(ix-1)*hi)/5:ix==6?0:255;
             int div=1+((col&255)>>3);
             int co=(((col>>16)&255)-128)/div,cg=(((col>>8)&255)-128)/div;
             col=unchecked((int)0xff000000)|(Clip(lum+co-cg)<<16)|(Clip(lum+cg)<<8)|Clip(lum-co-cg);
           }
           pixels[(j+y)*w+i+x]=col;
         }
       }
       Bitmap bmp=new Bitmap(w,h);var bits=bmp.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
       Marshal.Copy(pixels,0,bits.Scan0,pixels.Length);bmp.UnlockBits(bits);return bmp;
    }
    return null;
 }
 public static void Load(bool test=false){
   string root=Path.Combine(DB.Game,"pak01_");
   try{
    var t=File.ReadAllBytes(root+"dir.vpk");int pos=28;
    var index=new Dictionary<string,Entry>();
    for(string ext;(ext=Z(t,ref pos))!="";)for(string dir;(dir=Z(t,ref pos))!="";)for(string id;(id=Z(t,ref pos))!="";){
       if(ext=="vtex_c"&&dir.StartsWith("panorama/images/")&&(dir=="panorama/images/heroes"||dir=="panorama/images/heroes/icons"||dir.Contains("/heroes/selection")||dir.Contains("/items")||dir.Contains("/spellicons")||id=="item_affix_socket_png")){
         index[dir.Substring(16)+"/"+id]=new Entry{pack=BitConverter.ToUInt16(t,pos+6),start=BitConverter.ToInt32(t,pos+8),len=BitConverter.ToInt32(t,pos+12)};
       }
       pos+=18+BitConverter.ToUInt16(t,pos+4);
    }
    var needed=new Dictionary<string,string>();
    needed["socket"]="events/dark_carnival/icons/item_affix_socket_png";
    var aliases=new Dictionary<string,string>();
    foreach(string h in DB.Heroes){
     needed[h]="heroes/selection/"+h+"_png";
     foreach(string path in index.Keys.Where(x=>(x.StartsWith("heroes/"+h+"_",StringComparison.Ordinal)||x.StartsWith("heroes/icons/"+h+"_",StringComparison.Ordinal))&&x.EndsWith("_png")))
       aliases[path]=h;
     string prefix="heroes/selection/"+h+"_";
     foreach(string path in index.Keys.Where(x=>x.StartsWith(prefix,StringComparison.Ordinal)&&x.EndsWith("_png")&&x!=needed[h]))
       aliases[path]=h;
     foreach(string skill in Coach.AugmentSpells(h)){
       string std=skill.Replace("_dc","");needed[skill]="spellicons/"+(index.ContainsKey("spellicons/"+skill+"_png")?skill:std)+"_png";
     }
    }
    // Map installed ability_icon modifiers to the Midway skill IDs used by the strategy feed.
    needed["venomancer_snakekiss"]="spellicons/venomancer_snakebite_png";
    using(var file=new StreamReader(DB.Res("cosmetics.tsv"))){
      string row;while((row=file.ReadLine())!=null){
        var parts=row.Split('\t');
        if(parts.Length==2&&needed.ContainsKey(parts[0]))aliases["spellicons/"+parts[1]+"_png"]=parts[0];
      }
    }
    foreach(var path in aliases.Keys)needed[path]=path;
    foreach(var id in DB.Costs.Keys.Union(DB.Names.Keys.Where(x=>x.StartsWith(Vision.RelicPrefix)||x.StartsWith("item_dark_carnival_affix_")))){
       if(!id.StartsWith("item_")||id.StartsWith("item_recipe"))continue;
       var name=id.Substring(5)+"_png";
       needed[id]=(index.ContainsKey("items/dark_carnival_game_mode/"+name)?"items/dark_carnival_game_mode/":"items/")+name;
    }
    // Midway recipes with a different base texture name in the item definitions.
    // Nine souvenirs also use aliases in npc_items_relics.txt.
    needed[Vision.RelicPrefix+"whirlwind_rig"]="items/dark_carnival_game_mode/dark_carnival_relic_sappers_blade_png";
    needed[Vision.RelicPrefix+"gleaming_hammer"]="spellicons/dawnbreaker_celestial_hammer_png";
    needed[Vision.RelicPrefix+"sunward_armor"]="spellicons/dawnbreaker_fire_wreath_png";
    needed[Vision.RelicPrefix+"pulsar_explosion"]="spellicons/dawnbreaker_solar_guardian_png";
    needed[Vision.RelicPrefix+"solar_battery"]="spellicons/dawnbreaker_luminosity_png";
    needed[Vision.RelicPrefix+"bloated_bilesac"]="spellicons/bex_cosmic_horrors_png";
    needed[Vision.RelicPrefix+"fertile_wraps"]="spellicons/bex_eldritch_grasp_png";
    needed[Vision.RelicPrefix+"curse_whistle"]="spellicons/bex_shriek_png";
    needed[Vision.RelicPrefix+"engorgers_orb"]="spellicons/bex_howling_mass_png";
    needed["item_dc_arcanists_armor"]="items/force_field_png";
    needed["item_dc_vermillion_robe"]="items/dark_carnival_game_mode/vermillion_robe_png";
    needed["item_dc_telescope"]="items/spy_gadget_png";
    needed["item_dc_khanda"]="items/angels_demise_png";
    needed["item_dc_apex"]="items/apex_png";
    // Only the recipe diagram needs these. Keep them out of the scanner's
    // template pool so the scroll cannot be mistaken for a purchasable item.
    needed["item_dc_devils_will"]="items/dark_carnival_game_mode/devils_will_png";
    needed["recipe"]="items/recipe_png";
    foreach(var attr in new[]{"str","agi","int"})
       needed["item_dc_vambrace_"+attr]="items/vambrace_"+attr+"_png";
    foreach(var group in needed.Where(pair=>index.ContainsKey(pair.Value)).GroupBy(pair=>index[pair.Value].pack)){
     using(var f=File.Open(root+group.Key.ToString("000")+".vpk",FileMode.Open,FileAccess.Read,FileShare.ReadWrite)){
       foreach(var pair in group){
        try{
         var en=index[pair.Value];if(en.len>500000)continue;
         var block=new byte[en.len];f.Position=en.start;if(f.Read(block,0,block.Length)!=block.Length)continue;
         using(var img=Decode(block)){
            if(img==null)continue;
            if(pair.Key=="socket"){
              using(var flat=new Bitmap(64,64)){
                using(var g=Graphics.FromImage(flat)){g.Clear(Ink.Bg);g.DrawImage(img,0,0,64,64);}
                Socket=new Pattern("socket",flat,false);
              }
              if(test)Examples["socket"]=new Bitmap(img);
              continue;
            }
            string canonical;
            if(aliases.TryGetValue(pair.Key,out canonical)){
              if(pair.Key.StartsWith("heroes/icons/",StringComparison.Ordinal)){
                 using(var flat=new Bitmap(64,64)){
                    using(var canvas=Graphics.FromImage(flat)){canvas.Clear(Ink.Layer);canvas.DrawImage(img,0,0,64,64);}
                    ViewArt.Add(new Pattern(canonical,flat,false));
                    if(test)Examples[pair.Key]=new Bitmap(flat);
                 }
                 continue;
              }
              if(pair.Key.StartsWith("heroes/npc_dota_hero_",StringComparison.Ordinal)){
                 TeamArt.Add(new Pattern(canonical,img,false));
                 continue;
              }
              bool card=DB.Heroes.Contains(canonical);
              (card?ExtraCards:ExtraSkills).Add(new Pattern(canonical,img,card));
              if(test)Examples[pair.Key]=new Bitmap(img);
              continue;
            }
            bool hero=DB.Heroes.Contains(pair.Key);var bitmap=hero?new Bitmap(img,112,152):new Bitmap(img,52,Math.Max(30,52*img.Height/img.Width));
            (hero?Portrait:Icons)[pair.Key]=bitmap;
            if(pair.Key=="recipe"||pair.Key=="item_dc_devils_will"||pair.Key.StartsWith("item_dark_carnival_affix_"))continue;
            var repo=hero?Cards:pair.Key.StartsWith("item_")?Items:Abilities;
            repo[pair.Key]=new Pattern(pair.Key,bitmap,hero);
         }
        }catch(Exception){continue;}
       }
     }
    }
    // Some purchasable Midway items borrow a neutral item's artwork.
    // Share the display image without creating another recognition template.
    foreach(var id in DB.Parts.Keys.Where(k=>k.StartsWith("item_dc_")&&!Icons.ContainsKey(k))){
       Bitmap icon;
       if(Icons.TryGetValue("item_"+id.Substring(8),out icon))Icons[id]=icon;
    }
    Status=Cards.Count+" heroes   /   "+Items.Count+" items   /   "+(ExtraCards.Count+ExtraSkills.Count)+" variants";
   }catch{Status="Icons unavailable · text recognition only";}
 }
}
// A grayscale correlation score survives the dimming and desaturation of locked cards.
public class Pattern {
 internal readonly string RelicId,RelicHero;
 public string Id;public float[] Mat,Masked;internal int[] Medal,Gem;public int Brightness;
 public Pattern(string id,Bitmap b,bool card){
    Id=id;var p=new Plane(b);float[] sample=new float[48];p.Sample(0,0,b.Width,b.Height,card,sample);
    Mat=sample;
    // Landscape souvenir textures are center-cropped into a round HUD medal.
    if(id.StartsWith(Vision.RelicPrefix,StringComparison.Ordinal)){
       Medal=p.MedalColors(b.Width/2,b.Height/2,Math.Min(b.Width,b.Height));
       RelicId=id.Substring(Vision.RelicPrefix.Length);
       string[] skills;
       if(DB.Links.TryGetValue(RelicId,out skills))
          RelicHero=DB.Heroes.FirstOrDefault(h=>skills.Any(DB.Skills[h].Contains));
    }
    if(!card&&!id.StartsWith("item_")&&!id.StartsWith("npc_dota_hero_"))Gem=p.MedalColors(b.Width/2,b.Height/2,Math.Min(b.Width,b.Height));
    if(card){
      Brightness=p.Mean(0,0,b.Width,b.Height*3/4);
      Masked=new float[48];p.Sample(0,0,b.Width,b.Height,true,Masked,true);
    }
 }
}
public class Found {
 public string Id;public double Fit;public Rectangle Box;public bool Dark,Lock;
 public Found(string id,Rectangle box,double fit){Id=id;Box=box;Fit=fit;}
}
public partial class Plane {
 public int W,H;int[] pixels,area;
 public Plane(Bitmap b){
   W=b.Width;H=b.Height;pixels=new int[W*H];area=new int[(W+1)*(H+1)];
   var bits=b.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
   Marshal.Copy(bits.Scan0,pixels,0,pixels.Length);b.UnlockBits(bits);
   for(int y=0;y<H;y++){int sum=0;for(int x=0;x<W;x++){
    int c=pixels[y*W+x];sum+=((c&255)*2+((c>>8)&255)*9+((c>>16)&255)*5)>>4;
    area[(y+1)*(W+1)+x+1]=sum+area[y*(W+1)+x+1];
   }}
 }
 internal int Mean(int x,int y,int w,int h){
   int a=y*(W+1)+x,b=a+h*(W+1);
   return (area[b+w]-area[b]-area[a+w]+area[a])/(w*h);
 }
 static bool Covered(int x,int y,bool locked){
   return y>=3&&(locked?y<=6&&x>=1&&x<=4:y<=5&&(x==2||x==3));
 }
 public bool Sample(int left,int top,int w,int h,bool card,float[] z,bool locked=false){
   int sum=0,sq=0;
   for(int i=0;i<48;i++){
     int a=i%6,b=i/6,dx=Math.Max(1,w*14/100),dy=Math.Max(1,h*(card?9:10)/100);
     int x=left+w*(6+15*a)/100,y=top+h*(card?4+10*b:6+11*b)/100;
     int v=Mean(x,y,dx,dy);
     z[i]=v;
     if(card&&Covered(a,b,locked))continue;
     sum+=v;sq+=v*v;
   }
   int len=card?(locked?32:42):48;float avg=(float)sum/len;float var=sq-avg*sum;if(var<len*(card?4:15))return false;
   float k=1f/(float)Math.Sqrt(var);
   for(int i=0;i<48;i++)z[i]=(card&&Covered(i%6,i/6,locked))?0:(z[i]-avg)*k;
   return true;
 }
 public List<Found> Search(IEnumerable<Pattern> source,Rectangle region,int width,int height,int step,bool card,double threshold){
    var templates=source.ToArray();if(templates.Length==0)return new List<Found>();
    var matches=new List<Found>();var z=new float[48];region.Intersect(new Rectangle(0,0,W,H));
    for(int y=region.Top;y+height<=region.Bottom;y+=step)for(int x=region.Left;x+width<=region.Right;x+=step){
      int edge=card?Mean(x,y,width,height*3/4):0;
      int center=card?Mean(x+width*2/5,y+height*2/5,width/5,height/5):0;
      bool masked=card&&edge<44&&center>edge+25;
      if(!Sample(x,y,width,height,card,z,masked))continue;
      Pattern winner=null;double high=threshold;
      foreach(var p in templates){
         var mat=masked?p.Masked:p.Mat;float val=0;
         for(int i=0;i<48;i+=4)val+=z[i]*mat[i]+z[i+1]*mat[i+1]+z[i+2]*mat[i+2]+z[i+3]*mat[i+3];
         if(val>high){high=val;winner=p;}
      }
      if(winner!=null){
        var hit=new Found(winner.Id,new Rectangle(x,y,width,height),high);
        if(card){
          hit.Dark=edge<44&&edge<winner.Brightness*.64;
          hit.Lock=hit.Dark&&center>edge+25;
          if(hit.Dark&&!hit.Lock){
            int bright=0;
            for(int j=height/3;j<height*2/3;j+=2)for(int i=width/4;i<width*3/4;i+=2)
              if(Mean(x+i,y+j,1,1)>92)bright++;
            hit.Lock=bright>width*height/600;
          }
        }
        matches.Add(hit);
      }
    }
    var filtered=new List<Found>();
    foreach(var m in matches.OrderByDescending(v=>v.Fit))if(!filtered.Any(f=>f.Id==m.Id||f.Box.IntersectsWith(new Rectangle(m.Box.X+width/3,m.Box.Y+height/3,width/3,height/3))))filtered.Add(m);
    return filtered;
 }
 public bool Gold(int x,int y){
   if(x<0||x>=W||y<0||y>=H)return false;int v=pixels[y*W+x],r=(v>>16)&255,g=(v>>8)&255,b=v&255;
   return r>149&&g>95&&b<145&&r>b*1.38&&g>b*1.13;
 }
 public bool PurplePin(int cx,int cy,int radius){
   int count=0;
   for(int y=cy-radius;y<=cy+radius;y++)for(int x=cx-radius;x<=cx+radius;x++){
     if(x<0||x>=W||y<0||y>=H)continue;
     int c=pixels[y*W+x],b=c&255,g=(c>>8)&255,r=(c>>16)&255;
     if(b>145&&b>g+27&&b>r+14)count++;
   }
   return count>radius*radius/3;
 }
 public int Pips(Rectangle icon){
    int best=0;for(int y=icon.Bottom;y<icon.Bottom+icon.Height*.26;y++){
     int count=0,len=0;for(int i=icon.Left;i<=icon.Right;i++){
       if(Gold(i,y))len++;else{if(len>=Math.Max(2,icon.Width/19)&&len<icon.Width*.3)count++;len=0;}
     }
     if(count<=7)best=Math.Max(count,best);
    }
    return best;
 }
 public Rectangle Plus(Rectangle icon){
   int r=icon.Height/2,cx=icon.Left+icon.Width/2,cy=icon.Top-(int)(icon.Height*.48);
   int n=0,tot=0;
   for(int y=cy-r/2;y<cy+r/2;y+=2)for(int x=cx-r;x<cx+r;x+=2){if(Gold(x,y))n++;tot++;}
   if(n<tot*.18)return Rectangle.Empty;return new Rectangle(cx-r/2,cy-r/2,r,r);
 }
}
}
