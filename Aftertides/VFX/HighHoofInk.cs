using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

public abstract partial class TideLord
{
    bool OnSnow=>Index==5&&Grounded&&escaping==0&&!NPC.IsABestiaryIconDummy;

    // HartStep uses the age of D, not the stage clock. The AI increments
    // Tick once before PreDraw, so the last simulated age is Read(Tick-1).
    int SnowAir {
        get {
            if(Tick<=1||!hoofVault||hoofAttack<0||Grounded||
                escaping!=0||NPC.IsABestiaryIconDummy)return -100;
            var m=HighTime.Read(5,Phase,Tick-1);
            return m.Act==3?m.Age-hoofAttack:-100;
        }
    }
    partial void ChooseStag(ref Texture2D tex,ref Rectangle src,ref Vector2 center,ref Vector2 pos,ref float tilt)
    {
        int air=SnowAir;
        if(!OnSnow&&air==-100)return;
        int frame;
        int age=Tick<0?99:hoofThaw;
        if(air!=-100){
            int windup=HeelFlight(Phase>0?12:11)-11;
            // Tuck forelegs up through the crest, extend before colliding.
            frame=28+Math.Clamp((int)Round((air+windup)*11f/(windup+3)),0,11);
        }else if(age<7||Tick>0&&hoofPress){
            int load=age<7?(6-age)/2:2;
            frame=24+load;
        }else if(Abs(NPC.velocity.X)<.61f)
            frame=20+(int)(Main.GameUpdateCount/11%4);
        else frame=Math.Clamp((int)(hoofDistance*(20/103.2f)),0,19);
        tex=Ink.Art("Boss/RimehartStride");
        src=new Rectangle(152*(frame&1),140*(frame>>1),152,140);
        // Feet share the contact plane on all planted frames. The origin
        // lives at the sole; body breathing never tilts it off the ledge.
        center=new Vector2(76,135);
        pos.Y+=NPC.height*.5f;
        tilt=0;
    }

    partial void RimeBeat(Vector2 sole,bool strike)
    {
        var sound=strike?Soundboard.SeaGlass:Soundboard.Touch(1);
        sound.Volume=strike?.79f:.37f;
        sound.Pitch=strike?-.43f:-.27f;
        SoundEngine.PlaySound(sound,sole);
    }
    internal bool RimeInk(Vector2 camera,bool front)
    {
        if(Index!=5||escaping!=0||NPC.IsABestiaryIconDummy)return false;
        int air=SnowAir;
        Surge.HartOnStage(NPC,camera,front,OnSnow,Tick>0&&hoofPress,hoofDistance,
            Tick>0?hoofThaw:99,hoofStrike,hoofSalvo,air);
        // Leave the airborne wrists, crown, launch trail and the two
        // existing true-charge forecasts in the original flight pass.
        return OnSnow||air!=-100;
    }
}

internal static partial class Surge
{
    internal static void HartOnStage(NPC deer,Vector2 camera,bool front,bool walking,bool pressed,
        float stride,int age,Vector2 heel,bool salvos,int air)
    {
        Vector2 sole=deer.Bottom-camera;
        float now=(float)(Main.GameUpdateCount%21600);
        float face=deer.spriteDirection==1?-1:1;
        float run=Unit(Abs(deer.velocity.X)/12);
        float load=pressed?.8f:1-EaseInOutQuint(age/10f);
        var c=Voices[5];var blue=Tint(Cold,c,.62f);
        int stamp=unchecked(0x435D434+deer.whoAmI*2503);
        if((walking||air!=-100)&&Near(sole,311)){
            if(!front){
                var tail=sole+X(face*78,-88+5*load);
                Span<Vector2> hair=stackalloc Vector2[15];
                for(int i=0;i<2;i++){
                    float time=now-9*i;
                    for(int q=0;q<15;q++){
                        float u=q/14f;
                        float wave=Sin(time*.17f-u*12+1.81f*i);
                        hair[q]=tail+X(face*((30+112*run)*u+13*wave*u),
                            19*i-21*u+Sin(PI*u)*19*wave-35*u*u*run);
                    }
                    TideFX.Warp(Sigil.Crestveil,hair,48+i*19,blue,.37f+.56f*run,
                        time*.018f,.08f,true,face<0,glint:Fract(time*.026f),flex:.21f);
                }
                if(walking)TideFX.Infuse(Sigil.Fissure,sole-X(0,5),X(151+53*run,24+13*load),0,
                    c,.54f+.33f*load,now,force:.63f,motion:Current.Vein);
            }else{
                // Muzzle, far shoulder, two crown tips. Nothing drawn
                // beneath the tile surface substitutes for the actual legs.
                float dip=load*12;
                var eye=sole+X(-face*66,-123+dip);
                TideFX.Infuse(Sigil.SharpSpark,eye,X(39,18),-.24f*face,
                    blue,.62f+.27f*load,now,force:.41f,motion:Current.Vein);
                for(int bank=-1;bank<=1;bank+=2){
                    var tip=sole+X(bank*face*43,-185+dip+6*bank);
                    float foil=52+11*Cos(now*.17f+bank)+27*run+31*load;
                    TideFX.Infuse(Sigil.Boreal,tip,X(foil,foil*.95f),
                        bank*.42f,c,.68f+.32f*load,now+3*bank,flipX:bank<0,
                        force:.84f,motion:Current.Vein);
                }
                if(walking&&run>.08f&&Fract(stride/51.6f)<Abs(deer.velocity.X)/51.6f){
                    int hand=stride<51.6f?-1:1;
                    var foot=sole+X(hand*46*face,-4);
                    TideFX.Spray(stamp+(int)now,foot,X(face*(1+run*2),-1.5f),
                        Sigil.Shard,c,4,2.4f,17,6,.17f);
                }
            }
        }
        if(air is >=-39 and <=22&&!walking&&Near(sole,512)){
            float fall=EaseInCubic(1+air/30f);
            if(!front){
                Span<Vector2> barb=stackalloc Vector2[13];
                for(int j=-2;j<=2;j++){
                    for(int k=0;k<13;k++){
                        float a=k/12f;
                        float arch=Sin(PI*a)*(17+7*Cos(now*.17f+j));
                        barb[k]=sole+X(j*(42-19*a)+Math.Sign(j)*arch,
                            -158+251*a+46*fall-17*Abs(j));
                    }
                    TideFX.Warp(Sigil.Boreal,barb,56+25*fall,blue,.56f+.41f*fall,
                        now*.021f,0,glint:Fract(.03f*now),flex:.24f);
                }
            }else if(air<0&&air>=-3)Notice(sole,air+3,c,94,1,PI*.5f);
            else if(air>=0)Peak(sole,air,blue,161,.96f);
        }
        if(age<0||age>=36)return;
        var hit=heel-camera;
        if(!Near(hit,730))return;
        float exit=EaseInOutQuint((age-8)/27f);
        float crack=EaseOutExpo((age+1)/33f);
        float force=salvos?1:.53f;
        if(front){
            Peak(hit,age,blue,233*force,1);
            if(age<3){
                for(int j=-1;j<=1;j+=2)
                    TideFX.Spray(stamp+43*j+(int)now,hit,X(j*(4.3f+3*force),-4.7f*force),
                        Sigil.Shard,blue,salvos?11:5,8.7f,33,15,.27f);
            }
            return;
        }
        TideFX.Infuse(Sigil.Fissure,hit,X(263+296*crack,108+81*force),0,
            c,force,now,exit,force:.87f,motion:Current.Breaker);
        Span<Vector2> root=stackalloc Vector2[21];
        for(int hand=-1;hand<=1;hand+=2){
            for(int j=0;j<root.Length;j++){
                float u=j/20f;
                float tooth=8*Cos(u*51+hand)+4*Cos(13*u+now*.21f);
                root[j]=hit+X(hand*568*force*u*crack,-15+tooth-23*u*u);
            }
            TideFX.Warp(Sigil.Crestveil,root,78*force,c,.96f,now*.031f,exit,
                landscape:true,glint:crack,flex:.23f);
            TideFX.Trail(root,25*force,blue,.9f,now*.027f,exit,false);
            var tip=root[^1];
            TideFX.Infuse(Sigil.Boreal,tip-X(0,23),X(74,127)*force,-.43f*hand,
                c,.94f,now,exit,force:1,motion:Current.Vein);
        }
    }
}
