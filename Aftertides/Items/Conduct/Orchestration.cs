using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    static Spectrum Key(uint edge,uint body,uint white){
        static Color InkColor(uint rgb)=>new((int)(rgb>>16),(int)(rgb>>8&255),(int)(rgb&255));
        return new(InkColor(edge),InkColor(body),InkColor(white));
    }
    static readonly Spectrum[] Swell={
        Brass,Key(0x0b2940,0x3edeb5,0xfffbd9),Key(0x19204a,0x52ceff,0xfff3c4),Key(0x19183e,0x69ddda,0xfff3d2),
        Key(0x391729,0xff7233,0xfff1bb),Key(0x1e234e,0x699bff,0xf2ffff),Key(0x31222f,0xf2a44c,0xfff4dc),
        Key(0x0b3938,0x69df72,0xfff6cf),Key(0x39112e,0xff9924,0xfff2ab),Cobalt,Key(0x251443,0x8973f5,0xedfff3),
        Key(0x35102d,0xfd5950,0xfff6e8),Key(0x251037,0xfea855,0xfff8d3),Key(0x101d48,0x55dcd4,0xe6fffe),
        Key(0x390e3c,0xf63e6d,0xfff1d5),Key(0x21123d,0xb963ff,0xffeaff),Key(0x091747,0x44befe,0xf0ffff),
        Key(0x3a1320,0xf89925,0xfff2bd),Key(0x091332,0x32c7eb,0xfffcdf),Pulse
    };
    static Spectrum ColorOf(int n)=>Swell[n/4];
    static Spectrum CounterHue(int n)=>n switch{
        7 or 15 or 31 or 43 or 59 or 75=>Brass,
        11 or 27 or 51 or 63=>SeaGlass,
        19 or 35 or 47 or 71=>Swell[12],
        23 or 55=>Flood,67=>Swell[10],_=>Cobalt
    };
    static Vector2 On(Vector2 p)=>p-Main.screenPosition;
    float TimeSince(int t)=>Unit((Age-t)*.1f);
    float Charge(int t,int frames=10)=>EaseInCubic(U(Age,t-frames,t));
    float Kick(int t,int frames=8)=>EaseOutExpo(U(Age,t,t+frames));
    float FoldOut(int t,int frames=8)=>1-EaseInOutQuint(U(Age,t,t+frames));
    float Crest(int t,int frames=9)=>Kick(t,frames)*FoldOut(t+3,frames);
    float Lean=>Math.Clamp(q.velocity.X*.0105f,-.43f,.43f);
    // Cloth/exposed material follows the art. A bright interior is small in area;
    // the first paint pass of every element is its occluding dark edge.
    void Motif(Sigil id,Vector2 p,float w,float h,float angle,Spectrum ink,float a,bool mirror=false,
        Current fold=Current.Vein,float pull=.53f,float clock=1,float erode=.02f){
        TideFX.Infuse(id,p,new Vector2(w,h),angle,ink,Force*Sigh*Unit(a),clock*Clock,
            Max(erode,Damp),mirror,pull,fold);
    }
    // Fixed aperture socket release; impart momentum to a skin which rolls
    // underneath the carrier. The tiny flecks at -2,-1 are NOT contacts.
    void Break(int at,Vector2 socket,Vector2 direction,Spectrum ink,Sigil chips,Sigil after,float r=52){
        int d=Age-at;
        if(d< -2||d>11)return;
        var forward=direction.SafeNormalize(X);
        if(d<0){
            Light(d+2,socket,ink,r*.43f,.59f);
            if(d==-2)Scatter(at+149,socket,forward*.84f,SignSpark(chips),ink,3,1.35f,.035f);
            return;
        }
        float opening=Kick(at,10),fade=EaseInCubic(d/11f);
        var foot=socket+forward*(opening*r*.113f);
        float a=forward.ToRotation();
        Shade(foot,r*(.8f+.43f*opening),r*.57f,ink,.53f*(1-fade),a);
        Motif(after,foot,r*(.39f+.91f*opening),r*(.26f+.63f*opening),a+side*(.35f-.54f*opening),
            ink,.7f*(1-fade),side<0,Current.Breaker,.89f,-1.16f,fade);
        Light(d,socket,ink,r*1.29f,.88f);
        if(d==0||d==2)
            Scatter(at*31+d,socket,forward*(d==0?2.6f:1.8f)-Y*.95f,chips,ink,
                Quiet?3:d==0?7:4,d==0?4.9f:3.1f,chips==Sigil.Petal?-.04f:.11f);
        static Sigil SignSpark(Sigil v)=>v==Sigil.Foam?Sigil.Foam:Sigil.SharpSpark;
    }
    // The VFX spine uses the real wing, leaf or lamp rail as a chord; bends move
    // locally on that chord. Only the real moving endpoint can be a hit.
    Vector2 SweepInk(Sigil shape,Vector2 root,Vector2 end,float width,float pinch,float slide,
        Spectrum c,float alpha,Current texture=Current.Vein,bool mirror=false,float offset=0,float loss=.03f){
        if(Near(root,end,2)||alpha<.01f)return end;
        Span<Vector2> bank=stackalloc Vector2[10];
        var n=Normal(end-root).SafeNormalize(-X);
        float sec=Clock*slide+offset;
        for(int i=0;i<bank.Length;i++){
            float f=i/9f;
            bank[i]=Mix(root,end,f)+n*(Sin(PI*f)*pinch*(.83f+.22f*Sin(6*f-sec*.17f)));
        }
        TideFX.Surfing(shape,bank,width,c,Force*Sigh*alpha,sec,Max(Damp,loss),true,mirror,.73f,.354f,texture);
        return TideFX.SurfAnchor(new Vector2(.54f,.225f),bank,width,sec,true,mirror,.73f,texture);
    }
    void Glitter(int id,Vector2 p,Vector2 v,Sigil shape,Spectrum c,float speed,float gravity=.11f){
        if(!Quiet&&Age%3==1)Scatter(id,p,v,shape,c,2,speed,gravity);
    }
    void Palm(float tilt,float squash,bool reverse,float size=1){
        Body(tilt,Math.Clamp(squash,-.22f,.22f),reverse,size);
    }
}
