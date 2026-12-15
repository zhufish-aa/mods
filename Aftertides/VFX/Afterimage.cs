using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;
using Terraria.Audio;
using static System.MathF;

namespace Aftertides;

// Expanding screen-space ink, anchored in world space. Not another projectile or hitbox.
// A clock shared by hits from a gift also bounds the cost of a swarm of minions.
public sealed class Afterimage:ModSystem
{
    struct Mark{
        public int Gift,Age,Life;
        public Vector2 At;
        public float Turn,Scale,Intensity;
    }
    const int Slots=18;
    static readonly Mark[] paper=new Mark[Slots];
    static readonly int[] lockout=new int[Atlas.Count];
    static int current,voices;
    public override void ClearWorld(){
        Array.Clear(paper);Array.Clear(lockout);current=voices=0;
    }
    internal static void Imprint(Vector2 at,Vector2 v,int gift,bool critical)
    {
        if(Main.dedServ||Main.gameMenu||(uint)gift>=Atlas.Count||lockout[gift]>0)return;
        if(Vector2.DistanceSquared(at,Main.LocalPlayer.Center)>1900*1900)return;
        lockout[gift]=Glass.Quiet?19:11;
        int i=current++%Slots;
        var scale=critical?1.17f:1;
        paper[i]=new Mark{At=at,Gift=gift,Turn=v.ToRotation(),Life=Duration(gift),
            Scale=scale,Intensity=critical?1f:.87f};
        if(voices==0){
            voices=16;
            SoundEngine.PlaySound(Soundboard.Touch(gift) with{Pitch=critical?.12f:0},at);
        }
    }
    public static int Duration(int gift)=>gift switch {
        1 or 7 or 9 or 11 or 14 or 15 or 19=>32, 4 or 5 or 6 or 12 or 17 or 18=>25, _=>18
    };
    public override void PostUpdateEverything()
    {
        if(Main.dedServ)return;
        if(voices>0)voices--;
        for(int i=0;i<lockout.Length;i++)if(lockout[i]>0)lockout[i]--;
        for(int i=0;i<Slots;i++){
            ref var m=ref paper[i];
            if(m.Life==0)continue;
            if(++m.Age>=m.Life){m.Life=0;continue;}
            if(m.Age<7)Lighting.AddLight(m.At,Atlas.Data[m.Gift].Crest.ToVector3()*.35f*(1-m.Age/7f)*Glass.Flash);
        }
    }
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        int at=layers.FindIndex(l=>l.Name=="Vanilla: MP Player Names");
        layers.Insert(Math.Max(0,at),new LegacyGameInterfaceLayer("Aftertides: Imprints",DrawMarks,InterfaceScaleType.Game));
    }
    static bool DrawMarks(){
        if(Main.gameMenu||Main.mapFullscreen||current==0)return true;
        for(int i=0;i<Slots;i++){
            ref var m=ref paper[i];
            if(m.Life<=0)continue;
            Vector2 p=m.At-Main.screenPosition;
            if(p.X< -260||p.Y< -260||p.X>Main.screenWidth+260||p.Y>Main.screenHeight+260)continue;
            Paint(Main.spriteBatch,p,m.Gift,m.Age/(float)m.Life,m.Turn,m.Scale,m.Intensity);
        }
        return true;
    }
    static Vector2 U(float t)=>new(Cos(t),Sin(t));
    public static void Paint(SpriteBatch b,Vector2 p,int i,float t,float a,float scale=1,float alpha=.87f)
    {
        if(t>=1||t<0||(uint)i>=Atlas.Count)return;
        var d=Atlas.Data[i];
        Color body=d.Crest,rim=d.Pearl,white=new(252,254,246),gold=new(255,208,111);
        float tail=1-t,open=1-tail*tail*tail;
        float fade=(1-t*t)*Math.Min(1,tail*2.12f)*alpha*Glass.Flash;
        float size=scale*(.72f+i*.017f);
        float r=size*(16+73*open),spin=t*1.87f;
        var u=U(a);var v=new Vector2(-u.Y,u.X);
        Ink.Cross(b,p,white,42*size*tail,fade,a+.75f);
        Ink.Haze(b,p,body,.57f*fade,63*size);
        if(Glass.Quiet){Glass.Swash(b,p,rim,.80f*fade,r*.71f,a+spin,.78f);return;}
        switch(i){
            case 0: // Bell and its delayed, elliptical echo
                Glass.Wave(b,p,rim,fade,r,1);
                Glass.Wave(b,p+new Vector2(0,9),body,fade*.76f,r*1.23f,.29f);
                for(int j=0;j<3;j++){
                    var q=p+U(PI*1.23f+.26f*j)*r;
                    Ink.Cross(b,q,gold,10+9*tail,fade,0);
                }
                break;
            case 1: // Lamp boats drift apart
                for(int j=-1;j<=1;j++){
                    var q=p+new Vector2(j*r*.57f,-r*(.88f-.27f*Abs(j))+t*13);
                    Glass.Wave(b,q,body,fade*.84f,17,.68f,PI/2);
                    Ink.Cross(b,q,rim,18*tail+7,fade,0);
                    Glass.Stroke(b,q,q+new Vector2(0,17+open*14),gold,.64f*fade,8);
                }
                break;
            case 2:
                for(int j=-1;j<2;j++){
                    var dire=U(a+j*.34f);var x=p+v*j*7;
                    Glass.Stroke(b,x-dire*r*.79f,x+dire*r*1.54f,rim,fade,9);
                    Glass.Swash(b,x+dire*r*.53f,j==0?rim:body,.75f*fade,r*.7f,a+j*.34f,.4f);
                }
                break;
            case 3: // hairline fractures joined in gold
                for(int j=0;j<5;j++){
                    float angle=a+j*Tau/5;
                    var root=p+U(angle)*r*.33f;
                    var jaw=root+U(angle+.61f)*r*.39f;
                    var tip=jaw+U(angle-.22f)*r*.49f;
                    Ink.Line(b,p,root,2,Ink.Add(rim,fade));
                    Ink.Line(b,root,jaw,1.6f,Ink.Add(gold,fade));
                    Ink.Line(b,jaw,tip,1.35f,Ink.Add(white,fade));
                    Glass.Stroke(b,jaw,jaw+U(angle+1.32f)*r*.43f,body,fade,7);
                }
                break;
            case 4:
                Glass.Swash(b,p,body,fade,r*1.22f,a+spin,.79f);
                Glass.Swash(b,p+u*8,gold,fade,.85f*r,a+spin+.24f,.87f);
                for(int j=0;j<7;j++){
                    var q=p+U(a-1.6f+j*.49f)*(r*(j%2==0?.81f:1.33f))-Vector2.UnitY*t*t*46;
                    Glass.Stroke(b,q+Vector2.UnitY*14,q,rim,.93f*fade,8);
                }
                break;
            case 5: // forked frost branches
                for(int j=0;j<6;j++){
                    var arm=U(a+j*Tau/6+t*.29f);
                    var side=new Vector2(-arm.Y,arm.X);
                    var q=p+arm*r*.71f;
                    Glass.Needle(b,q,p+arm*r*.09f,rim,.8f*fade);
                    for(int s=-1;s<=1;s+=2)
                        Ink.Line(b,q-arm*r*.29f,q+side*r*.19f,2,Ink.Add(white,fade*.88f));
                }
                break;
            case 6:
                Ink.Seal(b,p,r*.91f,rim,.91f*fade,a+spin,11);
                for(int j=0;j<6;j++){
                    float angle=a-spin+j*Tau/6;
                    Glass.Stroke(b,p+U(angle)*r*.44f,p+U(angle)*r*.75f,gold,fade,9);
                }
                break;
            case 7:
                for(int j=0;j<5;j++){
                    var angle=j*Tau/5+t;
                    var bud=p+U(angle)*r*.38f;
                    Glass.Wave(b,bud,j%2==0?rim:body,fade,r*.5f,.32f+open*.14f,angle);
                    Ink.Cross(b,p+U(angle)*r*.9f,rim,19*tail,fade,angle);
                }
                break;
            case 8:
                Glass.Wave(b,p,gold,.89f*fade,r*.61f);
                for(int s=-1;s<=1;s+=2){
                    Glass.Swash(b,p,s==1?rim:body,fade,r*.98f,a+spin*1.6f+PI*.5f*s,.65f);
                    var q=p+U(a+spin*.9f)*r*1.32f*s;
                    Glass.Stroke(b,p,q,rim,fade,12);
                }
                break;
            case 9:
                for(int j=-1;j<=1;j++)
                    Glass.Wave(b,p+u*r*j*.54f,j==0?rim:body,.84f*fade,r*(1-j*.18f),.44f,a+PI*.5f);
                Glass.Froth(b,p,rim,fade*.62f,r*1.42f,spin,.93f);
                break;
            case 10:
                Glass.Wave(b,p,rim,fade,.99f*r,.47f+.17f*Sin(PI*t),a);
                Glass.Wave(b,p,body,fade,r*.43f,.57f,a+PI*.5f);
                Glass.Stroke(b,p-u*r*1.31f,p+u*r*1.31f,rim,.74f*fade,10);
                Ink.Cross(b,p,white,r*.65f,.84f*fade,a);
                break;
            case 11:
                for(int j=-1;j<=1;j++){
                    var q=p+new Vector2(j*r*.52f,r*(.46f+.19f*j*j));
                    var crown=q-Vector2.UnitY*r*(1.67f-.47f*Abs(j));
                    Glass.Stroke(b,q,crown,body,fade,29);
                    Glass.Stroke(b,q,crown,rim,fade,6);
                    Glass.Swash(b,crown,gold,.86f*fade,r*.24f,PI*1.5f+spin*.26f,.73f);
                }
                break;
            case 12:
                Ink.Seal(b,p,r,rim,.82f*fade,-t*.7f,12);
                for(int j=0;j<5;j++){
                    var hand=p+U(a-open*Tau+j*.17f)*r*(.87f-.045f*j);
                    Glass.Stroke(b,p,hand,j==0?white:body,(.85f-j*.136f)*fade,j==0?8:12);
                }
                Glass.Needle(b,p+U(a-PI*.5f-t*.31f)*r*.48f,p,gold,.76f*fade);
                break;
            case 13:
                for(int j=-3;j<=3;j++){
                    var q=p+new Vector2(j*r*.21f,r*.49f);
                    var top=q-Vector2.UnitY*r*(.62f+.71f*Abs(Cos(j*.62f+t*2)));
                    Glass.Stroke(b,q,top,body,.85f*fade,16);
                    Ink.Line(b,q,top,2,Ink.Add(rim,fade*.74f));
                    Ink.Cross(b,top,gold,13*tail,fade,j);
                }
                Glass.Wave(b,p+Vector2.UnitY*r*.49f,rim,fade*.8f,r*1.2f,.19f);
                break;
            case 14:
                for(int j=0;j<9;j++){
                    float angle=Tau*j/9+spin*.56f;
                    var q=p+U(angle)*(j%2==0?.36f:.51f)*r;
                    Glass.Swash(b,q,j%2==0?body:rim,.81f*fade,.47f*r,angle+1.15f,.65f);
                }
                Glass.Froth(b,p,body,.78f*fade,r*1.07f,spin*.78f);
                break;
            case 15:
                for(int j=0;j<7;j++){
                    float angle=Tau*j/7-spin*.33f;
                    var x=U(angle);
                    Glass.Wave(b,p+x*r*.53f,rim,.83f*fade,r*.58f,.25f,angle+.18f);
                    Ink.Cross(b,p+x*r*(1.17f+.05f*Sin(j)),body,22*tail,fade,spin);
                }
                break;
            case 16:
                for(int j=0;j<4;j++){
                    float theta=j*PI*.5f+t*.22f;
                    var x=U(theta);
                    Glass.Needle(b,p+x*r*1.24f,p+x*r*.11f,j==0?gold:rim,fade);
                    Ink.Line(b,p+x*r*.61f,p+U(theta+PI*.5f)*r*.61f,1.6f,Ink.Add(body,fade));
                }
                Glass.Wave(b,p,rim,fade,r*.94f);
                break;
            case 17:
                var summit=p-Vector2.UnitY*(r*2.51f);
                Glass.Stroke(b,summit,p+Vector2.UnitY*29,rim,.83f*fade,29);
                Glass.Stroke(b,summit,p,white,.97f*fade,6);
                for(int s=-1;s<=1;s+=2){
                    var point=p+new Vector2(s*r*.67f,-r*.17f);
                    Glass.Stroke(b,summit,point,body,fade,16);
                }
                for(int j=0;j<3;j++)Glass.Wave(b,p-new Vector2(0,j*r*.28f),rim,fade*.8f,r*(1-j*.23f),.18f);
                break;
            case 18:
                for(int s=-1;s<=1;s+=2){
                    float a0=a+(s==-1?PI:0)+open*4;
                    var hue=s==1?new Color(94,191,255):new Color(255,169,81);
                    var comet=p+U(a0)*r*.92f;
                    Glass.Swash(b,p,hue,fade,r*1.18f,a0-1,.98f);
                    Ink.Cross(b,comet,hue,27*tail+9,fade,a0);
                    for(int j=0;j<5;j++)Ink.Haze(b,p+U(a0-j*.23f)*r*.92f,hue,fade*(.7f-.125f*j),21-j*3);
                }
                break;
            case 19:
                Glass.Froth(b,p,body,.75f*fade,r*1.36f,a+t);
                for(int s=-1;s<=1;s+=2)for(int j=0;j<5;j++){
                    var q=p+new Vector2(s*r*(1.18f-j*.115f),r*(-.94f+j*.284f+t*.37f));
                    var from=p+new Vector2(s*r*.09f,(j-2)*6);
                    Glass.Stroke(b,from,q,j%2==0?gold:rim,.88f*fade,17);
                    Ink.Cross(b,q,j%2==0?white:body,14*tail+4,fade,t*.73f);
                }
                Glass.Swash(b,p,gold,.76f*fade,r*.67f,spin);
                Ink.Cross(b,p,rim,r*.98f,fade,0);
                break;
        }
    }
}
