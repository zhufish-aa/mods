using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.GameContent.Drawing;
using Terraria.ID;

namespace Aftertides;

// Every ore has all 16 arrangements of open edges. We only change draw frames:
// no special placement metadata or continuously growing decorative tiles in old worlds.
public abstract partial class Vein
{
    static bool Open(int i,int j){
        var at=Main.tile[i,j];
        return !at.HasUnactuatedTile||!Main.tileSolid[at.TileType]||Main.tileSolidTop[at.TileType];
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,ref short tileFrameX,ref short tileFrameY) {
        if(!WorldGen.InWorld(i,j,2))return;
        int edges=(Open(i,j-1)?1:0)|(Open(i,j+1)?2:0)|(Open(i-1,j)?4:0)|(Open(i+1,j)?8:0);
        tileFrameX=(short)(18*(i&7));tileFrameY=(short)(18*((j&7)+edges*8));
    }
    public override void PostDraw(int i,int j,SpriteBatch b){
        if(!WorldGen.InWorld(i,j,8))return;
        var tile=Main.tile[i,j];
        if(tile.IsActuated||tile.IsHalfBlock||tile.Slope!=SlopeType.Solid||tile.TileColor!=0||!TileDrawing.IsVisible(tile))return;
        if(Main.tile[i,j+1].HasTile&&Main.tile[i,j-1].HasTile)return;
        var offset=Main.drawToScreen?Vector2.Zero:new Vector2(Main.offScreenRange);
        var p=new Vector2(i*16,j*16)-Main.screenPosition+offset;
        Meadow(b,i,j,p,Lighting.GetColor(i,j),Main.GlobalTimeWrappedHourly);
    }
    public static void Meadow(SpriteBatch b,int i,int j,Vector2 p,Color c,float now){
        int salt=unchecked((i*7613)^(j*33791)^((i+j)*127))&int.MaxValue;
        if(salt%5==1||Main.tile[i,j].WallType!=WallID.None)return;
        bool up=!Main.tile[i,j-1].HasTile&&Main.tile[i,j-1].LiquidAmount==0;
        bool down=!Main.tile[i,j+1].HasTile&&Main.tile[i,j+1].LiquidAmount==0&&(salt%7!=3);
        if(!up&&!down)return;
        if(up&&Main.tile[i,j-2].HasTile)up=false;
        if(down){
            for(int n=2;n<=6;n++)if(Main.tile[i,j+n].HasTile){down=false;break;}
        }
        if(!up&&!down)return;
        int style=(salt>>3)%12;
        float gust=.037f*MathF.Sin(now*1.75f+i*.46f)+.036f*MathF.Sin(now*1.18f+i*.22f);
        SpriteEffects flip=(salt&8)==0?SpriteEffects.None:SpriteEffects.FlipHorizontally;
        var map=Ink.Art("Tiles/Meadow");
        if(up)b.Draw(map,p+new Vector2(8,3),new Rectangle(style*48,0,48,104),c, -gust,
            new Vector2(24,104),1f,flip,0);
        if(down)b.Draw(map,p+new Vector2(8,12),new Rectangle(style*48,104,48,104),c, gust,
            new Vector2(24,0),1f,flip,0);
    }
}
