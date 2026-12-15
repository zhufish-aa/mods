using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe {
    void PostalCanvas(Point origin,int j,int day) {
        if(device==null||font==null)return;
        int orig=T.myPlayer,w=T.screenWidth,h=T.screenHeight;
        var screen=T.screenPosition;
        bool direct=T.drawToScreen;
        if (j==0&&day==0) {
            Lighting.Initialize();
            Lighting.Mode=Terraria.Graphics.Light.LightMode.Color;
            typeof(Lighting).GetField("_activeEngine",(System.Reflection.BindingFlags)60)!.SetValue(null,new StudyLight());
        }
        try{
            T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;T.drawToScreen=true;
            T.screenPosition=origin.ToVector2()*16+new Vector2(72,100)-new Vector2(W/2,H/2);
            device.SetRenderTarget(target);
            device.Clear(new Color(21,38,58));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            TideWindow.Passage(batch,W,H,T.screenPosition,j*5+1,day*5.4f+j*2.1f,1);
            int stone=0,station=0;
            for(int y=origin.Y-15;y<=origin.Y+25;y++)
            for(int x=origin.X-32;x<=origin.X+40;x++){
                if(!WorldGen.InWorld(x,y,1))continue;
                var tile=T.tile[x,y];
                if(!tile.HasTile)continue;
                var what=TileLoader.GetTile(tile.TileType);
                if(what is not (PostalStation or PostalBlock))continue;
                int width=16,high=16,d=0;short u=tile.TileFrameX,v=tile.TileFrameY;
                what.SetDrawPositions(x,y,ref width,ref d,ref high,ref u,ref v);
                int fx=0,fy=0;
                if(what is PostalStation){
                    T.tileFrame[tile.TileType]=(j+day*5)%12;
                    what.AnimateIndividualTile(tile.TileType,x,y,ref fx,ref fy);station++;
                }else stone++;
                var map=maps[what.Texture["Aftertides/Assets/".Length..]];
                var rect=new Rectangle(u+fx,v+fy,width,high);
                Check(rect.Left>=0&&rect.Top>=0&&rect.Right<=map.Width&&rect.Bottom<=map.Height,"station crop "+j);
                batch.Draw(map,new Vector2(16*x,16*y+d)-T.screenPosition,rect,day==0?Color.White:new Color(225,233,255));
                what.PostDraw(x,y,batch);
            }
            Write($"PIER {j+1}.{day} stone={stone} hut={station} fragments.");
            Check(stone>5&&station==72,"station placement "+j);
            Save($"Postal_{j+1}_{day}");
        }finally{T.myPlayer=orig;T.screenWidth=w;T.screenHeight=h;T.drawToScreen=direct;T.screenPosition=screen;}
    }
}
