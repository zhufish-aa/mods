using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace Aftertides;

// Catching the paper and lifting it away must be one continuous gesture.
// During overlap, pass just the piece of paper through
// the ordinary player draw cache, never the trail or world lighting pass.
// This keeps the measured position intact even when the player stands still.
public sealed class ShoreParcelLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>new AfterParent(PlayerDrawLayers.Head);
    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        var p=d.drawPlayer;
        if(d.headOnlyRender||d.shadow!=0||Main.gameMenu||Main.dedServ||
            p.whoAmI!=Main.myPlayer||p!=Main.LocalPlayer||p.dead||p.ghost||!p.active)return false;
        var h=p.GetModPlayer<ShoreHand>();
        return Front(h)&&h.Free;
    }
    internal static bool Front(ShoreHand h)
    {
        bool signed=h.Page<0&&h.Finished&&h.EventPage==9&&h.WakeCount>0;
        if(!signed&&(h.Page!=9||h.Stage<2))return false;
        var p=h.Player;
        if(p.invis||Math.Abs(p.fullRotation)>.01f||p.gravDir<0)return false;
        var w=h.Record;
        var at=signed?h.WakePoint:w.Plane;
        var d=at-p.Center;
        return Math.Abs(d.X)<37&&Math.Abs(d.Y)<46;
    }
    protected override void Draw(ref PlayerDrawSet d)
    {
        var h=d.drawPlayer.GetModPlayer<ShoreHand>();
        if(!Front(h))return;
        var w=h.Record;
        bool signed=h.Page<0;
        var pos=(signed?h.WakePoint:w.Plane)-Main.screenPosition;
        float angle=w.FoldAngle(signed?326-h.Flash:0,Main.GlobalTimeWrappedHourly)+.55f;
        int n=(int)ShoreInk.Paper(angle-.55f,Main.GlobalTimeWrappedHourly);
        d.DrawDataCache.Add(new DrawData(Ink.Art("Aftermath/Wharf"),
            new Vector2(MathF.Round(pos.X),MathF.Round(pos.Y)),new Rectangle(n%8*32,n/8*32,32,32),
            Color.White*.96f,angle,new Vector2(16),1.72f,SpriteEffects.None,0));
    }
}
