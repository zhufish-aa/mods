using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{

    // The long falling seam is final-leg heavy; the rolled lips on the
    // side walls are first-leg heavy. These are the SAME two pieces of
    // fired glaze that used to hide at the wrist. Lay them along the true,
    // time-stamped seam, clear of the centre where the player may be.
    static void FiredLip(in LowPitch path,bool wall,int age,float bend,float strain,
        float side,Spectrum dye)
    {
        Span<Vector2> rib=stackalloc Vector2[8];
        float end=wall?.271f+.058f*strain:.792f+.077f*strain;
        float begin=wall?.009f:.512f+.098f*strain;
        float step=path.Span*bend;
        for(int i=0;i<rib.Length;i++)
            rib[i]=path.At(step*(begin+(end-begin)*(i/7f)));
        var axis=rib[^1]-rib[0];
        if(axis.LengthSquared()<24)return;
        float turn=axis.ToRotation(),pressure=EaseOutExpo((age+1)/13f);
        float ink=pressure*(wall?.66f:.76f)+.19f*strain;
        float breathe=Cos(age*.142f+side)*(1-strain);
        float width=(wall?33:42)+5*breathe-9*strain;
        Vector2 throat=rib[3];
        float opacity=ink*Room(throat,49);
        TideFX.Stamp(Sigil.SmokePuff,throat,X(wall?92:106,width*1.43f),
            turn,dye,.87f*opacity,-age*.071f,.26f);
        // The porcelain narrows to a downward chip. Its ribs deform as
        // the kiln seam opens. There is no free-floating golden token.
        TideFX.Surfing(Sigil.Crazing,rib,width,dye,opacity,age,
            .39f-.26f*pressure,flipX:side>0,force:.79f,motion:Current.Vein);
        if(Glass.Quiet)return;
        // Let the warm thread travel *inside* the outer glaze and stop
        // short of the tip. Neither this nor the blue wisp is a live shot.
        float q=begin+(end-begin)*(.34f+.24f*pressure+.22f*strain);
        float area=q*step;
        var tangent=path.Tangent(area);
        var thread=path.At(area)+N(tangent)*(side*(3+breathe)*(1-.82f*strain));
        TideFX.Infuse(Sigil.Fissure,thread,X(width*.77f,(wall?43:52)+7*pressure),
            tangent.ToRotation()-PI*.5f,Forecast(Brass),ink*.94f*Room(thread,44),
            age,.26f-.14f*strain,side<0,.6f,Current.Fall);
    }

    // Read only the release-bound projectile. Staggered pupils see one
    // hairline grow out of its own broken rim, not a pre-drawn mesh.
    static void CrackLead(Projectile note,Vector2 home,Vector2 shot,int age,int delay)
    {
        var path=new LowPitch(3,home,shot,LowPitch.ScoreLength(3,note.ai[2]));
        var hue=Voices[3];var dye=Forecast(hue);
        var surface=path.Tangent(0);
        float u=age/(float)delay;
        float lift=EaseOutExpo(age/16f),strain=EaseInCubic(u);
        float opacity=lift*(.49f+.44f*strain)*(path.Span>=40?.86f:1);
        float lean=.46f*Sin(.173f*age+R(note.identity)*Tau)*(1-strain);
        float side=shot.X<0?1:-1;
        float roll=surface.ToRotation();
        float flow=.056f*age;
        bool wall=path.Span>=40;
        bool primary=!wall&&shot.Y>2.8f;
        bool kiln=wall||primary;
        float bend=lift*(.95f+.05f*strain);
        if(kiln)FiredLip(path,wall,age,bend,strain,side,dye);
        else{
            var hinge=home+surface*10;
            float local=Room(home)*opacity;
            TideFX.Stamp(Sigil.SmokePuff,home,X(63,31),roll,dye,.73f*local,-flow,.19f);
            var tip=Hinge(Sigil.Crazing,hinge,X(118,206),X(151,50),
                X(27+9*lift-11*strain,24+19*lift-11*strain),roll-PI*.5f+lean,
                side>0,dye,.92f*local,age,.24f,1.15f-u*1.35f);
            if(!Glass.Quiet)
                TideFX.Infuse(Sigil.Fissure,tip,X(23,35),roll+PI*.5f-lean,
                    Forecast(Brass),.76f*local,age,.33f,side<0,.61f,Current.Vein);
        }
        Span<Vector2> seam=stackalloc Vector2[21];
        for(int i=0;i<seam.Length;i++){
            float t=i/20f;
            float sample=(1-t)*path.Span*bend;
            float flake=Sin(t*PI)*(5*lean+side*4)*(1-strain);
            seam[i]=path.At(sample)+N(surface)*flake;
        }
        // Preserve the cobalt inlay, but reserve the fire-gold score for
        // the suspended central shear. The player's cool airborne hook
        // repeatedly crossed this course. A gold seam must remain legible
        // on either side of the overlap without painting a live head.
        var lead=primary?Forecast(Brass):dye;
        TideFX.Wisp(seam,(kiln?24:19)-6*strain,lead,opacity*.96f,-flow,.1f,
            shoulder:kiln?.205f:.34f);
        int warning=age-delay+3;
        Notice(home,warning,hue,18,.71f,roll);
        if((uint)warning<3)
            TideFX.Spray(NoteKey(note,697),home,-surface*1.39f,Sigil.Shard,dye,3,2.2f,17,8,.134f);
    }
}
