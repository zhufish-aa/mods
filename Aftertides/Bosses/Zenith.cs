using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.SunMark;
using static Aftertides.VFXEasing;

namespace Aftertides;

// A verse has its own meter and is never stretched to make room for an
// extra projectile. Consecutive verses can overlap through the barline.
internal enum SunMark:byte { Northglass, Bearing, Quill, Sail, Crosswind, Westward,
    Watch, Coal, Groundburst, Shoal, Lantern, Shelter, Koi, Scale, Halo, Sunfire, Spindrift }
internal readonly record struct Stanza(int Id,int Stage,int Phrase,int Age,int Beats)
{
    internal static Stanza Read(int id,int phase,int tick){
        int length=id==16?180:168;
        int phrase=Math.Max(0,tick)/length;
        return new(id,phase,phrase,Math.Max(0,tick)%length,length);
    }
    internal int Theme=> (Id,Phrase%5) switch{
        (16,0 or 1)=>0,(16,2 or 3)=>1,(16,_)=>2,
        (_,0 or 3)=>0,(_,1 or 4)=>1,_=>2
    };
    internal int Hit=>Id==16?54:Theme==1?64:36;
    internal int Side=>((Phrase+Stage)&1)==0?1:-1;
    internal int Tail=>Theme==0?0:Theme==1?9:30;
    internal bool Down=>Age==Hit||Id==16&&Theme==0&&Age==90||Id==18&&Theme==2&&Age==108;
}
public abstract partial class TideLord
{
    Vector2 zStart,zAxis,zTarget;
    bool footing;
    int lastLanding=-4096;
    float odometer;
    int GroundAge=>Tick-2-lastLanding;
    internal static bool ZenithBar(int id,int tick,int phase)=>tick>0&&id!=17&&Stanza.Read(id,phase,tick-1).Down;
    void WriteZenith(BinaryWriter w){
        w.WriteVector2(zStart);w.WriteVector2(zAxis);w.WriteVector2(zTarget);
        w.Write(footing);w.Write(lastLanding);w.Write(odometer);
    }
    void ReadZenith(BinaryReader r){
        var a=r.ReadVector2();var b=r.ReadVector2();var c=r.ReadVector2();
        bool d=r.ReadBoolean();int e=r.ReadInt32();float f=r.ReadSingle();
        if(Authority||!float.IsFinite(a.X+a.Y+b.X+b.Y+c.X+c.Y+f)||b.LengthSquared()>4096*4096)return;
        zStart=a;zAxis=b;zTarget=c;footing=d;lastLanding=e;odometer=f;
    }
    void Aria(string name,Vector2 q,float volume){
        if(Main.dedServ)return;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Zenith/"+name){
            Volume=volume,PitchVariance=0,MaxInstances=3
        },q);
    }
    void BeaconNote(SunMark mode,Vector2 from,Vector2 arm,int lane,int lead,int life,float bend=0,float force=.86f){
        if(!Authority)return;
        int hurt=Math.Max(9,(int)(D.Contact*.45f*force*(Main.masterMode?.57f:Expert?.69f:1)));
        int k=Projectile.NewProjectile(NPC.GetSource_FromAI(),from,Vector2.Zero,ModContent.ProjectileType<GreatCircle>(),hurt,1,
            Main.myPlayer,NPC.whoAmI,(int)mode,lane);
        if((uint)k<Main.maxProjectiles&&Main.projectile[k].ModProjectile is GreatCircle strand)
            strand.Prime(Index,Phase,Tick-1+lead,lead,life,from,arm,bend);
    }
    partial void Zenith(){
        var m=Stanza.Read(Index,Phase,Tick-1);
        int a=m.Age;
        SetPiece(a,m.Hit,Index==16?18:22,m.Beats-m.Tail,m.Beats,m.Theme);
        if(a==0){
            zStart=C;
            Mark=P+X(0,Index==16?-86:-71);
            zAxis=U((P-C).ToRotation());
            zTarget=P;
            if(Authority)NPC.netUpdate=true;
        }
        if(Index==16)BrokenNorth(m);
        else TwoHalves(m);
    }
    // Paired bearings read from the same mechanical lens, but slot B is
    // perpendicular to slot A. Warm and cool sectors change hands.
    void BrokenNorth(Stanza m){
        int a=m.Age,s=m.Side,p=m.Stage;
        if(a==0)Aria("Pointer",Mark,.42f);
        if(a==m.Hit)Aria("Azimuth",C,.47f);
        if(m.Theme==0){
            if(a==0){
                Mark+=X(-183*s,-56);
                zAxis=U((P-Mark).ToRotation()+(p==0?.25f:.18f)*s);
                if(Authority)NPC.netUpdate=true;
            }
            var anchor=Mark+X(231*s,-53);
            if(a<36)NPC.velocity=(anchor-C)/Math.Min(9,36-a);
            else{
                float phase=(a-36)*.034f-.24f;
                Move(Mark+X(s*241*Cos(phase),182*Sin(phase)),16,.18f);
            }
            int n=6+(p==2?2:0);
            if(a==0||a==64){
                int q=a==0?1:-1;
                var u=zAxis.RotatedBy(q==1?0:PI/n);
                for(int j=0;j<n;j++){
                    int delay=(a==0?54:43)+(j%3)*9;
                    BeaconNote(SunMark.Northglass,Mark,u.RotatedBy(Tau*j/n),j+q*n,delay,44+p*4,s*q*.39f,1.04f);
                }
            }
            int every=Expert?8:10;
            if(a>=34&&a<154&&(a-34)%every==0){
                int r=(a-34)/every;
                // A pinion per meridian. The whole pair opens and closes
                // around its own rotating ruler, not against its neighbours.
                int feathers=p==0?2:3;
                float azimuth=zAxis.ToRotation()+s*(r<6?.058f*r:.29f-.047f*(r-5));
                for(int j=0;j<n;j++)for(int blade=0;blade<feathers;blade++){
                    float offset=(blade-.5f*(feathers-1))*(.12f+.037f*Sin(.52f*r));
                    var v=U(j*Tau/n+azimuth+offset);
                    BeaconNote(SunMark.Bearing,Mark,v,j*feathers+blade,20,126,s*.077f,.72f);
                }
            }
        }else if(m.Theme==1){
            if(a==0){
                zAxis=To(X(s,s<0?.39f:-.39f));
                Mark=P+Vector2.Clamp(V*10,X(-94,-76),X(94,76));
                zTarget=Mark-zAxis*638;
                BeaconNote(SunMark.Sail,Mark,zAxis,s,54,29,s,1.1f);
                if(Authority)NPC.netUpdate=true;
            }
            if(a<36)NPC.velocity=(zTarget-C)/Math.Min(7,36-a);
            else if(a<54)NPC.velocity=Vector2.Zero;
            else if(a<83){
                NPC.velocity=Mark+zAxis*(1276*(a-53)/29f-638)-C;
                Run();
            }else Move(Mark+X(235*s,-208),20,.18f);
            if(a>=48&&a<=142&&(a-48)%18==0){
                int wave=(a-48)/18;
                int cols=8+p;
                for(int j=-cols;j<=cols;j++){
                    // Leave the same eye in both banks while the diagonals turn.
                    float y=61*j+(j<0?-43:43)+58*Sin(.66f*wave+.33f*s);
                    int dir=((j+wave)&1)==0?1:-1;
                    var q=Mark+X(-dir*824,y);
                    BeaconNote(SunMark.Crosswind,q,X(dir,0),j,16+(j+cols)%4*3,147,(wave&1)==0?1:-1,.8f);
                }
            }
            if(a>=54&&a<83&&(a-54)%3==0){
                var along=X(-zAxis.Y,zAxis.X);
                for(int side=-1;side<=1;side+=2)
                    BeaconNote(SunMark.Quill,C,along*side,side,22,109,side*.11f);
            }
        }else{
            var q=Mark+X(318*Cos(a*.035f)*s,-94+139*Sin(a*.035f));
            Move(q,20,.175f);
            int every=Expert?7:9;
            if(a>=34&&a<150&&(a-34)%every==0){
                int t=(a-34)/every;
                for(int dir=-1;dir<=1;dir+=2){
                    var pole=Mark+X(469*dir,134*Sin(t*.29f)*s);
                    int n=6+p;
                    for(int i=0;i<n;i++){
                        float k=(i+.5f)/n-.5f;
                        float wing=k*2.39f+(k<0?-.16f:.16f);
                        var d=U(PI*(dir>0?1:0)+dir*(wing+.12f*s*Sin(t*.47f)));
                        BeaconNote(SunMark.Westward,pole,d,dir,20+(dir>0?12:0),128,dir*.071f,.82f);
                    }
                }
            }
        }
    }
    void TwoHalves(Stanza m){
        int a=m.Age,s=m.Side,p=m.Stage;
        if(m.Theme==0){
            float q=Tau*(a/168f+.104f);
            Move(Mark+X(351*s*Cos(q),183*Sin(q*2)-54),22,.28f);
            if(a==0)Aria("Swell",Mark,.48f);
            if(a is 0 or 72){
                for(int j=-1;j<=1;j+=2)
                    BeaconNote(SunMark.Koi,Mark,X(j,0),j,36,95,s*(a==0?1:-1),1.12f);
            }
            if(a is >=29 and <162&&(a-29)%7==0){
                int stamp=a+7-36;
                if(stamp>=72)stamp-=72;
                for(int h=-1;h<=1;h+=2){
                    int d=a>=101?-s:s;
                    var knot=Mark+GreatCircle.Race(stamp,h,d);
                    // Opposite fins share the same envelope, the spine of
                    // the departing fish remaining hollow at its centre.
                    for(int i=-3;i<=3;i++){
                        if(i==0)continue;
                        var v=U((h>0?PI:0)+h*(i*.277f+.091f*Sign(i)+s*.117f*Sin(stamp*.066f)));
                        BeaconNote(SunMark.Scale,knot,v,h,7,125,h*.081f,.78f);
                    }
                }
            }
        }else if(m.Theme==1){
            if(a==0){
                Mark=P+X(-102*s,-132);zAxis=U(-PI*.56f+.17f*s);if(Authority)NPC.netUpdate=true;
            }
            var sweep=EaseInOutQuint(a/64f);
            if(a<64)NPC.velocity=(Vector2.Lerp(zStart,Mark,sweep)-C);
            else{
                float r=EaseOutExpo((a-64)/64f),theta=(a-64)*.056f;
                Move(Mark+X(286*s*Cos(theta)*r,164*Sin(theta)*r),25,.24f);
            }
            if(a==28)Aria("Swell",Mark,.48f);
            if(a==64)Aria("Union",Mark,.52f);
            if(a==28){
                int n=6+p;
                for(int j=0;j<n;j++)
                    BeaconNote(SunMark.Halo,Mark,zAxis.RotatedBy(j*Tau/n),j,36+6*(j%3),53+p*4,s*.58f,1.08f);
            }
            int every=Expert?7:9;
            if(a>=46&&a<151&&(a-46)%every==0){
                int r=(a-46)/every;
                // The corona belongs to the arms of the same sun.
                // Three quanta per arm, with a shared inter-ray window.
                int teeth=6+p;
                for(int j=0;j<teeth;j++)for(int tooth=-1;tooth<=1;tooth++){
                    float theta=zAxis.ToRotation()+j*Tau/teeth+.58f*s*EaseOutExpo(r/10f)+tooth*.125f;
                    BeaconNote(SunMark.Sunfire,Mark,U(theta),3*j+tooth,18,121,.062f*s,.75f);
                }
            }
        }else{
            float b=a*.026f;
            Move(Mark+X(231*s*Sin(2*b),-144*Cos(b)),19,.15f);
            if(a==0)Aria("Swell",Mark,.48f);
            if(a==36)Aria("Union",Mark,.52f);
            int every=Expert?6:8;
            if(a>=18&&a<=143&&(a-18)%every==0){
                int j=(a-18)/every;
                for(int k=-1;k<=1;k+=2){
                    // One nested spiral (two inks), not two wheels of
                    // independent homing shards. Each pair has a wide lee.
                    int n=8+p;
                    for(int i=0;i<n;i++){
                        float theta=i*Tau/n+s*(.105f*j)+k*.064f;
                        var d=U(theta);
                        BeaconNote(SunMark.Spindrift,Mark+d*43,d,k,18,120,-s*.071f,.8f);
                    }
                }
            }
        }
    }
}
