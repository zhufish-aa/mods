using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// #27: the actual fish turns; a golden wake does not telegraph an imaginary third stroke.
// All positions below are read-only except the local, stack-backed pigment coordinates.
internal sealed partial class Lead
{
    static readonly Spectrum Verdigris=Key(0x132349,0x3dd2da,0xe9fffb);
    int LeadWingCel()
    {
        if(Age<=25)return Age switch{
            <=3=>2, <=6=>1, <=12=>0, <=14=>1, <=17=>2, <=20=>5, <=23=>4, _=>5
        };
        if(Age<Throw)return Age==26||Age>=Throw-1?2:Route==1?5:Age<Throw-5?1:0;
        if(Age>Settle)return (Age-Settle) switch{<=2=>2,<=4=>5,<=7=>4,<=10=>5,_=>2};
        int t=Age-Throw;
        if(Route==1)return t switch{0=>5,<=4=>3,<=7=>4,<=9=>5,_=>2};
        return t switch{0=>1, <=6=>0, <=9=>1, <=11=>2, <=13=>5, <=15=>4, <=17=>5, _=>2};
    }

    // Keep the newest part of the measured arc and interpolate exactly one last sample.
    // A budget in ticks would give a long, straight bar at peak speed.
    static int TailLength(ReadOnlySpan<Vector2> recent,Span<Vector2> points,Vector2 camera,float limit)
    {
        if(recent.Length<2||limit<.35f)return 0;
        int n=1;
        points[0]=recent[0]-camera;
        for(int i=1;i<recent.Length&&n<points.Length;i++){
            var step=recent[i]-recent[i-1];
            float s=step.Length();
            if(s<.01f)continue;
            if(s>=limit){
                points[n++]=recent[i-1]-camera+step*(limit/s);
                break;
            }
            points[n++]=recent[i]-camera;
            limit-=s;
            if(limit<.01f)break;
        }
        return n;
    }
    void Slipstream(Spectrum pigment)
    {
        if(trail<2)return;
        float lost=Hot?0:EaseInOutQuint(U(dryAge,0,5));
        float fresh=1-lost;
        if(fresh<.01f)return;
        float limit=lastTint!=2?65:Route==1?53:91;
        float pressure=Unit(Vector2.Distance(wake[0],wake[1])/20);
        Span<Vector2> skin=stackalloc Vector2[25];
        int n=TailLength(wake.AsSpan(0,trail),skin,Main.screenPosition,limit*fresh);
        if(n<2)return;
        var cut=skin[..n];
        float span=lastTint!=2?11:Route==1?14:12;
        float power=(lastTint!=2?.56f:.72f)*Force*Sigh*fresh;
        TideFX.Trail(cut,span*(.66f+.34f*pressure)*(.34f+.66f*fresh),pigment,
            power,.109f*Clock,.082f+.77f*lost);
        if(Quiet||n<3||pressure<.21f||lost>.3f)return;
        // This film rides the same ordered points as the dark core. As always, the
        // Surfing helper refuses an inverted chord instead of folding the strip.
        TideFX.Surfing(Sigil.ChoirKeel,cut,span*(1.32f+.58f*pressure),pigment,
            power*.69f,-Clock*1.42f,.094f+.8f*lost,false,heading<0,.79f,.26f,Current.Fall);
    }

    // The art is a mechanical sail. Its rivet is near the lower left; the leading
    // tooth is at the opposite corner. Translate AFTER advection so the rivet
    // cannot skate away from the fish even during a tight turn.
    static Vector2 PinSail(Span<Vector2> rail,Vector2 pivot,Vector2 axis,bool flip,
        float extent,float width,float curve,float tick,float force)
    {
        var up=Normal(axis)*(flip?1:-1);
        for(int i=0;i<rail.Length;i++){
            float p=i/(float)(rail.Length-1);
            rail[i]=axis*((p-.82f)*extent)+up*(Sin(PI*p)*curve*(1.34f-.63f*p));
        }
        Vector2 shift=pivot-TideFX.SurfAnchor(new Vector2(.247f,.708f),rail,width,tick,
            false,flip,force,Current.Vein);
        for(int i=0;i<rail.Length;i++)rail[i]+=shift;
        return TideFX.SurfAnchor(new Vector2(.713f,.209f),rail,width,tick,
            false,flip,force,Current.Vein);
    }
    void BellWash(int cast,Vector2 basePoint,Vector2 sail,Spectrum tint,bool down,float size)
    {
        int dt=Age-cast;
        if((uint)dt>=10)return;
        float press=EaseOutExpo((1+dt)/11f);
        float late=EaseInCubic(U(dt,3,10));
        float arc=(down?1:-1)*sail.X;
        float tilt=sail.ToRotation()+arc*(.68f-.59f*EaseOutBack(press));
        var first=On(basePoint);
        // Roll away from the release point; not attached to the caller's mouth
        // after the attack has departed.
        var center=first-sail*(press*size*.19f)+Y*((down?1:-1)*press*size*.14f);
        float power=Force*(1-late);
        Shade(center,size*(.52f+press*.36f),.45f*size,tint,.44f*power,tilt);
        if(dt<3)Light(dt,first,tint,size*.72f,.61f);
        if(dt!=0)
            TideFX.Infuse(Sigil.Crest,center,new Vector2(size*(.37f+press*.71f),
                size*(.24f+.54f*EaseOutBack(U(dt,0,7)))),tilt,tint,power*.61f,
                -Clock*1.27f,.05f+.9f*late,arc<0,.74f,Current.Breaker);
    }

    void GearPaint(Spectrum iron)
    {
        bool shortCut=Route==1&&Age>=26;
        bool turned=Age>=Throw;
        int hinge=Throw-1;
        bool swapped=Age>=hinge;
        float load=EaseInCubic(U(Age,1,13));
        float brace=EaseInOutQuint(U(Age,25,hinge));
        float unfold=EaseOutBack(U(Age,hinge,Throw+4));
        float lunge=EaseOutExpo(U(Age,13,17))*FoldOut(20,7);
        float returnThrust=EaseOutExpo(U(Age,hinge,Throw+4))*FoldOut(Settle-3,4);
        float openWing=turnLoad();
        float tilt;
        var sail=swapped?-Fin:Fin;
        bool lowered=shortCut&&swapped;
        if(Hot)
            tilt=Atan2((To.Y-From.Y)*sail.X,Max(1,Abs(To.X-From.X)));
        else if(Age<14)
            tilt=-heading*(.17f-.25f*load);
        else if(!swapped)
            tilt=heading*(shortCut?1:-1)*.38f*brace;
        else
            tilt=-sail.X*(Age>=Settle?.17f:shortCut?-.24f:.41f);
        var d=new Vector2(Cos(tilt),Sin(tilt))*sail.X;
        var up=Normal(d)*(lowered?sail.X:-sail.X);
        var root=At-d*5.1f+up*3.4f;
        float narrow=1-foldWidth();
        float beam=(13+openWing*(lowered?24:34))*Max(.32f,narrow);
        float chord=(23+openWing*(lowered?29:43))*Max(.39f,narrow);
        float pitch=Sin(.43f*Clock+.64f);
        float bend=beam*(.14f+.08f*pitch-.093f*returnThrust);
        float weight=(.64f+.21f*openWing)*Sigh*Force;
        var pigment=turned?Verdigris:iron;
        Slipstream(lastTint==2?Verdigris:iron);
        Shade(root,62+18*openWing,33,pigment,.56f*weight,tilt);
        Span<Vector2> rail=stackalloc Vector2[9];
        bool flip=(sail.X<0)!=lowered;
        float tick=Clock*1.16f;
        float force=.69f*Force;
        var tooth=PinSail(rail,root,d,flip,chord,beam,bend,tick,force);
        TideFX.Surfing(Sigil.ChoirGear,rail,beam,pigment,weight,tick,Damp+.18f*(1-openWing),
            false,flip,force,.354f,Current.Vein);
        float squash=-.13f*load*(1-lunge)*(Age<=14?1:0)+.11f*lunge-.34f*(1-narrow)+.12f*returnThrust;
        Body(tilt,squash,sail.X<0,1+.04f*openWing-.15f*(1-narrow));
        if(!Quiet&&Sigh>.75f&&openWing>.16f&&Age%3==1){
            bool alight=Age is 13 or 16||Age==Throw||Age==Throw+1;
            var drift=up*(1.18f+.58f*pitch)-d*(1.32f+.11f*Min(17,q.velocity.Length()));
            TideFX.Spray(Seed^(610+Age),tooth,drift,alight?Sigil.SharpSpark:Sigil.Foam,
                pigment,CuePocket.Loose(tooth,alight?4:2),alight?3.4f:1.9f,9,5,.125f);
        }
        BellWash(14,Axle-Fin*114,Fin,iron,false,49);
        BellWash(Throw,GearTooth,-Fin,Verdigris,shortCut,shortCut?46:67);

        float turnLoad()=>Age<14?.29f+.52f*load:!swapped?.48f+.34f*lunge+.27f*brace:
            (.24f+.36f*unfold+.36f*returnThrust)*FoldOut(Settle,7)+.15f*(1-returnThrust);
        float foldWidth()=>.59f*brace*(1-Unit(unfold));
    }
}
