using System;
using System.Drawing;
using System.Linq;

namespace Midway {
public partial class Vision {
 // Dota puts the upgrade thumbnails in a vertical strip beside each recipe.
 // Locate revealed upgrades so the guide can outline them in place.
 internal static void ReadRecipeUpgrades(Plane image,ShopScan shop,string hero,Func<int,int> z){
    foreach(var recipe in shop.Recipes.Where(r=>!r.Conflict)){
       var art=RecipePaths.Parents(recipe.Id,hero).Where(Art.Items.ContainsKey).Select(id=>Art.Items[id]).ToArray();
       if(art.Length==0)continue;
       int x=recipe.Icon.Right+z(36),y=z(212);
       var strip=new Rectangle(x-z(26),y-z(63),z(52),z(126));
       if(!new Rectangle(0,0,image.W,image.H).Contains(strip))continue;
       var tent=image.AntiqueTent(x,y,z);
       recipe.Revealed=image.Search(art,strip,z(38),z(28),1,false,.87);
       if(tent.IsEmpty||!recipe.HasIcon)continue;
       recipe.Revealed.RemoveAll(hit=>tent.IntersectsWith(hit.Box));
       var options=RecipePaths.AntiqueUpgrades(recipe.Id,hero)
          .Except(recipe.Revealed.Where(hit=>hit.Fit>=.91).Select(hit=>hit.Id)).ToList();
       if(options.Count!=1||!Art.Icons.ContainsKey(options[0]))continue;
       // Leave the placeholder visible. The small gap before the gold emblem
       // in the hover tooltip also fits the preview at this size.
       var box=new Rectangle(tent.Right+z(3),tent.Top+z(2),z(32),z(24));
       if(box.Right>=image.W||shop.Popup!=null&&shop.Popup.Box.IntersectsWith(Rectangle.Union(tent,box)))continue;
       recipe.Antique=new Found(options[0],box,1);
    }
 }
}

public partial class Plane {
 // Purple roof and pillars with a dark doorway. Check both sides of the
 // silhouette so the purple shop wall and ordinary upgrade art fail closed.
 bool TentPurple(int x,int y){
    int p=pixels[y*W+x],r=p>>16&255,g=p>>8&255,b=p&255;
    return r>=35&&r<=100&&b>=60&&b<=132&&b>=r+13&&b>=g+15;
 }
 internal Rectangle AntiqueTent(int cx,int cy,Func<int,int> z){
    int side=z(7),baseY=z(7),edge=z(15);
    // One, two or three upgrades are centered with a 32-unit row pitch.
    foreach(int offset in new[]{0,-16,16,-32,32,-48,48}){
       int y=cy+z(offset);
       for(int dx=0;dx<=z(4);dx++)foreach(int x in new[]{cx+dx,cx-dx}){
          if(!TentPurple(x,y)||!TentPurple(x,y-z(4))||Mean(x,y+baseY,1,1)>24)continue;
          if(!TentPurple(x-side,y)||!TentPurple(x+side,y)||
             !TentPurple(x-side,y+baseY)||!TentPurple(x+side,y+baseY))continue;
          if(Mean(x-edge,y,1,1)>35||Mean(x+edge,y,1,1)>35||
             Mean(x-side,y-z(5),1,1)>37||Mean(x+side,y-z(5),1,1)>37)continue;
          return new Rectangle(x-z(19),y-z(14),z(38),z(28));
       }
    }
    return Rectangle.Empty;
 }
}
}
