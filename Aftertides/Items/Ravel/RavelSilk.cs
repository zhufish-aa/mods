using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhaleCable;
using static Aftertides.WhalePaint;

namespace Aftertides;

// The visible chest slot (including vanity) chooses the real cloth. The
// attachment to the nape, trailing joint and cuff share the body's dye.
public sealed class RavelSilk : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>new AfterParent(PlayerDrawLayers.BackAcc);
    public override bool GetDefaultVisibility(PlayerDrawSet d)=>
        !d.headOnlyRender && !d.drawPlayer.dead && !d.drawPlayer.ghost && !d.drawPlayer.invis &&
        d.drawPlayer.body==EquipLoader.GetEquipSlot(Mod,nameof(WhaleMantle),EquipType.Body);

    static Vector2 Turn(Vector2 v,float a)=>new(v.X*Cos(a)-v.Y*Sin(a),v.X*Sin(a)+v.Y*Cos(a));
    static void Fold(ref PlayerDrawSet d,Texture2D map,Vector2 pos,float angle,float scale,Vector2 pivot)
    {
        if((d.playerEffect&SpriteEffects.FlipHorizontally)!=0)pivot.X=map.Width-pivot.X;
        if((d.playerEffect&SpriteEffects.FlipVertically)!=0)pivot.Y=map.Height-pivot.Y;
        var data=new DrawData(map,new Vector2(Floor(pos.X),Floor(pos.Y)),null,
            d.colorArmorBody,angle,pivot,scale,d.playerEffect,0);
        data.shader=d.cBody;
        d.DrawDataCache.Add(data);
    }
    protected override void Draw(ref PlayerDrawSet d)
    {
        var p=d.drawPlayer;
        float g=p.gravDir,f=p.direction>0?1:-1;
        int frame=p.bodyFrame.Y/56;
        float bob=frame is 7 or 8 or 9 or 14 or 15 or 16?-2*g:0;
        var chest=d.Position-Main.screenPosition+p.bodyPosition+new Vector2(p.width*.5f,p.height-21+bob);
        var seam=chest+Turn(new Vector2(-6*f,-9*g),p.bodyRotation);
        float t=(Main.GameUpdateCount%3600u)*(Tau/120f)+p.whoAmI*.43f;
        float wind=Math.Clamp(p.velocity.X/12,-1,1);
        float fall=Math.Clamp(g*p.velocity.Y/14,-1,1);
        float sway=Glass.Quiet?.52f:1;
        // Unfold against the slipstream. Opposed walking folds the hem under
        // the shoulder instead of turning the entire robe through the torso.
        float fly=Atan2(.48f*f+.79f*wind+.27f*f*Max(0,fall),1-.55f*fall);
        float a=p.bodyRotation+g*(fly+.085f*sway*Sin(t));
        float b=p.bodyRotation+g*(fly+.23f*f+.17f*sway*Sin(t-1.37f)-.17f*f*fall);
        var cuff=seam+Turn(new Vector2(-2*f,12*g),a);
        var map=Ink.Art("Ravel/Silk");
        Fold(ref d,map,cuff,b,.82f,new Vector2(11,3));
        Fold(ref d,map,seam,a,1,new Vector2(11,3));
        Fold(ref d,Ink.Art("Ravel/Feather"),cuff,b+.27f*f*g,.77f,new Vector2(11,3));
    }

    // All arcs are screen-space submissions to the same back pass. No state
    // changes, target acquisition or artificial screen shake in a gear proc.
    internal static void Show(Player p,RavelMotion knot,Vector2 camera)
    {
        int age=knot.Curl,burst=age-RavelMotion.DrawIn;
        if((uint)age>=RavelMotion.Echo)return;
        float tuck=EaseInCubic(age/9f),open=EaseOutExpo(burst/7f);
        float close=EaseInOutQuint((burst-3)/13f);
        float fade=EaseInCubic((burst-3)/13f);
        float turn=knot.School switch{0=>.56f,1=>-.13f,2=>-.71f,_=>.29f};
        var axis=Towards(knot.Heading,new Vector2(-p.direction,0));
        // The travelling brooch peels up from the two long cloth layers.
        // The pearl instead falls straight through the boot line. These
        // offsets are visual only; the observed follow-through never moves.
        if(knot.School!=2 && Abs(axis.X)>.45f)
            axis=Turn(axis,-Sign(axis.X)*p.gravDir*(.53f-.16f*open));
        var side=Across(axis);
        var center=p.Center-camera;
        var at=center+axis*(RavelWakes.Reach(tuck,open,close)+4.25f-3.5f*close);
        if(!TideFX.InRange(at,48))return;
        float a=Atan2(axis.Y,axis.X)+turn-.58f*tuck+.69f*open+close*.51f;
        float light=(.43f+.46f*tuck)*(1-fade);
        float r=21-4*tuck+8*open-6*close;
        TideFX.Stamp(Sigil.SmokePuff,at,new Vector2(1.87f*r,1.26f*r),a-.24f,WhalePaint.Wake,
            .82f*(1-fade),age*.018f,fade);
        TideFX.Branch(BranchLaw.Clasp,Sigil.WhaleKnot,at,new Vector2(r,r*(.92f+.17f*tuck)),
            a,Gold,light,-age*.037f,fade,load:tuck*(1-close));
        if((uint)burst<3)
        {
            TideFX.Flash(at,31,Gold,burst,.87f);
            int key=unchecked(0x546C12A^p.whoAmI*1211^knot.School*827^(int)(Main.GameUpdateCount-burst));
            TideFX.Spray(key,at,axis*.53f-side*.44f,Sigil.WhaleShed,Gold,3,1.32f,13,6,.05f*p.gravDir);
        }
        Span<Vector2> arc=stackalloc Vector2[14];
        for(int hand=-1;hand<=1;hand+=2)
        {
            float rate=hand>0?1.37f:.82f;
            RavelWakes.Weave(arc,knot.School,hand,tuck,open,close);
            for(int i=0;i<arc.Length;i++)arc[i]=center+axis*arc[i].X+side*arc[i].Y;
            TideFX.Trail(arc,(hand>0?5.2f:3.6f)*(.73f+.27f*open),hand>0?WhalePaint.Wake:Gold,
                light*(hand>0?.82f:.62f),hand*age*.055f*rate,fade);
        }
    }
}

// A non-luminous clasp placed on the requested side also works with low flash
// or no additive path. Never paint another wearer's hint or a portrait icon.
public sealed class RavelTassel : PlayerDrawLayer
{
    public override Position GetDefaultPosition()=>new AfterParent(PlayerDrawLayers.Head);
    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        var p=d.drawPlayer;
        return !d.headOnlyRender && !Main.gameMenu && !Main.dedServ && d.shadow==0 &&
            p.whoAmI==Main.myPlayer && p.active && !p.ghost && !p.dead && !p.invis &&
            Math.Abs(p.fullRotation)<.01f && p.GetModPlayer<SaltKnots>().Pick(0)!=null;
    }
    protected override void Draw(ref PlayerDrawSet d)
    {
        var p=d.drawPlayer;
        var k=p.GetModPlayer<SaltKnots>().Pick(0);
        if(k==null)return;
        var tag=Ink.Art(k.School switch{0=>"Ravel/WhaleFang",1=>"Ravel/Feather",2=>"Ravel/Pearl",_=>"Ravel/Bell"});
        var u=Towards(k.Heading,new Vector2(-p.direction,0));
        float time=(Main.GameUpdateCount%3600u)*(Tau/60f);
        float tuck=EaseOutExpo((k.Time+1)/11f);
        float sway=Glass.Quiet?0:Sin(time)*.12f;
        var center=d.Position-Main.screenPosition+new Vector2(p.width*.5f,p.height*.5f);
        float arm=Abs(u.Y)>Abs(u.X)?31:33;
        var point=center+u*(arm+3-3*tuck)+(k.Pending==2?-u*4:Across(u)*(sway*12));
        float turn=k.School==1?Atan2(u.Y,u.X)+1.02f:0;
        if(k.School==2&&p.gravDir<0)turn=PI;
        float scale=k.School==0?.48f:.9f;
        d.DrawDataCache.Add(new DrawData(tag,new Vector2(Floor(point.X),Floor(point.Y)),null,
            Color.White*(.86f*tuck),turn+sway,tag.Size()*.5f,scale*(.76f+.24f*tuck),SpriteEffects.None,0));
    }
}
