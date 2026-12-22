using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
public partial class Vision {
 internal sealed class ItemPopup {
    internal string Id;
    internal Rectangle Box;
    internal readonly List<AugmentCard> Cards=new List<AugmentCard>();
    internal List<Readout> Outside(List<Readout> lines){
       return lines.Where(line=>!Box.Contains(line.X,line.Y)).ToList();
    }
    // OCR can drop a letter in the large serif title (REAVER → RAVER).
    // This only narrows the icon search, never identifies an offer.
    static bool MissingLetter(string title,string name){
       if(title.Length<4||name.Length!=title.Length+1)return false;
       int i=0;
       while(i<title.Length&&title[i]==name[i])i++;
       for(;i<title.Length;i++)if(title[i]!=name[i+1])return false;
       return true;
    }
    // The game's popup has a larger gap between the icon and name than a
    // shop row. Verify the artwork and both black edges before using it.
    internal static ItemPopup Find(Plane image,List<Readout> lines,Dictionary<string,string> names,Func<int,int> z){
       foreach(var line in lines){
          string id,key=DB.Key(line.Text);
          bool exact=names.TryGetValue(key,out id);
          if(!exact&&(key.Length<4||line.Box.Height<z(10)||line.Box.Height>z(23)))continue;
          int left=line.Box.Left-z(91),top=line.Box.Top-z(18),width=z(360);
          if(left<0||left+width>image.W||top<0)continue;
          int start=left+z(9),span=width-z(18);
          // The inventory title is vertically centered in a taller header.
          // Its top is about 27 logical pixels below the border (shop: 18).
          int y=Math.Max(0,top-z(13));
          for(;y<=top+z(6)&&y+z(6)<image.H;y++)
             if(image.Mean(start,y,span,1)<4&&image.Mean(start,y+z(5),span,1)>14)break;
          if(y>top+z(6)||y+z(70)>=image.H)continue;
          var ids=exact?new[]{id}:names.Where(n=>MissingLetter(key,n.Key)).Select(n=>n.Value);
          var patterns=ids.Where(k=>Art.Items.ContainsKey(k)&&DB.Data.Guides.Equipment.Contains(EquipmentId(k)))
             .Select(k=>Art.Items[k]).ToArray();
          if(patterns.Length==0)continue;
          var icon=image.Search(patterns,new Rectangle(left+z(8),y+z(6),z(78),z(58)),
             z(66),z(48),Math.Max(1,z(1)),false,exact?.84:.88).FirstOrDefault();
          // When OCR drops the first glyph (QUICKENING → UICKENING),
          // its text box moves right too. Recover the edge from the art.
          if(icon==null&&!exact&&left>=z(22)&&names.Keys.Any(k=>k.Length==key.Length+1&&k.EndsWith(key,StringComparison.Ordinal))){
             icon=image.Search(patterns,new Rectangle(left-z(8),y+z(6),z(94),z(58)),
                z(66),z(48),Math.Max(1,z(1)),false,.88).FirstOrDefault();
             if(icon!=null){
                left=icon.Box.Left-z(14);
                start=left+z(9);
                if(left<0||left+width>image.W||image.Mean(start,y,span,1)>=4||image.Mean(start,y+z(5),span,1)<=14)continue;
             }
          }
          // Only extend the box across the socket column when the same
          // black border and filled header continue above that column.
          int wide=z(608),extra=left+width+z(9),length=wide-width-z(18);
          if(left+wide<=image.W&&image.Mean(extra,y,length,1)<4&&image.Mean(extra,y+z(5),length,1)>14){
             width=wide;
             // A grade or other overlay can cover the lower half of the
             // icon in a screenshot. Require the exact title and a strong
             // match on the exposed half of a two-column header.
             if(icon==null&&exact){
                var pattern=new GearIcon{Id=id,Shape=GearShape(patterns[0].Mat,GearDetail.Header)};
                var box=new Rectangle(left+z(14),y+z(10),z(66),z(48));
                var hit=GearMatch(image,box,new[]{pattern},z,0,GearDetail.Header);
                if(hit!=null&&hit.Fit>=.95)icon=hit;
             }
          }
          if(icon==null)continue;
          int bottom=y+z(70);
          while(bottom<image.H&&image.Mean(start,bottom,span,1)>=4)bottom++;
          if(bottom==image.H)continue;
          var popup=new ItemPopup{Id=EquipmentId(icon.Id),Box=new Rectangle(left,y,width,bottom-y+z(2))};
          if(width==wide){
             // Keep equipped augments local to the verified socket column.
             // Neither the item description nor the shop behind it is a roll.
             var sockets=lines.Where(t=>popup.Box.Contains(t.X,t.Y)).ToList();
             popup.Cards.AddRange(GradeColumn(sockets,popup.Box.Right-z(131),y+z(92),bottom-z(10),z,true));
          }
          return popup;
       }
       return null;
    }
 }
}
}
