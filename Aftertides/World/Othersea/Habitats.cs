using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static Aftertides.Atlas;
using static Aftertides.Othersea;
using Plate = Aftertides.TideHud.Plate;

namespace Aftertides;

internal static partial class OtherseaUI
{
    // Crop within a single sheet cell. Never sample the adjoining habitat.
    static void Scenery(SpriteBatch b,Rectangle dest,int site,bool live,Color color){
        Texture2D art;
        Rectangle src;
        if(site<=0){
            art=Ink.Art(site==0?"Othersea/Harbour":"Othersea/Tides");
            src=site==0?new(1,live?629:1,1252,622):new(live?838:1,site==-1?2:473,833,465);
        }else if(site is Reflection.Jungle or Reflection.Ice or Reflection.Dunes){
            int row=site-Reflection.Jungle;
            art=Ink.Art(live?"Othersea/Flourish":"Othersea/Withered");
            src=live?row switch {0=>new(3,78,1248,340),1=>new(3,465,1248,338),_=>new(3,876,1248,376)}:
                new(3,row*417+3,1248,410);
            if(live)b.Draw(Ink.Art("ReefSky"),dest,color);
        }else{
            var (name,row)=OtherseaArt.Scenery(site);
            art=Ink.Art("Othersea/"+name);
            int cellW=art.Width/2,cellH=art.Height/2;
            src=new((live?cellW:0)+5,row*cellH+5,cellW-10,cellH-10);
        }
        float ratio=(float)dest.Width/dest.Height;
        int w=Math.Min(src.Width,(int)(src.Height*ratio)),h=Math.Min(src.Height,(int)(src.Width/ratio));
        b.Draw(art,dest,new Rectangle(src.Center.X-w/2,src.Center.Y-h/2,w,h),color);
    }
    static void Journey(SpriteBatch b,float w,float h,Player player){
        var page=new Page(b,w,h);
        if(page.Header(L("生境地志","Habitats"),"Othersea/Glass"))return;
        int total=0,restored=0;
        for(int i=1;i<=Reflection.Bands;i++){
            if(Reflection.Sites[i]==default)continue;
            total++;
            if(Reflection.Lit(i))restored++;
            int x=29+(i-1)%3*286,y=76+(i-1)/3*85;
            bool over=page.Over(x,y,276,75),lit=Reflection.Lit(i),target=i==Route;
            page.Tile(Plate.Sheet,x,y,276,75);
            Scenery(b,page.Rect(x+3,y+3,270,69),i,lit,over||target?new Color(194,199,212):new Color(147,164,190));
            page.Tile(Plate.Veil,x+1,y+1,274,73,.46f);
            if(over||target)page.Tile(Plate.Rim,x,y,276,75);
            page.Label(Reflection.Land(i),x+15,y+23,lit?Gold:Color.White,.94f,211);
            page.Label(DirectionText(Reflection.Centre(i)-player.Center),x+15,y+53,Foam,.75f,224);
            if(target||lit)page.Icon(target?"Othersea/Sextant":"Othersea/Lamp",x+248,y+35,33);
            else if(Reflection.WasMissing(i))page.Label("◇",x+246,y+35,Gold,1f,32,.5f);
            if(over&&Pressed){
                Route=Route==i?-1:i;Toggle();return;
            }
        }
        page.Label(L($"已复苏    {restored} / {total}",$"Restored    {restored} / {total}"),650,40,Foam,.86f,292,1);
        string key=Reflection.Recovered!=0?L("◇   里世界缺失的生境","◇   Missing in the inner world"):"";
        if(Route>0){
            if(page.Button(29,511,418,44,L("取消追踪    ","Untrack    ")+Reflection.Land(Route),true,"Othersea/Sextant")){
                Route=-1;Toggle();return;
            }
        }else if(key.Length>0)page.Label(key,30,534,Muted,.79f,412);
        Leave(page,player);
    }
}
