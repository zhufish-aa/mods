using System;
using Terraria;
using Terraria.ID;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static void RainJump()
    {
        // Let Terraria run gravity, jump, all ModPlayers and collision.
        // Identical starts in a small disposable air shaft on a stone floor.
        int who=3;
        var old=T.player[who];
        try {
            var ground=AtSurface.ToTileCoordinates();
            for(int x=ground.X-14;x<=ground.X+14;x++)
            for(int y=ground.Y-44;y<=ground.Y+4;y++) {
                T.tile[x,y].ClearEverything();
                if (y>=ground.Y) T.tile[x,y].ResetToType(TileID.Stone);
            }
            (float,int) Test(bool rain,bool drop)
            {
                Set("Season",Key("Watch",rain?"Rain":"Calm"));
                Set("Paused",false);
                var p=T.player[who]=new Player{whoAmI=who,active=true,dead=false,name="Drop",
                    statLife=100,statLifeMax=100,statLifeMax2=100};
                p.Bottom=ground.ToWorldCoordinates(8,0);
                p.grappling[0]=-1;
                p.gravDir=1;
                float foot=p.Bottom.Y;
                float apex=0;
                int ticks=0;
                for(;ticks<300;ticks++){
                    Tick();
                    p.controlJump=ticks>=3 && ticks<32;
                    p.controlDown=drop;
                    p.Update(who);
                    float rise=foot-p.Bottom.Y;
                    if (rise>apex) apex=rise;
                    if(apex>10&&rise<.05f)break;
                }
                Log($"Player.Update rain={rain} down={drop} apex={apex:F1}px time={ticks-3} ticks.");
                Check(apex>25&&ticks<300,"jump and return to floor");
                return (apex,ticks);
            }
            var a=Test(false,false);
            var b=Test(true,false);
            var c=Test(true,true);
            Check(b.Item1>a.Item1+6 && b.Item2>a.Item2+4 && Math.Abs(a.Item1-c.Item1)<1,"rain height and down override");
        } finally {
            T.player[who]=old;
            Set("Season",Key("Watch","Calm"));
        }
    }
}
