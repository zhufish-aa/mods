// 14F. Uncommanded players of the chorus. Room for one eave, one lighthouse:
// the other calves carry raindrops, and the other owls have short reading lamps.
// Nothing in this file changes collision while another score owns the actor.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

public sealed partial class WakeFriend
{
    bool rainLive,watchLive;
    bool rallied,visiblePier,metWall;
    int ensembleFrame,ensembleMark=-1,wetCount,shutters;
    Vector2 lensTip,wick,previousLens;
    Vector2[] beads;
    int Seat=>Math.Max(0,Projectile.minionPos);
    int PartSeed=>unchecked(Projectile.identity*930271^Projectile.owner*750727^Slot*524287);
    float Hand=>((Seat&1)==0?1:-1);
    float CurrentAge=>Projectile.ai[2]+Seat*7.23f;
    static readonly Spectrum NightRain=new(new(11,35,64),new(40,188,233),new(241,255,254));
    static readonly Spectrum SunRain=new(new(40,23,44),new(255,134,96),new(255,247,202));
    static readonly Spectrum CopperLamp=new(new(58,19,32),new(248,153,37),new(255,242,189));
    static readonly Spectrum PealLamp=new(new(17,50,59),new(82,212,201),new(246,255,204));
    // Suppress stale paths on retarget, synchronisation, long return and score handoff.
    void CutChorus(){
        rallied=visiblePier=false;RestSchool();ensembleMark=-1;wetCount=ensembleFrame=shutters=0;
    }
    void BeginBar(NPC subject,int frame){
        if(subject.whoAmI!=ensembleMark||frame!=ensembleFrame+1||frame==1){
            wetCount=0;visiblePier=false;shutters=0;
            rallied=frame==1;
        }
        ensembleMark=subject.whoAmI;
        ensembleFrame=frame;
    }
    static float Portion(int age,int begin,int end)=>Unit((age-begin)/(float)(end-begin));
    // The former cameo was 181px per whale and all minions aimed at y=-166.
    // Lay out a scalloped shoal; compact drops trace from the actual moving fin.
    void CarryRain(NPC subject,int frame){
        rainLive=true;
        BeginBar(subject,frame);
        int lane=Seat/2;
        float pulse=CurrentAge*.093f;
        float x=Hand*(68+42*(lane%4)+Sin(pulse)*12+17*Sin(Hand*.9f+lane*.82f));
        float y=-62-27*(lane%2)-23*(lane/4)+Cos(pulse*.83f)*13+Hand*10
            -13*Sin(lane*2.1f+pulse*.57f);
        float pump=EaseInCubic(Portion(frame,1,8))*(1-EaseOutExpo(Portion(frame,8,17)));
        Follow(subject.Center+new Vector2(x,y-12*pump),28,.42f);
        angle+=Hand*(.16f*pump-.13f*Sin(pulse*.71f));
        wick=Projectile.Center+new Vector2(-Hand*10,9).RotatedBy(angle);
        // A minion that has only just arrived must not damage a target along
        // a world-spanning connector, even when synchronised mid-note.
        if(frame==9&&Vector2.DistanceSquared(wick,subject.Center)>297*297)rallied=false;
        if(!rallied||frame<9||frame>33)return;
        float u=Portion(frame,8,33);
        float gravity=u*u*(1.98f-.98f*u);
        var dim=new Vector2(Hand*Min(15,subject.width*.21f),Min(subject.height*.28f,32));
        var end=subject.Center+dim;
        // t=.72 coincides with the enemy; thereafter the bead visibly splashes below.
        float wash=Unit((u-.72f)/.28f);
        var head=Vector2.Lerp(wick,end,Min(1,gravity*1.52f))
            +new Vector2(Hand*(Sin(u*PI)*23-21*wash*wash+7*Sin(u*Tau)),45*wash*wash-18*Sin(PI*Unit(u*1.29f)));
        if(wetCount>0&&Vector2.DistanceSquared(beads[0],head)>91*91){
            wetCount=0;rallied=false;return;
        }
        beads??=new Vector2[12];
        var old=wetCount>0?beads[0]:wick;
        if(wetCount==0){beads[0]=wick;wetCount=1;}
        int used=Math.Min(wetCount,beads.Length-1);
        Array.Copy(beads,0,beads,1,used);
        beads[0]=head;
        wetCount=used+1;
        if(frame>=11&&frame<32)Thread(old,head,24,0);
    }
    void PaintRain(){
        var body=Projectile.Center-Main.screenPosition;
        var spout=wick-Main.screenPosition;
        float f=CurrentAge,light=Glass.Quiet?.53f:.81f;
        float hold=EaseInCubic(Portion(Frame,1,8));
        float fold=EaseInOutQuint(Portion(Frame,10,19));
        float halo=(.22f+.62f*hold)*(1-fold)*light;
        if(rallied&&halo>.005f){
            var cap=body+new Vector2(3*Hand,-12-6*hold).RotatedBy(angle);
            TideFX.Stamp(Sigil.SmokePuff,cap,new Vector2(42,23),angle,NightRain,.6f*halo,f*.037f,.04f);
            TideFX.Infuse(Sigil.ChoirRoof,cap,new Vector2(41+19*hold,28-11*fold),angle*.58f,
                NightRain,halo,f,.05f+.81f*fold,Hand<0,.32f,Current.Vein);
            TideFX.Infuse(Sigil.Ghostlight,spout,new Vector2(11+7*hold,17+8*hold),angle,
                NightRain,.84f*halo,-f,.04f+.69f*fold,Hand<0,.73f,Current.Fall);
        }
        DrawBody(Main.spriteBatch,.98f);
        if(!rallied||wetCount<2)return;
        float enter=EaseOutExpo(Portion(Frame,8,16));
        float die=EaseInOutQuint(Portion(Frame,32,40));
        float alpha=light*enter*(1-die);
        if(alpha<.003f)return;
        Span<Vector2> path=stackalloc Vector2[12];
        for(int i=0;i<wetCount;++i)path[i]=beads[i]-Main.screenPosition;
        Vector2 dir=(path[0]-path[1]).SafeNormalize(Vector2.UnitY);
        var head=path[0];
        float width=(15+6*enter)*(1-.85f*die);
        float loss=.044f+.69f*die;
        TideFX.Trail(path[..wetCount],width,NightRain,alpha,-.087f*f,loss);
        TideFX.Infuse(Sigil.Foam,head,new Vector2(width*1.24f,width*1.53f),dir.ToRotation()-PI*.5f,
            NightRain,alpha,f,loss,Hand<0,.7f,Current.Fall);
        if(Frame is >=9 and <=11)TideFX.Flash(path[wetCount-1],34,NightRain,Frame-9,light*.68f);
        if(Frame is >=26 and <=39){
            float s=EaseOutExpo(Portion(Frame,25,36));
            var seat=path[Math.Min(wetCount-1,Math.Max(0,Frame-26))];
            TideFX.Infuse(Sigil.Crest,seat-dir*5,new Vector2(29+33*s,16+15*s),.27f*Hand*(s-.33f),
                NightRain,.6f*alpha,-f,loss,Hand<0,.85f,Current.Breaker);
            if(Frame==26&&!Glass.Quiet)TideFX.Spray(PartSeed,seat,dir*.7f-Vector2.UnitY*2.1f,
                Sigil.Foam,NightRain,4,2.8f,13,7,.19f);
        }
        if(Frame%6==4&&Frame<28&&!Glass.Quiet)
            TideFX.Spray(PartSeed^Frame,head,-dir*.71f,Sigil.SharpSpark,SunRain,2,1.1f,9,3.7f,.12f);
    }

    void WatchPier(NPC subject,int frame){
        watchLive=true;
        BeginBar(subject,frame);
        int lane=Seat/2;
        float pulse=CurrentAge*.077f;
        float x=Hand*(72+39*(lane%4)+Sin(pulse)*11);
        float y=-18-45*(lane%2)+53*(lane/2%2)+Cos(pulse+lane)*17+Hand*11;
        Follow(subject.Center+new Vector2(x,y),33,.46f);
        angle+=.21f*Hand*Cos(.13f*frame+lane*.8f);
        wick=Projectile.Center+new Vector2(-Hand*11,4).RotatedBy(angle);
        previousLens=lensTip;
        shutters=frame<=16?frame:frame-16;
        int end=frame<=16?14:17;
        float u=Ease(Portion(shutters,5,end));
        var delta=subject.Center-wick;
        var n=delta.SafeNormalize(new Vector2(-Hand,0));
        float lean=Hand*(Verse==0?1:-1);
        var ray=n.RotatedBy(lean*(.56f-1.12f*u));
        // Ordinary owls own only a small lamp centered on their individual perch.
        // Distinct perches, asynchronous shutters and the 230px hard reach keep the
        // command's distant ground scan unique. The lens is covered on long returns.
        float reach=Min(230,delta.Length()+32);
        lensTip=wick+ray*reach;
        visiblePier=rallied&&shutters>=5&&shutters<=end&&delta.LengthSquared()<270*270;
        metWall=false;
        if(!visiblePier)return;
        lensTip=CloseWater.End(wick,ray,reach,out metWall);
        if(Vector2.DistanceSquared(lensTip,wick)<25){visiblePier=false;return;}
        Thread(wick,lensTip,19,4);
    }
    void PaintPier(){
        var lamp=wick-Main.screenPosition;
        var ray=(lensTip-wick).SafeNormalize(Vector2.UnitY);
        float f=CurrentAge,alpha=Glass.Quiet?.34f:.53f;
        float hold=EaseInCubic(Portion(shutters,0,5));
        float turn=EaseOutExpo(Portion(shutters,4,11));
        int end=Verse==0?14:17;
        float seal=EaseInOutQuint(Portion(shutters,end-1,end+5));
        float opening=(.49f+.48f*hold)*(1-seal)*alpha;
        float tilt=ray.ToRotation();
        var metal=Verse>0?PealLamp:CopperLamp;
        // Two tapered iridescent ear tufts, one folded away from the scanning side.
        // A feather flexes at its root when that owl's shutter opens.
        var roost=Projectile.Center-Main.screenPosition;
        float flap=Sin(f*.25f);
        if(!Glass.Quiet)for(int side=-1;side<=1;side+=2){
            float fold=side*Hand<0?hold*(1-seal):.21f;
            float lean=side*(.55f+.42f*fold+.17f*flap)+angle;
            var wing=roost+new Vector2(side*(14+5*fold),-5-4*flap).RotatedBy(angle);
            TideFX.Infuse(Sigil.Feather,wing,new Vector2(14+9*fold,31+6*flap),lean,
                metal,.41f+fold*.11f,f+side,.17f,side<0,.51f,Current.Vein);
        }
        DrawBody(Main.spriteBatch,.92f);
        if(!rallied||opening<.003f)return;
        TideFX.Stamp(Sigil.SmokePuff,lamp,new Vector2(31,29),angle,metal,.72f*opening,.061f*f,.1f);
        TideFX.Infuse(Sigil.ChoirBeacon,lamp,new Vector2(23+11*turn,35-7*seal),.15f*Hand+.2f*angle,
            metal,.9f*opening,-f,.04f+.7f*seal,Hand<0,.32f,Current.Vein);
        if(!visiblePier)return;
        if(shutters<8)TideFX.Flash(lamp,32,metal,shutters-5,.62f*alpha);
        var foot=lensTip-Main.screenPosition;
        var n=Side(ray);
        float sweep=shutters<6?0:Math.Clamp(Vector2.Dot(lensTip-previousLens,n),-28,28);
        Span<Vector2> shaft=stackalloc Vector2[9];
        for(int j=0;j<shaft.Length;j++){
            float u=j/8f;
            shaft[j]=Vector2.Lerp(foot,lamp,u)+n*Sin(PI*u)*(1.6f*Sin(7*u-.21f*f)-sweep*.081f);
        }
        float bevel=.13f+.24f*(1-turn);
        TideFX.Surfing(Sigil.ChoirKeel,shaft,17+6*turn,metal,.92f*opening,.16f*f,bevel,
            true,Hand<0,.94f,.47f,Current.Spill);
        TideFX.Trail(shaft,7+4*turn,metal,.81f*opening,.19f*f,bevel,true);
        TideFX.Infuse(Sigil.Ghostlight,lamp+ray*7,new Vector2(21,36),tilt-PI*.5f,
            metal,opening,-f,bevel,Hand<0,.74f,Current.Spill);
        var shape=metWall?Sigil.Fissure:Sigil.Feather;
        TideFX.Infuse(shape,foot,new Vector2(metWall?36:22,19),tilt+PI*.5f,
            metal,.91f*opening,f,bevel,Hand<0,.6f,Current.Spill);
        if(shutters%5==1&&!Glass.Quiet){
            var wind=-ray*(metWall?2:.65f)-n*(sweep*.049f);
            TideFX.Spray(PartSeed^shutters,foot,wind,metWall?Sigil.Shard:Sigil.SharpSpark,metal,
                metWall?4:2,metWall?2.9f:1.4f,10,5,metWall?.21f:.018f);
        }
    }
}
