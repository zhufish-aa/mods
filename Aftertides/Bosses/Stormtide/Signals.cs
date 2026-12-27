using System;
using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
namespace Aftertides;

// Anticipation lives on the thing that will hit, its shadow or cast light.
// These are lit on top of the world at game resolution even without Effekseer.
// No ruler, rectangular corridor or bracket around the player.
internal static class StormCue
{
    internal static readonly Color Black = new(26,14,35);
    internal static readonly Color Light = new(255,242,200);
    internal static void Glow(SpriteBatch b,Vector2 at,float angle,float length,float height,Color tint,float intensity,bool additive=true)
    {
        if (length<.5f || height<.5f || intensity<=.003f) return;
        var map=Ink.Art("FX/Halo");
        b.Draw(map,at,null,additive?Ink.Add(tint,intensity):tint*intensity,angle,map.Size()*.5f,
            new Vector2(length,height)/map.Size(),SpriteEffects.None,0);
    }
    internal static void Spark(SpriteBatch b,Vector2 p,Vector2 axis,float length,float width,Color ink,float opacity)
    {
        if (opacity<=.02f || length<.8f || width<.4f) return;
        // A grain of metal turns onto its light face as it moves.
        float hot=.56f+.44f*opacity;
        var end=p+axis*length;
        Ink.Line(b,p,end,width,ink*opacity);
        if (length>2) Ink.Line(b,end-axis*length*.42f,end,width*.64f,Light*(opacity*hot));
    }
    internal static void Incandesce(SpriteBatch b,Vector2 at,Color ink,float pressure,float size)
    {
        float edge=pressure*pressure;
        Glow(b,at,0,size*2.4f,size*1.9f,ink,(.45f+.23f*edge)*pressure*Glass.Flash);
        Glow(b,at,0,size*.74f,size*.55f,Light,edge*.89f);
        if (pressure>.58f) Ink.Cross(b,at,ink,size*(pressure-.43f),.81f*edge*Glass.Flash,.12f);
    }
    // Small backdraw at the leading joint. The subject fills the foreground,
    // so the paths of incoming grains end at the joint, never at the player.
    internal static void DrawIn(SpriteBatch b,Vector2 at,Vector2 axis,float width,Color hue,float time)
    {
        float q=Math.Clamp(time,0,1);
        var n=new Vector2(-axis.Y,axis.X);
        int count=Glass.Quiet?2:5;
        for(int k=0;k<count;k++) {
            float f=Math.Clamp((q-k*.102f)*1.91f,0,1);
            float u=1-f*f;
            float side=(k%2==0?1:-1);
            float height=(.29f+.087f*k)*width*side;
            var near=at+axis*((7+width*1.16f)*u)+n*(height*u);
            var motion=(-axis-n*height/(width*1.37f)).SafeNormalize(-axis);
            Spark(b,near,motion,1.8f+f*(3+k%3),1.67f,hue,Sin(PI*f)*.88f);
        }
        Incandesce(b,at,hue,q,width*.67f);
    }
    // Moving light just above a surface. The darker contact patch is
    // important over pale stone. The warm reflection contracts at the hit.
    internal static void Pool(SpriteBatch b,Vector2 at,float extent,Color ink,float time)
    {
        float q=Math.Clamp(time,0,1), gather=q*q, width=extent*(1.47f-.47f*gather);
        float light=.48f+.47f*q;
        Glow(b,at,0,extent*4,18,Black,.85f,false);
        Glow(b,at,0,width*3.6f,18+17*q,ink,.77f*Glass.Flash);
        Glow(b,at,0,width*2.8f,7+2*q,ink,.84f,false);
        Glow(b,at,0,width*1.9f,4,Light,light);
        Glow(b,at-new Vector2(0,5),0,width*.88f,20+q*23,ink,gather*.49f*Glass.Flash);
    }
    // A jumping weight dislodges deck grit within its true landing width.
    internal static void Settle(SpriteBatch b,Vector2 at,float extent,Color ink,float time)
    {
        float q=Math.Clamp(time,0,1);
        float weight=q*q, tremor=.33f+.67f*weight;
        var hit=at-new Vector2(0,1);
        Glow(b,at,0,extent*(4.5f-1.63f*weight),41-21*weight,Black,.91f,false);
        Glow(b,at,0,extent*(3.4f-.56f*weight),14,Black,1,false);
        Glow(b,hit,0,extent*3.08f,13+15*weight,ink,.43f+weight*.49f);
        Glow(b,hit,0,extent*2.65f,5,ink,.24f+.65f*q);
        for(int i=0;i<(Glass.Quiet?5:11);i++) {
            float t=q*(1.75f+.29f*(i%4))+.37f*i;
            t-=Floor(t);
            float x=extent*(((i*37)%77)/39f-.96f);
            float rise=4*t*(1-t);
            float h=(3+(i*23)%11)*tremor*rise;
            var grain=hit+new Vector2(x*(1.16f-.2f*t),-h);
            float length=1.65f+(i%3)*1.25f;
            var axis=(i*4.38f-1.7f*t).ToRotationVector2();
            Ink.Line(b,grain+new Vector2(0,1),grain+axis*length+Vector2.UnitY,2.7f,Black*(rise*.89f));
            Spark(b,grain,axis,length,1.85f,Color.Lerp(new Color(144,78,56),ink,q),rise*.91f);
        }
        if (q>.62f) Glow(b,hit,0,extent*1.72f,5,Light,(q-.62f)*2.11f);
    }
    // A pulse travels from source to receiver. A wet glint in the air and
    // light reflected on the floor, without continuously outlining the cast.
    internal static void Descend(SpriteBatch b,Vector2 at,Vector2 end,float radius,Color hue,float time)
    {
        var delta=end-at;
        float len=delta.Length();
        if (len<1) return;
        var axis=delta/len;
        var n=new Vector2(-axis.Y,axis.X);
        float q=Math.Clamp(time,0,1);
        for(int i=0;i<(Glass.Quiet?2:4);i++) {
            float t=Math.Clamp((q-i*.145f)*1.74f,0,1);
            if (t<=0 || t>=1) continue;
            float h=.36f*t+.64f*t*t, a=Min(1,Sin(t*PI)*2);
            var offset=n*(radius*((i*3)%5-2)*.27f*(1-t));
            var p=at+axis*(len*h)+offset;
            Glow(b,p,delta.ToRotation(),17+16*h,8,hue,a*.8f);
            Spark(b,p,axis,2.2f+4*h,1.9f,hue,a);
        }
        Incandesce(b,at,hue,q,radius*1.4f);
    }
    internal static void BeamBody(SpriteBatch b,Vector2 a,Vector2 z,float width,Color hue,float strength)
    {
        // Only the actual damaging beam uses a full-length body.
        Ink.Line(b,a,z,width,Color.Lerp(Black,hue,.52f)*strength);
        Ink.Line(b,a,z,width*.82f,hue*strength);
        Ink.Line(b,a,z,width*.44f,Light*strength);
        Glow(b,(a+z)*.5f,(z-a).ToRotation(),Vector2.Distance(a,z)*2.16f,width*2.65f,hue,.55f*strength);
    }
}
