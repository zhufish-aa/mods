using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using V=Aftertides.VFXEasing;

namespace Aftertides;

// Paths are authored once, on the simulation clock, in world coordinates.
// Every contact segment is also the backbone of the strip submitted to TideFX.
// Contact can be delayed or wind down while a prior stroke is still evaporating.
public sealed partial class WakeTrace
{
    static readonly Spectrum Sol=new(new(33,17,39),new(255,113,57),new(255,246,188)),
        Luna=new(new(21,20,55),new(99,223,238),new(235,255,255)),
        Silk=new(new(35,14,41),new(253,113,134),new(255,250,203)),
        Chiffon=new(new(18,29,51),new(120,237,232),new(234,255,243)),
        Amber=new(new(23,21,56),new(255,163,61),new(255,255,212)),
        Breaker=new(new(10,25,49),new(73,197,215),new(219,255,255));

    const int ThreadLength=19;
    sealed class WarpLoom
    {
        internal readonly Vector2[] Needle=new Vector2[ThreadLength*4];
        internal Span<Vector2> Row(int n)=>Needle.AsSpan(n*ThreadLength,ThreadLength);
        internal float Step,Pressure,Fade;
        internal Vector2 Cloud,Beam;
        internal int Age;
    }
    WarpLoom hem;
    void StartHem(int age,int rise,float fade)
    {
        hem??=new();
        hem.Age=age;
        hem.Pressure=V.EaseInCubic(age/(float)rise);
        hem.Fade=V.EaseInOutQuint(fade);
    }
    void Lay(Span<Vector2> row,float width,int dye=0)
    {
        if(width<=0)return;
        for(int j=1;j<row.Length;j++){
            float taper=1f-(j-1f)/(row.Length-1);
            Thread(row[j-1],row[j],width*(.39f+.61f*Sqrt(taper)),dye);
        }
    }
    static void Screen(Span<Vector2> dest,ReadOnlySpan<Vector2> row,Vector2 camera)
    {
        for(int i=0;i<row.Length;i++)dest[i]=row[i]-camera;
    }
    int SaltKey=>0x2100000+Projectile.whoAmI*16;
    float Veil=>Opacity*(Projectile.owner==Main.myPlayer?1:.68f)*(Glass.Quiet?.78f:1);
    public override bool PreDraw(ref Color lightColor)
    {
        if(Slot is 10 or 13){
            if(Frame<1)return false;
            if(Slot==10)DrawGale(reprise,Veil);
            else DrawGlaze(Frame<=FlightTicks,Veil);
            return false;
        }
        if(Slot is not (56 or 69 or 72))return base.PreDraw(ref lightColor);
        if(hem==null||Frame<1)return false;
        switch(Slot){
            case 72:PrintFish();break;
            case 56:PrintWaltz();break;
            case 69:PrintLamp();break;
        }
        return false;
    }

    // The far bank is fixed to the cast, not to the bearer. A sidestep
    // between the two notes changes the return chord without moving that bank.
    void Eclipse()
    {
        int t=Frame-13*Verse;
        StartHem(t,3,(t-9f)/5);
        float z=Window(t,2,12);
        float weight=.46f*z+.54f*Ease(z);
        hem.Step=weight;
        var far=anchor+D*(233+63*Ease(Window(reach,158,325)));
        if(!reprise&&Vector2.DistanceSquared(far,Origin)>480*480){Projectile.Kill();return;}
        hem.Cloud=far;
        int count=reprise?2:1;
        float sign=Verse==0?1:-1;
        for(int side=0;side<count;side++){
            Span<Vector2> row=hem.Row(side);
            bool day=reprise?side==Verse:Verse==0;
            for(int i=0;i<ThreadLength;i++){
                float f=i/(ThreadLength-1f);
                if(reprise){
                    float u=Sat(weight-f*.44f);
                    float a=angle+PI*side+turn*sign*(u*2.07f-.89f);
                    float r=19+(1-u)*(128+42*hem.Pressure)+29*Sin(u*PI);
                    row[i]=Origin+Ray(a)*r;
                }else{
                    float u=day?weight*(1-f):1-weight*(1-f);
                    var start=Origin+D*12+N*turn*(1-hem.Pressure)*9;
                    Vector2 normal=Side((far-start).SafeNormalize(D));
                    float bow=turn*sign*(26*Sin(PI*u)+23*Sin(Tau*u)*(1-weight*.38f));
                    row[i]=L(start,far,u)+normal*bow;
                }
            }
            bool live=t>=3&&t<=12;
            Lay(row,live?21:0,day?4:3);
            var head=row[0];
            var axis=(head-row[3]).SafeNormalize(reprise?Ray(angle+side*PI+sign*PI*.5f):D*sign);
            // The barb is sharp across, never a full rectangular fish hitbox.
            float breadth=live?20:0;
            Thread(head-Side(axis)*breadth,head+Side(axis)*breadth,breadth,day?4:3);
            Pin(head,.58f,axis.ToRotation(),day?4:3);
        }
    }
    void PrintFish()
    {
        var cam=Main.screenPosition;
        var bank=hem.Cloud-cam;
        int t=hem.Age,life=Frame;
        float press=hem.Pressure,flow=life*.079f,weight=hem.Step,ink=Veil;
        if(!reprise){
            float swell=V.EaseOutExpo((life-8)/7f);
            float vanish=V.EaseInOutQuint((life-14)/10f);
            if(life>=9){
                float turnOver=V.EaseInOutQuint((life-10f)/9f);
                var peel=Verse==0?Sol:Luna;
                TideFX.Stamp(Sigil.SlashArc,bank,new Vector2(66+34*swell,42+40*swell),
                    angle+turn*(.65f-2.9f*turnOver),peel,ink*.73f*swell,flow,vanish);
                TideFX.Stamp(Sigil.Meridian,bank,new Vector2(39+18*swell,42+14*swell),
                    angle+turnOver,peel,ink*.8f*swell,-flow,vanish);
                if(life is >=11 and <=13)TideFX.Spray(SaltKey+7,bank,-D*2,Sigil.SharpSpark,Sol,9,6,20,13,.05f);
            }
        }
        Span<Vector2> coast=stackalloc Vector2[ThreadLength];
        for(int i=0;i<(reprise?2:1);i++){
            bool day=reprise?i==Verse:Verse==0;
            Spectrum dye=day?Sol:Luna;
            Screen(coast,hem.Row(i),cam);
            Vector2 point=coast[0];
            Vector2 axis=(point-coast[4]).SafeNormalize(reprise?Ray(angle+i*PI+(Verse==0?1:-1)*PI*.5f):day?D:-D);
            float a=axis.ToRotation(),size=.65f+.35f*press+.14f*Sin(weight*PI);
            float gain=ink*(.25f+.75f*press);
            float dust=.65f*hem.Fade;
            TideFX.Trail(coast,21*size,dye,gain*.91f,flow,dust);
            if(!Glass.Quiet){
                for(int j=0;j<ThreadLength;j++){
                    float v=(float)j/(ThreadLength-1);
                    coast[j]+=Side(axis)*(turn*(day?1:-1)*Sin(PI*v)*(8+3*Sin(flow*4+v*Tau)));
                }
                TideFX.Trail(coast,8*size,dye,gain*.64f,-flow*.75f,.13f+dust);
            }
            TideFX.Stamp(day?Sigil.Solfish:Sigil.Lunafish,point-axis*12,
                new Vector2(86,57)*size,a,dye,gain,flow*.6f,dust,flipX:false);
            if(t<=5)TideFX.Flash(point,48,dye,t-3,gain);
            if(t is >=3 and <12)TideFX.Spray(SaltKey+i,point-axis*8,-axis*2.3f,
                day?Sigil.SharpSpark:Sigil.Foam,dye,t<6?6:3,2.6f,15,day?11:8,day?.04f:-.04f);
        }
    }

    // A ruff follows the outer hem; a separate needle along the sleeve
    // connects it back to the hand. Left hand has a partnered mirror only
    // on the invitation. Neither the petals nor their embers grant free hits.
    void Waltz()
    {
        StartHem(Frame,4,(Frame-14)/7f);
        float u=Window(Frame,3,17);
        float pace=.41f*u+.59f*Ease(u);
        float step=beat switch {0=>2.64f,1=>3.35f,_=>Tau};
        if(reprise)step=2.89f;
        hem.Step=pace;
        int count=reprise?2:1;
        for(int arm=0;arm<count;arm++){
            float flip=arm==0?1:-1;
            float x=arm==0?pace:1-pace;
            float yaw=turn*step*(x-(reprise?.49f:beat==2?.345f:.42f));
            float flounce=hem.Pressure;
            float floor=reprise?111:beat==2?139:112;
            float reach0=reprise?65:beat==2?175:beat==0?135:157;
            float axis=angle+PI*arm;
            Span<Vector2> fan=hem.Row(2*arm);
            for(int i=0;i<ThreadLength;i++){
                float j=(float)i/(ThreadLength-1);
                float rad=yaw-flip*turn*Min(pace*step,beat==2?1.15f:.81f)*j;
                float lobe=.5f+.5f*Cos(rad);
                float r=floor+reach0*lobe*lobe*lobe;
                r*=.16f+.84f*flounce;
                fan[i]=Origin+Ray(axis+rad)*r;
            }
            Vector2 tip=fan[0];
            float a=axis+yaw;
            Vector2 shoulder=Origin+Ray(a)*11;
            Vector2 crook=Origin+Ray(a-.57f*turn*flip)*Vector2.Distance(tip,Origin)*.54f;
            Span<Vector2> sleeve=hem.Row(2*arm+1);
            for(int i=0;i<ThreadLength;i++){
                float r=i/(ThreadLength-1f);
                sleeve[i]=L(L(tip,crook,r),L(crook,shoulder,r),r);
            }
            bool live=Frame is >=4 and <=17;
            Lay(fan,live?23:0,arm);
            Lay(sleeve,live?20:0,arm);
            Pin(tip,.63f,a,arm,live?31:0);
        }
    }
    void PrintWaltz()
    {
        float pressure=hem.Pressure,flow=Frame*.055f,step=hem.Step;
        float fade=hem.Fade;
        float ink=Veil*(.32f+.68f*pressure);
        Vector2 cam=Main.screenPosition;
        Span<Vector2> fan=stackalloc Vector2[ThreadLength];
        Span<Vector2> sleeve=stackalloc Vector2[ThreadLength];
        for(int arm=0;arm<(reprise?2:1);arm++){
            Screen(fan,hem.Row(arm*2),cam);Screen(sleeve,hem.Row(arm*2+1),cam);
            bool alternate=(arm!=0)^(beat==2&&!reprise);
            Spectrum dye=alternate?Chiffon:Silk,other=alternate?Silk:Chiffon;
            float handed=turn*(arm==0?1:-1);
            Vector2 tip=fan[0];
            Vector2 axis=(tip+cam-Origin).SafeNormalize(D);
            Vector2 kick=Side(axis)*handed;
            float a=axis.ToRotation(),spin=a+handed*(2.4f*step+.61f*arm);
            float stretch=pressure*(.9f+.20f*Sin(PI*step));
            float s=reprise?.8f:beat==2?1.1f:.96f;
            if(!Glass.Quiet){
                TideFX.Stamp(Sigil.SmokePuff,tip-kick*16,
                    new Vector2(87,47)*s*stretch,a+PI*.5f,dye,.36f*ink,flow,fade);
            }
            TideFX.Trail(sleeve,19+6*stretch,dye,ink*.84f,flow,fade*.61f);
            TideFX.Trail(fan,(27+12*stretch)*s,dye,ink,-flow,fade*.66f);
            if(pressure>.05f){
                // A clasp follows the dancer; a long skirt rolls around the
                // anchor and a separate seam catches light at the hem.
                Vector2 middle=sleeve[8];
                float r=Vector2.Distance(tip,middle);
                TideFX.Stamp(Sigil.Ruffle,L(middle,tip,.34f)-kick*(s*9),
                    new Vector2(r*1.24f,68*s*stretch),a+handed*.91f,dye,
                    ink*.83f,flow+.31f,fade,flipX:handed<0);
                TideFX.Stamp(Sigil.Hibiscus,tip,new Vector2(74,67)*(.14f+stretch)*s,
                    spin,dye,ink,flow,fade*.8f);
                if(!Glass.Quiet){
                    float ripple=V.EaseOutBack((Frame-5f)/10);
                    TideFX.Stamp(Sigil.Hibiscus,tip-kick*(12+9*ripple),
                        new Vector2(58,72)*ripple*s,-.7f*spin,other,ink*.48f,-flow,fade+.11f);
                    for(int j=1;j<=3;j++){
                        int at=3+j*4;
                        Vector2 p=fan[at]+(fan[at]+cam-Origin).SafeNormalize(axis)*(j==2?-16:11);
                        TideFX.Stamp(Sigil.Petal,p,new Vector2(31-j*3,15)*s*stretch,
                            spin+j*.75f,j==2?other:dye,(.79f-j*.10f)*ink,flow,fade);
                    }
                }
            }
            if(Frame<=6)TideFX.Flash(tip,46*s,dye,Frame-4,ink);
            if(Frame>=4&&Frame<19){
                TideFX.Spray(SaltKey+arm,tip,kick*(2+4*Sin(step*PI)),Sigil.Petal,dye,
                    Frame<7?6:3,3.5f,26,10,.11f);
                if(!Glass.Quiet&&Frame<8)TideFX.Spray(SaltKey+4+arm,tip,kick*3,Sigil.SharpSpark,other,5,3,16,11,.09f);
            }
        }
    }

    // Wind the beacon from a hanging spark or build it from the waterline.
    // A moving origin of light and contact at the foot distinguish the sweep
    // from the shallow two-way ripple, including when colour is switched off.
    void Lift()
    {
        int catchAt=reprise?6:4+Math.Clamp((int)Round(reach/52f),5,12);
        int age=Frame-catchAt;
        StartHem(age,reprise?6:4,(Frame-27)/8f);
        hem.Pressure=V.EaseInCubic(Frame/(reprise?6f:4f));
        float p=reprise?Window(age,0,23):Window(age,0,31-catchAt);
        float g=.33f*p+.67f*Ease(p);
        var x=Vector2.UnitX;var y=Vector2.UnitY;
        Span<Vector2> main=hem.Row(0);
        hem.Step=g;
        float width=Frame<=31?1f:0f;
        if(reprise){
            float arc=turn*(.5f-g);
            float theta=.23f*Sin(g*PI*1.7f)*turn;
            var lamp=Focus-y*(169+15*Cos(PI*g))+x*Sin(theta)*91;
            var toe=Focus+x*(470*arc)+y*(106-21*Cos(g*Tau));
            float drop=V.EaseOutExpo((Frame-5)/6f);
            toe=L(lamp,toe,drop);
            for(int i=0;i<ThreadLength;i++){
                float v=(float)i/(ThreadLength-1);
                main[i]=L(toe,lamp,v)+x*(turn*drop*16*Sin(v*PI)*Sin(g*PI));
            }
            hem.Cloud=lamp;hem.Beam=toe;
            if(age>=0)Lay(main,28*width,4);
            float shore=26+33*Sin(p*PI);
            Span<Vector2> mark=hem.Row(1);
            for(int i=0;i<ThreadLength;i++){
                float a=1-2f*i/(ThreadLength-1);
                mark[i]=toe+x*(a*shore)+y*(a*a*7);
            }
            if(age>=1)Lay(mark,16*width,1);
            Pin(toe,.65f,theta,4);
        }else if(age<0){
            float u=Window(Frame,3,catchAt);
            for(int i=0;i<ThreadLength;i++){
                float a=Sat(u-i*2.5f/((catchAt-3)*(ThreadLength-1f)));
                float s=.59f*a+.41f*Ease(a);
                main[i]=L(Origin,Focus,s)-y*(Min(reach*.095f,52)*Sin(s*PI));
            }
            hem.Beam=main[0];hem.Cloud=Origin;
            Lay(main,Frame>=4?20:0,4);
            Pin(main[0],.55f,angle,4);
        }else{
            // The connecting segment on arrival closes the final high-speed
            // step even when the cursor is at maximum range.
            if(age==0){
                float a=1-1.7f/(catchAt-3),s=.59f*a+.41f*Ease(a);
                Thread(L(Origin,Focus,s)-y*(Min(reach*.095f,52)*Sin(s*PI)),Focus,19,4);
            }
            float h=19+108*V.EaseOutExpo(p*1.36f);
            var tip=Focus-y*h;
            hem.Cloud=tip;hem.Beam=Focus;
            for(int i=0;i<ThreadLength;i++)main[i]=L(tip,Focus,i/(ThreadLength-1f));
            Lay(main,19*width,4);
            for(int arm=0;arm<2;arm++){
                Span<Vector2> sea=hem.Row(arm+1);
                float wave=(10+192*g)*(arm==0?-1:1);
                for(int i=0;i<ThreadLength;i++){
                    float a=1f-i/(ThreadLength-1f);
                    sea[i]=Focus+x*(a*wave)-y*((4+12*p)*a*a*(.6f+.4f*Cos(Tau*a)));
                }
                Lay(sea,23*width,1);
            }
            Pin(tip,.62f,0,4);
        }
    }

    void PrintLamp()
    {
        Vector2 cam=Main.screenPosition;
        Vector2 lamp=hem.Cloud-cam,toe=hem.Beam-cam;
        int age=hem.Age;
        float pressure=hem.Pressure,g=hem.Step;
        float flow=Frame*.047f,ink=Veil*(.25f+.75f*pressure);
        float fade=hem.Fade;
        Span<Vector2> line=stackalloc Vector2[ThreadLength];
        Screen(line,hem.Row(0),cam);
        if(reprise){
            float theta=.23f*Sin(g*PI*1.7f)*turn;
            float open=V.EaseOutExpo((age+1)*.18f);
            float draw=ink*(.43f+.57f*open);
            var lift=Vector2.UnitY;
            if(age>=0){
                TideFX.Trail(line,42*open,Amber,draw,-flow*2.9f,fade*.65f,true);
                TideFX.Trail(line,15*open,Amber,draw*.76f,-flow*4,fade*.74f);
                TideFX.Stamp(Sigil.Crest,toe,new Vector2(92,34)*open,theta,Breaker,ink,-flow,fade*.8f,flipX:turn<0);
                Screen(line,hem.Row(1),cam);
                TideFX.Trail(line,17,Breaker,draw,-flow,fade*.74f);
                TideFX.Spray(SaltKey+4,toe,new Vector2(3*turn,-2),Sigil.SharpSpark,Amber,4,4,20,8,.12f);
            }
            TideFX.Stamp(Sigil.Tourmaline,lamp,new Vector2(122,88)*(.56f+.44f*pressure),
                theta,Amber,ink,flow*.5f,fade*.65f);
            if(age<0)for(int i=-1;i<=1;i+=2){
                Vector2 seed=lamp+Vector2.UnitX*(i*56*(1-pressure))-lift*(8+13*pressure);
                TideFX.Stamp(Sigil.SharpSpark,seed,new Vector2(32,8),i*.47f,Amber,ink,flow);
            }
            if(age<=2)TideFX.Flash(lamp,53,Amber,age,ink);
        }else if(age<0){
            TideFX.Trail(line,17,Amber,ink,flow);
            TideFX.Stamp(Sigil.Tourmaline,toe,new Vector2(48,41)*(.33f+.67f*pressure),
                angle+PI*.5f,Amber,ink,flow);
            if(Frame<=6)TideFX.Flash(lamp,49,Amber,Frame-4,ink);
            if(Frame>=4)TideFX.Spray(SaltKey,toe,-D*1.6f,Sigil.SharpSpark,Amber,4,1.8f,13,9,-.06f);
        }else{
            float h=Vector2.Distance(lamp,toe),open=V.EaseOutBack((age+1)/9f);
            float foams=V.EaseOutExpo((age+1)/8f);
            TideFX.Trail(line,16,Amber,.64f*ink,-flow,fade*.6f);
            TideFX.Stamp(Sigil.Farol,(lamp+toe)*.5f-Vector2.UnitY*4,
                new Vector2(109*open,1.1f*h),0,Amber,ink,flow*.3f,fade*.71f);
            TideFX.Stamp(Sigil.SharpSpark,lamp,new Vector2(76,19)*open,.04f*Sin(flow*5),
                Amber,.79f*ink,flow,fade);
            for(int side=0;side<2;side++){
                int dir=side==0?-1:1;
                Screen(line,hem.Row(side+1),cam);
                var roll=line[0];
                TideFX.Trail(line,19*foams,Breaker,ink,flow,fade*.5f);
                TideFX.Stamp(Sigil.Billow,roll+new Vector2(-dir*9,-8)*open,
                    new Vector2(55,43)*open,dir*.22f,Breaker,ink,-flow,fade,flipX:side==0);
                if(age<=19)TideFX.Spray(SaltKey+2+side,roll,new Vector2(dir*(1.3f+g),-2.5f),
                    Sigil.Foam,Breaker,4,3.6f,17,11,.21f);
            }
            if(age<=2)TideFX.Flash(toe,62,Amber,age,ink);
            if(age<=11)TideFX.Spray(SaltKey+4,lamp,-Vector2.UnitY*2.5f,Sigil.SharpSpark,Amber,4,3,24,10,-.11f);
        }
    }
}
