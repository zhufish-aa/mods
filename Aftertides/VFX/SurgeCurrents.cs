using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // The same physical sheet rises under a bell or turns against a moving
    // prow. The curl touches the foam socket in source space; any change to
    // the swell tugs the particles with it rather than leaving a static nozzle.
    static Vector2 SaltLip(Vector2 centre,Vector2 size,float angle,bool mirror,Spectrum tint,
        float gain,float clock,float force,float melt)
    {
        if(gain<.006f||melt>=1||!Near(centre,Max(size.X,size.Y)+84))return centre;
        var x=U(angle);
        var y=N(x);
        Span<Vector2> spine=stackalloc Vector2[7];
        float tilt=Sin(clock*.182f)*.042f;
        float flex=(mirror?-1:1)*Min(size.Y*.36f,size.X*.18f)*force;
        for(int i=0;i<spine.Length;i++){
            float u=i/6f;
            float lean=Sin(u*PI)*(.52f+.4f*Sin(u*3.1f-clock*.211f))+tilt*(1-u);
            spine[i]=centre+y*((u-.5f)*size.Y)+x*(lean*flex);
        }
        TideFX.Surfing(Sigil.Crest,spine,size.X,tint,gain,clock,melt,flipX:mirror,force:force);
        return TideFX.SurfAnchor(X(.4336f,.297f),spine,size.X,clock,flipX:mirror,force:force);
    }

    readonly partial struct Channel
    {
        // Fret is measured against the composer's locked chord, never camera
        // position, projectile allocation order, or the player's current X.
        // The absences are real rests; no new column can be added here.
        // Sounding rank: one valve is physically tied to each real beam. A
        // contrabass throat rises from the sea. A treble pipe descends from
        // the fixed emitter. Missing notes never have a case or a mouth.
        void RankShell(int live,float gain,float loss)
        {
            int note=Mod(fret+2*octave,7);
            bool underneath=note is 1 or 3 or 6;
            var axis=underneath?-d:d;
            var shoulder=N(axis);
            float side=Mod(fret+octave,2)==0?-1:1;
            float strike=EaseOutExpo((live+1)/14f);
            float spill=EaseOutBack((live+1)/13f);
            float air=Sin(live*.241f+note*1.75f);
            float draw=1-.41f*loss;
            float reach=note switch{
                0=>142,1=>151,2=>86,3=>184,4=>112,5=>174,_=>105
            };
            // The lower end is locked to the level of the water in the
            // score, not the camera border. The hit beam continues beyond it.
            var foot=underneath?p+d*799:p-d*18;
            var collar=foot+axis*(reach*draw*strike+5*air);
            float pitch=axis.ToRotation()-.5f*PI;
            float lean=(.018f*air+.11f*(1-spill))*side;
            float breadth=underneath?72:56;
            var valve=collar-axis*(6-2.5f*air);
            if(!Near(valve,254))return;
            float fade=EaseInOutQuint((loss-.21f)/.79f);
            float power=(.47f+.35f*strike)*gain*(1-.31f*loss);
            var bronze=Tint(Brass,c,underneath?.62f:.28f);
            var rim=Tint(Brass,c,underneath?.37f:.13f);
            float height=reach+75;
            var shaft=collar-axis*(height*.471f);
            // The shaft is a rigid object. Its moulding does not flow
            // with the water that moves through it.
            float sweep=Fract(note*.17f+live*.038f);
            Inlay(Sigil.Rank,shaft,X(107+4*note,height),pitch,false,bronze,
                power*(.51f+.49f*Cover(shaft)),live,.06f+.81f*fade,1.25f-sweep*1.49f);
            float pop=EaseOutBack((live+1)/9f);
            var bell=new Fitting(valve,X(128,48),
                X(breadth*(.61f+.39f*pop+.054f*air),40+13*pop-4*air),pitch+lean,false);
            var lip=bell.At(128,195);
            float weight=power*(.39f+.61f*Cover(lip));
            bell.Draw(Sigil.Bellmouth,rim,weight,live*.031f,.036f+.89f*fade);
            var slit=bell.At(128,161);
            Peak(slit,live,rim,43,.81f*weight,3);
            if(!Glass.Quiet){
                var rimPoint=bell.At(side<0?62:194,175);
                var vel=axis*3.2f+shoulder*side*1.79f;
                if(live<3)TideFX.Spray(unchecked(key+7812),rimPoint,vel,
                    Sigil.SharpSpark,rim,6,3.28f,15,6,underneath?.11f:.24f);
                float h=40+66*spill+17*air;
                var throat=lip+axis*(h*.57f)+shoulder*(side*6*air);
                var curl=lip+axis*h+shoulder*(side*18*air);
                Plume(lip,throat+shoulder*17*side,curl-shoulder*21*side,curl+axis*17,
                    24+4*air,c,weight*.62f,-live*.088f,.108f+.68f*fade);
                var nozzle=Ply(Sigil.Foam,rimPoint,X(150,59),X(65,206),X(22+11*strike,h*.77f),
                    pitch+lean,side>0,c,.74f*weight,live+note*6,.78f,fade,Current.Fall);
                if(Mod(live+note,11)<3)
                    TideFX.Spray(unchecked(key+7813),nozzle,axis*2.52f,Sigil.Foam,c,4,
                        2.83f,16,7,underneath?.13f:.25f);
            }
        }

        void OrganFlow(int live,float gain,float loss)
        {
            RankShell(live,gain,loss);
            float pulse=EaseOutExpo((live+1)/13f);
            int stop=Mod(fret+octave,3);
            float beat=fret*1.736f+octave*2.45f;
            float breath=Sin(beat+live*.164f);
            float lean=(Mod(fret+octave,2)==0?-1:1);
            var tint=stop==0?Tint(c,Cold,.54f):stop==1?c:Tint(c,Brass,.24f);
            // Long pressure side and the little air-side of the reed run
            // against each other. Keep the axis open to the real damage core.
            Span<Vector2> sheet=stackalloc Vector2[9];
            int voices=Glass.Quiet?1:2;
            for(int k=0;k<voices;k++){
                bool vent=k>0;
                float distance=vent?121+17*breath:210+48*breath-32*stop;
                float lateral=(vent?24:18)*lean*(vent?-1:1);
                float speed=vent?-12-1.6f*stop:19-2.2f*stop;
                float cycle=Fract(.51f+.408f*Sin(beat*.713f)+k*.683f+speed*live/(length+distance));
                var centre=p+d*(cycle*(length+distance)-distance*.5f)+n*lateral;
                if(!Near(centre,distance*.69f+51))continue;
                float envelope=Ramp(0,.083f,cycle)*Ramp(1,.93f,cycle);
                float cover=Cover(centre);
                float strength=envelope*gain*(.55f+.31f*pulse)*(.28f+.72f*cover);
                if(strength<.055f)continue;
                for(int i=0;i<sheet.Length;i++){
                    float f=i/8f;
                    float wave=Sin(f*5.2f+beat-live*(vent?-.19f:.24f));
                    float bend=Sin(f*PI)*(7*wave+3*Sin(beat-f*4+live*.31f));
                    sheet[i]=centre+d*((f-.5f)*distance)+n*(bend*lean);
                }
                float width=(vent?37:54)-4*stop+5*breath;
                // Align source flow to the physical direction of travel. The
                // return voice folds inward, it is not a second descending ray.
                float time=live+5*fret+octave*19;
                bool mirror=(lean<0)!=vent;
                var material=vent?Current.Breaker:Current.Fall;
                var style=vent?Sigil.Conch:Sigil.Veil;
                TideFX.Surfing(style,sheet,width,tint,strength*(vent?.66f:.59f),
                    time,.096f+.29f*loss,flipX:mirror,force:.88f,motion:material);
                if(vent&&Mod(live+fret*5,11)<3){
                    var lip=TideFX.SurfAnchor(X(.596f,.384f),sheet,width,time,
                        flipX:mirror,force:.88f,motion:material);
                    TideFX.Spray(unchecked(key+8323),lip,-d*3.91f+n*(1.79f*lean),Sigil.Foam,
                        tint,4,2.71f,18,7,-.07f);
                }
            }
        }

        void Descant(int live,float gain,float loss)
        {
            // A thinner compound ribbon climbs through each moving register
            // once. No tiled mould of identical knots down all ten pipes.
            float lean=Mod(fret+octave,2)==0?-1:1;
            float step=Mod(fret+octave,3);
            float beat=fret*1.736f+octave*2.45f;
            float lift=Fract(.47f+.318f*Cos(beat)-(13.1f+2.4f*step)*live/length);
            var knot=p+d*(length*lift);
            if(!Near(knot,112))return;
            float alpha=gain*Cover(knot)*Ramp(0,.07f,lift)*Ramp(1,.92f,lift);
            if(alpha<.08f)return;
            float spread=lean*(8+7*Sin(beat+.22f*live));
            var lip=knot+n*spread-d*32;
            var throat=knot+d*57-n*(spread*.54f);
            Plume(knot-d*12,lip+n*13*lean,knot+d*7+n*19*lean,throat,
                20+5*step,c,.59f*alpha,-live*.081f,.065f+.33f*loss);
            if(!Glass.Quiet&&Mod(live+3*fret,9)<3)
                TideFX.Spray(unchecked(key+8414),lip,-d*2.9f+n*lean,Sigil.SharpSpark,
                    step==0?Brass:c,3,1.9f,17,5,-.087f);
        }
    }

}

