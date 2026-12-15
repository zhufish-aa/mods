using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.WhaleCable;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;
using static System.MathF;

namespace Aftertides;

public sealed class WhaleArrow : WhaleInk
{
    public override string Texture=>"Aftertides/Assets/WhaleRefrain/Pinion";
    protected override DamageClass School=>DamageClass.Ranged;
    bool Home=>Voice==2;
    int Open=>Home?19:Voice==0?4:Voice<0?8:12;
    int Flight=>Math.Clamp((int)Round((Span+117)/22),12,38);
    int Land=>Home?53:Open+Flight;
    protected override int Duration=>Land+10;
    protected override bool Live=>Age>=Open && Age<=Land;
    Vector2 Beak=>Start+Axis*Span;
    public Vector2 Mooring=>Home?Finish:Beak;
    protected override Vector2 Sightline=>Home && Age>=31?Finish:Start;
    // The launch point is stationary. During the outward flight, a line
    // points to the moving hand. At the fluke-turn the hand is sampled once.
    Vector2 Sample(float age)
    {
        if(!Home)
        {
            float t=Smooth((age-Open+1)/(Flight+1));
            float f=1.0f+117/Max(1,Span);
            float x=Span*f*t;
            float u=Unit(x/Max(1,Span));
            float wing=Min(119,Span*.30f)*Sin(PI*u)*(1+.17f*Sin(2*PI*u));
            float y=Voice*(wing-25*Sin(Unit((x-Span)/117)*PI)) + 8*Sin(Tau*u);
            return Start+Axis*x+Normal*y;
        }
        if(age<=30)
        {
            float t=Smooth((age-18)/12f);
            return Start+Axis*(Span*t)+Normal*(13*Sin(Tau*t));
        }
        float r=Smooth((age-30)/23f);
        float tilt=Vector2.Dot(Finish-Start,Normal);
        float arc=Min(83,Span*.21f)-tilt*.28f;
        return Vector2.Lerp(Beak,Finish,r)+Normal*(arc*Sin(PI*r));
    }
    protected override void Move()
    {
        if(Home && Age<=30)
        {
            var shift=Bearer.MountedCenter-Start;
            Finish=Start+Towards(shift,Vector2.Zero)*Min(302,shift.Length());
            if(Age==30 && P.owner==Main.myPlayer)P.netUpdate=true;
        }
        if(Home && Age==31)
        {
            Array.Clear(P.localNPCImmunity);
            Sound(WhaleStudio.Home,Beak);
        }
        if(Age==Open && Voice!=0)Sound(WhaleVoices.Weft,Start,Voice<0?.25f:Home?0:.58f);
        P.Center=Sample(Age);
    }
    protected override bool Cross(Rectangle box)
    {
        for(int i=0;i<5;i++)
            if(Hit(box,Sample(Age-i*.2f),Sample(Age-(i+1)*.2f),Home?26:18))return true;
        return false;
    }
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers mods)=>
        mods.SourceDamage*=Home?(Age>30?2.16f:1.10f):Voice==0?.84f:.49f;
    public override void Paint(SpriteBatch batch,Vector2 camera)
    {
        float t=Age/60f;
        if(Age<Open && !Home && Age<Open-4)return;
        float prep=EaseInCubic(Age/(float)Open),fade=EaseInCubic((Age-Land)/10f);
        float energy=(1-fade)*EaseOutExpo((Age+1)/7f);
        if(Home && Age<=30)
        {
            float f=EaseInCubic((Age-16)/14f);
            var bud=Start-camera;
            Span<Vector2> future=stackalloc Vector2[29];
            for(int i=0;i<future.Length;i++)future[i]=Sample(30+23*i/(float)(future.Length-1))-camera;
            WhaleThread.Stream(future,15-6*f,t,.46f*energy,0,true,true);
            WhaleThread.Knot(Beak-camera,(59-24*f)*energy,t,.77f*energy);
            if(Age<Open)
            {
                TideFX.Stamp(Sigil.SmokePuff,bud,new(81,57),Axis.ToRotation(),WhalePaint.Wake,.7f*energy,-t);
                TideFX.Branch(BranchLaw.Fin,Sigil.WhaleSleeve,bud,new(73-29*prep,53),
                    Axis.ToRotation()+PI,WhalePaint.Wake,.80f*energy,t,load:prep);
            }
        }
        if(Age<Open)return;
        var point=P.Center-camera;
        var direction=Towards(Sample(Min(Land,Age))-Sample(Min(Land,Age)-.44f),Axis);
        float angle=direction.ToRotation();
        Span<Vector2> tail=stackalloc Vector2[19];
        for(int j=0;j<tail.Length;j++)tail[j]=Sample(Age-j*(Home?.31f:.36f))-camera;
        WhaleThread.Stream(tail,Home?26:16,t,.79f*energy,fade,Home&&Age>30);
        WhaleThread.Burst(Key,Age-Open,Start-camera,Axis,Home?57:37);
        if(Home)WhaleThread.Burst(Key-11,Age-30,Beak-camera,-Axis,82,true);
        if(Live)WhaleThread.Flecks(Key,Age,point,direction);
        var art=Ink.Art("WhaleRefrain/Pinion");
        float scale=(Home?1.1f:.86f)*(.74f+.26f*EaseOutBack((Age-Open+1)/5f))*(1-.42f*fade);
        var flip=direction.X<0?SpriteEffects.FlipVertically:SpriteEffects.None;
        // The actual outline is the engraved shuttle, not a plain line.
        var outline=new Color(8,19,45)*energy;
        batch.Draw(art,point,null,outline,angle,art.Size()*.5f,scale*1.14f,flip,0);
        batch.Draw(art,point,null,Color.White*energy,angle,art.Size()*.5f,scale,flip,0);
        TideFX.Stamp(Sigil.WhaleShed,point-direction*6,new(42*scale,22*scale),angle+PI,
            Home&&Age>30?Gold:WhalePaint.Wake,.85f*energy,-t*.7f,fade);
        TideFX.Stamp(Sigil.SharpSpark,point+direction*10,new(24,10),angle,Gold,.85f*energy,t,fade);
    }
}
