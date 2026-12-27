using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.WellIrisArt;

namespace Aftertides;

public sealed class Underwell : StormHazard
{
    // 0 contains the reflected pupil, 1 rises, 2 pours down.
    Vector2 Axis=>Kind==2?Vector2.UnitY:-Vector2.UnitY;
    Vector2 end;
    float reach;
    int closing,outlet;
    Vector2 Lip=>Origin+Axis*16+new Vector2(19*outlet,0);
    Vector2 Exit=>new(.8f*outlet,.6f*Axis.Y);
    EffectInstance vapour,column;
    protected override bool Live=>closing==0 && Frame>=1 && Frame<19 && reach>12;
    internal bool Reflected=>Kind==0;
    internal static void Raise(TideLord from,Vector2 spot,int lead,int role,int phase,int side=0)
    {
        var p=Spawn<Underwell>(from,spot,Vector2.Zero,role,1.29f,lead,30,23);
        if(p==null)return;
        p.end=spot;
        p.outlet=side;
        p.reach=StormMath.ClipLength(spot,p.Axis,578+phase*66);
    }
    internal void Seal()
    {
        if(Frame>=0 || closing>0)return;
        closing=1;
        Projectile.netUpdate=true;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(reach);w.Write(end.Y);w.Write((byte)closing);w.Write((sbyte)outlet);
    }
    protected override void Unpack(BinaryReader r)
    {
        reach=r.ReadSingle();end=new(Origin.X,r.ReadSingle());closing=r.ReadByte();outlet=r.ReadSByte();
    }
    // The bright head of the pressure front and its collision share this
    // rise and drain curve with Tools/Stormtide/wells.py.
    static float SpanAt(int frame)
    {
        float k=Math.Clamp((frame+1)/13f,0,1);
        return k*(2-k)*Math.Clamp((27-frame)/10f,0,1);
    }
    protected override void Step()
    {
        if(closing>0) {
            vapour?.Stop();
            if(++closing>=11)Clear();
            return;
        }
        if(Frame<0) {
            if(Frame>=-26 && vapour==null) {
                vapour=StormStage.Emit("Stormtide/Wellhead",Origin,EffectRenderLayer.BehindProjectiles,6,Projectile.identity);
                vapour?.SetRotation(Axis.ToRotation());
                if(Reflected)vapour?.SetColor(SoundingGlass.Ice);
            }
            return;
        }
        if(Frame==0) {
            vapour?.Stop();
            // Respect blocks placed or actuated during the tell.
            reach=StormMath.ClipLength(Origin,Axis,reach);
            if(reach>=14) {
                if(Captain.Storm is SoundingGlass eye)eye.Discharge(Origin,Axis);
                column=StormStage.Emit("Stormtide/Plumb",Origin,EffectRenderLayer.BehindProjectiles,9,Projectile.identity);
                column?.SetRotation(Axis.ToRotation()).SetScale(new Vector3(reach/345f,1,1));
            } else { Clear();return; }
        }
        if(Frame==5 && outlet!=0 && reach>48)Spill();
        end=Origin+Axis*(reach*SpanAt(Frame));
        Here=(Origin+end)*.5f;
    }
    // On marked rims, let the compression escape sideways after
    // the front has cleared the mouth. The locked rays can only move
    // farther from the cut-out lane. They expire before the next blink.
    void Spill()
    {
        if(Host) {
            int phase=(int)Captain.NPC.ai[1];
            int count=4+phase+(Main.expertMode?1:0);
            for(int i=0;i<count;i++) {
                float k=i/(count-1f);
                float pitch=.16f+k*1.01f;
                var velocity=new Vector2(Cos(pitch)*outlet,Sin(pitch)*Axis.Y)*
                    (12.8f+phase*.64f+1.53f*(1-k));
                StormRound.Fire(Captain,StormAmmo.Pearl,Lip,velocity,7.25f,36,.95f);
            }
        }
        StormStage.Fx("Stormtide/Prism",Lip,Exit.ToRotation(),.66f);
        StormStage.Play("Stormtide/Spindle",Lip,.38f);
    }
    protected override void Finish()
    {
        vapour?.Stop();
        column?.Stop();
    }
    internal override void Protect(Vector2 camera)
    {
        if(closing!=0)return;
        if(Frame<0)CuePocket.Eye(Origin-camera,42,Reflected?.95f:.76f);
        else if(Live)CuePocket.Guard(Origin-camera,end-camera,Radius+12,.91f);
    }
    internal override bool Hits(Vector2 at,Vector2 half)=>StormMath.Test(at,half,Origin,end,Radius);
    protected override void Render(SpriteBatch b,Vector2 camera)
    {
        float k=Math.Clamp((Warning+Frame+1)/8f,0,1);
        float alpha=Min(k,Math.Clamp((29-Frame)/9f,0,1))*(1-closing*.088f);
        if(alpha<=0)return;
        var pen=new StormPen(b,camera,Number,-1,alpha,Color.White);
        var seat=Origin+Axis*(4+2*Sin((Frame+Warning)*.18f));
        bool mirror=Reflected && Frame<0;
        // A reflection in the basin, not an extra target or a platform.
        // The bright slit remains legible when particles are disabled.
        var col=mirror?SoundingGlass.Ice:SoundingGlass.Lilac;
        pen.Part(A.Well,seat,Kind==2?PI:0,stretch:new Vector2(.69f+.32f*k,.79f*k),
            tint:mirror?Color.White:new Color(184,160,210));
        float lit=Math.Clamp((Frame+26)/22f,0,1);
        StormCue.Glow(b,seat-camera,0,63,17,col,alpha*(mirror?.8f:.31f+.49f*lit));
        if(mirror) {
            pen.Part(A.Iris,seat+Axis*5,stretch:new Vector2(.74f,.46f*k));
            if(closing==0)pen.Shine(seat,SoundingGlass.Ice,.49f,31);
        } else if(Frame<0 && closing==0) {
            for(int j=-1;j<=1;j++) {
                float u=(Frame+Warning+7*j+210)%21/21f;
                var p=seat+Axis*(7+(11+25*lit)*u)+new Vector2(j*15,0);
                StormCue.Spark(b,p-camera,Axis,3+4*lit,2,col,alpha*Sin(u*PI));
            }
        }
        if(outlet!=0 && closing==0 && Frame is >=-19 and <5 && reach>48) {
            float load=(Frame+19)/24f;
            StormCue.DrawIn(b,Lip-camera,Exit,17,SoundingGlass.Ice,load);
            pen.Shine(Lip,SoundingGlass.Ice,load*.85f,24);
        }
        if(Live && column?.IsAlive()!=true)
            StormCue.BeamBody(b,Origin-camera,end-camera,46,SoundingGlass.Lilac,1);
    }
}
