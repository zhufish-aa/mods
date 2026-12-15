using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

internal static partial class Surge
{
    // Player-scale floor. Both shoulders are measured from the normal of
    // the true path; on a curtsy the inner one travels a much shorter arc.
    // Do not use the sprite's transparent costume as contact geometry.
    static void OpenFloor(Vector2 pivot,MasqueTime m,MasqueRun run,float keel,bool dash)
    {
        int age=m.Age-run.Release,id=m.Id;
        if(m.Age<run.Call||m.Age>=run.End+14)return;
        int key=OriginKey(pivot,2017+run.Motif*41);
        var c=Voices[id];
        var wash=Forecast(c);
        var seam=Mantling(id);
        float clock=m.Base+m.Age;
        float slide=clock*.034f;
        bool quiet=Glass.Quiet;
        float width=2*keel;
        if(age<0){
            int load=run.Release-run.Call;
            float u=Unit(1+(age+1f)/load);
            float close=EaseInCubic((age+m.Hold+3f)/m.Hold);
            float page=EaseOutExpo((load+age+1)/18f);
            float light=page*(.78f+.22f*close);
            float shoulder=keel*(1.132f-.132f*close);
            Span<Vector2> left=stackalloc Vector2[39];
            Span<Vector2> right=stackalloc Vector2[39];
            Span<Vector2> middle=stackalloc Vector2[39];
            for(int i=0;i<middle.Length;i++){
                float k=run.Count*i/38f;
                var cross=N((run.At(k+.47f)-run.At(k-.47f)).SafeNormalize(Vector2.UnitX));
                var p=pivot+run.At(k);
                middle[i]=p;
                left[i]=p-cross*shoulder;
                right[i]=p+cross*shoulder;
            }
            // Each motif is oriented along the path, never axis-aligned
            // to a screen. A close is a real constriction of its margins.
            var central=id switch{13=>Sigil.Chanter,14=>Sigil.RuchedTrain,_=>Sigil.Sepal};
            TideFX.Warp(central,middle,width*.98f,wash,light*.53f,slide,.08f*(1-close),
                flipX:run.Side>0,refuge:HighRefuge,radius:68,landscape:id!=15,
                glint:u,flex:.178f);
            TideFX.Trail(left,15+6*close,c,.88f*light,-slide,.045f,false,HighRefuge,55);
            TideFX.Trail(right,16+6*close,c,.84f*light,-slide*.92f,.055f,false,HighRefuge,55);
            // The curtsy and both turns pair a brooch on each side of
            // one shoulder. No wrapping: a second start at the approach
            // end was easy to mistake for a reprisal from the other side.
            // At the last three pulses the clasps return to the body.
            bool court=id==14;
            float train=Unit((load+age+1f)/(load-3));
            for(int j=0;j<2;j++){
                if(court&&age>=-3)break;
                int side=j==0?-1:1;
                float v=court?train-.053f*Sin(Tau*train):Fract(u*1.47f+j*.41f);
                float k=v*run.Count;
                var d=(run.At(k+.5f)-run.At(k-.5f)).SafeNormalize(Vector2.UnitY);
                var point=pivot+run.At(k)+N(d)*(side*shoulder);
                float level=Room(point,75)*light*(.28f+.72f*Sin(PI*v));
                if(court){
                    float tilt=.29f*side*(1-close)*Cos(PI*v);
                    float silk=Sin(clock*.21f+.39f*side);
                    TideFX.Infuse(Sigil.CourtClasp,point,
                        X(56+7*close,44+5*silk-6*close),d.ToRotation()+tilt,
                        Tint(c,Cold,.19f),level,clock-3*j,
                        EaseInOutQuint((train-.82f)/.18f),force:.88f,motion:Current.Fall);
                }else TideFX.Infuse(seam,point,X(id==15?41:65,id==15?56:42),d.ToRotation()+(id==15?1.24f:0),
                    wash,level,clock-5*j,flipX:id==15&&side<0,motion:Season(id));
            }
            if(age>=-3){
                Vector2 d=(middle[1]-middle[0]).SafeNormalize(Vector2.UnitX);
                Notice(middle[0],3+age,c,width,.96f,d.ToRotation());
                if(age==-3)TideFX.Spray(key-15,middle[0],d*2.1f,Grain(id),c,quiet?4:9,4.1f,17,7.7f,Buoyancy(id));
            }
            return;
        }

        // The live pass and its contact cue depend on Traverse, which
        // declines contact if a late recipient is still catching up.
        if(age<run.Count&&!dash)return;
        int step=Math.Min(age+1,run.Count);
        var anchor=pivot+run.At(step);
        var axis=(run.At(step)-run.At(step-1)).SafeNormalize(Vector2.UnitX);
        if(dash){
            // Leave the untraversed portion visible. Its start is the live
            // shoulder, not a re-aimed player mark. Turn cues contract as
            // the charge advances and cannot suggest damage after End.
            int future=run.Count-step;
            if(future>=2){
                Span<Vector2> flank=stackalloc Vector2[24];
                int count=Math.Min(24,future+1);
                float gain=.57f*EaseOutExpo(future/22f);
                for(int side=-1;side<=1;side+=2){
                    for(int j=0;j<count;j++){
                        float sample=step+future*(j/(float)(count-1));
                        var cross=N((run.At(sample+.4f)-run.At(sample-.4f)).SafeNormalize(axis));
                        flank[j]=pivot+run.At(sample)+cross*(side*keel);
                    }
                    var lip=flank[..count];
                    TideFX.Trail(lip,14,wash,gain,-slide,.09f,false,HighRefuge,61);
                    if(!quiet)
                        TideFX.Warp(seam,lip,39,wash,gain,.86f*slide,.078f,flipX:side<0,
                            refuge:HighRefuge,radius:60,landscape:id!=15,glint:Fract(slide),flex:.16f);
                }
            }
            Peak(pivot+run.From,age,c,width*1.51f);
            if(age==0)
                TideFX.Spray(key,pivot+run.From,-axis*4.3f,Grain(id),c,quiet?7:16,6.3f,29,9,Buoyancy(id));
            float head=Room(anchor,83);
            // A tension wave breaks at the leading shoulder; the far end
            // of the train remains dark, not an extra contact obstacle.
            var prow=anchor+axis*keel;
            TideFX.Infuse(seam,prow,X(.88f*width,1.21f*width),
                axis.ToRotation()+(id==15?1.24f:0),c,.73f*head,clock,
                force:.89f,motion:Season(id));
            if(!quiet&&step%3==2){
                var point=anchor+N(axis)*(((step/3)%2==0?1:-1)*keel*.8f);
                TideFX.Spray(key+age+1,point,-axis*1.8f,Grain(id),c,2,3.7f,19,7.2f,Buoyancy(id));
            }
        }
        int span=Math.Min(step,id==14?23:17);
        if(span<2)return;
        Span<Vector2> mid=stackalloc Vector2[24];
        Span<Vector2> turn=stackalloc Vector2[24];
        float ash=EaseInOutQuint((age-run.Count+2)/15f);
        float force=EaseOutExpo(step/23f);
        float swell=1+.21f*Sin(.2f*age);
        for(int j=0;j<=span;j++){
            float v=j/(float)span;
            int k=step-j;
            var x=pivot+run.At(k);
            var n=N((run.At(k+.39f)-run.At(k-.39f)).SafeNormalize(axis));
            float billow=Sin(PI*v)*Cos(7*v-.21f*age);
            mid[j]=x;
            turn[j]=x+n*(keel*run.Side*(id==14?.71f:.57f)*billow);
        }
        var wake=mid[..(span+1)];
        var rib=turn[..(span+1)];
        float glint=Fract(age*.048f);
        TideFX.Trail(wake,width*.58f*swell,wash,.52f*force,-slide,.067f+.933f*ash,false,HighRefuge,84);
        TideFX.Warp(seam,wake,width*(id==14?1.11f:.87f),wash,force*.74f,slide,
            ash,true,run.Side<0,refuge:HighRefuge,radius:88,landscape:id!=15,glint:glint,flex:.21f);
        if(!quiet)
            TideFX.Trail(rib,width*.18f,wash,force*.67f,-slide*1.18f,.11f+.89f*ash,false,HighRefuge,82);
    }
}
