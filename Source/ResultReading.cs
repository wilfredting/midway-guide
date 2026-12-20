using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace Midway {
public partial class Vision {
 // The post-game board can be opened without a preceding HUD scan.
 // The difficulty badge is on the left, well away from the player names.
 internal static bool StageSummary(List<Readout> lines,int w,int h){
    return lines.Any(t=>Math.Abs(t.X-w/2+803*h/1440)<h*.09&&Math.Abs(t.Y-h*.498)<h*.018&&
       Regex.IsMatch(DB.Key(t.Text),"^sta[gc]esummary$"));
 }
 static string ResultHero(List<Readout> lines,int center,int h){
    // OCR can merge the circular level number with the name, or split
    // a long name into separate words. Never read the player handle below.
    var words=lines.Where(t=>Math.Abs(t.X-center)<h*.13&&Math.Abs(t.Y-h*.419)<h*.009)
       .OrderBy(t=>t.X).Select(t=>t.Text);
    return HeroName(Regex.Replace(DB.Key(string.Concat(words)),@"^\d+",""));
 }
 void ConfirmWin(Reading read,string hero,int difficulty){
    if(hero==null||difficulty<5||difficulty>6||replay||cameraFrame||ObserveOnly||singlePreview||
       read.State.Viewing!=null&&read.State.Mine==null){wins=0;return;}
    string key=hero+"|"+difficulty;
    wins=prevVictory==key?wins+1:1;
    prevVictory=key;
    if(wins<2)return;
    read.State.Diff=difficulty;
    read.Clear=hero;
    read.Mode="Confirmed clear · "+DB.Name(hero);
 }
 void ReadSummary(Reading read,Plane screen,List<Readout> lines){
    var r=read.State;
    int w=screen.W,h=screen.H;
    Func<int,int> px=n=>(int)Math.Round(n*h/1440.0);
    read.Facts.Screen="Result";
    read.Mode="Result · check courier progress";
    var headings=lines.Where(t=>Math.Abs(t.X-w/2+px(807))<px(110)&&Math.Abs(t.Y-px(565))<px(40)).ToArray();
    var defeat=headings.FirstOrDefault(t=>DB.Key(t.Text)=="defeat");
    if(defeat!=null){
       read.Facts.Put("Result","Defeat",defeat.Box,"Stage summary heading");
       read.Mode="Run ended · no new clear";
       wins=0;return;
    }
    if(headings.Any(t=>t.Text.Contains("?"))){wins=0;return;}
    var victory=headings.FirstOrDefault(t=>DB.Key(t.Text)=="victory"||DB.Key(t.Text)=="vigtory");
    if(victory==null){wins=0;return;}
    read.Facts.Put("Result","Victory",victory.Box,"Stage summary heading");
    var badge=lines.Where(t=>Math.Abs(t.X-w/2+px(506))<px(78)&&Math.Abs(t.Y-px(593))<px(14)).ToList();
    var levels=Enumerable.Range(1,6).Where(i=>badge.Any(t=>DB.Key(t.Text)==DB.Key(Coach.Levels[i])||
        i==5&&DB.Key(t.Text)=="puppetkinc")).ToArray();
    if(levels.Length!=1){wins=0;return;}
    int difficulty=levels[0];
    read.Facts.Put("Difficulty",difficulty.ToString(),new Rectangle(w/2-px(586),px(514),px(160),px(105)),"Result badge");
    var centers=Enumerable.Range(0,4).Select(i=>w/2+px(-134+380*i)).ToArray();
    var heroes=centers.Select(cx=>ResultHero(lines,cx,h)).ToArray();
    var seen=heroes.Where(id=>id!=null).ToArray();
    if(seen.Length<2||seen.Distinct().Count()!=seen.Length){wins=0;return;}
    int highlighted=screen.ResultColumn(centers);
    string self=r.Mine??(known?r.Hero:null);
    if(highlighted>=0){
       if(self!=null&&heroes[highlighted]!=self){wins=0;return;}
       self=heroes[highlighted];
    }
    if(self==null||!seen.Contains(self)||Local!=null&&Local.Hero!=null&&Local.Hero!=self){wins=0;return;}
    int x=centers[Array.IndexOf(heroes,self)];
    read.Facts.Put("Hero",DB.Name(self),new Rectangle(x-px(180),px(583),px(360),px(38)),
       highlighted>=0?"Highlighted result column":"Confirmed player in results");
    ConfirmWin(read,self,difficulty);
 }
}
public partial class Plane {
 // Compare blank strips just inside each stat column. The local column
 // has a lighter purple background throughout, independent of text color.
 internal int ResultColumn(int[] centers){
    Func<int,int> px=n=>(int)Math.Round(n*H/1440.0);
    if(H<720||centers[0]<px(180)||centers.Last()>=W)return -1;
    int winner=-1;
    foreach(int y in new[]{680,740,800}){
       var shades=centers.Select(x=>Mean(x-px(178),px(y),px(10),px(18))).ToArray();
       int index=Array.IndexOf(shades,shades.Max());
       var rest=shades.Where((v,i)=>i!=index).ToArray();
       if(rest.Min()<10||rest.Max()-rest.Min()>4||shades[index]-rest.Max()<7||
          shades[index]>60||winner>=0&&winner!=index)return -1;
       winner=index;
    }
    return winner;
 }
}
}
