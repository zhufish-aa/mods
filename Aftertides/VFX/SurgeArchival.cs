using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // Source positions reference the normalized 256px plates. The root of
    // each part, not its rectangle centre, is glued to a painted actor socket.
    // The same basis carries pressure jets and dislodged chips as it pivots.
    readonly struct Fitting
    {
        readonly Vector2 size,centre,h,v;
        readonly float roll;
        readonly bool flip;
        internal Fitting(Vector2 mount,Vector2 pivot,Vector2 span,float angle,bool mirror,bool turned=false)
        {
            size=span;
            roll=angle+(turned?PI:0);
            flip=mirror!=turned;
            var x=U(roll);
            h=x*(1.526f/256*size.X*(flip?-1:1));
            v=N(x)*(1.526f/256*size.Y);
            centre=mount+h*(128-pivot.X)+v*(128-pivot.Y);
        }
        internal Vector2 At(float x,float y)=>centre+h*(x-128)+v*(y-128);
        internal void Draw(Sigil mask,Spectrum dye,float alpha,float t,float melt)
            =>TideFX.Stamp(mask,centre,size,roll,dye,alpha,t,melt,false,flip);
    }

    readonly partial struct Rig
    {
        void RootSong(Vector2 hand,int k,bool raise)
        {
            float side=k==0?-1:1;
            float step=beat*.81f-1.92f*k;
            float push=EaseOutExpo((epoch-k*3)/14f)*(1-EaseInOutQuint((epoch-10)/32f));
            float pull=EaseInCubic(load);
            float reach=(k==0?.76f:.89f)+(raise?.48f:0)+push*.26f-.13f*pull;
            float bend=.13f*Sin(step)+.19f*push-.12f*pull;
            // The woody fork follows the wrist first, its tips lag behind
            // under the water's drag. Parallel ribs keep the plate uncreased.
            Span<Vector2> stem=stackalloc Vector2[9];
            for(int i=0;i<stem.Length;i++){
                float u=i/8f;
                float lateral=u*(bend+.14f*Sin(step-2*u)+.12f*(1-u));
                stem[i]=hand+Local(side*lateral,u*reach-.018f)*r-actor.velocity*(.87f*u*u);
            }
            float span=r*((k==0?.53f:.66f)+.27f*push+.14f*(raise?1:0));
            float age=wind+side*.41f;
            var bark=Dye(0x1E1922,0xB68539,0xFFF7B1);
            var sap=Tint(bark,c,.22f+.64f*push+.14f*pull);
            float strength=(.51f+.28f*push+(raise?.16f:0))*o*Room(stem[3],86);
            float strain=.41f+.32f*push+(raise?.15f:0);
            float time=t-8*k;
            bool mirror=face*side<0;
            var offset=hand-TideFX.SurfAnchor(X(127,49)/256f,stem,span,time,
                flipX:mirror,force:strain,motion:Current.Vein);
            for(int i=0;i<stem.Length;i++)stem[i]+=offset;
            TideFX.Surfing(Sigil.Mangrove,stem,span,sap,strength,time,.123f-.11f*push,
                flipX:mirror,force:strain,motion:Current.Vein);
            var edge=Local(side,0)*span;
            var joint=TideFX.SurfAnchor(X(139,101)/256f,stem,span,time,
                flipX:mirror,force:strain,motion:Current.Vein);
            var curl=TideFX.SurfAnchor(X(174,151)/256f,stem,span,time,
                flipX:mirror,force:strain,motion:Current.Vein);
            var toe=TideFX.SurfAnchor(X(157,201)/256f,stem,span,time,
                flipX:mirror,force:strain,motion:Current.Vein);
            // The stream runs down one fork and falls away naturally. Never
            // draw a pair of cyan rods dangling below an otherwise solid hand.
            if(!quiet&&push>.045f){
                Plume(joint,stem[3]+edge*.47f,curl,toe,17,c,
                    push*strength,-age,ash*.66f);
                TideFX.Stamp(Sigil.Petal,curl,X(12+9*push,20+8*push),tilt+side*.84f,
                    c,strength*push,age,.37f*ash);
            }
            Breath(hand,c,101,56,tilt+side*.38f);
            Scatter(833+k,joint,Local(side*2.31f,2.12f),Sigil.Shard,bark,8,4.92f,25,11,.31f,epoch-k*2);
            Scatter(837+k,curl,Local(side*1.46f,-2.33f),Sigil.Petal,c,7,3.12f,42,11,.061f,epoch-2-k*2);
            if(raise)Shed(842+k,toe,Local(.39f*side,1.18f),Sigil.SharpSpark,c,2,2.35f,15,6,.095f,19);
        }

        void HourWing(Vector2 pivot,int side,int freeze,bool dial,Spectrum glass,Spectrum ochre)
        {
            // The plates reverse on different hinges. Turning through exactly
            // edge-on is the only point at which a reflected UV is substituted.
            int lag=side<0?0:3;
            int a=freeze-lag;
            float windup=dial?EaseInCubic((a+14)/14f)*(1-EaseOutExpo(a/8f)):0;
            float close=dial?EaseInOutQuint((a-2)/19f)*(1-EaseInOutQuint((a-29)/25f)):0;
            float release=dial?EaseOutExpo((a-23)/8f)*(1-EaseInOutQuint((a-30)/21f)):0;
            float hinge=Cos(close*PI);
            float beat0=.12f*Sin(beat*.71f+side);
            float lift=(side<0?-.21f:.26f)+beat0-.23f*windup+.49f*close-.37f*release;
            float roll=tilt+side*face*lift;
            bool back=hinge<0;
            var chart=back?X(55,148):X(56,146);
            var plate=X(r*(.93f+.09f*side+.24f*release),
                r*(.94f-.16f*windup)*Abs(hinge));
            var wing=new Fitting(pivot,chart,plate,roll,side*face<0,back);
            var tip=wing.At(208,back?71:62);
            var low=wing.At(back?132:160,back?182:195);
            var knot=wing.At(107,back?114:126);
            float hue=.13f+.74f*close+.11f*windup;
            var faceDye=Tint(glass,ochre,hue);
            float gain=o*(.49f+.22f*windup+.32f*release+.16f*close+.1f*power)*Room(knot,73);
            // Only one face at a time. As the hinge turns through
            // zero thickness the open engraving is replaced by the solid
            // return face. The caustic crosses the panes, not midair.
            if(plate.Y>=1.5f){
                Span<Vector2> ribs=stackalloc Vector2[13];
                for(int j=0;j<ribs.Length;j++)ribs[j]=wing.At(44.8f+j*(166.4f/12),128);
                var chord=ribs[^1]-ribs[0];
                bool down=Vector2.Dot(N(chord),wing.At(128,180)-wing.At(128,128))>0;
                float wave=dial?-.17f+1.38f*EaseInOutQuint((a+4)/28f):
                    1.41f*Fract(t/45f+side*.24f)-.21f;
                TideFX.Warp(back?Sigil.Lattice:Sigil.Glasswing,ribs,plate.Y,
                    faceDye,Min(.93f,gain*(back?.97f:1.23f)),wind*side,.054f+.05f*(1-close),
                    flipX:down,halfU:.305f,landscape:true,glint:back?1-wave:wave);
            }
            if(dial&&a is >=0 and <25){
                var toward=(pivot-knot).SafeNormalize(Vector2.UnitY);
                Flare(knot,(pivot-low).ToRotation(),23+14*(1-Abs(hinge)),ochre,.53f*gain,wind);
                Scatter(894+side,knot,toward*3.76f,Sigil.SharpSpark,ochre,6,2.41f,14,6,-.045f,a-6);
            }
            // Secondary ripples start at the painted tip, not the screen-centre.
            // They retain the original sense while the sand changes direction.
            if(dial&&a is >=24 and <44){
                float e=EaseOutExpo((a-23)/16f);
                float fade=EaseInOutQuint((a-24)/20f);
                float heading=(tip-pivot).ToRotation();
                Peak(tip,a-24,ochre,37,.71f*gain,2);
                Rill(tip,heading+.47f*side,-2.74f*side,5+e*33,23+e*42,.64f,19,glass,
                    .71f*gain,-wind,fade,roll);
                Scatter(899+side,low,(low-pivot).SafeNormalize(Vector2.UnitY)*2.14f,
                    Sigil.Shard,glass,6,2.64f,36,8,.084f,a-24);
            }
            if(!quiet&&Abs(hinge)>.48f&&actor.velocity.LengthSquared()>13){
                var wake=tip-actor.velocity*2.83f;
                Plume(tip,knot+(tip-knot)*.86f-actor.velocity*.81f,wake,wake-actor.velocity*1.37f,
                    17,faceDye,.42f*gain,wind,.16f);
            }
        }
        void Canticle(int side,Vector2 basePoint,bool pipes,int stage,int bar,Spectrum brass)
        {
            bool lead=(stage is 0 or 3 or 5)==(side<0);
            // An active register takes one long breath from b6 to b51.
            // The silent register and the two ring bars answer the short
            // hand-pulses instead. They cannot create extra lethal columns.
            int voice=bar/32;
            int delay=pipes?bar-51:bar%32-9;
            int lag=lead?0:3;
            float clamp=pipes?EaseInCubic((bar-5)/46f):EaseInCubic((bar%32+5)/14f);
            float breath=clamp*(1-EaseOutExpo((delay-lag)/10f));
            float release=EaseOutExpo((delay-lag+1)/12f)*(1-EaseInOutQuint((delay-lag-3)/21f));
            float incline=side*face;
            float step=.11f*Sin(cycle+side*.73f)+.05f*Sin(beat*.89f);
            float heft=(lead?1:.81f)*(pipes?1:.75f);
            // Rooted in the low outer case rather than above the tallest
            // organ pipe: it can play with the upper crown out of the viewport.
            float roll=tilt+incline*(.39f+step+.16f*breath-.25f*release);
            var bell=new Fitting(basePoint,X(65,204),X(r*(1.11f+.13f*release),r*(1.03f-.11f*breath))*heft,
                roll,incline<0);
            var longLip=bell.At(165,73);
            var shortLip=bell.At(175,138);
            var well=bell.At(118,154);
            var outflow=(longLip-well).SafeNormalize(-Vector2.UnitY);
            var answer=(shortLip-well).SafeNormalize(Vector2.UnitX*incline);
            float cover=Room(well,89);
            float gain=o*cover*(.57f+.21f*breath+.21f*release)*(lead?1:.84f);
            var copper=Tint(brass,c,.096f+.31f*breath);
            bell.Draw(Sigil.Cantor,copper,gain,wind*incline,.082f-.069f*breath);
            if(t<0)return;
            // The long bell closes into a cusp before the downbeat, then
            // spits out its own advancing wake. Short bell catches air later.
            if(breath>.021f){
                var tongue=longLip+outflow*(20+31*(1-breath));
                Plume(longLip,tongue,tongue+X(19*incline,-12),tongue+X(-3*incline,-46),19+10*breath,
                    c,gain*.77f*breath,wind+side,.11f);
                Flare(longLip,outflow.ToRotation(),19+24*breath,brass,gain*breath,wind);
            }
            int cue=delay+3;
            if(pipes&&cue is >=0 and <3){
                Notice(longLip,cue,brass,26,gain*.73f,outflow.ToRotation());
                Scatter(362+side,longLip,outflow*3.14f,Sigil.Shard,brass,5,3.73f,20,7,.13f,cue);
            }
            if(pipes||voice%2==(lead?0:1)){
                Peak(longLip,delay,c,54,gain*(lead?.91f:.47f));
                BellAir(longLip,outflow,incline,delay-lag,c,gain);
                BellAir(shortLip,answer,incline,delay-3-lag,brass,.63f*gain);
                Scatter(367+side,longLip,outflow*5.46f,Sigil.Foam,c,12,5.81f,33,11,-.083f,delay-lag);
                Scatter(372+side,shortLip,answer*3.3f,Sigil.SharpSpark,brass,7,3.8f,19,5,.22f,delay-3-lag);
            }
            if(t>=0&&breath>.09f)
                Shed(377+side,shortLip,answer*1.62f-X(0,1.84f),Sigil.Foam,c,3,2.01f,31,8,-.071f,13);
        }
        void BellAir(Vector2 lip,Vector2 outflow,float side,int a,Spectrum hue,float strength)
        {
            if(a<0||a>=23)return;
            float fall=EaseInOutQuint(a/23f);
            float e=EaseOutExpo((a+1)/19f);
            float angle=outflow.ToRotation();
            var foam=lip+outflow*(7+35*e)-X(0,32*fall);
            TideFX.Stamp(Sigil.TornRing,foam,X(14+31*e,16+45*e),angle+side*.23f*e,
                hue,strength*.81f,wind,fall,true);
            if(!quiet){
                var tip=foam+outflow*(21*e);
                Plume(lip,tip+N(outflow)*17*side,tip-X(side*29,25),tip-X(11*side,54+17*e),
                    23*e,hue,strength*.52f,-wind,fall);
            }
        }
    }
}

