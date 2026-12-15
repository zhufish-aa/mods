using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace Aftertides;

// One position and one draw for each catch and for the listening fry. Only
// the alpha sprite joins the player's draw cache on overlap. The parent stays
// in place; the shared effects pass is never flushed in the middle of armor.
internal readonly record struct EstuaryCatch(string Name,Vector2 At,float Roll,float Scale,float Opacity,int Direction,int Frames=1,int Pose=0)
{
    internal static bool CanCover(Player p) => !Main.dedServ && !Main.gameMenu &&
        p==Main.LocalPlayer && EstuaryMap.Awake(p) && !p.invis && p.gravDir>0 && MathF.Abs(p.fullRotation)<.01f;
    internal bool Covers(Player p)
    {
        var d=At-p.Center;
        return MathF.Abs(d.X)<p.width*.5f+18 && MathF.Abs(d.Y)<p.height*.5f+18;
    }
    internal DrawData Sprite(Vector2 camera)
    {
        var sheet=Ink.Art("Estuary/"+Name);
        var pos=At-camera;
        int height=sheet.Height/Frames;
        var src=new Rectangle(0,Pose*height,sheet.Width,height);
        float ink=Opacity;
        // The prop has a physical position: do not move it to avoid a face.
        // Instead let the eye line show through just during the overlap.
        var player=Main.LocalPlayer;
        if(CanCover(player)&&Covers(player))
        {
            var face=player.Center-new Vector2(0,player.height*.25f*player.gravDir);
            float dx=(At.X-face.X)/20f,dy=(At.Y-face.Y)/18f;
            float away=VFXEasing.Unit(dx*dx+dy*dy);
            ink*=.31f+.69f*away*away*(3-2*away);
        }
        return new DrawData(sheet,new Vector2(MathF.Round(pos.X),MathF.Round(pos.Y)),src,
            Color.White*ink,Roll,new Vector2(sheet.Width,height)*.5f,Scale,
            Direction>0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    internal void Base(SpriteBatch batch,Vector2 camera)
    {
        if(!CanCover(Main.LocalPlayer)||!Covers(Main.LocalPlayer))Sprite(camera).Draw(batch);
    }
}

public sealed class EstuaryCatchLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>new AfterParent(PlayerDrawLayers.Head);
    public override bool GetDefaultVisibility(PlayerDrawSet d) =>
        !d.headOnlyRender && d.shadow==0 && EstuaryCatch.CanCover(d.drawPlayer);
    protected override void Draw(ref PlayerDrawSet d)
    {
        Player p=d.drawPlayer;
        bool started=false;
        foreach(var n in Main.ActiveNPCs)
        {
            if(n.ModNPC is not EstuaryGuest g || g.State is <2 or >4 ||
                Vector2.DistanceSquared(p.Center,g.Home)>680*680)continue;
            if(!started){
                if(Atlas.Busy())return;
                started=true;
            }
            if(g is SpindleGlider w && g.State!=4)
            {
                var tuft=w.Catch;
                if(tuft.Covers(p))d.DrawDataCache.Add(tuft.Sprite(Main.screenPosition));
            }
            if(g is LamplitPolyp poly&&poly.FryVisible)
            {
                var fry=poly.Fry;
                if(fry.Covers(p))d.DrawDataCache.Add(fry.Sprite(Main.screenPosition));
            }
            if(g is not Airlung a)continue;
            if(a.ShowFree)
            {
                var free=a.Catch;
                if(free.Covers(p))d.DrawDataCache.Add(free.Sprite(Main.screenPosition));
            }
            foreach(byte index in a.Marked)
            {
                var companion=Main.player[index];
                if(!EstuaryMap.Awake(companion))continue;
                var taken=a.Carried(companion);
                if(taken.Covers(p))d.DrawDataCache.Add(taken.Sprite(Main.screenPosition));
            }
        }
    }
}
