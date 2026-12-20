using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;

namespace Midway {
public partial class Vision {
 internal sealed class ItemPopup {
    internal string Id;
    internal Rectangle Box;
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
          int y=Math.Max(0,top-z(6));
          for(;y<=top+z(6)&&y+z(6)<image.H;y++)
             if(image.Mean(start,y,span,1)<4&&image.Mean(start,y+z(5),span,1)>14)break;
          if(y>top+z(6)||y+z(70)>=image.H)continue;
          var ids=exact?new[]{id}:names.Where(n=>MissingLetter(key,n.Key)).Select(n=>n.Value);
          var patterns=ids.Where(k=>Art.Items.ContainsKey(k)&&DB.Data.Guides.Equipment.Contains(EquipmentId(k)))
             .Select(k=>Art.Items[k]).ToArray();
          if(patterns.Length==0)continue;
          var icon=image.Search(patterns,new Rectangle(left+z(8),y+z(6),z(78),z(58)),
             z(66),z(48),Math.Max(1,z(1)),false,exact?.84:.88).FirstOrDefault();
          if(icon==null)continue;
          int bottom=y+z(70);
          while(bottom<image.H&&image.Mean(start,bottom,span,1)>=4)bottom++;
          if(bottom==image.H)continue;
          return new ItemPopup{Id=EquipmentId(icon.Id),Box=new Rectangle(left,y,width,bottom-y+z(2))};
       }
       return null;
    }
 }
}
}
