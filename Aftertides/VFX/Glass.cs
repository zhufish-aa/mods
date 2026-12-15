using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

// The four glass stamps were authored in polar space. The thin core uses ordinary alpha;
// the outer colour uses zero-alpha premultiplication. No custom render target per spell.
internal static class Glass
{
    internal static bool Quiet=>ModContent.GetInstance<Display>()?.QuietTrails==true;
    internal static float Flash=>ModContent.GetInstance<Display>()?.LowFlash==true ? .43f:1f;
    static Vector2 D(float a)=>new(Cos(a),Sin(a));
    static void Stamp(SpriteBatch b,string tex,Vector2 p,Color c,float alpha,float angle,float x,float y)
    {
        if(alpha<.004f||x<=.01f||y<=.01f)return;
        var map=Ink.Art(tex);
        b.Draw(map,p,null,Ink.Add(c,alpha),angle,map.Size()*.5f,new Vector2(2*x/map.Width,2*y/map.Height),SpriteEffects.None,0);
    }
    internal static void Stroke(SpriteBatch b,Vector2 p,Vector2 q,Color c,float glow,float width)
    {
        Vector2 d=q-p;
        if(d.LengthSquared()<.2f)return;
        Stamp(b,"FX/Stroke",(p+q)*.5f,c,glow,d.ToRotation(),d.Length()*.68f,width);
    }
    internal static void Wave(SpriteBatch b,Vector2 p,Color c,float power,float size,float flat=1f,float a=0)
        =>Stamp(b,"FX/Ripple",p,c,power,a,size,size*flat);
    internal static void Swash(SpriteBatch b,Vector2 p,Color c,float power,float r,float a,float f=1f)
        =>Stamp(b,"FX/Cut",p,c,power,a,r,r*f);
    internal static void Froth(SpriteBatch b,Vector2 p,Color c,float power,float r,float a,float f=1f)
        =>Stamp(b,"FX/Froth",p,c,power,a,r,r*f);
    internal static void Needle(SpriteBatch b,Vector2 u,Vector2 v,Color c,float alpha)
    {
        Vector2 d=v-u;
        Ink.Line(b,u,v,4,new Color(9,17,37)*(.37f*alpha));
        Ink.Line(b,u,v,1.35f,Ink.Add(c,.88f*alpha));
        Stroke(b,u,v,c,.32f*alpha,18);
        Ink.Cross(b,u,c,11,alpha,.53f);
    }
    public static void Aura(SpriteBatch batch,Vector2 p,int id,float rad,float phaseTime,float opacity,float swell,bool awake,bool dash,Vector2 speed)
    {
        if(opacity<.015f)return;
        var spec=Atlas.Data[id];
        var light=spec.Pearl;var body=spec.Crest;
        float k=opacity*(awake?.52f:.28f);
        float t=phaseTime*.021f+id*.74f;
        float rf=rad*(1.02f+.046f*Sin(t*1.5f));
        if(dash){
            var dir=speed.SafeNormalize(Vector2.UnitX);var across=new Vector2(-dir.Y,dir.X);
            for(int j=-2;j<=2;j++){
                float off=rf*(j*.24f+.03f*Sin(t*5+j));
                var start=p+across*off;
                Stroke(batch,start,start-dir*rf*(2.15f-.31f*Abs(j)),j%2==0?light:body,.71f*Flash*opacity,12+10*(2-Abs(j)));
            }
            Swash(batch,p,light,k*1.7f,rf*.97f,speed.ToRotation(),.81f);
        }
        if(Quiet)return;
        switch(id){
            case 0:case 1:case 4:case 5:case 9:
                // Refracted water rings, or molten eddies for Caldera.
                for(int j=0;j<3;j++){
                    float f=((phaseTime+2300+j*35)%105)/105f;
                    Wave(batch,p+new Vector2(0,rad*.43f+rad*f*.26f),j==1?light:body,k*(1-f)*.83f,rad*(.70f+f*.95f),.21f);
                }
                if(id==4) Froth(batch,p,body,k*.89f,rf*1.1f,t*.32f);
                if(id==5) for(int j=0;j<7;j++)Ink.Cross(batch,p+D(t*.26f+Tau*j/7)*rf*.9f,light,17+8*Sin(t+j),k,t*.15f);
                break;
            case 2:case 3:case 7:case 15:
                for(int j=0;j<(id==2?3:6);j++){
                    float a=t*.23f+j*Tau/(id==2?3f:6f);
                    var q=p+D(a)*rf*.51f;
                    Swash(batch,q,j%2==0?body:light,k*.72f,rf*.74f,a+.63f,.5f);
                    Ink.Cross(batch,p+D(a+.43f)*rf*.95f,light,15+7*Cos(t*1.2f+j),k,a);
                }
                break;
            case 6:case 12:case 16:case 17:
                float sweep=id==12?-1:1;
                Ink.Seal(batch,p,rf*1.02f,light,k*.61f,sweep*t*.17f,16);
                for(int j=0;j<6;j++){
                    float a=j*Tau/6f-sweep*t*.11f;
                    var u=p+D(a)*rf*.81f;
                    var v=p+D(a)*rf*1.04f;
                    Stroke(batch,u,v,light,k,12); Ink.Line(batch,u,v,1.6f,Ink.Add(body,k));Ink.Cross(batch,v,light,12,k,a);
                }
                break;
            case 8:case 10:case 11:case 14:
                for(int j=0;j<2;j++){
                    Wave(batch,p,body,k,rf*(1.05f+.12f*j),.51f,(j==0?1:-1)*.42f+.09f*Sin(t));
                    Swash(batch,p,light,k*.94f,rf*1.13f,j*PI-t*.37f);
                }
                break;
            case 13:
                for(int j=0;j<15;j++){
                    float a=j*.22f-1.54f;
                    var dir=D(-PI*.5f+a);
                    var q=p+dir*rf*.61f;
                    var v=q+dir*rf*(.36f+.14f*Cos(j+t*4));
                    Ink.Line(batch,q,v,2,Ink.Add(light,k*.64f));
                    Stroke(batch,q,v,body,k,16);Ink.Cross(batch,v,light,10,k,a);
                }
                break;
            case 18:
                for(int j=0;j<2;j++){
                    float a=t*.52f+j*PI;
                    Swash(batch,p,j==0?body:light,k*1.42f,rf*1.16f,a);
                    Ink.Cross(batch,p+D(a+1.22f)*rf*.94f,j==0?body:light,28,k*1.3f,a);
                }
                break;
            case 19:
                var dawn=new Color(247,199,107);
                Ink.Seal(batch,p-new Vector2(0,rad*.13f),rf*1.08f,dawn,.44f*opacity,-t*.125f,18);
                for(int j=0;j<12;j++){
                    float a=j*Tau/12+t*.126f;
                    var q=p+D(a)*rf*.91f;
                    Ink.Cross(batch,q,j%3==0?dawn:light,(j%3==0?36:14)+7*Cos(t+j),k,a);
                    if(j%3==0)Stroke(batch,p+D(a)*rf*.64f,p+D(a)*rf*1.24f,light,k*.72f,29);
                }
                for(int j=0;j<3;j++)Swash(batch,p,light,k*.61f,rf*1.12f,j*Tau/3+t*.27f);
                break;
        }
        if(swell>.05f){
            float push=1-swell;
            Wave(batch,p,light,swell*.7f*Flash,rf*(.69f+1.1f*push));
            Froth(batch,p,body,swell*.51f*Flash,rf*(.88f+1.06f*push),t*.61f);
        }
    }
    // Legible, asymmetric motifs separate allied magic from hostile, dark-rimmed notes.
    public static void Signature(SpriteBatch b,Projectile q,int id,int mode,int age,float arg)
    {
        if(Quiet||mode!=0)return;
        var p=q.Center-Main.screenPosition;
        float a=q.velocity.SafeNormalize(q.rotation.ToRotationVector2()).ToRotation();
        float t=age*.105f;
        Vector2 u=D(a),v=D(a+PI*.5f);
        var d=Atlas.Data[id];
        float o=Flash;
        Color body=d.Crest,lit=d.Pearl;
        switch(id){
            case 0:
                Wave(b,p,body,.60f*o,27+5*Sin(t*1.7f));
                Wave(b,p,lit,.37f*o,46-12*Cos(t*.7f),.42f,t*.42f);break;
            case 1:
                for(int j=0;j<3;j++)Ink.Cross(b,p+D(j*Tau/3+t)*15f,lit,10,.65f*o,-t);
                Wave(b,p,body,.7f*o,24,.63f,PI*.5f);break;
            case 2:
                for(int s=-1;s<=1;s+=2)Stroke(b,p+v*s*4,p-u*77+v*s*18,lit,.94f*o,9);
                Swash(b,p-u*18,body,.54f*o,35,a);break;
            case 3:
                Swash(b,p-v*19,body,.75f*o,28,a+1.3f);Swash(b,p+v*19,lit,.7f*o,28,a-1.3f);break;
            case 4:
                Froth(b,p,body,.75f*o,42,t*1.86f,.74f);
                Swash(b,p-u*19,body,.75f*o,61,a,.83f);
                for(int j=-2;j<=2;j++)Ink.Cross(b,p+v*11*j-u*(10+5*Sin(t*3+j)),lit,13+5*Cos(t+j),.6f*o,t);
                break;
            case 5:
                if(age is >=6 and <=20)Ink.Seal(b,p,27+5*Sin(t*2),lit,.79f*o,t,6);
                else {Stroke(b,p,p-u*75,lit,.87f*o,17);Ink.Cross(b,p,lit,25,.66f*o,a);}
                break;
            case 6:Ink.Seal(b,p,25,lit,.76f*o,t*2.6f,8); Wave(b,p,body,.75f*o,32);break;
            case 7:
                for(int j=0;j<3;j++)Swash(b,p+D(j*Tau/3+t)*9,lit,.63f*o,19,j*Tau/3+t,.6f);break;
            case 8:
                Wave(b,p,body,.6f*o,29);Swash(b,p-u*13,lit,.95f*o,43,a+arg*.45f);
                Stroke(b,p,p-u*68,body,.82f*o,18);break;
            case 9:
                for(int j=0;j<3;j++)Wave(b,p-u*j*18,j==0?lit:body,(.82f-j*.19f)*o,19+j*10,.39f,a+PI*.5f);
                break;
            case 10:
                if(arg<0){Swash(b,p-u*8,lit,.89f*o,37,a,1.33f);Ink.Cross(b,p,lit,26,o,t);}
                Wave(b,p,body,.77f*o,23,.49f,a);break;
            case 11:
                for(int j=0;j<2;j++)Swash(b,p-u*5,j==0?lit:body,o*.76f,27,a+(j==0?.71f:-.71f),.74f);break;
            case 12:
                if(age is >=20 and <=34){
                    Ink.Seal(b,p,42,lit,.79f*o,-t*.48f,12);
                    Ink.Line(b,p,p+D(-t*1.6f)*34,2,Ink.Add(lit,o));
                    Ink.Line(b,p,p+D(-t*.39f)*26,2,Ink.Add(body,o));
                }else Swash(b,p-u*9,lit,.67f*o,32,a);
                break;
            case 13:
                for(int j=-1;j<=1;j++)Stroke(b,p+v*9*j,p-u*78+v*(9*j-4*Sin(t*2)),lit,.59f*o,6);
                break;
            case 14:
                for(int j=0;j<5;j++){float b0=t*.8f+j*Tau/5;Swash(b,p+D(b0)*13,body,.86f*o,14,b0,.58f);}
                break;
            case 15:Froth(b,p,body,.74f*o,22,t*1.3f);Wave(b,p,lit,.66f*o,29,.45f,-t);break;
            case 16:
                Ink.Cross(b,p,lit,32,.78f*o,a);Stroke(b,p+u*15,p-u*108,body,.99f*o,17);
                if(arg==0)Ink.Seal(b,p,26,lit,.58f*o,-t,4);break;
            case 17:
                Stroke(b,p+u*9,p-u*114,lit,.95f*o,39);Wave(b,p-u*5,body,.79f*o,31,.32f,a+PI*.5f);break;
            case 18:
                Stroke(b,p,p-u*87,arg<0?lit:body,.88f*o,22);
                Swash(b,p-u*9,arg<0?lit:body,.88f*o,27,a+arg*Cos(t)*.59f);break;
            case 19:
                Ink.Cross(b,p,lit,22,.76f*o,-t*.58f);
                Swash(b,p-u*5,body,.74f*o,26,a);break;
        }
    }
}
