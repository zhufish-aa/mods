using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A living seed enters this routine only after Echo.Quiet has cleared.
    // The bright contact is 14px. Only the husk can exceed that core; the
    // two leaves rotate from a measured basal socket, never a centre pivot.
    static void Fruit(SpriteBatch batch,Projectile owner,int id,Vector2 p,Vector2 d,int age,
        float flow,float softness,Spectrum hue)
    {
        int trigger=age-43;
        bool bark=id==7;
        float heading=d.ToRotation();
        var n=N(d);
        var shell=bark?Tint(hue,Brass,.62f):Tint(hue,Voices[14],.71f);
        float grow=EaseOutExpo((trigger+1)/13f);
        float tension=EaseInCubic((age-53)/17f);
        float aperture=.47f+grow*(bark?1.39f:1.11f)-tension*.64f;
        float hush=Room(p,72);
        float sway=Sin(age*.21f+R(NoteKey(owner,19))*Tau);
        float open=EaseOutBack((trigger+1)/13f);
        var baseAt=p-d*(5+4*grow);
        int sign=bark?1:-1;
        TideFX.Stamp(Sigil.SmokePuff,p,X(36+13*grow,29+11*grow),heading,hue,.68f*softness,flow);
        if(trigger<13){
            float burn=EaseInOutQuint((trigger+1)/13f);
            TideFX.Stamp(Sigil.TornRing,baseAt,X(27+36*grow,20+27*grow),
                heading+grow*.83f,shell,.65f*hush,-flow,burn,true);
            Peak(p,trigger,hue,31,.79f,2);
            if(trigger<3)TideFX.Spray(NoteKey(owner,323),p,-d*2.03f,bark?Sigil.Shard:Sigil.Petal,
                shell,5,3.2f,20,9,.10f);
        }
        for(int k=-1;k<=1;k+=2){
            int delay=k==sign?0:3;
            float lift=EaseOutBack((trigger+1-delay)/14f);
            if(lift<.02f)continue;
            var root=baseAt+n*(k*(3.7f+.51f*sway));
            float extent=(k==sign?22:18)*lift*(1+.24f*tension);
            var size=X(extent*(bark?.55f:.71f),extent);
            float aim=heading+k*(aperture+.17f*lift+.13f*sway)+(k==sign?.21f:-.09f);
            float roll=aim-Atan2(-139*size.Y,k*105*size.X);
            var tip=Ply(Sigil.Sepal,root,X(102,199),X(207,58),size,roll,k<0,
                k==sign?shell:hue,(.57f+.17f*hush)*lift,age+k*5,bark?.48f:.79f,.068f);
            if(k==sign&&trigger-delay is >=3 and <6)
                TideFX.Spray(NoteKey(owner,278),tip,U(aim)*2.39f,bark?Sigil.Shard:Sigil.Petal,
                    shell,3,2.31f,19,7,.125f);
        }
        // Follow the first real child direction as the case parts. The
        // bright mark at the nose is reserved for the last three pre-split ticks.
        var cusp=p+d*(9+8*tension);
        if(tension>.014f){
            Plume(cusp,p+n*(13+6*tension),baseAt+n*(9+3*sway),baseAt-d*13,
                12+5*tension,hue,.83f*tension*hush,-flow);
            Notice(cusp,age-67,hue,21,.87f,heading);
            if(age is >=67 and <=69)
                TideFX.Spray(NoteKey(owner,286),cusp,d*2.11f,bark?Sigil.Shard:Sigil.Petal,
                    shell,4,3.69f,19,9,.14f);
        }
        Jewel(batch,id,p,heading,22+3*open+4*tension,.053f*sway,1);
        TideFX.Stamp(Sigil.SharpSpark,p+d*3,X(12+4*grow,9),heading,hue,.73f,flow);
    }


    // Roots are fixed to an old planting. A single open, sap-carrying vine
    // reaches the *recorded* level, rather than a pair of little closed gates
    // hovering on two different rows. The closer it gets, the less it can sway.
    readonly partial struct Channel
    {
        internal void Cotyledon()
        {
            if(!Near(p,338))return;
            float sign=d.X<0?-1:1;
            var v=n*sign;
            float plot=R(key+928);
            float phase=Tau*plot+age*.143f;
            float bud=EaseOutExpo((age+1)/17f);
            float pull=EaseInOutQuint((u-.21f)/.77f);
            float tuck=1-pull;
            float height=229f/Max(.45f,-d.Y);
            float length=MathHelper.Lerp((68+69*plot)*bud,height,pull);
            float stretch=11+6*Sin(phase);
            var knot=p+d*4;
            var tip=p+d*length+v*((5+7*Sin(phase))*tuck);
            float grip=(.29f+.34f*bud)*(.85f+.15f*tension);
            float lever=(.22f+.78f*tuck)*stretch;
            var shade=Forecast(Tint(c,Resin,.19f));
            // Fast growth at the heel; a wave of flex travels to the tender
            // fibre. The terminal tip uncurls without crossing the next root.
            Span<Vector2> vine=stackalloc Vector2[19];
            for(int i=0;i<vine.Length;i++){
                float f=i/18f;
                float sw=Sin(PI*f)*(Sin(phase-f*6.6f)+.36f*Sin(f*11.2f-phase*.74f));
                vine[i]=Vector2.Lerp(tip,knot,f)+v*(lever*sw);
            }
            TideFX.Wisp(vine,18+5*bud,shade,grip,-flow,.10f,body,shield,.21f);
            // A single lateral shoot; alternate the joint, length and hand
            // per planted seed. The U bend stays behind the moving point.
            int joint=5+(int)(plot*7);
            var crotch=vine[joint];
            float fidget=Sin(phase-1.46f);
            var tendril=crotch+d*(8+18*bud+fidget*5)+v*(13+4*fidget-9*pull);
            float twig=Cover(crotch)*(.53f+.18f*tension);
            Draft(tendril,tendril-d*(17+7*fidget)+v*6,crotch-d*6+v*8,crotch-d*11,
                13,shade,twig,flow*.81f,.13f);
            float peel=EaseOutExpo((age-3-3*plot)/9f);
            if(peel>.02f&&!Glass.Quiet)
                Ply(Sigil.Sepal,crotch,X(102,199),X(207,58),X((14+5*fidget)*peel,28*peel),
                    heading+PI*.5f+sign*(.24f+.15f*fidget-.41f*pull),
                    sign<0,Forecast(c),.81f*twig,age+plot*23,.47f,.14f);
            // A receiving sprig at the locked crossing hints where to move,
            // without connecting a luminous line or inventing a missing root.
            var catchAt=p+d*height;
            if(tuck>.08f){
                float sag=Sin(phase+.81f)*tuck;
                var throat=catchAt-d*(12+9*sag);
                Draft(catchAt+d*(19+7*sag),catchAt+v*(13+5*sag),throat+v*8,throat-d*23,
                    17,shade,(.32f+.17f*bud)*(.53f+.47f*Cover(catchAt))*tuck,-flow,.17f);
            }
            Roots((.45f+.28f*tension)*Cover(p)*bud);
            int cue=age-clock+3;
            if((uint)cue<3){
                Notice(tip,cue,c,21,.79f,heading);
                Notice(p,cue,Resin,24,.74f,heading);
            }
        }
    }

    static readonly Spectrum Resin=Dye(0x351822,0xE48B29,0xFFF4CF);
    static readonly Spectrum Leaf=Dye(0x0E3432,0x70DE9A,0xF7FFDF);
    static readonly Spectrum Burr=Dye(0x152F28,0xE4C530,0xFFF3CA);
    static Spectrum RootPitch(EchoMode kind,Spectrum usual)
        =>kind switch{EchoMode.Lance=>Resin,EchoMode.Wave=>Leaf,EchoMode.Curl=>Burr,_=>usual};

    static void Samara(Projectile owner,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float a,float flow,float alpha,int age,int spent,Vector2 origin)
    {
        float gust=Sin(flow*4.34f);
        if(kind==EchoMode.Lance){
            float side=d.X<0?-1:1;
            float rise=EaseOutExpo((spent+1)/10f);
            var tooth=p-d*(6+2*rise);
            // The orange heartwood appears only on the real upward shot.
            Plume(p+d*5,tooth+n*4,tooth-d*11+n*(3+gust),tooth-d*(14+10*rise),
                16,Resin,.91f*alpha,-flow);
            if(!Glass.Quiet){
                var rib=tooth+n*side*2;
                TideFX.Infuse(Sigil.Shard,rib,X(12,23+5*rise),a+1.03f+.09f*gust,Resin,
                    alpha*.84f,age,force:.48f,motion:Current.Vein);
            }
            if(spent>=20)return;
            float e=EaseOutExpo((spent+1)/21f);
            float melt=EaseInOutQuint(spent/20f);
            float cover=Room(origin);
            var tip=Ply(Sigil.Mangrove,origin-d*7,X(127,49),X(159,196),
                X(27+26*e,66+23*e),a-PI*.5f+side*e*.33f,side<0,
                Tint(Voices[7],Resin,.46f),.83f*cover,age,.63f,melt);
            var curl=Vector2.Lerp(origin,tip,.69f)+n*side*(5+4*e);
            Rill(curl,a-.72f*side,-side*2.17f,13,23+11*e,.63f,16,Resin,.63f*cover,-flow,melt);
            if(spent is >=0 and <3)
                TideFX.Spray(NoteKey(owner,265),tip,-d*.89f+n*side*3.2f,Sigil.Shard,
                    Resin,5,5.23f,29,9,.27f);
        }else if(kind==EchoMode.Wave){
            // The wave's forward heading is its true oldPos tangent, not
            // its unmodulated launch vector. The folded wing trails that tip.
            float flex=Cos(age*.12f);
            float side=owner.velocity.X>0?1:-1;
            var root=p-d*3+n*(side*2);
            var leaf=Ply(Sigil.Sepal,root,X(102,199),X(207,58),X(17+4*flex,29+3*gust),
                a-PI*.5f+side*(.18f+.3f*flex),side<0,Leaf,alpha*.84f,age,.63f,.04f);
            if(!Glass.Quiet)
                Draft(root,root+n*(8*side),leaf+5*d,leaf,9,Voices[7],alpha*.54f,-flow,.11f);
        }else{
            float hand=owner.ai[2]<0?-1:1;
            TideFX.Infuse(Sigil.Petal,p-d*8+n*(4*hand),X(13,21+4*gust),
                a+1.12f+.33f*gust,kind==EchoMode.Curl?Burr:Voices[7],alpha*.78f,age,
                flipX:hand<0,force:.62f,motion:Current.Vein);
        }
    }
}

