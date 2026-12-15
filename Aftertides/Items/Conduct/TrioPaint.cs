using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    void BellPaint(){
        float loading=EaseInCubic(U(Age,0,10)),kick=EaseOutBack(U(Age,10,15));
        bool turning=Age>=24;
        float second=EaseInCubic(U(Age,24,34));
        float hook=Route==1?EaseOutBack(U(Age,signal-1,signal+4)):0;
        float pull=turning?second:loading;
        float snap=turning?EaseOutExpo(U(Age,34,40)):kick;
        int hand=turning?-side:side;
        var root=At+new Vector2(-hand*(12+5*pull),-14-7*hook);
        float swing=hand*(.45f*pull-.97f*snap+.47f*Sin((Age-8)*.44f)*snap);
        float w=28+12*pull+4*snap;
        var hue=turning?SeaGlass:Brass;
        var back=turning?Brass:SeaGlass;
        Shade(root,52+9*pull,52,hue,.60f*Sigh,swing);
        Body(Math.Clamp(q.velocity.X*.012f,-.37f,.37f)-.07f*hook*side,
            .13f*pull-.16f*snap,hand<0);
        // The brass hangs from a real pivot. The clapper carries a different phase
        // than the bell; the upward pickup inverts it before the return swing.
        var down=new Vector2(-Sin(swing),Cos(swing));
        var hub=root+down*5;
        TideFX.Infuse(Sigil.ChoirBell,hub,new Vector2(w,w*1.1f),swing,hue,
            (.54f+.41f*pull)*Sigh*Force,Clock,Damp,hand<0,.12f,Current.Vein);
        var tongue=hub+down*(.32f*w)+new Vector2((float)hand*Sin(Age*.54f)*4,-hook*11);
        TideFX.Infuse(Sigil.Foam,tongue,new Vector2(12,9),swing*.9f,back,.64f*Sigh,Clock,Damp,
            false,.65f,Current.Spill);
        if(Age is 9 or 10 or 33 or 34){
            Light(0,tongue,hue,27,.59f);
            Scatter(331+hand,tongue,new Vector2(hand*1.25f,-1.5f),Sigil.SharpSpark,hue,3,1.8f);
        }
        if(Route==1&&Age-signal<3)Light(Age-signal,root-Y*14,SeaGlass,29,.77f);
        var start=BellSeat-X*112-Main.screenPosition;
        var far=BellFar-Main.screenPosition;
        int k=Age<29?Age-11:Age-35;
        var heel=Age<29?start:far;
        if(k is >=0 and <12){
            float u=Unit(k/11f),thrust=EaseOutExpo(u);
            Light(k,heel,hue,61);
            TideFX.Infuse(Sigil.Crest,heel+new Vector2(-hand*12,7),new Vector2(29+52*thrust,28+31*thrust),
                -.18f*hand-.26f*u,hue,Force*.7f*(1-u*u),Clock*1.3f,u*u,hand<0,1,Current.Spill);
            if(!Quiet)TideFX.Infuse(Sigil.TornRing,heel,new Vector2(31+78*thrust,16+36*thrust),hand*(.4f-.9f*u),back,
                .65f*(1-u*u),-Clock,u*u,false,1,Current.Breaker);
            if(k==0)Scatter(158+hand,heel,new Vector2(-hand*2f,-2.3f),Sigil.Shard,back);
        }
    }
    void RoofPaint(){
        var floor=Eaves-Main.screenPosition;
        var cloud=Cloud-Main.screenPosition;
        float gather=EaseInCubic(U(Age,0,16)),fall=U(Age,16,23);
        float after=U(Age,23,40);
        float collapse=EaseOutExpo(after);
        float burst=U(Age,32,50);
        var niche=Mix(cloud,floor,fall*fall*(2-fall));
        float fade=1-EaseInOutQuint(U(Age,32,51));
        float amp=(.25f+.71f*EaseOutExpo(U(Age,0,19)))*fade*Force;
        float glide=gather*(1-fall);
        Shade(floor,133,45,Cobalt,amp*.63f);
        Shade(niche,165,86,Clay,.78f*amp);
        Body(Math.Clamp(q.velocity.X*.021f,-.31f,.31f),
            .19f*Sin(PI*U(Age,22,29))-.10f*Sin(PI*fall),q.velocity.X<0);
        // Roof tiles keep their weight. The three pendants are the only place where
        // the rain begins; streams lean and detach rather than stretching the bricks.
        var ledge=niche-Y*(30-23*collapse);
        float yaw=.109f*Sin(Age*.21f)*glide;
        float roofSpan=135+28*glide+21*collapse;
        TideFX.Infuse(Sigil.ChoirRoof,ledge,new Vector2(roofSpan,roofSpan*.45f*(1-.48f*collapse)),yaw,Clay,
            .9f*amp,Clock,.04f+.8f*(1-fade),false,.13f,Current.Vein);
        if(Age<21){
            for(int i=-1;i<=1;i++){
                if(i!=0&&Quiet)continue;
                float f=.5f+.5f*Sin(3.8f*i+Clock*.32f);
                var socket=ledge+new Vector2(i*roofSpan*.3f,roofSpan*(i==0?.19f:.14f)).RotatedBy(yaw);
                var toe=socket+new Vector2(8*Sin(Age*.32f+i),Min(Max(11,floor.Y-socket.Y),11+glide*(62+42*f)));
                if(i==0)toe.Y-=13;
                Feather(socket,toe,16+8*f,3*Sin(Age*.23f),3,Cobalt,amp*.7f,Clock+3*i,Current.Fall,i<0,.056f);
                if(Age%6==3&&glide>.15f)Scatter(1131+i,toe,Y*2.7f,Sigil.Foam,Cobalt,2,1.2f,.14f);
            }
            Light(Age-14,ledge,Clay,65,.68f);
            if(Age==15)Scatter(1060,niche,-Y*2.5f,Sigil.Foam,Cobalt);
        }
        if(Age>=23&&Age<39){
            Light(Age-23,floor,Clay,116);
            float cut=after*after;
            TideFX.Infuse(Sigil.TornRing,floor,new Vector2(65+128*collapse,32+51*collapse),-.19f+.44f*after,Cobalt,
                (1-cut)*Force,Clock,cut,false,1,Current.Breaker);
            if(Age==23){
                Scatter(903,floor,-Y*2.85f,Sigil.Shard,Clay,11,5.3f,.25f);
                Scatter(904,floor,-Y*4.1f,Sigil.Foam,Cobalt,9,6.9f,.16f);
            }
        }
        if(Age>=31){
            float lean=U(Age,31,33);
            float mist=EaseInOutQuint(U(Age,50,58));
            var toe=Age<33?floor:At;
            var n=Route==0?-Y:(Keel(Min(1,burst+.06f))-Keel(Max(0,burst-.06f))).SafeNormalize(X);
            if(Route!=0&&Age<=48){
                float bend=Math.Clamp((pick.Y-stand.Y)/156,-1,1);
                var curl=toe+n*12-Y*(6+9*lean);
                float tension=EaseOutExpo(U(Age,30,36))*FoldOut(41,8);
                Shade(curl,92,39,Cobalt,.53f*tension,n.ToRotation());
                if(!Quiet){
                    var froth=SweepInk(Sigil.Billow,toe-n*42,curl,57,(17+13*bend)*Route,
                        1.18f,Flood,.54f*tension,Current.Breaker,Route<0);
                    if(Hot)Glitter(822,froth,-n*1.4f-Y*2,Sigil.Foam,Flood,1.8f);
                }
            }
            var wave=toe+n*(15*lean);
            var shore=toe-n*(22+86*Sin(PI*burst));
            var lip=Feather(shore,wave,Route==0?73:66,-18*Sin(burst*PI),21,Cobalt,
                Force*.78f*(1-mist),Route==0?-Clock:Clock,Route==0?Current.Fall:Current.Breaker,Route<0,.04f+.79f*mist);
            TideFX.Infuse(Sigil.Billow,toe,new Vector2(83+15*lean,47+21*lean),n.ToRotation()+PI*.5f,
                Cobalt,.68f*(1-mist)*Force,-Clock*.89f,.04f+.79f*mist,Route<0,.97f,Current.Breaker);
            Light(Age-33,floor,Cobalt,74);
            if(Hot&&Age%4==1)Scatter(827,lip,n*2-Y*1.7f,Sigil.Foam,Cobalt,6,3.6f,.15f);
        }
    }
    void HeartPaint(){
        var near=Gate-Main.screenPosition;
        var far=Far-Main.screenPosition;
        int t=Age-Second;
        float inhaled=EaseInCubic(U(Age,0,12))*(1-EaseOutExpo(U(Age,12,19)));
        float held=EaseInOutQuint(U(Age,26,34))*(1-EaseOutExpo(U(Age,Second,Second+6)));
        float squeeze=.18f*inhaled+.27f*held-.12f*Sin(U(t,0,17)*PI);
        float open=EaseOutBack(U(t,0,8));
        var hue=t<=0?Pulse:Flood;
        var shade=t<=0?Flood:Pulse;
        var direction=(To-From).SafeNormalize(t<=0?Ray:-Ray);
        float breath=Sin(.39f*Clock);
        Shade(At,110,87,hue,.67f*Sigh);
        Body(Math.Clamp(q.velocity.X*.017f,-.38f,.38f),squeeze,direction.X<0,.96f+.04f*breath);
        // Leave a thin, dark seam in the previous stroke. It is the exact route of the
        // automatic return and disappears if the player chooses a fresh direction.
        if(Age>12&&Age<=Second+18){
            float seamAmount=Route==1?1-EaseInOutQuint(U(Age,signal,signal+5)):1-EaseInOutQuint(U(t,9,18));
            Span<Vector2> seam=stackalloc Vector2[25];
            int count=0;
            float advance=Glide(U(Age,12,30));
            float back=1-Glide(U(t,0,17));
            float range=Min(advance,back);
            for(int k=0;k<seam.Length;k++){
                float u=range*(1-k/24f);
                seam[count++]=Artery(u)-Main.screenPosition;
            }
            if(range>.02f)TideFX.Trail(seam,14.5f,Pulse,.42f*seamAmount*Force,-Clock*.11f,.19f+.51f*(1-seamAmount));
            if(Route==1&&Age>=signal&&Age<Second+8){
                float latch=EaseOutExpo(U(Age,Second-2,Second+2));
                var mark=(feature==2?Mix(root,pick,latch):pick)-Main.screenPosition;
                float blink=EaseInCubic(U(t,2,8));
                float pinch=EaseInOutQuint(U(Age,signal,Second));
                if(feature!=0){
                    var wake=mark+new Vector2(-side*(21-9*pinch),9*breath);
                    Shade(mark,60,40,Flood,.62f*(1-blink));
                    Motif(Sigil.ChoirHeart,wake,23+7*pinch,34-8*pinch,-side*(.48f-.28f*pinch),Pulse,
                        .69f*(1-blink),side>0,Current.Vein,.53f,-1.2f,blink);
                }
                float flick=EaseOutExpo(U(Age,signal,Second+2));
                TideFX.Infuse(Sigil.ChoirHeart,mark,new Vector2(39+22*flick,44+11*breath),.20f*side,Flood,
                    (.84f-.53f*EaseInCubic(U(t,0,7)))*Force,Clock,blink,side<0,.87f,Current.Vein);
            }
        }
        if(Age<=Second+12){
            float film=1-EaseInCubic(U(t,0,12));
            float size=46+12*breath+27*held-17*inhaled;
            var pulse=held>.05f?far:At;
            if(Age>=30)pulse=far;
            else if(Age>12)pulse=At;
            var vessel=pulse-Y*(34+7*breath);
            Shade(vessel,size*1.25f,size*1.3f,hue,.74f*film);
            TideFX.Infuse(Sigil.ChoirHeart,vessel,new Vector2(size*(1+.19f*open),size*(1-.24f*held)),.14f*breath,
                hue,.91f*film*Force,Clock,.05f+.69f*(1-film),false,.78f,Current.Vein);
            for(int i=-1;i<=1;i+=2){
                float phase=Sin(Clock*.26f+1.3f*i);
                var root=vessel+new Vector2(i*size*.18f,1);
                var tip=root+new Vector2(i*(39+10*phase+29*open+18*held),-17-24*phase-15*open);
                var spark=Feather(root,tip,36+13*held,phase*11,17,shade,film*.69f*Force,Clock*1.16f+5*i,Current.Spill,
                    i<0,.063f+.8f*(1-film));
                if((Age+2*i)%9==2&&!Quiet)Scatter(518+i,spark,(tip-root).SafeNormalize(-Y)*1.45f,Sigil.Foam,shade,2,3);
            }
        }
        if(Age is >=10 and <=12 || t is >=-2 and <=0){
            var root=t<=-3?near:far;
            Light(t<=-3?Age-10:t+2,root,hue,46,.69f);
            if(Age==10||t==-2)Scatter(2981+Age,root,-direction*2.4f,Sigil.SharpSpark,shade,5,3.8f);
        }
        if(Age is >=13 and <24 || t is >=1 and <=12){
            int k=t>0?t-1:Age-13;
            var root=t>0?far:near;
            Light(k,root,hue,94);
            float rate=EaseOutExpo(k*.1f),fold=EaseInCubic(k*.088f);
            TideFX.Infuse(Sigil.TornRing,root,new Vector2(56+97*rate,36+63*rate),direction.ToRotation()-.46f*rate,
                shade,.79f*(1-fold)*Force,Clock,fold,false,.89f,Current.Breaker);
            if(k==0)Scatter(1571+Age,root,-direction*3.4f,Sigil.SharpSpark,hue,11,7.2f);
        }
    }
}
