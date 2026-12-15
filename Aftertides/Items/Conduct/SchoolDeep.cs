using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

public sealed partial class WakeFriend
{
    void GlassRay(){
        Articulate(5,Verse==0?13:17);
        float side=Hand*(Verse==0?1:-1);
        float turn=Cos(PI*Ease(Portion(Frame,9,26)));
        Follow(Focus+new Vector2(Hand*turn*112,-94+17*Sin(Phase*1.8f)-Rank%3*17),29,.56f);
        angle+=turn*Hand*.31f;
        elbow=Actor+new Vector2(-7*side,10);
        wing=turn-.46f*schoolStrike;
        Headstrike(elbow);
        if(!chiming)return;
        float ray=Ease(Portion(schoolBeat,4,11));
        // Each reflecting face tilts around its own local caustic. A reflected
        // ray begins only when the incoming ray actually reaches the prism.
        var lens=Focus+new Vector2(side*9,-15+21*ray);
        var outPos=lens+new Vector2(side*(79+18*ray),63-99*ray);
        Sweep(0,elbow,Vector2.Lerp(elbow,lens,.49f)+new Vector2(-8*side,7),lens,17,Min(1,ray*1.85f));
        Sweep(1,lens,lens+new Vector2(49*side,32-49*ray),outPos,16,Unit((ray-.56f)/.44f));
        if(ray>.54f){hammer=lens;Roll(2,outPos,8,false,0,6);}
    }
    void Fox(){
        Articulate(Verse==0?5:4,Verse==0?18:19,7);
        tracks??=new Vector2[16];
        var axis=new Vector2(.91f*Hand,-.41f);
        var bank=Focus-axis*105+Accompany*.45f;
        // Reverse is a traversal of stored world-space paw prints, not a second
        // auto-aim. A target that leaves the line will evade the return.
        if(Verse==0){
            if(schoolBeat==5)hammer=Actor;
            float dash=Ease(Portion(schoolBeat,4,17));
            var now=Bow(hammer,Focus+new Vector2(0,-9),Focus+axis*115,dash);
            Follow(schoolBeat<5?bank:now,39,.72f);
            if(chiming&&schoolCount<tracks.Length)tracks[schoolCount++]=Actor;
            if(!chiming&&schoolBeat>=5&&schoolBeat<=18)schoolCount=0;
        }
        else{
            float p=Ease(Portion(schoolBeat,3,19));
            bool valid=schoolCount>=10;
            if(valid){
                float idx=(1-p)*(schoolCount-1);
                int at=Math.Min(schoolCount-2,(int)idx);
                var dest=Vector2.Lerp(tracks[at],tracks[at+1],idx-at);
                if(schoolBeat>19)dest=Vector2.Lerp(dest,bank,Ease(Portion(schoolBeat,19,27)));
                if(Vector2.DistanceSquared(dest,Actor)>124*124)schoolCount=0;
                Follow(dest,38,.85f);
            }else Follow(bank,30,.41f);
            if(schoolCount==0)chiming=lightOn=false;
        }
        angle=Hand*(-.28f+.17f*Cos(Phase*3.7f));
        schoolPose.X+=.2f*Unit(Projectile.velocity.Length()/20);
        elbow=Actor-axis*6;
        Headstrike(Actor);
        wing=Sin(Phase*2.5f)*.34f+Rake;
        if(chiming)Roll(0,Actor,38,true,0,8);
    }
    void Bellows(){
        Articulate(5,Verse==0?15:19,7);
        float side=Hand*(Verse==0?1:-1);
        float take=schoolGather*(1-schoolStrike);
        float blow=schoolStrike*(1-schoolDim);
        // Undulating eel has two different concertina endpoints. Offset the
        // second rising vent by a few ticks rather than drawing three bars.
        Follow(Focus+new Vector2((48+19*take+Rank%4*14)*Hand,72+12*Cos(Phase)),26,.46f);
        angle+=.31f*side*Sin(Phase);
        schoolPose+=new Vector2(-.21f*take+.12f*blow,.14f*take-.12f*blow);
        elbow=Actor+new Vector2(-10*Hand,-8);
        Headstrike(elbow);
        wing=(1-take)*.54f-side*blow*.33f;
        if(!chiming)return;
        var lip=Focus+new Vector2(-41*Hand+12*side,-123);
        var mid=Focus+new Vector2(-19*Hand,24);
        Sweep(0,elbow,mid,lip,21,Ease(Portion(schoolBeat,4,13)));
        Sweep(1,elbow+Vector2.UnitX*Hand*7,mid+Vector2.UnitX*46*side,
            lip+new Vector2(31*side,47),13,Ease(Portion(schoolBeat,6,15)));
    }
    void Peacock(){
        Articulate(Verse==0?6:5,Verse==0?16:19,7);
        float spread=Ease(Portion(schoolBeat,schoolCut-1,schoolRest));
        float fold=Verse==0?spread:1-spread;
        wing=fold*(1.02f+Rake*.31f);
        angle=0;
        var perch=Focus+new Vector2(-Hand*(86+Rank%3*11),8+14*Sin(Phase));
        Follow(perch,27,.57f);
        angle+=-.14f*Hand*fold;
        elbow=Actor+new Vector2(Hand*8,-4);
        Headstrike(elbow);
        if(!chiming)return;
        var spine=(Focus-elbow).SafeNormalize(new Vector2(Hand,0));
        float len=Math.Clamp(Vector2.Distance(elbow,Focus)+39,72,182);
        float ready=Verse==0?Ease(Portion(schoolBeat,5,10)):1;
        float lift=.09f*Sin(Phase*1.8f);
        // Three flexing strokes, not 7 rays plus a 325px-wide background cameo.
        // A deliberate gap at the outer edges lets very small mobs slip through.
        for(int j=0;j<3;j++){
            float bearing=j==0?lift:j==1?Hand*(-.11f-wing*.65f):Hand*(.13f+wing*.51f);
            float reach=len*(j==0?1.08f:j==1?.94f:.88f);
            var barb=elbow+spine.RotatedBy(bearing)*reach;
            var curve=elbow+spine.RotatedBy(bearing*.67f-.20f*Hand)*reach*.52f;
            Sweep(j,elbow,curve,barb,j==0?18:12,ready);
        }
    }
    void Tern(){
        Articulate(4,Verse==0?12:15);
        float drift=Tau*U*Hand+Rake;
        Follow(Focus+new Vector2(108*Cos(drift),82*Sin(drift)),31,.56f);
        angle+=.31f*Hand*Sin(Phase*2);
        wing=.52f*Cos(drift*3);
        var along=Ray(.18f+Verse*PI*.5f)*Hand;
        var across=Side(along);
        float u=Ease(Portion(schoolBeat,3,schoolRest));
        var comb=Focus+across*(64-130*u);
        elbow=comb-along*106;
        // During the interval before touch the bearing opens out of the shuttle;
        // it is never the disconnected crosshair of the old polar grid.
        Headstrike(elbow);
        if(!chiming)return;
        var far=comb+along*124;
        Sweep(0,elbow,comb+across*(17*Cos(PI*u)),far,20,EaseOutExpo(Portion(schoolBeat,3,11)));
        if(school[0].Count>=2)Roll(1,school[0].Head,12,false,0,8);
    }
    void Homes(){
        Articulate(5,Verse==0?15:17);
        float side=Hand*(Verse==0?1:-1);
        float enter=Ease(Portion(schoolBeat,4,schoolRest));
        float pitch=Sin(Phase*.86f);
        // The second body follows a different current to the first; its blue
        // tide crosses the last warm wake below rather than copying its lane.
        var dock=Focus+new Vector2(side*98,-61+16*pitch+Rake*27);
        Follow(dock,37,.54f);
        angle+=side*pitch*.21f;
        elbow=Actor+new Vector2(-side*12,4);
        if(schoolBeat==5)hammer=elbow;
        Headstrike(elbow);
        wing=.41f*Cos(enter*PI);
        if(!chiming)return;
        var end=Focus+new Vector2(-side*102,47+13*pitch);
        var mid=Focus+(Focus-hammer)*.52f+(Focus-end)*.52f;
        var fish=Bow(hammer,mid,end,enter);
        Roll(0,fish,31,true,0,11);
        Roll(1,fish+new Vector2(side*7,7*Sin(PI*enter)+6),9,false,0,6);
    }
}
