using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// All glyphs are authored luminance masks. Specular travel deforms the watercolor,
 // not the object that carries it. No SpriteBatch state changes on the projectile side.
internal sealed partial class Lead
{
    static readonly Spectrum Brass=new(new(33,22,45),new(255,151,65),new(255,247,217));
    static readonly Spectrum SeaGlass=new(new(21,40,62),new(55,201,192),new(233,255,246));
    static readonly Spectrum Cobalt=new(new(23,36,64),new(54,192,238),new(244,255,254));
    static readonly Spectrum Clay=new(new(47,22,43),new(255,116,76),new(255,240,191));
    static readonly Spectrum Pulse=new(new(37,15,41),new(255,68,109),new(255,242,213));
    static readonly Spectrum Flood=new(new(16,40,57),new(32,229,204),new(237,255,252));
    int Seed=>unchecked((q.identity*73856093)^(q.owner*19349663)^serial*83492791);
    Vector2 At=>here-Main.screenPosition;
    bool Quiet=>Glass.Quiet;
    float Clock=>Age;
    float Sigh=>1-EaseInOutQuint(U(Age,duration-10,duration));
    float Damp=>.04f+.85f*(1-Sigh);
    float Force=>Quiet?.59f:1f;
    int lastTint;
    void Shade(Vector2 pt,float x,float y,Spectrum c,float strength,float a=0){
        TideFX.Stamp(Sigil.SmokePuff,pt,new Vector2(x,y),a,c,strength,Clock*.053f,Damp);
    }
    void Light(int delay,Vector2 p,Spectrum c,float size,float alpha=1){
        if((uint)delay<3)TideFX.Flash(p,size,c,delay,alpha*Force);
    }
    void Scatter(int key,Vector2 p,Vector2 v,Sigil shape,Spectrum ink,int total=7,float speed=4,float gravity=.11f){
        TideFX.Spray(Seed^key,p,v,shape,ink,CuePocket.Loose(p,total),speed,17,8,gravity);
    }
    // A leading fin follows a curved sheet, not a uniformly enlarged sprite. Use the
    // actual source-space tip as particle socket, so spray cannot detach on strong turns.
    Vector2 Feather(Vector2 foot,Vector2 tip,float width,float bow,float torque,Spectrum col,float amount,
        float seconds,Current mode,bool mirror=false,float loss=.04f){
        Span<Vector2> axis=stackalloc Vector2[8];var dir=Normal(tip-foot).SafeNormalize(X);
        for(int i=0;i<axis.Length;i++){
            float f=i/(float)(axis.Length-1);
            axis[i]=Mix(foot,tip,f)+dir*(Sin(PI*f)*(bow+torque*(f-.5f)));
        }
        TideFX.Surfing(Sigil.ChoirKeel,axis,width,col,amount,seconds,loss,flipX:mirror,force:Force,motion:mode);
        return TideFX.SurfAnchor(new Vector2(.712f,.554f),axis,width,seconds,flipX:mirror,force:Force,motion:mode);
    }
    void Body(float tilt,float squash,bool faceLeft,float pulse=1){
        Texture2D art;Rectangle source;float length;
        int at=slot/4;
        if(q.ModProjectile is WakeFriend){
            art=Ink.Art(WakeBook.Arts[slot].SwimArt);
            int row=slot==27?LeadWingCel():((int)(q.ai[2]/5)+Math.Max(0,q.minionPos))%6;
            source=new Rectangle(1,48*row+1,46,46);
            length=46f*(.99f+.019f*at);
        }else{
            art=Ink.Art("Boss/"+Atlas.Data[at].Key);
            source=new Rectangle(0,((int)q.ai[1]/4%16)*art.Width,art.Width,art.Width);
            length=64f+at*.8f;
        }
        var scale=new Vector2(1+squash,1-squash)*(length*pulse/source.Width);
        Main.spriteBatch.Draw(art,At,source,Color.White*CuePocket.Body(At),tilt,source.Size()*.5f,scale,
            faceLeft?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    void PaintTrail(Spectrum ink,Spectrum secondary){
        if(trail<2)return;
        Span<Vector2> points=stackalloc Vector2[25];
        float clock=Age*.076f;
        for(int i=0;i<trail;i++)points[i]=wake[i]-Main.screenPosition;
        float density=Hot?1:(1-EaseInOutQuint(U(dryAge,0,8)))*Sigh;
        float cut=.032f+.65f*(1-density);
        float width=Breadth*(.79f+.12f*Sin(clock*2.6f))*(.22f+.78f*density);
        TideFX.Trail(points[..trail],width,ink,Force*.79f*density,clock,cut);
        if(trail>3&&!Quiet){
            for(int i=0;i<trail;i++){
                float u=i/(float)(trail-1);
                var d=wake[Math.Min(i+1,trail-1)]-wake[Math.Max(i-1,0)];
                var tangent=Normal(d).SafeNormalize(Vector2.Zero);
                points[i]+=tangent*(width*(.18f+.11f*Sin(clock*2.7f+u*11))*Sin(PI*u));
            }
            TideFX.Trail(points[..trail],width*.28f,secondary,density*.69f,-clock*1.3f,cut+.075f);
        }
        if(Hot&&(Age%3)==1){
            var falling=(From-To).SafeNormalize(-X);
            Scatter(18+Age%11,points[0],falling*2.7f-Y*1.7f,Sigil.Foam,secondary,Quiet?1:3,2.4f);
        }
    }
    void PaintHit(Spectrum c,Spectrum second){
        if(impactAge>=10)return;
        var site=strike-Main.screenPosition;
        if(slot==27){
            WakeFriend.SounderReply(site,impactDir,impactAge,critical?1.18f:1,
                Seed^(850+sounderPhrase*3),sounderPhrase);
            return;
        }
        float s=EaseOutExpo(impactAge/10f),a=impactDir.ToRotation();
        float exposure=slot is 39 or 63 or 71?.68f:1f;
        float amp=(critical?1.19f:1)*Force*exposure;
        // Five layers live through the contact independently of how long the minion stays.
        Shade(site,79+35*s,55+22*s,c,(1-s*.91f)*.74f,a);
        float tail=EaseInCubic(impactAge/9f);
        TideFX.Infuse(Sigil.SlashArc,site+impactDir*(s*11),new Vector2(68+28*s,39+11*s),a+.31f*s,
            c,amp*.72f*(1-tail),Age,tail,side<0,.72f,Current.Spill);
        Light(impactAge,site,c,critical?109:76,exposure);
        TideFX.Infuse(Sigil.TornRing,site,new Vector2(29+81*s,19+44*s),a-.2f-.53f*s,
            second,.67f*amp*(1-tail),-Clock*1.3f,tail,false,.79f,Current.Breaker);
        if(impactAge<2){
            Scatter(700+lastTint,site,impactDir*3-Y*1.35f,Sigil.SharpSpark,c,10,6.7f,.16f);
            if(!Quiet)Scatter(701+lastTint,site,Normal(impactDir)*1.3f-Y*1.6f,Sigil.Shard,second,5,4.2f,.23f);
        }
    }
    internal void Paint(){
        if(!Claimed||q==null||!Finite(here))return;
        var first=slot switch{3=>Brass,39=>Cobalt,79=>Pulse,_=>ColorOf(slot)};
        var second=slot switch{3=>SeaGlass,39=>Clay,79=>Flood,_=>CounterHue(slot)};
        if(Note>0)lastTint=Note;
        var hot=lastTint==2?second:first;var cold=lastTint==2?first:second;
        if(slot==39)PaintTrail(Cobalt,Clay);
        else if(slot is not (27 or 71))PaintTrail(hot,cold);
        switch(slot){
            case 3:BellPaint();break;
            case 39:RoofPaint();break;
            case 79:HeartPaint();break;
            case 7:ReedPaint(first,second);break;
            case 11:KitePaint(first,second);break;
            case 15:MothPaint(first,second);break;
            case 19:KilnPaint(first,second);break;
            case 23:JackPaint(first,second);break;
            case 27:GearPaint(first);break;
            case 31:PodPaint(first,second);break;
            case 35:SunPaint(first,second);break;
            case 43:LensPaint(first,second);break;
            case 47:ShrinePaint(first,second);break;
            case 51:PrintPaint(first,second);break;
            case 55:PipePaint(first,second);break;
            case 59:QuillPaint(first,second);break;
            case 63:LotusPaint(first,second);break;
            case 67:TernPaint(first,second);break;
            case 71:BeaconPaint(first,second);break;
            case 75:TwinPaint(first,second);break;
        }
        PaintHit(hot,cold);
    }
}
