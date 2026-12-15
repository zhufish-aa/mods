using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    readonly partial struct Rig
    {
        // Heights in the actual 16-cell atlas. Six feet and a heavy low
        // claw share the floor in alternation. Max support is tested AFTER
        // mirroring and posing; the 132px stamp's centre is not its ankle.
        static readonly byte[] SoleSteps={
            50,50,49,55,44, 51,51,48,54,47, 50,52,45,52,49, 48,50,42,48,49,
            44,47,44,46,47, 42,46,48,46,44, 43,49,52,49,42, 46,52,54,53,41,
            50,54,54,55,44, 51,54,52,53,48, 47,51,50,48,49, 44,48,46,46,47,
            42,46,46,46,45, 43,43,46,48,43, 44,45,47,51,41, 48,48,49,54,42
        };
        static void FitBell(NPC npc,bool planted,float scale,float side,
            ref Vector2 pin,ref Vector2 pose,ref float tilt)
        {
            int cel=(int)npc.frameCounter&15;
            float speed=Min(1,Abs(npc.velocity.X)*.115f);
            float toe=0;
            if(planted){
                tilt=.28f*tilt+.038f*Sin(cel*PI/4)*speed;
                pose*=X(1+.038f*speed,1-.064f*speed);
            }else tilt=tilt*.82f+side*Sin(.18f*npc.velocity.Y)*.11f;
            for(int k=0;k<5;k++){
                float x=k switch{0=>-41,1=>-18,2=>-1,3=>24,_=>43};
                toe=Max(toe,side*x*pose.X*Sin(tilt)+SoleSteps[cel*5+k]*pose.Y*Cos(tilt));
            }
            pin.Y+=npc.height*.5f-toe*scale+1;
        }
        void SeaBook()
        {
            switch(id){
                case 0: Clang();break;
                case 1: WindEffigy();break;
                case 2: Kestrel();break;
                case 3: IceFan();break;
                case 4: CalderaMouth();break;
            }
        }

        // CalderaVault has three joints: a hot seam across the broken lip,
        // an upturned pair of horns and the dripping jaw. The jaw must stay
        // fixed in the rock as the surface heaves and the horns spall.
        void CalderaMouth()
        {
            int f=t%648;
            bool steam=f<211, breath=f is >=241 and <389;
            int beatAt;
            float yaw=0;
            Vector2 hinge;
            if(steam){
                var vent=new Vent(t,phase,Main.expertMode);
                if(vent.Delta<0)return;
                beatAt=vent.Delta-vent.Warning+1;
                var head=vent.Tongue(mark,0);
                hinge=head.From;
                yaw=vent.Hand*.23f;
            }
            else if(breath){
                beatAt=f-261;
                hinge=actor.Center-camera;
                var hot=new BellowsPitch(Math.Clamp(f,261,341),phase,Main.expertMode);
                // Follow the breath itself, not the atlas facing. The wide
                // kiln turns sideways as it inhales for the second bank.
                float at0=new BellowsPitch(261,phase,Main.expertMode).Angle;
                float aim=hot.Angle;
                if(f is >261 and <341){
                    var next=new BellowsPitch(Math.Min(341,261+5*(hot.Rank+1)),phase,Main.expertMode);
                    var prev=new BellowsPitch(261+hot.Rank*5,phase,Main.expertMode);
                    aim=MathHelper.Lerp(prev.Angle,next.Angle,(f-261)%5*.2f);
                }
                yaw=PI*.5f+MathHelper.Lerp(at0,aim,EaseOutExpo((beatAt+1)/9f));
            }else if(f is >=490 and <566){
                var run=new FurnaceRun(t,phase,mark);
                beatAt=f-run.Release;
                hinge=run.Start;
                yaw=run.Hand*.037f;
            }else return;
            int note=breath?beatAt-Math.Clamp(beatAt/20,0,4)*20:beatAt;
            int warm=steam?27:breath?20:24;
            int cool=steam?34:breath?44:51;
            int down=beatAt-(breath?80:0);
            if(beatAt< -warm||down>=cool)return;
            float lead=(beatAt+warm+1)/(float)warm;
            float swell=EaseInCubic(lead);
            float flare=EaseOutExpo((note+1)/10f);
            float lift=EaseOutExpo((beatAt+1)/16f);
            float shut=EaseInOutQuint((down-4)/(float)(cool-4));
            float v=.31f*EaseOutExpo(lead)+.39f*swell+.32f*lift;
            float wave=Sin(.142f*beatAt);
            var hotC=Tint(c,Brass,.28f);
            var rim=beatAt<0?Forecast(hotC):hotC;
            float a=(.52f*EaseOutExpo(lead)+.29f*swell+.18f*lift)*o;
            float roll=yaw+.053f*wave+.034f*lift;
            var outflow=U(roll-PI*.5f);
            var side=N(outflow);
            var size=X((steam?337:breath?419:638)*(1+.091f*wave),(steam?281:breath?352:437)+41*flare)*v;
            float dissolve=.23f*(1-swell)+shut;
            TideFX.Stamp(Sigil.SmokePuff,hinge-outflow*33,size*1.24f,roll,c,.92f*a,-beat,dissolve);
            var corner=Ply(Sigil.CalderaVault,hinge,X(128,111),X(174,45),
                size,roll,false,rim,a,t,.74f,dissolve,Current.Fall);
            var drift=(corner-hinge);
            var flank=side*Vector2.Dot(side,drift);
            var bleed=hinge-outflow*size.Y*.51f;
            TideFX.Infuse(Sigil.Fissure,hinge-side*15,
                X(size.X*.73f,size.Y*.25f),roll,Brass,.79f*a,t+17,dissolve,false,.84f,Current.Spill);
            for(int i=-1;i<=1;i+=2){
                var horn=corner+(i-1)*flank;
                var ray=(horn-hinge).SafeNormalize(outflow);
                var wick=horn+ray*(41+31*wave+99*flare);
                var root=hinge+i*flank*.67f;
                Plume(horn,wick,root+outflow*43,root,19+22*swell,rim,.9f*a,beat+i*.42f,shut);
                if(beatAt<0){
                    Notice(horn,beatAt+3,rim,48,a,ray.ToRotation());
                    continue;
                }
                var air=hinge+outflow*(53*flare+31*i)+side*(i*47*flare);
                var halo=X((226+i*41)*flare+92,73+77*flare);
                float fade=EaseInOutQuint((note-3)/18f);
                TideFX.Stamp(Sigil.TornRing,air,halo,roll+.16f*i-.36f*flare,
                    i>0?c:Brass,.88f*a,beat+i*.37f,Max(shut,fade),true);
                Scatter(1639+i,horn,ray*7.14f,Sigil.Shard,c,16,6.1f,31,14,.31f,note);
                Scatter(1643+i,hinge,ray*9.1f,Sigil.SharpSpark,Brass,12,7.4f,22,12,.22f,note-2);
                Shed(1647+i,horn,ray*3+outflow*2.2f,Sigil.SharpSpark,c,4,3.17f,24,11,.12f,8);
            }
            if(beatAt<0)return;
            Peak(hinge,note,Brass,breath?182:213,a,3);
            Shed(1650,bleed,-outflow*2.2f,Sigil.Shard,c,5,2.9f,33,12,.34f,9);
        }

        void WindEffigy()
        {
            int f=t%560;
            int rel=f switch{
                <112=>f-56,
                <179=>f-136,
                <238=>f-214,
                <321=>f-276,
                <391=>f-349,
                <466=>f-449,
                <516=>f-467,
                _=>f-538
            };
            if(rel< -23||rel>39)return;
            bool exchange=f is >=186 and <406;
            float q=EaseInCubic((rel+24)/24f), pre=EaseOutExpo((rel+24)/21f);
            float rise=EaseOutExpo((rel+1)/19f), fall=EaseInOutQuint((rel-6)/33f);
            float veil=Sin(.089f*(rel+14));
            float alpha=(.45f*pre+.23f*q+.31f*rise)*o;
            int answer=exchange&&actor.ModNPC is TideLord voice?voice.Call?.Answer??0:0;
            int turn=new Foreshore(t,phase,Main.expertMode).Sway;
            int n=exchange||f>=406?2:1;
            for(int k=0;k<n;k++){
                int side=k==0?-turn:turn;
                bool freed=answer==side&&f>=235;
                var anchor=A(-.49f,.53f);
                var rig=anchor+X(side*(71+152*rise+31*veil),47+(freed?-127:87)*rise+34*veil);
                var hue=freed?Brass:k==0?c:Tint(c,Brass,.41f);
                if(rel<0)hue=Forecast(hue);
                float sway=side*(.26f*veil-.11f+.39f*rise-.21f*fall);
                if(freed)sway+=side*.77f*rise;
                float breath=.22f*pre+.41f*q+.47f*rise;
                var size=X(209+54*rise,294+77*veil)*breath;
                var knot=Vector2.Lerp(anchor,rig,.46f)+X(12*side,-68-58*rise);
                Plume(rig,rig-X(0,73),knot,anchor,35+8*q,hue,alpha,beat+.1f*k,fall);
                TideFX.Stamp(Sigil.SmokePuff,rig,size*.94f,sway,hue,.93f*alpha,-beat,fall);
                var tassel=Ply(Sigil.Effigy,rig,X(104,127),X(192,203),size,
                    sway,side<0,hue,alpha,t+12*k,1,fall+.16f*(1-q),Current.Fall);
                var head=rig-X(side*3,8*rise);
                TideFX.Stamp(Sigil.TornRing,rig,X(93+162*rise,46+87*q),sway+.18f,
                    Brass,.78f*alpha,wind+.12f*k,fall,true);
                if(rel<0){
                    Notice(head,rel+3,Brass,34,alpha);
                    continue;
                }
                var ray=(tassel-head).SafeNormalize(Vector2.UnitY);
                Peak(head,rel,Brass,117,alpha,3);
                Scatter(1512+k,tassel,ray*4.4f,Sigil.Petal,hue,17,6.5f,33,14,.12f,rel);
                Scatter(1515+k,head,X(side*3.54f,-3.11f),Sigil.SharpSpark,Brass,11,5.44f,27,9,.11f,rel-4);
                Shed(1518+k,tassel,ray*2+N(ray)*1.7f,Sigil.Petal,hue,4,3,29,9,.19f,7);
            }
        }

        void IceFan()
        {
            var phrase=new GlazePhrase(t,phase);
            int f=phrase.T;
            int hand=phrase.Hand;
            int rel=f switch{
                <84=>f-38,<175=>f-129,<247=>f-194,<333=>f-302,
                <415=>f-367,<513=>f-475,<573=>f-540,_=>f-596
            };
            if(rel< -26||rel>41)return;
            bool twin=f is >=95 and <245 or >=441;
            for(int k=0;k<(twin?2:1);k++){
                int side=k==0?hand:-hand;
                int age=rel-k*(f>=441?11:4);
                if(age< -26)continue;
                bool inverted=f is >=245 and <418||k>0;
                var root=A(.76f*side,-.84f+.08f*Sin(cycle+side));
                float charge=EaseInCubic((age+27)/27f);
                float bind=EaseOutExpo((age+27)/23f);
                float lift=EaseOutExpo((age+1)/17f);
                float split=EaseInOutQuint((age-5)/29f);
                float wind=Sin(.093f*(age+12));
                float opacity=(.46f*bind+.27f*charge+.28f*lift)*o;
                float width=(143*bind+82*charge+231*lift);
                float height=(131*bind+68*charge+112*lift);
                float sweep=side*(.64f-.29f*charge+.58f*lift+.37f*split);
                float turn=sweep+(inverted?PI:0)+.12f*wind;
                var pivot=root+X(side*(29+98*lift),32+51*lift);
                var hue=k==0?c:Tint(Brass,c,.23f);
                if(age<0)hue=Forecast(hue);
                var rib=-U(turn+PI*.5f);
                var crown=pivot+rib*(height*.41f);
                TideFX.Stamp(Sigil.SmokePuff,crown,X(width,height)*.86f,turn,
                    hue,.81f*opacity,beat,split);
                var chip=Ply(Sigil.FanShard,pivot,X(128,183),X(161,76),
                    X(width,height*1.24f),turn,side<0,hue,opacity,t+side*5,
                    .73f,.21f*(1-charge)+split,Current.Vein);
                Plume(root,root+X(side*44,-30),pivot-rib*17,pivot,26,hue,opacity,-beat,split);
                TideFX.Stamp(Sigil.Fissure,crown,X(width*.91f,63+110*lift),turn,
                    Brass,.84f*opacity,-beat+.21f*k,split);
                if(age<0){Notice(chip,age+3,Brass,49,opacity);continue;}
                Peak(pivot,age,hue,112,opacity,3);
                Rill(crown,turn+.06f,-2.78f,width*.51f,height*.51f,
                    .76f,45,hue,.89f*opacity,beat*side,split,turn*.31f);
                Scatter(1531+k,chip,rib*7+N(rib)*3*side,Sigil.Shard,Brass,13,8.62f,27,16,.29f,age);
                Scatter(1534+k,crown,rib*9,Sigil.Crazing,hue,12,6.2f,31,22,.34f,age-4);
                Shed(1537+k,chip,rib*3.66f,Sigil.Shard,hue,4,2.56f,21,10,.09f,6);
            }
        }

        void Clang()
        {
            if(actor.ModNPC is not TideLord lord)return;
            var f=new Foreshore(t,phase,Main.expertMode);
            var feet=actor.Bottom-camera;
            if(lord.OnTheRoad){
                float vx=actor.velocity.X;
                float grip=Unit(Abs(vx)/7f);
                var shade=feet-X(0,4);
                TideFX.Stamp(Sigil.SmokePuff,shade,X(135+48*grip,26+8*grip),-.016f,c,.81f*o,-wind,.23f);
                if(grip>.08f){
                    float toe=Sin(cycle*2);
                    float back=vx>0?-1:1;
                    var kick=feet+X(back*(41+12*toe),-7+5*toe);
                    var trail=kick+X(back*(47+71*grip),-18+13*toe);
                    Plume(kick,kick+X(4*back,-17),trail-X(back*14,22*grip),trail,25*grip+9,
                        c,(dash?.92f:.69f)*o,-beat,.29f);
                    Shed(1462,kick,X(back*(1.34f+2.66f*grip),-2.75f),Sigil.Foam,c,
                        dash?8:4,2.25f,20,9,.32f,dash?4:7);
                }
            }
            int age=f.Knock;
            bool slide=f.Bell>=350;
            int rel=slide?f.Bell-394:age-new BellVault(phase).Swing;
            if(rel< -24||rel>31)return;
            if(!slide&&lord.OnTheRoad&&rel>=0)return;
            float load=EaseInCubic((rel+25)/25f);
            float open=EaseOutExpo((rel+1)/13f);
            float drop=EaseInOutQuint((rel-7)/22f);
            float shape=(.16f+.54f*load+.34f*open)*(1-.32f*drop);
            float sweep=Sin((rel+19)*.12f);
            float turn=slide?face*.74f:face*(.37f*sweep+.36f*load-.67f*open);
            var front=slide?A(-.76f,-.13f):A(.22f,-.44f);
            var anchor=front+X(face*(slide?23:57)*sweep,-26*open);
            var dye=rel<0?Forecast(c):Tint(c,Brass,.19f);
            float alpha=(.55f*EaseOutExpo((rel+25)/19f)+.29f*load+.14f*open)*o;
            float size=slide?264:328;
            var cord=anchor-X(0,63*shape);
            TideFX.Stamp(Sigil.SmokePuff,cord,X(331,270)*shape,turn,c,.85f*alpha,-beat,drop);
            var knot=Ply(Sigil.BellTide,anchor,X(128,197),X(128,51),
                X(size*(1+.19f*open),size*(1-.11f*open))*shape,turn,face<0,dye,
                alpha,t,.59f,.17f*(1-load)+drop,Current.Spill);
            var hoop=anchor+(knot-anchor)*.69f;
            TideFX.Stamp(Sigil.TornRing,hoop,X(368+126*open,83+73*load)*shape,
                turn+.07f*sweep,Brass,.81f*alpha,wind,drop,true);
            if(rel>=0){
                Peak(knot,rel,Brass,91,.97f*o,3);
                Scatter(1470,knot,X(2.36f*face,-4.31f),Sigil.SharpSpark,Brass,14,7.11f,27,10,.23f,rel);
                Shed(1473,hoop,X(3.06f*face,-2.7f),Sigil.Foam,c,5,3.12f,19,13,.27f,6);
            }
        }

        // A real wing goes from shoulder to first primary. The return cut
        // is cupped, not a mirrored copy of the downward dive. The tips
        // trail their proper driver rather than orbit the camera.
        void Kestrel()
        {
            var run=new EbbRun(2,t,phase,Main.expertMode,mark);
            int rel=run.T switch{
                <124=>run.T-68,
                <274=>run.T-212,
                <382=>run.T-356,
                <420=>run.T-410,
                _=>run.T-435
            };
            if(rel< -25||rel>33)return;
            bool scoop=run.Leg==1;
            bool closing=run.T>=382;
            float lift=EaseInCubic((rel+26)/26f);
            float open=EaseOutExpo((rel+1)/14f);
            float windup=EaseOutExpo((rel+26)/20f);
            float shed=EaseInOutQuint((rel-7)/25f);
            float fold=EaseInOutQuint((rel-3)/22f);
            for(int k=0;k<2;k++){
                float hand=(k*2-1)*face;
                var wrist=k==0?A(-.595f,-.55f):A(.63f,-.22f);
                var bearing=actor.velocity.SafeNormalize(-Vector2.UnitX*face);
                var root=wrist-bearing*(10+61*fold);
                bool high=hand*run.Sign<0;
                float beatA=Sin(.103f*(rel+11)+k*.57f);
                float rake=closing?(high?.62f:-.32f):scoop?.68f:.34f;
                // The lower primaries uncurl in response to the return beat.
                float turn=hand*(rake+.48f*(1-lift)+.32f*beatA+(scoop?-.59f:.44f)*fold);
                float bow=.32f*windup+.19f*lift+.52f*open;
                float longWing=(high?456:362)*(closing?.79f:1)*bow;
                float depth=(high?292:233)*(1-.42f*fold)*bow;
                var size=X(longWing,depth);
                float alpha=(.58f*windup+.22f*lift+.18f*open)*o;
                var hue=high?c:Tint(c,Brass,.43f);
                if(rel<0)hue=Forecast(hue);
                var ridge=Ply(Sigil.Gyrfalcon,root,X(59,156),X(207,51),size,turn,hand<0,
                    hue,alpha,t+k*7,.92f,.19f*(1-lift)+shed,Current.Vein);
                var flight=ridge-root;
                var axis=flight.SafeNormalize(new Vector2(hand,0));
                var bend=N(axis)*hand*(39+16*beatA)*bow;
                var elbow=root+flight*.36f-bend;
                Plume(ridge,ridge-flight*.23f-bend*.3f,elbow,root,23+19*open,hue,.92f*alpha,
                    beat-.24f*k,shed);
                if(rel<0){
                    Notice(ridge,rel+3,Brass,43,alpha,axis.ToRotation());
                    continue;
                }
                var echo=elbow+flight*.14f;
                var arm=axis.ToRotation();
                TideFX.Stamp(Sigil.TornRing,echo,X(longWing*.93f,depth*.59f),
                    arm+.19f*hand,hue,.87f*alpha,-beat,shed,true);
                Peak(ridge,rel,hue,108,o,3);
                Scatter(1491+k,ridge,axis*7+N(axis)*hand*5,Sigil.Feather,hue,15,8.1f,27,17,.18f,rel);
                Scatter(1495+k,elbow,axis*3-bearing*6,Sigil.SharpSpark,Brass,13,7.3f,25,11,.09f,rel-3);
                Shed(1497+k,ridge,-bearing*6+N(axis)*hand,Sigil.Feather,c,4,4.6f,23,13,.1f,5);
            }
        }
    }
}

