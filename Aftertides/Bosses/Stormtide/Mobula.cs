using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.ChronorayArt;
namespace Aftertides;

internal sealed partial class SecondHand
{
    // Yaw and the distal end of the tail have different inertia.
    // During a bank we see the open gills, then the opposite shoulder.
    // Keep the actual face used for the next aiming decision independent.
    float yaw,finYaw;
    int Profile=>yaw<0?-1:1;
    float TurnWeight=>1-Smooth(Ratio(.07f,1,Abs(yaw)));
    float Roll=>Tilt*yaw-.17f*TurnWeight*Face;
    float FanAxis=>Roll-PI*.48f*TurnWeight;
    Vector2 Rib(float x,float y)=>C+X(x*yaw,y).RotatedBy(Roll);
    Vector2 Gill(int j)=>Rib(22-6.5f*j,9-.67f*j);
    Vector2 Jaw=>Rib(77,5);
    Vector2 Eye=>Abs(yaw)>.7f?Rib(44,-3):
        C+X((Abs(yaw)<.25f?23:19)*Profile,-5).RotatedBy(Roll);
    float Sail(int side,float f)
    {
        float beat=Gait+side*.38f-f*.89f;
        float drop=.71f+.26f*Sin(beat)+side*bank+.12f*f*Cos(beat);
        float closed=.092f+.061f*f;
        return Math.Clamp(drop*(1-heave)+closed*heave,.064f,1.05f);
    }
    Vector2 Wing(float u,int side)
    {
        // The anterior edge leads. Flexion travels from rib to tip.
        float roll=Sail(side,u);
        roll+=(.84f-roll)*TurnWeight;
        float slip=heave*41+10*Cos(Gait-1.29f*u)+13*side*bank;
        return C+X((-7-u*slip)*yaw,side*(4+u*roll*121+31*TurnWeight)).RotatedBy(FanAxis);
    }
    Vector2 FinTip(int side)=>Wing(.96f,side)+X(-56*yaw,0).RotatedBy(FanAxis);

    // Four intervals from the tail socket to the amber barb, evaluated
    // from a common parameter for animation, aim and projectile release.
    Vector2 Socket=>Rib(-101,4);
    Vector2 Spine(float u)
    {
        float f=u*1.13f;
        float wave=Sin(Gait-2.7f*u)*15;
        float bend=1-Abs(finYaw);
        var along=X(-111*u*(yaw*.31f+finYaw*.69f),
            arch*u+(wave+twitch)*f*f-bend*57*f);
        var root=Socket;
        var free=along.RotatedBy(Roll);
        var align=Aim*111*u+Local(0,-23*Sin(u*PI)*(1-trim));
        return root+Mix(free,align,trim);
    }
    Vector2 StingBase=>Spine(1);
    Vector2 Stinger=>UnitVector(StingBase-Spine(.83f));
    Vector2 Spike=>StingBase+Stinger*29;
    protected override void Advance()
    {
        int t=Time;
        if(yaw==0 && finYaw==0)yaw=finYaw=Face;
        yaw+=Math.Clamp(Face-yaw,-.154f,.154f);
        finYaw+=Math.Clamp(yaw-finYaw,-.12f,.12f);
        bool diving=Alive && Act==Passage;
        bool caught=Alive && Snapped;
        bool arming=Alive && Act==Barb && t<VolleyAt;
        bool frozen=diving && sweep>0 && Time>=LungeAt+sweep && Time<ReturnAt;
        float shut=0,shift=0,lift=0,shock=0;
        float pitch= Math.Clamp(Speed.Y*.016f,-.33f,.34f);
        if(Alive) {
            if(Act==Barb) {
                shut=.62f*Gate(VolleyAt-40,VolleyAt-11,VolleyAt-4,VolleyAt+7);
                shift=.21f*Gate(VolleyAt-27,VolleyAt-8,VolleyAt+3,VolleyAt+16);
                lift=-48*Gate(6,VolleyAt-28,VolleyAt-23,VolleyAt-10);
                if(arming && t>=VolleyAt-24)pitch=-.34f*Aim.Y;
                if(caught) {
                    float stagger=Gate(cut,cut+6,cut+27,cut+58);
                    shock=39*stagger;
                    pitch=.61f*stagger;
                    shift=-.32f*stagger;
                }
            } else if(diving) {
                float poise=Gate(LungeAt-30,LungeAt-17,LungeAt-9,LungeAt+1);
                float run=Gate(LungeAt-12,LungeAt-1,LungeAt+Math.Max(1,sweep)-1,LungeAt+Math.Max(1,sweep)+6);
                float back=sweep==0?0:Gate(ReturnAt-10,ReturnAt-1,ReturnAt+sweep-1,ReturnAt+sweep+7);
                shut=Max(run,back);
                shift=poise*.21f;
                if(t>=LungeAt-19&&(sweep==0||t<ReturnAt+sweep+4))
                    pitch=Atan2(Aim.Y,Max(.01f,Abs(Aim.X)));
                if(frozen)shock=-18*Sin(PI*Ratio(LungeAt+sweep,ReturnAt,t));
            } else if(Act is ShoalStop or SplitSecond) {
                float gather=Gate(12,29,35,48);
                float cut=Gate(CutAt-14,CutAt,CutAt+GlideTicks-2,CutAt+GlideTicks+7);
                shift=.47f*Face*Sin(PI*Ease(18,CutAt))-.31f*Face*cut;
                shut=.45f*gather+(Act==SplitSecond?.98f:.57f)*cut;
                lift=-53*gather+32*cut;
                if(Time>=ReadCut && Time<CutAt+GlideTicks)pitch=Atan2(Aim.Y,Abs(Aim.X));
                if(Time>=SealAt && Time<CutAt)shock=-17*Sin(PI*Ratio(SealAt,CutAt,Time));
            } else if(Act is Wake or Rewind) {
                int launch=PassIndex*PulseGap+RunUp;
                shut=.96f*Gate(launch-10,launch,launch+21,launch+27);
                lift=-38*Gate(launch-23,launch-14,launch-7,launch+2);
                shift=.24f*Sin(Offset*.16f);
                if(Offset is >=18 and <67)pitch=Atan2(Aim.Y,Abs(Aim.X));
            } else if(Act==Shoal) {
                int k=FinTime;
                int beat=k-Time>21 && FinNow>0 ? k-SchoolStep:k;
                int side=beat==k?FinFirst:-FinFirst;
                shift=side*.38f*(Gate(beat-21,beat-6,beat,beat+6)-Gate(beat+1,beat+9,beat+11,beat+20));
                shut=.32f*Gate(beat+12,beat+16,beat+17,beat+21);
                lift=17*shift;
            } else {
                shut=.65f*Gate(Next-19,Next-8,Next+9,Next+16);
                shift=-.25f*Gate(Next+5,Next+15,Next+18,Next+26);
                pitch=Math.Clamp(Atan2(D.Y,Abs(D.X))*.39f,-.51f,.45f);
            }
        }
        bool still=Act is ShoalStop or SplitSecond && Time>=SealAt && Time<CutAt;
        Gait=(Gait+(frozen || still?.017f:.099f)+.0022f*Speed.Length())%Tau;
        heave+=(shut-heave)*(Cutting?.69f:.44f);
        bank+=(shift-bank)*.46f;
        Tilt+=(pitch+.022f*Cos(Gait)*(1-heave)-Tilt)*(Cutting?.77f:.31f);
        arch+=.24f*(Math.Clamp(lift-Speed.Y*.57f,-49,55)-arch);
        twitch+=.18f*(shock+arch*.4f-twitch);
        float shaft=arming?Ease(VolleyAt-23,VolleyAt-7):0;
        trim+=(shaft-trim)*.49f;
        if(!Alive)return;
        if(caught && accent!=Turn && t-cut<8) {
            accent=Turn;
            StormStage.Hit("Stormtide/PointBreak","Stormtide/SnapBarb",point,Aim,1.21f,3.51f);
        }
        if(Cast) {
            int key=Stopped?2:t>=RecallAt?3:1;
            if(playing!=key || tail==null || !tail.IsAlive()) {
                tail?.Stop();
                tail=StormStage.Emit(Stopped?"Stormtide/Flint":"Stormtide/TemperPoint",
                    point,EffectRenderLayer.BehindProjectiles,9,Body.whoAmI);
                playing=key;
            }
            var heading=t>=RestAt?-Aim:Aim;
            tail?.SetPosition(point).SetRotation(heading.ToRotation()).SetScale(Stopped?2.15f:1.2f);
        } else {tail?.Stop();tail=null;playing=0;}
        if(Cutting || Slicing) {
            var u=Retreating?-Aim:Aim;
            wind??=StormStage.Emit("Stormtide/Spindrift",C+Speed,EffectRenderLayer.BehindNPCs,8,Body.whoAmI);
            wind?.SetPosition(C+Speed+u*62).SetRotation(u.ToRotation())
                .SetScale(new Vector3(Math.Clamp(Speed.Length()/33,.73f,1.57f),1,1));
        } else {wind?.Stop();wind=null;}
    }
    void Fan(StormPen p,int side)
    {
        var part=side>0?A.Mantle:A.Lining;
        float start=part.Pivot.Y;
        int rows=part.Cut.Height;
        var shade=side>0?Color.White:Color.Lerp(new Color(189,219,229),Color.White,TurnWeight*.6f);
        // A horizontal section keeps its true span as the wing changes its
        // projected height. Both faces meet behind the gill plate.
        int stride=heave>.79f?21:10;
        for(int row=0;row<rows;row+=stride) {
            int dy=Math.Min(rows-row,stride);
            float u0=(row/(float)rows-start)/(1-start);
            float u1=((row+dy)/(float)rows-start)/(1-start);
            var mid=Wing((u0+u1)*.5f,side);
            float height=Abs((Wing(u1,side)-Wing(u0,side)).RotatedBy(-FanAxis).Y);
            var cut=part.Cut;
            cut.Y+=row;cut.Height=dy;
            var band=new StormPart(cut,X(part.Size.X*(1-.33f*TurnWeight),height+.35f),X(part.Pivot.X,.5f),default);
            p.Part(band,mid,FanAxis+(side<0?PI:0),face:Abs(yaw)<.48f?-side:Profile*side,tint:shade);
        }
    }
    void TailArt(StormPen p)
    {
        var shaft=A.Spine;
        int width=shaft.Cut.Width;
        for(int j=0;j<9;j++) {
            int a=j*width/9,b=(j+1)*width/9;
            var piece=shaft.Cut;
            piece.X+=a;piece.Width=b-a;
            float ax=(float)a/width,bx=(float)b/width;
            var left=Spine(ax);var right=Spine(bx);
            var link=new StormPart(piece,X((right-left).Length()+.81f,shaft.Size.Y),X(.5f,.5f),default);
            p.Part(link,(left+right)*.5f,(right-left).ToRotation(),face:-1);
        }
        float thaw=Cast?0:Snapped?Ease(cut+31,cut+61):1;
        if(thaw>0)p.Part(A.Sting,StingBase,Stinger.ToRotation(),thaw,face:-1);
    }
    protected override void Paint(StormPen p)
    {
        Fan(p,-1);
        TailArt(p);
        float angleWeight=Abs(yaw);
        bool under=angleWeight<=.70f;
        if(under)Fan(p,1);
        var plate=angleWeight<.25f?A.HeadOn:under?A.Quarter:A.Body;
        float span=133+65*angleWeight;
        p.Part(plate,C,Roll,face:Profile,stretch:X(span/plate.Size.X,1));
        if(!under)Fan(p,1);
        if(!Alive)return;
        if(Cast) {
            var dir=Time>=RestAt?-Aim:Aim;
            p.Part(A.Sting,point-dir*28,dir.ToRotation(),1.13f,face:-1,tint:Stopped?Aqua:Color.White);
            if(Stopped) {
                float close=Ease(RecallAt-11,RecallAt-2);
                p.Shine(point,Color.Lerp(Aqua,Gold,close),.69f,43);
                StormCue.DrawIn(p.Batch,point-p.Camera,-Aim,33,Gold,close);
            } else p.Shine(point,Gold,.41f,23);
        }
        if(Act is Wake or Rewind && Charge>0)StormCue.DrawIn(p.Batch,Jaw-p.Camera,Aim,65,Aqua,Charge);
        if(Act==Barb && Time<VolleyAt)StormCue.DrawIn(p.Batch,Spike-p.Camera,Aim,37,Gold,Charge);
        if(Act==Barb && Stopped && Time>=RecallAt-16)
            StormCue.DrawIn(p.Batch,Jaw-p.Camera,UnitVector(Mark-Jaw),33,Aqua,Charge);
        if(Act==Passage && Charge>0) {
            bool reverse=Time>=LungeAt;
            var at=reverse?StingBase:Jaw;
            StormCue.DrawIn(p.Batch,at-p.Camera,reverse?-Aim:Aim,46,reverse?Gold:Aqua,Charge);
        }
        if(Act==Shoal && Charge>0) {
            int side=Time>=FinTime?-FinFirst:FinFirst;
            var at=FinTip(side);
            StormCue.DrawIn(p.Batch,at-p.Camera,UnitVector(Mark-at),33,side==FinFirst?Gold:Aqua,Charge);
        }
        if(Act==Hunt) {
            for(int j=0;j<4;j++) {
                int t=Next+j*3;
                float glint=Gate(t-14,t-5,t-1,t+4);
                p.Shine(Gill(j),Aqua,glint*.84f,20);
            }
            StormCue.DrawIn(p.Batch,Jaw-p.Camera,Aim,29,Gold,Gate(Next+1,Next+12,Next+15,Next+20));
        }
        p.Shine(Eye,Snapped?Aqua:Gold,.21f+.58f*Charge,17);
    }

    protected override void Write(BinaryWriter w)
    {
        w.Write((byte)flight);w.Write((short)cut);w.Write(turns);w.Write((byte)sweep);
        void Put(Vector2 v){w.Write(v.X);w.Write(v.Y);}
        Put(stream);Put(previous);Put(point);Put(anchor);Put(far);Put(from);Put(other);
        w.Write(yaw);w.Write(finYaw);w.Write(heave);w.Write(bank);w.Write(arch);w.Write(trim);w.Write(twitch);
    }
    protected override void Read(BinaryReader r)
    {
        flight=r.ReadByte();cut=r.ReadInt16();turns=r.ReadInt32();sweep=r.ReadByte();
        Vector2 Get()=>new(r.ReadSingle(),r.ReadSingle());
        stream=Get();previous=Get();point=Get();anchor=Get();far=Get();from=Get();other=Get();
        yaw=r.ReadSingle();finYaw=r.ReadSingle();heave=r.ReadSingle();bank=r.ReadSingle();arch=r.ReadSingle();trim=r.ReadSingle();twitch=r.ReadSingle();
    }
}
