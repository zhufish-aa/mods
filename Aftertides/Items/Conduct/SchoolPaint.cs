// The active fibre is built in AI. Painting NEVER owns contact positions or note advance.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

internal sealed partial class Lead
{
    internal static Sigil Brooch(int n)=>n switch{
        3=>Sigil.ChoirBell,7=>Sigil.ChoirReed,11=>Sigil.ChoirKite,15=>Sigil.ChoirMoth,
        19=>Sigil.ChoirKiln,23=>Sigil.ChoirJack,27=>Sigil.ChoirGear,31=>Sigil.ChoirPod,
        35=>Sigil.ChoirSun,39=>Sigil.ChoirRoof,43=>Sigil.ChoirLens,47=>Sigil.ChoirShrine,
        51=>Sigil.ChoirPrint,55=>Sigil.ChoirPipe,59=>Sigil.ChoirQuill,63=>Sigil.ChoirLotus,
        67=>Sigil.ChoirTern,71=>Sigil.ChoirBeacon,75=>Sigil.ChoirTwin,_=>Sigil.ChoirHeart
    };
    internal static Sigil Flake(int n)=>n switch{
        7 or 31 or 63=>Sigil.Petal,11 or 59 or 67=>Sigil.Feather,
        15 or 23 or 43=>Sigil.Shard,39 or 55 or 75=>Sigil.Foam,_=>Sigil.SharpSpark
    };
}
public sealed partial class WakeFriend
{
    void PaintSchool(){
        float t=CurrentAge;
        bool prime=Seat==0;
        bool spare=Glass.Quiet;
        bool reverse=Hand<0;
        var main=Lead.SchoolHue(Slot);
        var foil=Lead.SchoolFoil(Slot);
        if(Slot==27)foil=SoundingBlue;
        if((Slot==75||Slot==51||Slot==43)&&Verse==1)(main,foil)=(foil,main);
        var shape=Lead.Brooch(Slot);
        var body=Actor-Main.screenPosition;
        var joint=elbow-Main.screenPosition;
        float breath=.5f+.5f*Sin(t*.21f);
        float glow=(spare?.53f:prime?.81f:.62f)*(Slot==59?.87f:1);
        float squeeze=schoolGather*(1-schoolStrike);
        float fall=EaseInOutQuint(Unit((schoolTime-1)/7f));
        float lockIn=(.24f+.65f*schoolGather)*(1-fall);
        var flow=Slot switch{7 or 23=>Current.Fall,11 or 59 or 67=>Current.Vein,
            19 or 35 or 75=>Current.Breaker,_=>Current.Spill};
        // The lamp is placed at the actual socket. It shrinks as the tips leave;
        // not a glyph stuck in the middle of a projectile.
        if(lightOn&&lockIn>.01f){
            float g=glow*lockIn;
            float h=Slot switch{7=>37,11=>27,23=>23,59=>39,67=>28,_=>30};
            float yaw=Slot switch{3=>angle+wing,11=>angle*.7f,23=>-.21f*Hand,
                35=>wing*.44f,55=>angle*.74f,67=>angle+Verse*1.44f,_=>wing*.31f+angle};
            TideFX.Stamp(Sigil.SmokePuff,joint,new Vector2(h+13-9*squeeze,h+6),yaw,main,.75f*g,t*.091f,.13f);
            TideFX.Infuse(shape,joint,new Vector2(h+1-9*squeeze,h*(.9f+.17f*breath)+6*squeeze),
                yaw,main,g,t,.08f+.51f*fall,reverse,.67f,flow);
        }
        if(!spare&&Slot==11){
            var jointA=body+new Vector2(-Hand*(9+3*wing),-3-6*wing);
            var jointB=body+new Vector2(-Hand*5,1+8*wing);
            TideFX.Infuse(Sigil.Feather,jointA,new Vector2(21,29+5*wing),angle-Hand*(.55f+wing*.33f),main,
                .41f*glow,t,.17f,reverse,.87f,Current.Vein);
            TideFX.Infuse(Sigil.Feather,jointB,new Vector2(15,19+7*wing),angle+Hand*(.47f+wing*.26f),foil,
                .31f*glow,t-2,.22f,!reverse,.69f,Current.Vein);
        }
        DrawBody(Main.spriteBatch,.99f);
        if(lightOn&&schoolTime>=0&&schoolTime<=9){
            var knot=startLight-Main.screenPosition;
            var dir=(Focus-startLight).SafeNormalize(new Vector2(-Hand,0));
            if(schoolTime<=2)TideFX.Flash(knot,prime?35:23,main,schoolTime,glow*.79f);
            if(!spare){
                float swell=EaseOutExpo(Portion(schoolTime,-1,10));
                var wave=Slot switch{
                    3=>Sigil.Bellmouth,7=>Sigil.Wick,11 or 51=>Sigil.SlashArc,
                    19=>Sigil.Furnace,23=>Sigil.Hoarfrost,27=>Sigil.Fuller,35=>Sigil.Crest,
                    43=>Sigil.Crazing,55=>Sigil.Billow,59=>Sigil.HibiscusTrain,
                    67=>Sigil.Meridian,_=>Sigil.Spindrift
                };
                TideFX.Infuse(wave,knot-dir*(4+swell*5),new Vector2(17+39*swell,11+24*swell),
                    dir.ToRotation()+Hand*(swell*.43f-.24f),foil,glow*.52f*(1-fall),t*.83f,.09f+.73f*fall,
                    reverse,.84f,flow);
                if(schoolTime==0)
                    TideFX.Spray(PartSeed^Frame,knot,-dir*1.9f+(Slot==23?-Vector2.UnitY*1.7f:Vector2.Zero),
                        Lead.Flake(Slot),main,prime?6:3,2.6f,18,6,Slot==23?.22f:Slot==19?-.07f:.06f);
            }
        }
        if(!rallied)return;
        if(Slot==27){PaintSounder(glow,spare);return;}
        Span<Vector2> scratch=stackalloc Vector2[16];
        for(int i=0;i<3;i++){
            var r=school[i];
            if(r.Count<1)continue;
            float fade=Max(EaseInOutQuint(r.Still/6f),schoolDim);
            if(Slot==23&&i==2)fade=EaseInOutQuint(r.Still/6f);
            float amount=(1-fade)*glow*(i==0?1:i==1?.69f:.51f);
            if(amount<.01f)continue;
            var hue=i==0?main:foil;
            float dissolve=.07f+.77f*fade;
            float width=r.Width*(r.Fibre?1.36f:.91f);
            float current=t*(i==0?1:i==1?.81f:.72f)+i*2.7f;
            var path=scratch[..r.Count];
            for(int j=0;j<path.Length;j++)path[j]=r.Spine[j]-Main.screenPosition;
            if(path.Length>1){
                // The primary trail survives even on a bent-back path (where
                // a separate skinned crest cannot be laid without self-overlap).
                TideFX.Trail(path,width,hue,amount*(r.Fibre?.86f:.71f),-current*.102f,dissolve,r.Fibre);
                if(r.Fibre&&(!spare||i==0)){
                    TideFX.Surfing(Sigil.ChoirKeel,path,width*1.37f,hue,amount*.69f,current,dissolve,
                        true,reverse,.83f,.46f,flow);
                }
            }
            if(i>0&&(spare||Slot is 11 or 23 or 43 or 67 or 75))continue;
            var tip=path[0];var forward=r.Tangent;
            float tilt=forward.ToRotation();
            if(i==0){
                if(Slot==43&&school[1].Count>0)tilt=wing*.44f;
                else if(Slot==3)tilt=Hand*(.41f+wing);
                else if(Slot==35)tilt=wing;
                else if(Slot==23)tilt=-.19f*Hand;
                else if(Slot==51)tilt=angle;
                else if(Slot is 7 or 11 or 55 or 59 or 67)tilt+=PI*.5f;
            }
            var accent=Slot switch{
                7=>Sigil.Ghostlight,11=>Sigil.Feather,19=>Sigil.Wick,
                23=>Sigil.Hoarfrost,43 when i==1=>Sigil.Tourmaline,
                75=>Verse==0?Sigil.Solfish:Sigil.Lunafish,_=>shape
            };
            if(Slot is 3 or 11 or 51)tip-=forward*(Slot==3?-11:14);
            if(Slot==23&&i==0)tip=imprint-Main.screenPosition-Vector2.UnitY*10;
            if(Slot==43&&i==0)tip=path[0];
            float shell=Slot switch{3=>27,7=>28,11=>17,19=>31,23=>63,35=>57,43=>36,
                51=>19,55=>23,59=>34,67=>26,_=>42};
            var size=new Vector2(shell*(.92f+.16f*breath),shell*(Slot==23?.62f:Slot==59?1.25f:.88f));
            if(i>0)size*=.69f;
            TideFX.Infuse(accent,tip,size,tilt,hue,amount*(Slot is 11 or 51?.58f:.9f),current,
                dissolve,reverse,.81f,flow);
            if(!spare&&i==0&&chiming&&r.Still==0&&(Frame+Seat)%5==0)
                TideFX.Spray(PartSeed^Frame*14281,tip,-forward*.87f,Lead.Flake(Slot),foil,prime?2:1,
                    1.33f,11,4.3f,Slot is 7 or 19?-.12f:.06f);
        }
    }
}
