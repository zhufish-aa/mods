using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// The brass in the score is touchable, not harmful. A missed invitation
// folds away without a false 'broken' flash. Only samples accepted by the
// host can fill a socket, sound a note or cut a gap in the next phrase.
internal static partial class Surge
{
    static readonly Spectrum Invitation=Dye(0x46232D,0xEEAF56,0xFFFFDE);
    static void ShowCall(Vector2 camera,MasqueTime m,DanceCard card)
    {
        int cut=m.Id==13&&card.Won(m.Id)?card.At:
                m.Id==15&&card.Won(m.Id)?Math.Max(card.At,card.Then):m.Seal;
        int age=m.Age,after=age-cut;
        if(after>=30)return;
        float enter=EaseOutExpo((age+1)/13f);
        float fade=EaseInOutQuint((after-2)/27f);
        float air=enter*(1-.43f*fade);
        Vector2 origin=card.Origin-camera;
        if(!Near(origin,1190))return;
        var hue=Tint(Invitation,Voices[m.Id],card.Won(m.Id)?.68f:.08f);
        int key=OriginKey(origin,1843+m.Phase*311+m.Id*17+m.Part);
        float clock=m.Base+age;
        if(m.Id==13)HollowKey(camera,m,card,hue,key,air,fade,clock);
        else if(m.Id==14)RememberSteps(camera,m,card,hue,key,air,fade,clock);
        else PourDew(camera,m,card,hue,key,air,fade,clock);
    }

    static void HollowKey(Vector2 camera,MasqueTime m,DanceCard card,Spectrum c,
        int key,float air,float fade,float clock)
    {
        var gate=card.Aperture-camera;
        int after=card.At<0?-1:m.Age-card.At;
        float breath=Cos(clock*.126f);
        float release=after<0?0:EaseOutBack(after/17f);
        float width=232+51*release;
        float height=122+11*breath-34*release;
        // The 63-texel opening on the 256px key is roughly 88 world
        // pixels wide at the contact plane. Leave the middle unlit.
        TideFX.Stamp(Sigil.SmokePuff,gate,X(width*.9f,height*.78f),0,c,
            .33f*Room(gate,80)*air,clock*.016f,fade);
        TideFX.Infuse(Sigil.DumbKey,gate-X(0,16*release),X(width,height),0,c,air,clock,fade,
            force:.29f,motion:Current.Vein);
        if(after<0){
            // Air rises on the side of the lips. Neither this ornament
            // nor the user's starting position is a required first pad.
            Span<Vector2> path=stackalloc Vector2[12];
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<path.Length;j++){
                    float u=j/11f;
                    path[j]=gate+X(side*(44+6*Sin(PI*u))-
                        card.Side*43*(1-u)*(1-u),86-91*u);
                }
                TideFX.Warp(Sigil.Chanter,path,22,c,.54f*air,-.032f*clock,fade,
                    landscape:true,glint:Fract(clock*.052f),flex:.21f,refuge:HighRefuge,radius:53);
                if(!Glass.Quiet&&(m.Age+side*3+10)%11==2&&m.Age<m.Seal)
                    TideFX.Spray(key+side+m.Age,path[3],X(card.Side*.7f,-3.1f),Sigil.Foam,
                        c,1,.82f,21,5.45f,-.063f);
            }
            return;
        }
        var point=card.First-camera;
        Peak(point,after,c,85,.97f);
        if(after==0)TideFX.Spray(key+448,point,X(0,-3.4f),Sigil.Foam,c,12,4.6f,25,8,-.09f);
        TideFX.Infuse(Sigil.Whistle,point+X(0,-37*release),X(62+15*release,39),
            -PI*.5f,c,.82f*air,clock,fade,motion:Current.Vein);
    }

    static void RememberSteps(Vector2 camera,MasqueTime m,DanceCard card,Spectrum c,
        int key,float air,float fade,float clock)
    {
        // The lesson is an arched skip, not 'stand on this side'. The
        // suggestion is replaced by the two real stamps as they arrive.
        Vector2 p=card.Origin-camera;
        var second=card.At<0?p+X(card.Side*89,-99):card.First-camera;
        int dir=card.At<0||Abs(second.X-p.X)<9?card.Side:Math.Sign(second.X-p.X);
        var last=card.Then<0?p+X(dir*Math.Clamp(2*Abs(second.X-p.X),105,376),0):card.Second-camera;
        bool won=card.Won(14);
        Span<Vector2> curve=stackalloc Vector2[23];
        for(int i=0;i<curve.Length;i++){
            float t=i/22f;
            curve[i]=Vector2.Lerp(p,last,t)+(second-(p+last)*.5f)*(4*t*(1-t));
        }
        float pass=Unit(m.Age/(float)m.Q(12));
        TideFX.Warp(Sigil.RuchedTrain,curve,47,c,.76f*air,.025f*clock,fade,
            flipX:dir<0,landscape:true,glint:pass,flex:.2f,refuge:HighRefuge,radius:63);
        if(card.At>=0){
            int n=card.Then>=0?curve.Length:12;
            TideFX.Trail(curve[..n],10,c,.64f*air,.034f*clock,fade,false,HighRefuge,47);
        }
        for(int j=0;j<3;j++){
            var point=j==0?p:j==1?second:last;
            int stamp=j==0?0:j==1?card.At:card.Then;
            int hit=stamp<0?-1:m.Age-stamp;
            int left=(j==1?m.Q(6):m.Q(12))-m.Age;
            float place=stamp<0?.71f+.25f*EaseInCubic(1-left/17f):.98f;
            float turn=stamp<0?.39f:1-EaseOutExpo(hit/14f);
            float shift=dir*((j-1)*.51f+turn*.81f);
            float size=(stamp<0?66:77)*(1+.22f*turn);
            float heel=j==1?-33:31;
            var knot=point+X(0,heel);
            float cover=Room(knot,49);
            TideFX.Stamp(Sigil.SmokePuff,knot,X(size*1.13f,size),shift,c,
                .74f*place*air*cover,clock*.018f,fade);
            TideFX.Infuse(Sigil.LaceCard,knot,X(size,size*.89f),shift,c,
                place*air*(.45f+.55f*cover),clock+j*17,fade,flipX:dir<0,motion:Current.Fall);
            if(hit<0)continue;
            Peak(knot,hit,c,won&&j==2?93:47,.83f);
            if(hit==0)TideFX.Spray(key+j,knot,X(dir*2.07f,-2.48f),Sigil.Petal,c,
                j==2&&won?12:5,3.27f,21,7,.105f);
        }
        if(!won)return;
        float crest=EaseOutBack((m.Age-card.Then)/18f);
        TideFX.Infuse(Sigil.CourtClasp,last+X(0,19+29*crest),
            X(56+39*crest,52),-.13f*dir,c,.88f*air,clock,fade,flipX:dir<0,motion:Current.Vein);
    }

    static void PourDew(Vector2 camera,MasqueTime m,DanceCard card,Spectrum c,
        int key,float air,float fade,float clock)
    {
        // The paired flower stays outside both measured lanes so a harmless
        // socket and a moving, damaging drop can never share a silhouette.
        float breath=Cos(.142f*clock);
        bool won=card.Won(15);
        float open=won?EaseOutBack((m.Age-Math.Max(card.At,card.Then))/19f):0;
        var flower=card.Origin-camera+X(card.Side*151,-86-17*open);
        float width=164+14*open;
        float height=107+7*breath;
        Span<Vector2> stem=stackalloc Vector2[3]{flower-X(0,height*.5f),flower,flower+X(0,height*.5f)};
        TideFX.Stamp(Sigil.SmokePuff,flower,X(width,height),0,c,.4f*air*Room(flower,65),clock*.03f,fade);
        TideFX.Surfing(Sigil.Binate,stem,width,c,.97f*air,clock,fade,force:.64f,motion:Current.Spill);
        Span<Vector2> vein=stackalloc Vector2[13];
        for(int i=0;i<2;i++){
            int sign=i==0?-1:1,t=i==0?card.At:card.Then;
            var slot=TideFX.SurfAnchor(X(.5f+sign*.102f,.472f),stem,width,clock,force:.64f,motion:Current.Spill);
            if(t<0){
                float pull=EaseInCubic(1-(m.Climax+DanceCard.Lag(m,i==1)-m.Age)/24f);
                if(m.Age<m.Seal&&!Glass.Quiet&&(m.Age+i*4)%10==1)
                    TideFX.Spray(key+i*300+m.Age,slot+X(0,11),X(sign*.3f,-1.7f),
                        Sigil.Foam,c,1,.72f,16,4+2*pull,-.047f);
                continue;
            }
            int n=m.Age-t;
            var start=(i==0?card.First:card.Second)-camera;
            float lift=EaseOutExpo(n/17f);
            for(int j=0;j<vein.Length;j++){
                float u=lift*j/12f;
                vein[j]=Vector2.Lerp(start,slot,u)+X(sign*31*Sin(PI*u),0);
            }
            if(n<22)
                TideFX.Trail(vein,12,Invitation,air*.74f,-clock*.025f,
                    EaseInOutQuint((n-7)/14f),false,HighRefuge,53);
            TideFX.Infuse(Sigil.Updrop,vein[^1],X(39+3*breath,23),-PI*.5f,
                c,air,clock+11*i,fade,force:.68f,motion:Current.Spill);
            Peak(slot,n-4,c,won?72:43,.96f);
            if(n==4)TideFX.Spray(key+713+i,slot,X(sign*1.14f,-1.98f),Sigil.Foam,
                c,won?11:5,3.22f,26,6.97f,-.113f);
        }
    }
}
