using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

internal sealed partial class AshBearer
{
    void Hammer()
    {
        int launch=FistAt;
        int lockAt=launch-(Chain==0?24:19);
        if(Time<lockAt) {
            float height=Chain switch {0=>161,1=>124,_=>239};
            Approach(Chain==2?182:312,height,Chain>0?37:29);
            if(Time<9)carrier=Chain%2==0?Face:-Face;
        } else if(Time<launch) {
            if(Time==lockAt) {
                Look();
                stream=Course;
                var lead=Estimate(Sailing||Running?launch-lockAt+11:14,730,.78f);
                var goal=lead+UnitVector(lead-C)*47;
                if((goal-C).Length()<127)goal=C+UnitVector(goal-C)*127;
                // Projected fall velocity can put the target below the
                // deck. Search from the feet NOW to the forecasted hit.
                float ground=StormMath.FloorAt(goal.X,Target.Bottom.Y-2,21,
                    Math.Clamp(goal.Y-Target.Bottom.Y+65,110,845));
                if(float.IsFinite(ground))goal.Y=Min(goal.Y,ground-20);
                Commit(goal);
                Aim=UnitVector(Mark-C);
                StormStage.Play("Stormtide/SetIron",C,.78f);
            }
            DriftWith(X(stream.X*.61f,Math.Clamp(stream.Y*.48f,-6,3.1f)),.55f);
            if(Speed.Y>0) {
                float deck=StormMath.FloorAt(C.X+Speed.X,C.Y,0,118);
                if(float.IsFinite(deck))Speed=X(Speed.X,Min(Speed.Y,Max(-8,deck-C.Y-88)));
            }
            Prime(Ease(lockAt,launch-3));
        } else if(Time==launch) {
            Seat=C;
            // The glove has to reach the marked point in both directions,
            // even if the mark is right on the deck. Pull the shoulder up
            // rather than burying the robe in the floor.
            pivot=Mark-Aim*120+X(0,25);
            float y=StormMath.FloorAt(Mark.X,Mark.Y+18,8,93);
            if(float.IsFinite(y))pivot.Y=Min(pivot.Y,y-94);
            else if(Chain==2)pivot.Y=Min(pivot.Y,Mark.Y-56);
            drive=(int)Math.Clamp(Ceiling(Vector2.Distance(Seat,pivot)/(25+Mode*1.6f+Phase*1.24f)),8,24);
            fist=lastFist=Knuckle(carrier);
            hook=fist-Seat;
            StormLimb.Reach(Lord,2,drive,Chain==Extra?1.29f:1.15f);
            // The sustained combustion belongs to the moving gauntlet.
            // Leave only a brief metal spark at the release point.
            StormStage.Hit("Stormtide/CastIron","Stormtide/Stroke",fist,Aim,.51f,.8f);
            Sync();
        }
        if(Time<launch)return;
        int frame=Time-launch;
        if(frame<drive) {
            float f=(frame+1f)/drive;
            float weight=.54f*f+.46f*f*f;
            Speed=Mix(Seat,pivot,weight)-C;
            lastFist=fist;
            fist=C+Speed+Mix(hook,Mark-pivot,Smooth(f*1.42f));
            if(frame+1==drive) {
                float surface=StormMath.FloorAt(fist.X,fist.Y+19,8,17);
                bool grounded=float.IsFinite(surface);
                var point=grounded?X(fist.X,surface-1):fist;
                StormStage.Hit(grounded?"Stormtide/Hearth":"Stormtide/Smite","Stormtide/ImpactIron",
                    point,grounded?Vector2.UnitX:Aim,Chain==Extra?1.12f:.96f,Chain==Extra?4.9f:3.7f);
                // The follow-through has a physical source at the knuckles.
                // Leave the line back through his ribs open.
                bool impact=Chain==Extra;
                {
                    int total=(impact?8+Phase*2:5+Phase)+Mode;
                    for(int i=0;i<total;i++) {
                        float fraction=(i+.5f)/total;
                        if(i==(Chain%2==0?total/3:2*total/3))continue;
                        float turn=Face*(fraction*2-1)*1.52f;
                        var dir=Axis(-PI*.5f+turn);
                        var v=LaunchVelocity(dir*(11.4f+Mode+.83f*(i%2)),stream*.72f);
                        StormRound.Fire(Lord,StormAmmo.Cinder,fist,v,7.4f,113,.95f,.24f);
                    }
                    if((impact || Expert) && !float.IsFinite(StormMath.FloorAt(fist.X,fist.Y,8,impact?68:139))) {
                        int fan=impact?2+Mode/2:2;
                        for(int k=-fan;k<=fan;k++) if(k!=Face) {
                            var jet=Axis(PI*.5f+k*(.94f/fan))*(13+Mode*.72f);
                            StormRound.Fire(Lord,StormAmmo.Wick,fist,LaunchVelocity(jet,stream*.67f),7.2f,92,.99f);
                        }
                    }
                }
                if(Phase==2 && impact) {
                    float floor=StormMath.FloorAt(fist.X,fist.Y+19,5,29);
                    if(float.IsFinite(floor))foreach(int s in new[]{-1,1})
                        StormRound.Fire(Lord,StormAmmo.Oil,X(fist.X,floor-12),X(s*12.6f,0),12,51,1.04f);
                }
            }
        } else {
            int t=frame-drive;
            if(t==0)Speed=X(stream.X*.71f,Min(0,stream.Y*.48f))-Aim*3.9f;
            if(t>=7 && (Distance>450 || Sailing))GlideAt(X(FarSide*266,-154),44,.23f);
            else Brake(.77f);
            bool last=Chain==Extra;
            if(last)Open(1.18f);
            if(t>=(last?31:13)-Phase*2) {
                if(!last) {
                    Chain++;
                    Begin(Strike);
                } else Begin(Form==0?Rain:Reprise());
            }
        }
    }

    int LiftAt=>52-Phase*3-Mode;
    int Waves=>Form==2?3:3+Phase;
    int Period=>42-Phase*4-Mode*2;
    // A low, side-on pitch. Every arc has a fixed time of arrival. Two
    // empty lanes migrate through successive falls. Never replace the
    // gap with a delayed projectile following the player.
    int Counterstroke {
        get {
            int t=Time-LiftAt;
            return t<0 || t>=(Waves-1)*Period+14 ? -1:t%Period;
        }
    }
    void Coals()
    {
        // The pot hand lifts a sheet of coals. Twelve ticks later the
        // empty palm answers across their apex, picking off a flat ascent.
        // Both planes use the same lock, visible before the first pitch.
        if(Counterstroke==12) {
            var source=Fingers(-carrier);
            int rank=(Time-LiftAt)/Period;
            int n=5+Phase+Mode;
            int clear=(rank%2==0?1:n-2);
            var velocity=UnitVector(Mark+X(0,-147-53*(rank%2))+stream*12-source);
            for(int i=0;i<n;i++) {
                if(i==clear)continue;
                var dir=velocity.RotatedBy(Face*(1.69f*i/(n-1)-.845f));
                var speed=dir*(12.9f+Mode*.93f+Phase*.71f);
                StormRound.Fire(Lord,StormAmmo.Wick,source,
                    LaunchVelocity(speed,X(stream.X*.81f,stream.Y*.52f)),7.5f,92,1.01f);
            }
            StormStage.Hit("Stormtide/Bellows","Stormtide/Handful",source,velocity,.88f,1.05f,.61f);
        }
        int k=Math.Clamp((Time-LiftAt+Period-1)/Period,0,Waves-1);
        int beat=LiftAt+k*Period;
        if(Time<beat-18) {
            Approach(304,204,31);
        } else if(Time<=beat) {
            DriftWith(stream*.89f,.6f);
            if(Time==beat-18) {
                Look(21);
                carrier=k%2==0?Face:-Face;
                stream=Course;
                var goal=Estimate(18,457,.62f)+X(0,13);
                if(Abs(V.Y)<.7f)goal=StormMath.Foot(goal,16,58)-X(0,8);
                Commit(goal);
                StormStage.Play("Stormtide/Shovel",C,.66f);
            }
            Prime(Ease(beat-17,beat));
            if(Time==beat) {
                int empty=(k%2==0?-1:1)*Face;
                int columns=(Phase==2?6:5)+Mode/2;
                var pos=Socket(carrier);
                int duration=43-Mode*2-Phase*2;
                const float gravity=.495f;
                for(int lane=-columns;lane<=columns;++lane) {
                    if(lane==empty)continue;
                    var hit=Mark+X(lane*(Phase==0?103:91),0);
                    float t=duration+((lane+4)%3)*2;
                    var v=LaunchVelocity((hit-pos)/t-X(0,gravity*(t+1)*.5f),X(stream.X*.94f,stream.Y*(Expert && k%2==0?.76f:.29f)),33);
                    StormRound.Fire(Lord,StormAmmo.Cinder,pos,v,8.4f,116,.99f,gravity);
                }
                StormStage.Hit("Stormtide/HotAir","Stormtide/Cinders",pos,UnitVector(Mark-pos-X(0,530)),1.07f,1.53f);
                Speed=stream*.89f-Local(4,-.65f);
                Sync();
            }
        } else if(Time>beat+7 && (Sailing || Distance>531))GlideAt(X(FarSide*307,-178),46,.24f);
        else Brake(.90f);
        if(Time>=LiftAt+(Waves-1)*Period+50-Phase*4)Begin(Form==2?Anvil:Furnace);
    }

    int ClapAt=>60-Phase*3-Mode*2;
    int ClapPeriod=>48-Phase*4;
    int Rows=>Form==1?3:3+Phase;
    void Bellows()
    {
        int row=Math.Clamp((Time-ClapAt+ClapPeriod-8)/ClapPeriod,0,Rows-1);
        int beat=ClapAt+row*ClapPeriod;
        if(Time<beat-24) {
            Approach(431,137,34);
        } else {
            // At high speed a reversal can carry the palms out of view.
            // Brake the body but keep the old lock and the shot velocity.
            if(Time<=beat+7 && Distance>553 && Vector2.Dot(D,stream-Course)<0)
                DriftWith(Course+LimitLength(D*.031f,17),.58f);
            else if(Time<=beat+7)DriftWith(stream*.91f,.58f);
            else GlideAt(X(FarSide*318,-153),43,.2f);
            if(Time==beat-24) {
                Look();
                stream=Course;
                Commit(Estimate(30,702,.68f));
                Aim=UnitVector(Mark-C);
                StormStage.Play("Stormtide/Inhale",C,.76f);
            }
            Prime(Gate(beat-24,beat-4,beat,beat+7));
            int u=Time-beat;
            // A high and a low blast, seven ticks apart. The second one
            // follows the locked direction of the first. Both come from
            // his hands, so diving behind the swing is always safe.
            if(u==0 || u==7) {
                int side=(row%2==0?1:-1)*(u==0?1:-1);
                var at=Fingers(side);
                float speed=13.2f+Mode*.86f+Phase*.83f;
                int per=5+Phase+Mode;
                var to=UnitVector(Mark+stream*(u*.81f)-at);
                for(int i=0;i<per;i++) {
                    float curve=(u==0?1:-1)*Face*(.024f+i*(1.22f/per));
                    if(i==(row+Phase)%2+2)continue;
                    var v=LaunchVelocity(to.RotatedBy(curve)*(speed+.67f*(i%2)),X(stream.X*.81f,stream.Y*.53f));
                    StormRound.Fire(Lord,StormAmmo.Wick,at,v,7.5f,103,1.04f);
                }
                StormStage.Hit("Stormtide/Bellows","Stormtide/Handful",at,to,1.06f,1.6f,u==0?.82f:.7f);
                Speed=stream*.84f-to*4;
            }
        }
        if(Time>=ClapAt+(Rows-1)*ClapPeriod+49-Phase*5)Begin(Phase==0?Offering:Reprise());
    }
}
