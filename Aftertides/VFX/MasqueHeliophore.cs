using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// A socket, not an additive pile. In the first 200 pixels each of the
// 10–16 beams formerly painted the centre once more. Grade those *vertices*
// into the metal ring, retaining the whole real ray, all plume widths and
// the fire outside the socket. The jewel itself is drawn at full exposure.
internal static partial class TideFX
{
    internal static int Primo=>tick==Main.GameUpdateCount?top:0;
    internal static void Leadlight(int first,Vector2 origin,int kind,bool head)
    {
        if(tick!=Main.GameUpdateCount||first<0||first>=top)return;
        float inner=kind==8?92:kind==13?86:108;
        float limit=inner+(head?138:109);
        float floor=head?.21f:.11f;
        for(int i=first;i<top;i++){
            ref readonly var d=ref entries[i];
            int end=d.head+d.count;
            for(int v=d.head;v<end;v++){
                ref var vertex=ref page[v];
                float x=vertex.Position.X-origin.X,y=vertex.Position.Y-origin.Y;
                float square=x*x+y*y;
                if(square>=limit*limit)continue;
                float a=Unit((Sqrt(square)-inner)/(limit-inner));
                float gain=floor+(1-floor)*a*a*(3-2*a);
                vertex.Color.A=(byte)Round(vertex.Color.A*gain);
            }
        }
    }
}

internal static partial class Surge
{
    static readonly Spectrum DayMetal=Dye(0x4A170D,0xFFAB26,0xFFFAAF);
    static readonly Spectrum WindowMetal=Dye(0x321637,0xF0AC46,0xFFFADA);
    static readonly Spectrum DewMetal=Dye(0x192D42,0xFFC768,0xFFFFDA);
    static readonly Spectrum WickWhite=Dye(0x81390C,0xFFCE59,0xFFFFF1);
    static readonly Spectrum ScarabGlass=Dye(0x31102B,0xDE490D,0xFFE167);
    static readonly Spectrum ChoirGlass=Dye(0x161233,0x2263A4,0xA8FFFF);
    static readonly Spectrum LotusGlass=Dye(0x0A1C35,0x008D92,0xAEFFE6);
    static readonly Spectrum LipGlass=Dye(0x40122B,0xDF4880,0xFFF1CD);
    static Spectrum Cloisonne(int id)=>id switch{8=>ScarabGlass,13=>ChoirGlass,_=>LotusGlass};

    internal static void Heliophore(Projectile owner,MasquePrism cue,int age,
        ReadOnlySpan<Vector2> world,Vector2 camera)
    {
        var metal=cue.Id switch{8=>DayMetal,13=>WindowMetal,_=>DewMetal};
        var relief=cue.Id switch{8=>Sigil.Heliofern,13=>Sigil.RoseFinial,_=>Sigil.StarSepal};
        if(cue.Core){
            HaloCrown(owner,cue,age,owner.Center-camera,metal,relief);
            return;
        }
        if(world.Length!=MasquePrism.Steps+1)return;
        Span<Vector2> arm=stackalloc Vector2[MasquePrism.Steps+1];
        bool visible=false;
        for(int i=0;i<arm.Length;i++){
            arm[i]=world[i]-camera;
            visible|=Near(arm[i],184);
        }
        if(!visible)return;
        var enamel=Cloisonne(cue.Id);
        int firstStroke=TideFX.Primo;
        float warm=cue.Ramp(age),cold=cue.Leave(age);
        float dry=EaseInCubic(cold);
        int release=age-cue.Strike;
        float time=age*.044f+.107f*cue.Rank;
        var quiet=Glass.Quiet;
        float baseWidth=cue.Width(age);
        if(release<0){
            // Twin mouths on the outer faces; the channel between them
            // does not light until the projectile becomes a live hazard.
            float wind=EaseOutExpo((age-cue.Wind+1)/13f);
            float gain=wind*(.56f+.4f*EaseInCubic(warm));
            float radius=baseWidth*.51f+(1-EaseInOutQuint(warm))*27;
            var brass=Forecast(metal);
            Span<Vector2> trace=stackalloc Vector2[MasquePrism.Steps+1];
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<arm.Length;j++){
                    Vector2 move=arm[Math.Min(j+1,arm.Length-1)]-arm[Math.Max(0,j-1)];
                    float wake=Sin(j*.67f-3.4f*time)*8*(1-warm);
                    trace[j]=arm[j]+N(Vector2.Normalize(move))*(side*(radius+wake));
                }
                TideFX.Wisp(trace,11+8*warm,side<0?brass:Forecast(enamel),gain,
                    time*-.81f,.51f*(1-wind),shoulder:.17f);
            }
            // The etched outer stops roll toward the source, one visible
            // bend at a time. At the last count every arm snaps into focus.
            int first=3+(int)(18*(1-EaseInOutQuint(warm)));
            TideFX.Warp(relief,arm.Slice(first,11),157,brass,gain,-time,.26f*(1-warm),
                reversed:true,landscape:true,glint:Fract(time),flex:.22f);
            TideFX.Leadlight(firstStroke,owner.Center-camera,cue.Id,true);
            var mouth=arm[5]-arm[3];
            Notice(arm[4],release+3,metal,107,1,Atan2(mouth.Y,mouth.X));
            return;
        }

        float charge=EaseOutExpo((release+1)/10f);
        float bell=Sin(cue.Progress(age)*PI);
        float bloom=1+.29f*(1-charge)+.073f*bell;
        float strength=1-EaseInOutQuint(cold);
        // The radial hot spine retains its width throughout the danger
        // interval. Dissolution changes both lengthwise erosion and ribs.
        TideFX.Trail(arm,baseWidth*(1.36f+.42f*bloom),enamel,.85f*strength,time,dry,true);
        TideFX.Trail(arm,baseWidth*(1.08f+.26f*bloom),metal,strength,time*1.28f,dry,true);
        TideFX.Trail(arm,baseWidth*.64f,WickWhite,.92f*strength,-time*.93f,dry,true);
        float width=baseWidth*(cue.Id==8?3.35f:cue.Id==13?4.65f:5.16f)*bloom;
        // Carved figures overlap by several sample rows. All material
        // is advected across the same turn used in real collision.
        int row=0;
        for(int i=0;i<arm.Length-4;){
            int count=Math.Min(arm.Length-i,i<17?12:10);
            var panel=arm.Slice(i,count);
            if(Direct(panel[0],panel[^1],167)){
                bool stem=cue.Id==15&&cue.Family==1;
                float urge=Fract(time*.84f-row*.46f);
                float gain=(.83f+.12f*Cos(3.6f*time+row*1.27f))*strength;
                var pigment=row==0?enamel:row%2==1?metal:
                    cue.Id==15&&cue.Family==2?LipGlass:enamel;
                TideFX.Warp(relief,panel,width*(1+.13f*Sin(5.4f*time+row)),pigment,gain,
                    time+.1f*row,dry,reversed:stem,flipX:(row&1)==0,landscape:true,
                    glint:stem?1-urge:urge,flex:.24f);
            }
            if(i+count==arm.Length)break;
            i+=count-3;row++;
        }
        // Auxiliary wake arcs are dissolved first in quiet mode; none
        // of the four physical beam components above is omitted.
        if(!quiet){
            Span<Vector2> spin=stackalloc Vector2[24];
            for(int i=0;i<spin.Length;i++){
                float u=i/(float)(spin.Length-1);
                var n=N(Vector2.Normalize(arm[i+2]-arm[i]));
                float curl=Sin(time*6-i*.59f+cue.Hand)*(.29f+.47f*u);
                float strand=(cue.Rank%2==0?-1:1)*baseWidth*(.63f+curl);
                spin[i]=arm[i+1]+n*strand;
            }
            TideFX.Trail(spin,27,metal,.82f*strength,time*1.41f,dry);
        }
        TideFX.Leadlight(firstStroke,owner.Center-camera,cue.Id,false);
        var burst=arm[4];
        Peak(burst,release,metal,186,.87f);
        if((uint)release<3&&Near(burst,176)){
            var aim=Vector2.Normalize(arm[6]-arm[4]);
            TideFX.Spray(NoteKey(owner,732+release),burst,aim*10,Grain(cue.Id),
                metal,quiet?2:5,6,23,11,.074f);
        }
    }

    static void HaloCrown(Projectile owner,MasquePrism cue,int age,Vector2 at,Spectrum brass,Sigil tongue)
    {
        if(!Near(at,684))return;
        var foil=Cloisonne(cue.Id);
        int hit=age-cue.Strike;
        float now=age;
        float t=cue.Ramp(age);
        float light=EaseInCubic(t);
        float arrival=EaseOutExpo((age+1)/21f);
        float rise=EaseOutBack((hit+1)/14f);
        float kick=Unit(1-EaseOutExpo((hit+1)/14f));
        float melt=cue.Leave(age);
        float dry=EaseInCubic(melt);
        float breath=Sin(now*.19f)*.026f;
        float vigor=(1-EaseInOutQuint(melt))*arrival;
        bool armed=hit>=0;
        float opening=arrival*(.67f+.23f*t+.1f*rise+breath);
        float gauge=cue.Width(age)*opening;
        var coin=cue.Id switch{8=>Sigil.CoronaComb,13=>Sigil.GreatDiapason,_=>Sigil.WaterOpal};
        // Cool stained glass, solar rind or mother-of-pearl remain in
        // the foil even when the common gold-white centre is fully open.
        float wheel=cue.Id switch{
            8=>.118f*Sin(.108f*now)+.063f*rise,
            13=>cue.Hand*(.23f*Sin(now*.061f)+.33f*EaseInOutQuint(t)),
            _=>-.154f*Cos(.071f*now)+.11f*Sin(now*.087f)
        };
        Current op=cue.Id switch{8=>Current.Breaker,13=>Current.Vein,_=>Current.Spill};
        var shade=Tint(foil,brass,.06f);
        float factor=cue.Id switch{8=>2.67f,13=>2.98f,_=>2.46f};
        float diameter=factor*gauge;
        float relief=armed?1f:.74f+.21f*light;
        float strength=relief*vigor;
        var size=X(diameter,diameter*(cue.Id==13?1.10f:.96f));
        TideFX.Infuse(coin,at,size*1.21f,-wheel*.59f,shade,.47f*strength,
            -now*.89f,dry,flipX:true,force:.51f,motion:op);

        // The inner loom is not a circle stamp: individual filaments
        // buckle, pair and flare off the turning master. Each profile has
        // a different breathing point and order of release.
        int branches=cue.Id switch{8=>5,13=>8,_=>7};
        Span<Vector2> curl=stackalloc Vector2[15];
        for(int hand=-1;hand<=1;hand+=2){
            for(int branch=0;branch<branches;branch++){
                float index=Tau*(branch+(hand<0?.49f:0))/branches;
                float motion=Sin(index*2+now*.107f);
                float blend=armed?rise:light;
                float pulse=now*(cue.Id==13?.047f:.105f)*cue.Hand;
                float yaw=cue.Id switch{
                    8=>pulse*.32f*hand+.19f*motion,
                    13=>-.6f*wheel+.06f*Cos(pulse+branch),
                    _=>.26f*Cos(index)*Sin(pulse)+.13f*motion
                };
                var stem=U(index+wheel+yaw);
                var rib=N(stem)*hand;
                // A monotone skeleton along the chord keeps the etched
                // mask intact while the transverse profile unfolds.
                for(int i=0;i<curl.Length;i++){
                    float a=i/14f;
                    float distance=gauge*(.53f+a*(.73f+.42f*blend+.18f*motion));
                    float lip=Sin(PI*a);
                    float flutter=Sin(a*7.23f+now*.116f+branch*1.9f);
                    float turn=cue.Id switch{
                        8=>lip*(.27f+.26f*Cos(now*.09f-1.9f*a)+.14f*flutter),
                        13=>lip*(.19f+.076f*Cos(5*PI*a)+.065f*motion),
                        _=>lip*lip*(.27f+.14f*flutter)+lip*.16f*Sin(now*.12f-2.31f*a)
                    };
                    curl[i]=at+stem*distance+rib*(gauge*turn);
                }
                var tone=hand<0?shade:cue.Id==15?LipGlass:brass;
                TideFX.Warp(tongue,curl,gauge*(cue.Id==13?.95f:1.11f),
                    tone,strength*(hand<0?.74f:.58f),pulse*.17f,dry,
                    reversed:!armed,flipX:hand<0,landscape:true,glint:Fract(now*.039f+branch*.36f),flex:.25f);
                if(!Glass.Quiet)
                    TideFX.Trail(curl,21*opening,hand<0?foil:brass,strength*.36f,pulse*.21f,dry);
            }
        }
        var carving=armed?brass:Forecast(brass);
        TideFX.Infuse(coin,at,size,wheel,carving,strength,now,dry,force:.41f,motion:op);
        var luminous=armed?WickWhite:Forecast(brass);
        // The sun and the lotus already contain spherical highlights in
        // the engraving. A fluid bead grows inside those silhouettes.
        float offset=cue.Id==8?-.043f:cue.Id==15?-.04f:0;
        Vector2 lens=at+X(0,offset*diameter);
        float wake=armed?.91f:.19f+.27f*light;
        TideFX.Stamp(Sigil.SoftGlow,lens,X(gauge,gauge)*(armed?1.76f:1.18f),0,
            brass,vigor*wake,now*.028f,dry);
        TideFX.Infuse(cue.Id==15?Sigil.Stamen:Sigil.TimeEye,lens,X(gauge,gauge)*(1.09f+.17f*rise),
            -wheel*1.8f,luminous,vigor*wake,now*1.5f,dry,force:1.04f,motion:Current.Breaker);
        if(armed){
            float surface=1.06f+.34f*kick+.046f*Cos(.224f*now);
            TideFX.Infuse(Sigil.SoftGlow,lens,X(gauge,gauge)*surface,0,WickWhite,vigor,now,dry,
                force:.37f,motion:Current.Breaker);
            TideFX.Stamp(Sigil.SoftGlow,lens,X(gauge,gauge)*surface,0,WickWhite,vigor,now*.047f,dry);
            TideFX.Stamp(Sigil.SharpSpark,lens,X(diameter*1.37f,gauge*.72f),-.06f+wheel*.4f,
                WickWhite,vigor*(.42f+.39f*kick),now*.073f,dry);
        }
        for(int group=0;group<3;group++){
            int since=age-cue.Q(8+group*2);
            if(since<0){
                Notice(lens,since+3,brass,277,1,-.41f+group*.77f);
                continue;
            }
            if(since>17)continue;
            float start=EaseOutExpo((since+1)/18f);
            float flash=Glass.Flash*(1-EaseInCubic(since/17f));
            float d=(248+516*start)*(group==0?1:.86f);
            TideFX.Infuse(Sigil.TornRing,at,X(d,d*(cue.Id==15?.62f:1)),
                .44f*group+wheel*1.8f,group==1?foil:brass,flash*.94f,now,
                EaseInCubic(since/17f),force:.85f,motion:op);
            Peak(lens,since,WickWhite,group==0?623:464,1);
            if(since>=3)continue;
            TideFX.Spray(NoteKey(owner,810+since+group*23),at,X(0,-3),
                cue.Id==15?Sigil.Petal:Sigil.Shard,brass,Glass.Quiet?7:19,15,34,19,.17f);
        }
    }
}
