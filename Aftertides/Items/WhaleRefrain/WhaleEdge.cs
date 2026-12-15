using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.WhaleCable;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;
using static System.MathF;

namespace Aftertides;

public sealed class WhaleClasp : WhaleInk
{
    public override string Texture=>WhaleStudio.Art+"Blade";
    protected override int Duration=>75;
    protected override DamageClass School=>DamageClass.Melee;
    protected override bool Live=>false;
    protected override bool Cross(Rectangle box)=>false;
    protected override void Move(){ }
    internal static Projectile Last(Player p)
    {
        foreach(var mark in Main.ActiveProjectiles)
            if(mark.owner==p.whoAmI && mark.ModProjectile is WhaleClasp && WhaleStudio.Near(p,mark.Center,590))return mark;
        return null;
    }
    public override void Paint(SpriteBatch batch,Vector2 camera)
    {
        var at=Start-camera;
        float fade=EaseInCubic((Age-54)/21f);
        var lit=WhaleStudio.Near(Bearer,Start,590);
        WhaleThread.Knot(at,(lit?49:35)*EaseOutBack(Age/12f),Age/60f,(lit?.85f:.36f)*(1-fade),fade);
        if(!lit || Bearer.HeldItem.ModItem is not WhalebinderBlade || Glass.Quiet)return;
        var target=Bearer.MountedCenter-camera;
        var side=Across(Towards(target-at,Axis));
        Span<Vector2> loose=stackalloc Vector2[23];
        for(int i=0;i<loose.Length;i++)
        {
            float x=i/(float)(loose.Length-1);
            loose[i]=Vector2.Lerp(at,target,x)+side*((19+7*Sin(Age*.18f-x*5.3f))*Sin(PI*x));
        }
        TideFX.Trail(loose,9,Gold,.41f*(1-fade),Age*.009f,fade);
    }
}

public sealed class WhaleEdge : WhaleInk
{
    public override string Texture=>WhaleStudio.Art+"Edge";
    protected override int Duration=>34;
    protected override DamageClass School=>DamageClass.Melee;
    protected override Vector2 Sightline=>Return?Start:Bearer.MountedCenter;
    protected override bool Live=>Age>=9 && Age<=(Return?24:21);
    bool Return=>Voice==1;
    bool struck;
    float Hand=>(Axis.X<0?-1:1)*Bearer.gravDir;
    // Both the painted steel and the collision samples use this pivot. On a
    // splice the hand does not teleport to the knot: only the blade returns.
    Vector2 Pose(float age,out Vector2 grip,out Vector2 axis)
    {
        float t=Smooth((age-8)/(Return?16f:13f));
        float q=Unit(age/9f);
        float swing=Sin(PI*t);
        float h=Hand;
        if(!Return)
        {
            axis=Heading(Axis.ToRotation()+h*(-1.48f+2.96f*t+.36f*(1-EaseInCubic(q))));
            grip=Bearer.MountedCenter+axis*(14+11*swing);
            return grip+axis*(93+64*swing);
        }
        var center=Vector2.Lerp(Start,Finish,t)+Normal*(h*Sin(Tau*t)*Min(39,Span*.15f));
        axis=Heading(Axis.ToRotation()+h*(1.11f-2.27f*t+.52f*Sin(Tau*t)));
        grip=center-axis*(29+19*swing);
        return center+axis*(44+32*swing);
    }
    protected override void Move()
    {
        P.Center=Pose(Age,out var grip,out var axis);
        if(Age==1 && Return)Sound(WhaleVoices.Twine,Start,.25f);
        if(Age==9)Sound(Return?WhaleStudio.Splice:WhaleStudio.Cut,grip);
        if(Age==9 && Return)Pulse(Start,Axis,9,true);
        if(Age==18 && Return)Array.Clear(P.localNPCImmunity);
        if(!Return && (Bearer.HeldItem.ModItem is WhalebinderBlade))
        {
            if(Bearer.itemAnimation>0)
                Bearer.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,
                    axis.ToRotation()-MathHelper.PiOver2);
        }
    }
    protected override bool Cross(Rectangle box)
    {
        for(int j=0;j<=5;j++)
        {
            var tip=Pose(Age-j/5f,out var grip,out _);
            if(Hit(box,grip,tip,Return?38:29))return true;
        }
        return false;
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers mods)
    {
        if(Return)mods.SourceDamage*=Age<18?1.28f:.72f;
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        base.OnHitNPC(target,hit,damageDone);
        if(Return || struck || P.owner!=Main.myPlayer || damageDone<=0)return;
        struck=true;
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==P.owner && q.ModProjectile is WhaleClasp)q.Kill();
        var where=Vector2.Clamp(P.Center,target.position,target.position+target.Size);
        WhaleStudio.Cast<WhaleClasp>(Bearer,P.GetSource_OnHit(target),where,where+Axis*12,0,0);
        Sound(WhaleVoices.Twine,where);
    }
    public override void Paint(SpriteBatch batch,Vector2 camera)
    {
        float clock=Age/60f,build=EaseInCubic(Age/9f);
        float fade=EaseInCubic((Age-(Return?24:21))/(Return?10f:13f));
        float alpha=EaseOutExpo(Age/7f)*(1-fade);
        var point=Pose(Age,out var grip,out var axis)-camera;grip-=camera;
        float a=axis.ToRotation();
        if(Return && Age<10)
        {
            Span<Vector2> lead=stackalloc Vector2[29];
            for(int i=0;i<lead.Length;i++)
            {
                var tip=Pose(8+16*i/(float)(lead.Length-1),out var root,out _);
                lead[i]=Vector2.Lerp(root,tip,.43f)-camera;
            }
            WhaleThread.Stream(lead,21-8*build,clock,(.33f+.33f*build)*alpha,0,true,true);
            WhaleThread.Knot(Start-camera,54-15*build,clock,alpha);
        }
        if(Age>=9)
        {
            Span<Vector2> cut=stackalloc Vector2[23];
            for(int bank=0;bank<(Glass.Quiet?1:2);bank++)
            {
                for(int i=0;i<cut.Length;i++)
                {
                    float phase=Age-i*(Return?.33f:.29f);
                    var tip=Pose(Max(8,phase),out var hand,out _);
                    cut[i]=Vector2.Lerp(hand,tip,bank==0?1:.66f)-camera;
                }
                WhaleThread.Stream(cut,bank==0?44:22,clock+bank*.28f,alpha*(bank==0?.84f:.52f),fade,bank==1);
            }
            var focus=Return?Vector2.Lerp(grip,point,.55f):Bearer.MountedCenter-camera;
            float span=Return?116:189;
            TideFX.Stamp(Sigil.SlashArc,focus+(point-focus)*.49f,new Vector2(span,span*.85f)*EaseOutExpo((Age-8)/6f),
                a-Hand*.47f,WhalePaint.Wake,.45f*alpha,-clock*.71f,fade);
            WhaleThread.Burst(Key,Age-9,Return?Start-camera:grip,axis,Return?78:52,Return);
            if(Live)WhaleThread.Flecks(Key,Age,point,Across(axis)*Hand);
        }
        var art=Ink.Art("WhaleRefrain/Edge");
        var origin=new Vector2(12,69);
        float scale=Vector2.Distance(grip,point)/95f*(.73f+.27f*EaseOutBack(Age/9f))*(1-.36f*fade);
        TideFX.Stamp(Sigil.SmokePuff,(point+grip)*.5f,new(102*scale,36*scale),a,WhalePaint.Wake,.67f*alpha,clock,fade);
        batch.Draw(art,grip,null,Color.White*alpha,a+PI*.25f,origin,scale,SpriteEffects.None,0);
        TideFX.Stamp(Sigil.SharpSpark,point,new(35+18*build,14),a,Return?Gold:WhalePaint.Wake,.8f*alpha,clock,fade);
    }
}
