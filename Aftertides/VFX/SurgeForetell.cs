using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A forecast is not a dim copy of the firing art. Keep the negative
    // channel empty and the white register closed. The last two or three
    // frames have only a pin glint; the 4-way Flash belongs to the release.
    static Spectrum Forecast(Spectrum full)
        =>new(full.Edge,Color.Lerp(full.Edge,full.Body,.79f),Color.Lerp(full.Body,full.Core,.19f));
    static void Notice(Vector2 at,int age,Spectrum hue,float size,float gain,float direction=0)
    {
        if((uint)age>=3)return;
        float pulse=age==1?1:.73f;
        TideFX.Stamp(Sigil.SharpSpark,at,X(size*(.71f+.29f*pulse),size*.39f),
            direction,hue,gain*pulse*Glass.Flash*Room(at),age*.08f);
    }

    // A forecast loses its leading edge; an attack never calls this.
    static void Draft(Vector2 at,Vector2 a,Vector2 b,Vector2 tail,float width,Spectrum hue,
        float alpha,float scroll,float melt=0,Vector2? refuge=null,float shield=0,float shoulder=.285f)
    {
        if(width<1||alpha<.016f||melt>=1)return;
        Span<Vector2> path=stackalloc Vector2[17];
        for(int i=0;i<path.Length;i++){
            float u=i/16f,f=1-u;
            path[i]=at*(f*f*f)+a*(3*f*f*u)+b*(3*f*u*u)+tail*(u*u*u);
        }
        TideFX.Wisp(path,width,hue,alpha,scroll,melt,refuge,shield,shoulder);
    }

    readonly partial struct Channel
    {
        // A travelling projectile never gets the entire footprint of a beam.
        // Locate the nearest crossing in the locked construction frame (not
        // from a retargeting Main.LocalPlayer), draw a folded approach and a
        // separate receiving eddy. Both collapse onto the actual axis.
        float Crossing()=>id switch{
            1=>clock==58?330:293, 2=>442, 4=>269, 5=>clock==41?113:265,
            7=>233, 9=>358, 11=>447, 17=>357, _=>344
        };
        void Approach(float lead,float pressure)
        {
            float centre=Min(length-24,Crossing());
            float iris=EaseInOutQuint((u-.19f)/.74f);
            float fold=1-.77f*iris;
            float hue=R(key+764)*Tau;
            float bend=Sin(hue+flow*3.5f);
            var wash=Forecast(c);
            float side=S(key+9)<0?-1:1;
            float t=pressure*(.58f+.42f*lead);
            float stretch=EaseOutExpo((age+1)/(clock*.60f));
            float grip=(.46f+.21f*tension)*t;
            float r=17;
            float lip=centre+46*bend*fold;
            float lengthA=centre*(.32f+.21f*stretch);
            float lengthB=159*(1-.16f*iris);
            float returnFlow=(.61f+.16f*bend)*flow;
            // Gate nearest the muzzle: the inner strand turns back under
            // itself. Do not connect its point to the distant receiving lip.
            Fold(p+d*(lengthA*(.46f+.1f*bend)),lengthA,side,r,fold,grip,returnFlow,wash);
            Fold(p+d*lip,lengthB,-side,r*1.16f,fold,grip*.88f,-flow,wash);
            float far=Min(length-62,centre+315+126*Sin(hue+flow*1.68f));
            Fold(p+d*far,Min(171,centre*.38f),side,r*.84f,fold,.51f*grip,-returnFlow,wash);
            if(age>=clock-3&&age<clock){
                var point=p+d*centre;
                Notice(point,age-clock+3,c,19,.76f*Cover(point),heading);
            }
        }

        // One continuous crest, a shorter countercurrent. They have
        // unequal lengths and never share a starting cap. Only the lee
        // side rolls across the predicted line as both lips draw in.
        void Fold(Vector2 at,float extent,float side,float size,float slack,float gain,float scroll,Spectrum wash)
        {
            if(!Near(at,extent+25))return;
            var v=n*side;
            float sway=Sin(flow*4.9f+scroll*2.1f)*slack;
            float loop=(.34f+.66f*slack)*size;
            float drift=Cos(flow*2.36f+scroll*2.76f)*slack;
            var lead=at+d*(extent*(.51f+.08f*sway))-v*(2+4*slack);
            var shoulder=at+d*(extent*.23f)+v*(loop*(1.61f+.49f*sway));
            var after=at-d*(extent*.33f)-v*(loop*(.79f+.48f*drift));
            var baseAt=at-d*(extent*(.58f-.08f*sway))+v*(loop*.34f);
            float alpha=(.42f+.58f*Cover(at))*gain;
            Draft(lead,shoulder,after,baseAt,22+size*.38f,wash,alpha,-scroll,.10f);
            var lip=at+d*(extent*(.33f+.057f*drift))-v*(2+7*slack);
            var heel=at-d*(extent*(.19f+.082f*sway))+v*(3*slack);
            Draft(lip,lip-d*(extent*.19f)-v*(loop*1.04f),
                heel+d*(extent*.17f)-v*(loop*.78f),heel,15+size*.24f,wash,
                .79f*alpha,scroll*.77f,.16f,shoulder:.36f);
        }

        // An instant ray must still read over its entire span. Use short,
        // unequal concave pressure leaves; alternating tongues overlap by a
        // shoulder, but no edge extends from the emitter to the opposite wall.
        void AirBellows(float lead,float pressure)
        {
            float seal=EaseInOutQuint((u-.29f)/.68f);
            float slack=1-.84f*seal;
            float seed=organ?fret*1.71f+octave:heading*1.83f+Tau*R(key);
            float right=S(key+3)>0?1:-1;
            float strength=pressure*(.49f+.51f*lead)*(.47f+.22f*tension);
            float edge=chorus?55:0;
            float span=length;
            var shade=Forecast(c);
            int sets=organ?5:4;
            Span<Vector2> lip=stackalloc Vector2[17];
            for(int k=0;k<sets;k++){
                float v=(k+1)/(float)sets;
                float move=Sin(seed+1.43f*k+flow*3.53f);
                float end=k+1==sets?span:span*(v+(.032f+.021f*slack)*move);
                float reach=end-edge;
                float side=right*((k&1)==0?1:-1);
                float size=(organ?13:19)+6*move*slack;
                float pitch=(organ?21:24)-3*move;
                float head=edge-(k==0?0:18+22*slack);
                float layer=strength*(.91f+.13f*Sin(seed-1.6f*k));
                var center=p+d*((head+end)*.5f);
                if(Near(center,reach*.62f+52)){
                    for(int j=0;j<lip.Length;j++){
                        float f=j/16f;
                        float wave=Sin(5.4f*f+seed+2.43f*k+flow*4.8f);
                        float curl=Sin(f*PI)*((size+wave*7)*slack+4.6f);
                        float offset=side*(curl+2.7f+slack*1.34f*wave);
                        lip[j]=p+d*(head+f*(end-head))+n*offset;
                    }
                    TideFX.Trail(lip,pitch,shade,layer,-flow+k*.16f,.17f-.11f*seal,false,body,shield);
                    // A shorter counter-leaf keeps a path cue across the
                    // tapered end of the long one. No closed tube of light.
                    var tip=p+d*(end-9);
                    var root=p+d*(head+reach*.36f);
                    var a=tip-d*(reach*.15f)-n*(side*size*(.31f+.62f*slack));
                    var b=root+d*(reach*.17f)-n*(side*size*(.53f+.86f*slack));
                    Plume(tip,a,b,root,pitch*.81f,shade,layer*.76f,flow-k*.06f,.10f);
                }
                edge=end;
            }
        }

        // Two unequal, inward-breathing banks, not one bright ray. Both
        // taper towards the opposite bank's source, leaving a hollow throat
        // at the actual strike axis. No directional petals on the empty lane.
        void Banks(float lead,float pressure)
        {
            if(id<19){
                if(laser)AirBellows(lead,pressure);
                else Approach(lead,pressure);
                return;
            }
            Span<Vector2> lip=stackalloc Vector2[43];
            float lean=R(key+117)*Tau;
            float throat=laser?7.8f:6.4f;
            float weight=(laser?.39f:.35f)+.18f*tension;
            float room=1-tension;
            float pinch=EaseInOutQuint((u-.28f)/.69f);
            var wash=Forecast(c);
            for(int bank=-1;bank<=1;bank+=2){
                float move=bank==1?.78f:1.28f;
                float span=(laser?19:15)+6*room+bank*1.63f;
                for(int j=0;j<lip.Length;j++){
                    float b=j/(lip.Length-1f);
                    float v=bank<0?1-b:b;
                    // Folds advance towards the source. At the cue the
                    // inner shores pull back to the true width of the shaft.
                    float phase=17*v+lean+flow*(4.7f*move);
                    float bow=Sin(phase)+.28f*Cos(2.47f*phase+.8f*bank);
                    float current=Sin(v*33+lean+flow*6.4f)*2.1f;
                    float fold=(5.7f+bow*4.1f)*room+current*room;
                    float creep=1.3f*Sin(v*18+lean+flow*3.91f);
                    float brim=(throat+fold+creep*(1-.71f*pinch))*(.73f+.27f*lead);
                    lip[j]=p+d*(length*v)+n*(bank*brim);
                }
                TideFX.Trail(lip,span,wash,weight*pressure*(bank<0?.89f:1),
                    -bank*flow*move,.28f-.21f*tension,false,body,shield);
            }
        }
    }

    // Echo.Quiet is the same synchronized, per-projectile gate used by
    // CanDamage. A shooter may have moved away or entered a different phase.
    // Never promote a seed because of a subsequent pulse from the same boss.
    static void Sleeping(Projectile projectile,int id,EchoMode kind,int age,Vector2 p,
        Vector2 origin,ReadOnlySpan<Vector2> history,Vector2 d,float flow,Spectrum color,float softness)
    {
        bool fruit=kind==EchoMode.Bud,gear=kind==EchoMode.Orbit;
        int arm=fruit?43:gear?36:5;
        var shell=Forecast(color);
        var n=N(d);
        float a=d.ToRotation();
        float gather=EaseInCubic((age-arm+15)/15f);
        float growth=EaseOutExpo(age/(fruit||gear?17f:6f));
        float gain=.37f+.41f*growth;
        if(history.Length>1)
            TideFX.Trail(history,(fruit?19:gear?15:13)*growth,shell,softness*(.26f+.16f*gather),
                flow,.31f-.22f*gather);
        if(fruit){
            float sway=Sin(2.1f*flow);
            float width=(5.4f-.9f*gather)*growth;
            var sap=Tint(shell,Forecast(Brass),id==7?.47f:id==15?.13f:.23f);
            // Two folded husks, a seam and negative space. The calyx
            // silhouette, maternal flash and blossom arrive only on a43.
            for(int side=-1;side<=1;side+=2){
                float tip=side*(.34f-.16f*gather+.09f*sway);
                var stem=p+n*(side*width)-d*(2.1f+side*sway);
                TideFX.Stamp(Sigil.Petal,stem,X(10+2*growth,14+6*growth+3*gather),a+PI*.5f+tip,
                    side>0?sap:shell,gain,flow*side,.15f*(1-gather),false,side<0);
            }
            var cusp=p+d*(6+3*gather);
            Plume(cusp,p+n*(7+2*sway),p-d*7+n*3,p-d*14,8,sap,.53f*gain,flow);
        }else if(gear){
            // A free bearing, not a solid, dangerous tooth.
            float twist=flow*.39f;
            Rill(p,a-.82f+twist,2.61f,7+2*growth,11-2*gather,.72f,9,shell,.88f*gain,flow);
            TideFX.Stamp(id==6?Sigil.Shard:Sigil.Petal,p-n*(4-2*gather),
                X(9+2*growth,13+4*gather),a+.73f+.13f*Sin(twist),shell,gain,-flow,.12f);
        }else{
            // A real discharge with four invulnerable travel updates: a
            // little mouth ripple, then draw the moving pilot at its real
            // point, never a whole beam aimed into the future.
            var throat=origin+d*(2+5*growth);
            float fire=.39f*Room(origin);
            if(age<4){
                TideFX.Stamp(Sigil.SlashArc,throat,X(11+17*growth,8+11*growth),a-.62f,
                    shell,fire,-flow,EaseInOutQuint(age/5f),true);
                if(age<3)Notice(throat,age-1,color,15,fire*.88f,a);
            }
            float stir=Sin(3.81f*flow);
            var lip=p-d*4+n*stir*2.1f;
            TideFX.Stamp(Sigil.SharpSpark,lip,X(13+5*growth,7+3*growth),a,shell,gain,flow);
            if(!Glass.Quiet&&age>=2)
                Plume(p,p+n*(5*stir),p-d*8+n*(9*stir),p-d*11,8,shell,.49f*gain,flow);
        }
        if((fruit||gear)&&age>=arm-3){
            Notice(p,age-arm+3,color,19,.73f,a);
            TideFX.Spray(NoteKey(projectile,327),p,-d*1.37f,Grain(id),shell,3,1.93f,13,6,.051f);
        }
    }
}

