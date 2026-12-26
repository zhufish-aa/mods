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
        Luna=new(new(21,20,55),new(99,223,238),new(235,255,255));

    const int ThreadLength=19;
    sealed class WarpLoom
    {
        internal readonly Vector2[] Needle=new Vector2[ThreadLength*4];
        internal Span<Vector2> Row(int n)=>Needle.AsSpan(n*ThreadLength,ThreadLength);
        internal float Step,Pressure,Fade;
        internal Vector2 Cloud;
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
        if(Slot != 72)return base.PreDraw(ref lightColor);
        if(hem==null||Frame<1)return false;
        PrintFish();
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

}
