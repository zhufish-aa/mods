using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using System;
using T=Terraria.Main;
namespace HarbourCheck;
public sealed partial class Studio
{
    partial void SunTrial(int serial)
    {
        if(serial==9) Insolation();
        else SoundingTrial(serial);
    }
    partial void SoundingTrial(int serial);
    static void ShadeRun(NPC boss,int choice,int when,ref int step,ref bool jump)
    {
        int act=State(boss,"MoveIndex"),t=State(boss,"Frame");
        int face=Math.Sign(boss.Center.X-sailor.Center.X);
        int seal=boss.ai[1]>0?80:91;
        if(act==1) {
            if(choice==1 && t>=when && t<seal+7) {
                float dx=boss.Center.X-sailor.Center.X;
                if(Math.Abs(dx)>11)step=Math.Sign(dx-sailor.velocity.X*4.4f);
            }
            if(choice==2) {
                int lockAt=State(boss,"Count")>1 ? 58 : seal;
                if(t>=lockAt-5 && t<lockAt+55)step=-face;
            }
            if(choice==3 && t>=seal+2 && t<seal+31) {
                step=face;jump=true;
            }
        }
        if(act==2) {
            jump=t is >=23 and <53;
            if(t>=21 && t<47)step=face;
        }
        if(act==3) {
            if(t>=41 && t<81)step=-face;
            if(t>=70 && t<97)jump=true;
        }
        if(act==4) {
            if(t>=51 && t<83) step=face;
            if(t>=58 && t<88) jump=true;
        }
    }
    void Insolation()
    {
        foreach(int side in new[]{1,-1})
        foreach(int phase in new[]{0,1}) {
            int success=0,early=0,latest=0;
            int escapes=0,first=-1,endStep=-1;
            for(int dt=-11;dt<=6;dt++) {
                var n=FightAt(9,side,phase);
                int hits=0,shield=0;bool complete=false;
                for(int t=0;t<440;t++) {
                    int f=State(n,"Frame");
                    int seal=State(n,"Count")>1?58:phase==0?91:80;
                    bool move=f>=seal+dt && f<seal+56;
                    Keys(move?-side:0,false);
                    AdvanceCast(true); Bounds();
                    foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is ZenithBeam && q.ai[2]==0) {
                        ++hits;shield+=(int)q.ai[1];
                    }
                    if(State(n,"MoveIndex")==2) { complete=true;break; }
                }
                if(ReadNum("TRACE",0)==2) Log($"Lane {phase} {dt} hits {hits} times {string.Join(",",hurt.ConvertAll(k=>k[0]))}");
                Check(complete,"incomplete eclipse");
                if(hurt.Count==0 && hits==phase+1 && shield==0) {
                    if(escapes==0)first=dt;
                    endStep=dt;
                    ++escapes;
                }
            }
            Log($"Sprint {side} P{phase} first {first} last {endStep} count {escapes}");
            Check(escapes>=13 && first<=-9 && endStep>=1,"no ordinary exit under the sun");
            for(int begin=33;begin<=64;begin++) {
                var n=FightAt(9,side,phase);
                int covered=0,open=0,bolts=0;
                for(int t=0;t<357;t++) {
                    int step=0; bool jump=false;
                    ShadeRun(n,1,begin,ref step,ref jump);
                    Keys(step,jump);
                    AdvanceCast(true); Bounds();
                    if(Exposure(n)>1.5f)open++;
                    foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is ZenithBeam && q.ai[2]==0) {
                        bolts++;covered+=(int)q.ai[1];
                    }
                    if(State(n,"MoveIndex")==2)break;
                }
                if(covered==1 && bolts==1 && open>=51 && hurt.Count==0) {
                    ++success;
                    if(early==0)early=begin;
                    latest=begin;
                } else if(ReadNum("TRACE",0)==1 && side==1)
                    Log($"Sun step P{phase} choice {begin}, covered {covered} bolts {bolts} open {open} hurt {hurt.Count}");
            }
            Log($"Noon side {side} P{phase} shade starts {success} range {early}..{latest}");
            Check(success>=8,"no cover timing");
            foreach(int setup in new[]{0,1,2,3,4}) {
                try {
                    for(int i=anchor-68;i<=anchor+68;i++) {
                        if(setup==1) {
                            var tile=T.tile[i,pier];
                            tile.ResetToType(TileID.Platforms);tile.TileFrameX=18;tile.TileFrameY=0;
                        } else if(setup==2) {
                            T.tile[i,pier-17].ResetToType(TileID.Stone);
                        }
                    }
                    var n=FightAt(9,side,phase);
                    int ordinary=0,rays=0,wave=0,stones=0,horns=0,reflected=0,opening=0,damage=0;
                    int how=setup switch {0=>0,3=>2,_=>1};
                    for(int t=0;t<819;t++) {
                        int run=0;bool jump=false;
                        ShadeRun(n,how,35,ref run,ref jump);
                        if(setup==4 && t>=15 && t<=49)jump=true;
                        Keys(run,jump);
                        sailor.statLife=sailor.statLifeMax2;
                        AdvanceCast(true);Bounds();
                        int act=State(n,"MoveIndex");
                        if(act==1 && State(n,"Count")>1+phase)break;
                        if(act==1)damage=hurt.Count;
                        if(Exposure(n)>1.5f)opening++;
                        foreach(var q in T.ActiveProjectiles) if(q.ai[2]==0) {
                            switch(q.ModProjectile) {
                                case ZenithBeam ray:
                                    rays++;reflected+=(int)q.ai[1];
                                    var end=(Vector2)typeof(ZenithBeam).GetField("end",All).GetValue(ray);
                                    if(q.ai[1]==1)Check(end.Y<n.Center.Y && end.Y>=n.Center.Y-42,"undercut shell");
                                    if(q.ai[1]==0 && setup==0 && rays==1)Check(Math.Abs(end.Y-pier*16)<.27f,"pier leak");
                                    break;
                                case StormLimb: horns++;break;
                                case Daystone: stones++;break;
                                case StormRound:
                                    if(act==3)wave++;
                                    else if(act==1)ordinary++;
                                    break;
                            }
                        }
                    }
                    Log($"Shaft side {side} P{phase} scene {setup} blocked {reflected}/{rays} exposed {opening} hurt {damage} shards {ordinary} lift {horns} strafing {wave} solar {stones}");
                    bool high=(bool)TypeOf("HighNoon").GetField("aloft",All).GetValue(Fight(n));
                    int volley=high?(phase==0?18:32):(phase==0?12:20);
                    Check(wave==volley && horns==1+phase && stones==1,"scarab loop incomplete");
                    if(setup==0)Check(rays==1+phase && reflected==0 && opening==0 && ordinary>0 && damage>0,"standing sequence");
                    if(setup==3)Check(reflected==0 && ordinary>=6 && damage==0 && rays==phase+1,"lateral escape");
                    if(setup is 1 or 2 or 4)Check(reflected==1 && opening>=53 && rays==1 && damage==0,"shadow did not block column");
                } finally {
                    for(int i=anchor-68;i<=anchor+68;i++) {
                        T.tile[i,pier].ResetToType(TileID.WoodBlock);
                        T.tile[i,pier-17].ClearEverything();
                    }
                }
            }
        }
    }
}
