using System;
using Terraria;
using Terraria.ID;
using Microsoft.Xna.Framework;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    void Footings()
    {
        var method=TypeOf("StormMath").GetMethod("ClipLength",All);
        int x=anchor+7,y=pier-14;
        var zero=new Vector2(16*x,16*y);
        var tile=T.tile[x,y];
        int samples=0;
        void CheckDepth(float at,float height,bool below=false)
        {
            float actual=(float)method.Invoke(null,new object[]{
                zero+new Vector2(at,below?41:-25),below?-Vector2.UnitY:Vector2.UnitY,62f});
            float expected=height<0?62:25+height;
            Check(MathF.Abs(actual-expected)<.1f,$"expected {expected} actual {actual} slope {tile.Slope}");
            ++samples;
        }
        try {
            tile.ResetToType(TileID.Stone);
            CheckDepth(5,0); CheckDepth(5,0,true);
            tile.IsHalfBlock=true; CheckDepth(4,8); CheckDepth(4,0,true);
            tile.IsHalfBlock=false;
            foreach(var side in new[]{SlopeType.SlopeDownLeft,SlopeType.SlopeDownRight,SlopeType.SlopeUpLeft,SlopeType.SlopeUpRight}) {
                tile.Slope=side;
                foreach(int u in new[]{2,7,12}) {
                    float expected=side is SlopeType.SlopeDownRight or SlopeType.SlopeUpRight ? 16-u:u;
                    CheckDepth(u,expected,side is SlopeType.SlopeUpLeft or SlopeType.SlopeUpRight);
                }
            }
            tile.ResetToType(TileID.Platforms);
            tile.TileFrameX=18;tile.TileFrameY=0;
            CheckDepth(9,0);CheckDepth(9,-1,true);
            tile.IsActuated=true; CheckDepth(7,-1);
            tile.ClearEverything();CheckDepth(7,-1);
        } finally {tile.ClearEverything();}
        Log($"Clipped fire on stone, half blocks, four slopes and one-way platforms. {samples} stop distances.");
    }
}
