using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // Precursor strokes only. Nothing here paints a filled attack, a repeated
    // full-width track or a substitute core. The entire inside lane stays open.
    readonly partial struct Rig
    {
        // Brine hangs from the two claws. One tongue reaches towards
        // the shallows first; the other turns only as far as the bend.
        // Neither paints a damaging head during the arrest.
        void HangingBrine(Foreshore score,float keel)
        {
            int f=score.Knock,swing=new BellVault(phase).Swing,scoreStart=swing-18;
            if(f<scoreStart||f>=swing||!Near(mark,455))return;
            var foot=actor.Bottom-camera;
            // From the moving, already airborne sole to the floor selected
            // at take-off. The new centre line wakes on actual gravity.
            var fall=mark-foot;
            if(fall.Y<24)return;
            var across=N(fall.SafeNormalize(Vector2.UnitY));
            var ink=Forecast(c);
            float draw=EaseInCubic((f-scoreStart+1)/18f);
            Span<Vector2> bed=stackalloc Vector2[16];
            Span<Vector2> seam=stackalloc Vector2[16];
            for(int hand=-1;hand<=1;hand+=2){
                bool leading=hand==score.BellHand;
                float age=f-scoreStart+(leading?1:-2);
                if(age<=0)continue;
                float swell=EaseOutExpo(age/14);
                float reach=leading?.95f:.77f;
                float weight=(leading?.74f:.56f)*swell*o;
                float clock=f-scoreStart+hand*5;
                for(int j=0;j<bed.Length;j++){
                    float u=j/15f;
                    float q=.03f+u*(reach-.03f)*swell;
                    var outward=across*hand;
                    var centre=foot+fall*q;
                    float swellLip=Sin(PI*u)*(7.5f+3.5f*Sin(5*u-.21f*age));
                    float fork=(1-draw)*(8+4*Sin(u*5.4f+clock*.29f));
                    var edge=centre+outward*(keel+fork);
                    bed[j]=edge+outward*swellLip;
                    seam[15-j]=edge;
                }
                var point=bed[^1];
                var curl=bed[9];
                float heading=(point-curl).ToRotation();
                float width=(leading?62:48)*(1-.33f*draw);
                TideFX.Stamp(Sigil.SmokePuff,curl,X(99,width*1.28f),heading,
                    ink,.69f*weight,-age*.042f,.22f);
                TideFX.Surfing(Sigil.Foam,bed,width,ink,weight,clock,.26f-.12f*draw,
                    false,hand<0,.94f,motion:Current.Fall);
                TideFX.Wisp(seam,width*.32f,ink,weight*(.63f+.29f*draw),
                    -age*.077f,.21f-.11f*draw,shoulder:leading?.4f:.26f);
                Notice(point,f-swing+2,c,18,.54f*o,heading);
                Scatter(981+hand,point,X(-hand*1.7f,2.08f),Sigil.Foam,ink,3,2.3f,15,7,.12f,f-swing+2);
            }
        }

        void Opening(TideLord lord)
        {
            if(id==0)HangingBrine(new Foreshore(t,phase,Main.expertMode),lord.Keel);
            var path=new EbbRun(id,t,phase,Main.expertMode,mark);
            if(!path.Warn)return;
            int age=path.Hold+path.Step;
            float charge=EaseInCubic(age/(float)path.Hold), arc=EaseOutExpo(age/(path.Hold*.66f));
            float swell=.37f+.42f*charge;
            bool crab=id==0;
            float keel=lord.Keel;
            var haze=Forecast(c);
            Span<Vector2> arclet=stackalloc Vector2[18];
            for(int bank=-1;bank<=1;bank+=2){
                bool lee=bank*path.Sign>0;
                float back=lee?.04f:.18f;
                float lead=back+arc*(lee?.72f:.79f);
                float flow=age*(lee?.049f:.035f);
                for(int i=0;i<arclet.Length;i++){
                    float u=i/17f;
                    float sample=path.Count*(lead+(back-lead)*u);
                    var axis=(path.At(sample+.45f)-path.At(sample-.45f)).SafeNormalize(Vector2.UnitX);
                    float breathe=(1-charge)*(3*Sin(7*u+age*.19f)+12*Sin(PI*u));
                    arclet[i]=path.At(sample)+N(axis)*bank*(keel+breathe);
                }
                float opacity=swell*arc*o*(lee?.91f:.73f);
                var curl=arclet[5];var tip=arclet[1];
                var bearing=(tip-arclet[4]).SafeNormalize(Vector2.UnitX);
                float roll=bearing.ToRotation();
                TideFX.Stamp(Sigil.SmokePuff,curl,X(crab?131:116,crab?45:31),
                    roll,haze,opacity*.83f,-flow,.26f);
                TideFX.Wisp(arclet,crab?(lee?33:24):(lee?23:32),haze,
                    opacity,flow,.16f-.11f*charge,shoulder:lee?.24f:.42f);
                if(crab){
                    var at=Vector2.Lerp(curl,tip,.52f);
                    TideFX.Infuse(Sigil.Foam,at,X(56+17*charge,23+7*charge),roll,
                        haze,opacity,age+bank*7,.19f,false,.81f,Current.Spill);
                }else{
                    var quill=arclet[4];
                    var barb=quill-bearing*23+N(bearing)*bank*(5+11*(1-charge));
                    TideFX.Infuse(Sigil.Feather,barb,X(23,54),roll+.71f+bank*.14f*Sin(age*.21f),
                        haze,.96f*opacity,age+bank*13,.16f,bank>0,.67f,Current.Vein);
                }
                Notice(tip,path.Step+2,c,24,.61f*o,roll);
                Scatter(933+bank,tip,-bearing*2+N(bearing)*bank,crab?Sigil.Foam:Sigil.Feather,
                    haze,3,2.61f,15,crab?7:10,crab?.13f:.04f,path.Step+2);
            }
        }
    }

    internal static void OpeningLead(Projectile projectile,int id,Vector2 home,Vector2 shot,int age,int clock)
    {
        if(id==3){CrackLead(projectile,home,shot,age,clock);return;}
        if(id==4){FlueLead(projectile,home,shot,age,clock);return;}
        bool lamp=id==1;
        var route=new LowPitch(id,home,shot,LowPitch.ScoreLength(id,projectile.ai[2]));
        var c=Voices[id];
        var dye=Forecast(c);
        var direction=route.Tangent(1);
        float a=direction.ToRotation(),phase=age*.047f;
        int tick=age-clock+3;
        float burn=EaseInCubic(age/(float)clock),bloom=EaseOutExpo(age/17f);
        float strength=(lamp?.61f+.34f*burn:.47f+.39f*burn)*bloom;
        float swing=Sin(phase*3.4f+R(projectile.identity)*Tau);
        float coverage=strength*Room(home);
        float pinch=1-.41f*burn;
        var crown=home-direction*(5+18*pinch);
        Vector2 high=crown+N(direction)*swing*6;
        TideFX.Stamp(Sigil.SmokePuff,home,X(63,55),a,dye,coverage*.78f,-phase,.19f);
        var warm=Forecast(Brass);
        if(lamp){
            Ply(Sigil.Wick,high,X(128,51),X(127,207),X(39+9*pinch,25+13*pinch),
                a-PI*.5f+swing*.15f,false,dye,coverage*.85f,age,.56f,.28f);
            var lip=home+N(direction)*(6*pinch);
            Draft(lip,lip-direction*17-N(direction)*13,high-direction*7,high,
                13,warm,coverage,-phase,.22f);
        }else if(id==0){
            var rim=crown+direction*9-N(direction)*5;
            TideFX.Infuse(Sigil.Foam,rim,X(34+7*pinch,23),a+.12f*swing,
                dye,coverage,age,.18f,shot.X<0,.74f,Current.Breaker);
            var edge=rim-direction*(13+6*pinch);
            Draft(home,rim+N(direction)*21,edge+N(direction)*8,edge,15,
                warm,.81f*coverage,phase,.21f);
        }else{
            TideFX.Infuse(Sigil.Feather,crown,X(31,54),a+.79f+.14f*swing,
                dye,coverage,age,.19f,shot.X>0,.74f,Current.Vein);
        }
        // Trajectory is sampled at the exact travel clock, not a line from
        // origin to nearest player. Tangents also turn through the lamp's nadir.
        Span<Vector2> fan=stackalloc Vector2[19];
        float meet=route.Falling?.57f:.5f;
        for(int k=0;k<2;k++){
            float begin=k==0?.015f:meet-.04f;
            float end=k==0?meet+.027f:route.Falling?.92f:lamp?.96f:.94f;
            float sweep=bloom*(end-begin);
            for(int j=0;j<fan.Length;j++){
                float f=j/18f;
                float step=(begin+sweep*(1-f))*route.Span;
                float distance=Sin(f*PI)*(1-burn)*(k==0?10:-8);
                fan[j]=route.At(step)+N(route.Tangent(step))*distance;
            }
            float leadWidth=lamp&&!route.Falling?(k==0?28:24):(k==0?22:17);
            TideFX.Wisp(fan,leadWidth*(1-.21f*burn),dye,
                strength*(k==0?.82f:.68f),-phase+k*.21f,.13f,shoulder:k==0?.27f:.46f);
        }
        var hollow=route.At(meet*route.Span);
        var tangent=route.Tangent(meet*route.Span);
        var at=hollow+N(tangent)*(12+7*pinch);
        if(lamp&&!route.Falling)
            TideFX.Infuse(Sigil.Petal,at,X(17,35),tangent.ToRotation()+1.35f+.23f*swing,
                warm,.79f*strength*Room(at),age,.21f,false,.57f,Current.Fall);
        Notice(home,tick,c,22,.78f,a);
        if((uint)tick<3)
            TideFX.Spray(NoteKey(projectile,404),home,-direction*1.64f,
                lamp?Sigil.Petal:id==0?Sigil.Foam:Sigil.Feather,dye,3,2.13f,16,lamp?8:10,id==0?.14f:.037f);
    }
}
