using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// A sounding lead cast by a pair of brass fish. One gathers under the
// water and the other turns over it. Only the position on THIS tick is hot.
public sealed partial class WakeFriend
{
    static readonly Spectrum SoundingBlue=new(new(19,29,70),new(67,139,252),new(226,249,255));
    static readonly Spectrum SoundingGold=new(new(49,34,47),new(242,164,76),new(255,244,220));

    // These are wing poses in the replacement TinFinSwim, not combat gates.
    // Finish on the same middle pose as the next bar. Wait out a partial
    // first cycle without looking as if a ready fish is actively casting.
    int WingCel(int idle)=>!rallied?idle:Frame switch{
        <=2=>2, <=4=>1, <=8=>0, 9=>1, <=11=>2, <=13=>5, <=15=>4, <=18=>3,
        <=21=>4, <=23=>5, <=25=>2, <=27=>1, <=29=>0, 30=>1, 31=>2,
        <=33=>5, <=35=>4, 36=>5, _=>2
    };

    void CastSounder(){
        Articulate(8,30,7);
        float hand=Hand;
        bool sounding=hand>0;
        // Antiphase arcs and staggered sweeps, not two horizontal rulers.
        float radius=Rank%4;
        float plunge=Ease(Portion(Frame,9,sounding?29:26));
        float haul=Ease(Portion(Frame,29,38));
        float tilt=plunge-haul;
        float weight=Sin(PI*Portion(Frame,7,34));
        float depth=hand*(sounding?-72+91*tilt:-49+82*tilt)+11*Sin(Phase+Rake)-hand*radius*6;
        float reach=(sounding?124:113)+radius*8+7*Cos(Phase)-20*weight-10*schoolGather*(1-schoolStrike);
        Follow(Focus+new Vector2(hand*reach,depth),26,.51f);

        float rope=Ease(Portion(Frame,7,16));
        float coil=Ease(Portion(Frame,30,37));
        float wind=Sin(PI*Portion(Frame,7,30));
        float trawl=Ease(Portion(Frame,sounding?10:8,sounding?29:27));
        // Keep a stiff elbow at the mouth while the trailing edge bends
        // more deeply than the plumb. Trip one end first, not both together.
        var bob=Focus+new Vector2(-hand*((sounding?94:85)+radius*6+23*wind),
            hand*(sounding?-67+170*trawl:-88+155*trawl)+4*Cos(Phase*.8f));
        var belly=Focus+new Vector2(hand*(sounding?-13+35*wind:23-57*wind),
            hand*(sounding?-9+89*trawl+44*wind:4+90*trawl+29*wind)+6*Sin(Phase));
        float bend=Math.Clamp((belly.Y-Actor.Y)*.005f,-.61f,.61f);
        angle=angle*.28f-hand*(bend*rope*(1-coil)-.18f*schoolGather*(1-schoolStrike));
        schoolPose*=new Vector2(1+.078f*wind-.075f*haul*(1-coil),1-.054f*wind+.068f*coil*(1-haul));
        // Pin at the snout, not the middle of the body. DrawBody applies this
        // exact local pose. This joint does not turn with the captain's cursor.
        elbow=Actor+(new Vector2(-17*hand,0)*schoolPose*(.99f+.019f*Node)).RotatedBy(angle);
        wing=angle+.36f*hand*(1-schoolStrike);
        Headstrike(elbow);
        if(!lightOn||Frame>=37){school[0].Clear();school[1].Clear();return;}
        if(Frame<8)return;
        // Retrace from the live length to the mouth. No yellow line stays put
        // after the hit window and no reeling motion is accidentally armed.
        Sweep(0,elbow,belly,bob,18,rope*(1-coil),chiming);
        if(school[0].Count>0)
            Roll(1,school[0].Head,11,false,0,6);
        else school[1].Clear();
    }

    // These use the same centreline and joint as the live strand, never
    // reconstruct a contact curve at draw rate. Damping is local to this fish.
    void PaintSounder(float glow,bool spare){
        var cord=school[0];var wake=school[1];
        if(cord.Count<2||schoolDim>=.999f)return;
        float t=CurrentAge;
        float fade=Max(EaseInOutQuint(cord.Still/6f),schoolDim);
        float amount=glow*(1-fade);
        if(amount<.01f)return;
        float blur=.061f+.82f*fade;
        float pull=Ease(Portion(Frame,28,36));
        float wave=Sin(PI*Portion(Frame,8,30));
        float width=cord.Width*(1.22f+.15f*wave-.34f*pull);
        bool reverse=Hand<0;
        Span<Vector2> temp=stackalloc Vector2[16];
        var path=temp[..cord.Count];
        for(int j=0;j<path.Length;j++)path[j]=cord.Spine[j]-Main.screenPosition;
        var head=path[0];
        var along=cord.Tangent;
        var momentum=wake.Count>1?wake.Head-wake.Spine[1]:Vector2.Zero;
        float pressure=Unit(momentum.Length()*.038f);
        var drift=momentum.SafeNormalize(along);
        float twist=along.ToRotation()+Hand*(.81f*wave-.34f*pull);
        // Blue enamel falls away into a thin turned wake; golden inlay only
        // crests along the curled end. No continuously hot bar through the face.
        using var bank=new TideFX.Banks(OtherBank());
        TideFX.Trail(path,width,SoundingBlue,amount*.68f,-t*.091f+.71f*pull,blur,false);
        TideFX.Surfing(Sigil.ChoirKeel,path,width*(1.12f+.19f*wave),SoundingGold,
            amount*.74f,t+4*pull,blur,true,reverse,.82f,.42f,Current.Vein);
        TideFX.Infuse(Sigil.ChoirGear,head,new Vector2(33+9*pressure,32-6*pressure),
            twist,SoundingGold,amount*.91f,t,blur,reverse,.72f,Current.Vein);
        if(spare||wake.Count<2)return;
        var slip=temp[..wake.Count];
        for(int j=0;j<slip.Length;j++)slip[j]=wake.Spine[j]-Main.screenPosition;
        TideFX.Trail(slip,9+5*pressure,SoundingGold,amount*(.27f+.34f*pressure),-t*.123f,blur);
        if(wake.Count>=3&&pressure>.09f){
            TideFX.Surfing(Sigil.ChoirKeel,slip,13+13*pressure,SoundingBlue,
                amount*.73f*pressure,t*.83f,.18f+.68f*fade,false,!reverse,.96f,.35f,Current.Fall);
        }
        if(chiming&&cord.Still==0&&pressure>.13f&&(Frame+Seat)%4==0)
            TideFX.Spray(PartSeed^Frame*14281,head,-drift*(.79f+1.32f*pressure),Sigil.SharpSpark,
                SoundingGold,CuePocket.Loose(head,Seat==0?2:1),1.51f,11,4.3f,.066f);
    }
}
