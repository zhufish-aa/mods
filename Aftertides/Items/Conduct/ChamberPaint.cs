using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;
public sealed partial class Chorus
{
    void PaintChamber(){
        var tex=Ink.Art("Boss/"+Atlas.Data[Id].Key);
        bool still=Glass.Quiet,first=Chair==0;
        float t=Hum,side=Arm;
        var main=Lead.SchoolHue(At);
        var foil=Lead.SchoolFoil(At);
        var src=new Rectangle(0,((int)(t/4)%16)*tex.Width,tex.Width,tex.Width);
        var body=Projectile.Center-Main.screenPosition;
        var pos=nozzle-Main.screenPosition;
        float gain=still?.51f:first?.75f:.53f;
        float lamp=barTarget<0?.28f:1f;
        float energy=gain*lamp;
        float yaw=aperture.ToRotation(),axis=side<0?PI:0;
        var normal=new Vector2(-aperture.Y,aperture.X);
        float recoil=EaseOutExpo(P(attackAge,-1,7))*(1-EaseInOutQuint(P(attackAge,4,13)));
        float foot=1+.07f*shrink-.1f*recoil;
        var style=Id switch{3=>Current.Vein,7=>Current.Fall,11=>Current.Spill,15=>Current.Vein,_=>Current.Breaker};
        float h=Id switch{3=>47,7=>52,11=>54,15=>51,_=>56};
        float scale=h/tex.Width;
        if(Id==19&&dashCount>0){
            Span<Vector2> wake=stackalloc Vector2[dashCount+1];
            wake[0]=body;
            for(int i=0;i<dashCount;i++)wake[i+1]=dash[i]-Main.screenPosition;
            float dissolve=EaseInOutQuint(1-Unit(barEcho/8f));
            float ink=gain*(1-dissolve);
            TideFX.Trail(wake,27,main,ink,t*-.157f,dissolve);
            TideFX.Surfing(Sigil.ChoirKeel,wake,38,foil,ink*.7f,t,.14f+.66f*dissolve,
                true,side<0,.78f,.46f,Current.Spill);
            if(!still&&barEcho>7&&barEcho%3==0)
                TideFX.Spray(DashKey,body,-aperture*2,Lead.Flake(At),main,2,1.1f,11,4.2f,.08f);
        }
        // Compose one moving joint, not a miniature recolour of the entire attack.
        TideFX.Stamp(Sigil.SmokePuff,body,new Vector2(h+5,h*.8f),tilt,main,.56f*gain,.08f*t,.11f);
        if(!still){
            switch(Id){
                case 3:{
                    float flutter=.22f*Sin(t*.42f);
                    var pinion=body+new Vector2(-side*(9+13*hinge),-7+13*flutter);
                    TideFX.Infuse(Sigil.Glasswing,pinion,new Vector2(18+16*hinge,32),
                        side*(.55f+hinge*.52f),main,energy*.69f,t,.13f,side<0,.81f,Current.Vein);
                    var lower=body+new Vector2(-side*(7+10*hinge),6+6*flutter);
                    TideFX.Infuse(Sigil.Glasswing,lower,new Vector2(15+11*hinge,23),
                        side*(1.51f-hinge*.43f),foil,energy*.52f,t-2,.22f,side>0,.71f,Current.Vein);
                    break;
                }
                case 7:{
                    var calyx=body-aperture*11+normal*(hinge*9);
                    TideFX.Infuse(Sigil.Calyx,calyx,new Vector2(24+21*hinge,37),
                        yaw-PI*.5f+side*.19f,main,energy*.73f,t,.09f,side<0,.76f,Current.Fall);
                    break;
                }
                case 11:{
                    var lampA=body+new Vector2(-side*11,-7-15*hinge);
                    TideFX.Infuse(Sigil.Thurible,lampA,new Vector2(29-8*shrink,25+17*hinge),
                        side*(.36f-hinge*.35f),main,energy*.73f,t,.14f,side<0,.81f,Current.Spill);
                    break;
                }
                case 15:{
                    var calyx=body-aperture*9+normal*Sin(.13f*t)*6;
                    TideFX.Infuse(Sigil.Sepal,calyx,new Vector2(28+23*hinge,29+14*shrink),
                        yaw+side*(1.8f-hinge*.42f),main,energy*.65f,t,.13f,side<0,.86f,Current.Vein);
                    break;
                }
                default:{
                    var valve=body-aperture*13+normal*(hinge*5);
                    TideFX.Infuse(Sigil.Pleura,valve,new Vector2(25+12*shrink,31+8*hinge),
                        tilt+side*.18f,main,energy*.71f,t,.13f,side>0,.72f,Current.Breaker);
                    break;
                }
            }
        }
        var pose=Id==19&&Projectile.ai[2]>0?new Vector2(1.22f,.83f):new Vector2(foot,1/foot);
        Main.EntitySpriteDraw(tex,body,src,Color.White*CuePocket.Body(body),tilt,src.Size()*.5f,pose*scale,SpriteEffects.None);
        if(barWarm>0){
            float ease=EaseInCubic(P(barWarm+3,0,Intake+3));
            TideFX.Infuse(Lead.Brooch(At),pos,new Vector2(37-11*ease,27+4*ease),
                yaw+side*.23f*hinge,main,energy*(.28f+.65f*ease),t,.5f-.46f*ease,
                side<0,.83f,style);
        }
        if(attackAge<=2)TideFX.Flash(opening-Main.screenPosition,first?39:28,main,attackAge,gain*.83f);
        if(barLast>11)return;
        var at=emission-Main.screenPosition;
        float pulse=EaseOutExpo(P(barLast,-1,9));
        float loss=EaseInOutQuint(P(barLast,2,12));
        var echo=Id switch{3=>Sigil.Crazing,7=>Sigil.Petal,11=>Sigil.Wick,15=>Sigil.Hibiscus,_=>Sigil.Crest};
        var span=exitDir.ToRotation()+side*(.18f-.34f*pulse);
        TideFX.Infuse(echo,at-exitDir*(3+4*pulse),new Vector2(11+29*pulse,9+18*pulse),span,
            barAccent==0?main:foil,gain*(1-loss)*.76f,t,.07f+.71f*loss,side<0,.82f,style);
        if(!still&&barLast==0)
            TideFX.Spray(DashKey^barAccent,at,-exitDir*(1.24f+hinge),Lead.Flake(At),main,
               barAccent==0?4:2,1.94f,14,4.7f,Id==11?-.15f:.08f);
    }
    int DashKey=>unchecked(Projectile.identity*65267^Projectile.owner*671113^At*524287);
}
