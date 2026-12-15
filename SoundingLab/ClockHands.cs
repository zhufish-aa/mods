using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using static System.MathF;
using T=Terraria.Main;
namespace SoundingLab;

// Advisory sampler, not compiled into Aftertides. It can ask for what is on
// the screen at this instant only. One observation per five game ticks. No
// reading from boss.ai, its HP thresholds or unpublished target positions.
public sealed partial class Probe
{
    sealed class Loom
    {
        public Vector2[] current=new Vector2[13], prior=new Vector2[13];
        public int recent=-1, previous=-1, points;
        public float width;
        public bool active;
        public string kind;
        public bool Update(CantataNote lace,Vector2 hero,int tick)
        {
            (current,prior)=(prior,current);
            int n=lace switch{
                GreatCircle sun=>sun.Contour(current),
                CanticleSeed vessel=>vessel.Contour(current),
                _=>0
            };
            if(n<=0)return false;
            float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue;
            for(int i=0;i<n;i++){
                var d=current[i]-hero;
                minX=Min(minX,d.X);minY=Min(minY,d.Y);maxX=Max(maxX,d.X);maxY=Max(maxY,d.Y);
            }
            if(minX>W*.5f||maxX<-W*.5f||minY>H*.5f||maxY<-H*.5f)return false;
            previous=n==points?recent:-1;recent=tick;
            points=n;width=lace.Projectile.width*.5f;
            kind=lace.Voice;active=lace.Live;
            return true;
        }
        // "weave" only. Estimate a fan's advance from successive *drawn*
        // contours. Intersect the entire five-tick sweep for fast grains.
        static float Gap(Vector2 v,Vector2 w){
            var d=w-v;
            return (v+d*Math.Clamp(-Vector2.Dot(v,d)/Max(1,d.LengthSquared()),0,1)).Length();
        }
        public float ThreadRisk(Vector2 origin,ReadOnlySpan<Vector2> route){
            float worst=0;
            bool delta=previous>=0&&recent-previous==5;
            bool knife=kind is "Sail" or "Cut";
            bool tooth=kind=="Tooth"&&!active;
            bool fan=kind is "Watch" or "Northglass" or "Halo" or "Lantern";
            Vector2 toothUnit=Vector2.Zero;
            float toothLaunch=0;
            if(tooth){
                Vector2 needle=current[1]-current[0];
                toothUnit=needle.SafeNormalize(Vector2.UnitX);
                // The white glint lengthens by ~16 px before a tooth opens.
                // Its visible length is our only timing information.
                toothLaunch=5.7f*(1-Cbrt(Math.Clamp((needle.Length()-19)/16,0,1)));
            }
            float radius=knife?70:width+18f;
            float buffer=knife?45:points>1?35:24;
            float horizon=knife||!delta?0:kind switch{
                "Gate"=>3.8f,"Sextile" or "Equator"=>4.5f,
                "Hand"=>1.4f,"Tooth"=>5.5f,_=>5.4f};
            if(!active&&!fan&&points>1||kind is "Corona" or "Arch" or "Spout")horizon=0;
            var last=current[0]-origin;
            bool swept=kind is "Koi";
            Vector2 axis=fan?current[1]-current[0]:Vector2.Zero;
            float turn=0;
            if(fan&&delta){
                var before=prior[1]-prior[0];
                turn=Atan2(before.X*axis.Y-before.Y*axis.X,Vector2.Dot(before,axis));
                turn=Math.Clamp(turn,-.17f,.17f);
            }
            for(int i=0;i<route.Length;i++){
                int j=i+1;
                float travel=Min(j,horizon);
                Vector2 point=route[i],v0=current[0]+(current[0]-prior[0])*travel;
                float dst;
                if(tooth){
                    if(j<toothLaunch-1.8f)continue;
                    float run=Max(0,j-toothLaunch);
                    float p=49+run*(195+18*run);
                    var basePoint=current[0]-point;
                    dst=Gap(basePoint+toothUnit*Max(0,p-380),basePoint+toothUnit*(p+125));
                }else if(points==1){
                    Vector2 ahead=v0-point;
                    var start=swept&&delta?last-1.2f*(current[0]-prior[0]):last;
                    dst=Gap(start,ahead);last=ahead;
                }else if(fan){
                    dst=Gap(v0-point,v0+axis.RotatedBy(turn*travel)-point);
                }else{
                    dst=float.MaxValue;
                    for(int m=1;m<points;m++){
                        var v1=current[m]+(current[m]-prior[m])*travel;
                        dst=Min(dst,Gap(v0-point,v1-point));v0=v1;
                    }
                }
                if(dst>radius+buffer)continue;
                float risk=dst<radius?.87f+1.01f*(radius-dst)/radius:
                    .46f*(radius+buffer-dst)/buffer;
                float weight=active?152f/(.56f+.28f*j):
                    knife?17*(2+i):tooth?114:points==1?2:kind=="Corona"?14+10*i:8+5*i;
                worst=Max(worst,risk*weight);
            }
            return worst;
        }
        public float Cost(ReadOnlySpan<Vector2> route)
        {
            float worst=0;
            bool delta=previous>=0&&recent-previous==5;
            float horizon=kind switch{"Cut" or "Tooth"=>0,"Gate"=>3.7f,"Equator" or "Sextile"=>4.1f,_=>4.6f};
            float radius=kind switch{"Cut"=>71,"Tooth"=>19,"Hand"=>25,_=>width+17};
            for(int i=0;i<route.Length;i++){
                int j=i+1;
                float travel=delta?Min(j,horizon):0;
                Vector2 point=route[i],v0=current[0]+(current[0]-prior[0])*travel;
                float dst=points==1?Vector2.Distance(v0,point):float.MaxValue;
                for(int m=1;m<points;m++){
                    Vector2 v1=current[m]+(current[m]-prior[m])*travel;
                    var diff=v1-v0;
                    float q=Math.Clamp(Vector2.Dot(point-v0,diff)/Max(1,diff.LengthSquared()),0,1);
                    dst=Min(dst,Vector2.Distance(point,v0+diff*q));v0=v1;
                }
                // Consider the hero's 42px height as well as width. Near
                // misses are cheaper than being in the centre of a seam.
                float risk=dst<radius?1.2f+(radius-dst)/radius:
                    dst<radius+30?.27f*(radius+30-dst)/30f:0;
                float weight=active?(7-i)*17.5f:kind=="Cut"?17*(2+i):kind=="Tooth"?9*(1+i):1.7f*(1+i);
                worst=Max(worst,risk*weight);
            }
            return worst;
        }
    }
    readonly Dictionary<CantataNote,Loom> dialRow=new();
    readonly List<Loom> visibleLace=new();
    readonly List<CantataNote> fadedLace=new();
    string dialWatch;
    bool Weaving(int id)=>(id is >=16 and <=19 or >=10 and <=12)&&dialWatch=="weave";
    bool Track(int id)=>id==19&&(dialWatch is "see" or "dance" or "turn")||Weaving(id);
    void SeeDial(Player hero,int step)
    {
        if(step==0){dialRow.Clear();visibleLace.Clear();}
        fadedLace.Clear();visibleLace.Clear();
        foreach(var pair in dialRow)if(step-pair.Value.recent>15)fadedLace.Add(pair.Key);
        foreach(var piece in fadedLace)dialRow.Remove(piece);
        foreach(var p in T.ActiveProjectiles){
            if(!p.hostile||p.ModProjectile is not CantataNote lace)continue;
            if(!((lace is GreatCircle or CanticleSeed)&&dialWatch=="weave"))continue;
            if(!dialRow.TryGetValue(lace,out Loom shape))shape=dialRow[lace]=new Loom();
            if(shape.Update(lace,hero.Center,step))visibleLace.Add(shape);
        }
    }
    float SeeCost(ReadOnlySpan<Vector2> positions,float best)
    {
        float price=0;
        foreach(var visible in visibleLace){
            price+=visible.Cost(positions);
            if(price>best)break;
        }
        return price;
    }
    // A second, deliberately separate controller. No changes to damage,
    // equipment, touch invulnerability or missiles. Reconsider 6 directions
    // every five world ticks, and plan for a possible key release or reversal
    // near the middle of each 30-tick interval. Flight is approximated from
    // observed positions in the common Solar wing fixture.
    (int,bool) WeaveKeys(Player a,NPC n,Vector2 home,int wish,bool lift,int old,bool oldLift,int school){
        Vector2 origin=a.Center;
        bool grounded=Abs(a.velocity.Y)<.003f&&Abs(home.Y-origin.Y)<3;
        bool fly=a.wingTimeMax>0&&a.wingTime>6;
        bool orbit=false;
        foreach(var v in visibleLace)if(v.kind is "Hand" or "Ripple"){orbit=true;break;}
        float best=float.MaxValue;
        int chosen=wish;bool press=lift;
        Span<Vector2> at=stackalloc Vector2[6];
        for(int plan=0;plan<36;plan++){
            int first=plan%6,second=plan/6;
            int mx=first%3-1;bool lift0=first>=3;
            float cost=(mx==old?0:1)+(lift0==oldLift?0:1)+(mx==wish?0:1)+
                (mx==0?1:0)+(first==second?0:3);
            Vector2 w=origin,v=a.velocity;
            bool prev=oldLift;
            int spring=grounded?0:a.jump;
            for(int i=0;i<6;i++){
                int input=i<2?first:second;
                int move=input%3-1;
                bool up=input>=3;
                for(int j=0;j<5;j++){
                    bool floor=w.Y>=home.Y-2&&Abs(v.Y)<.01f;
                    float accel=move==0?(floor?.20f:.10f):
                        floor?.133f:v.X*move<0?.534f:Abs(v.X)<5?.334f:.133f;
                    v.X+=Math.Clamp(move*9.12f-v.X,-accel,accel);
                    if(up&&!prev&&floor)spring=13;
                    if(up&&spring>0){v.Y=-4.61f;spring--;}
                    else if(up&&fly&&!floor)v.Y=Max(-7.2f,v.Y-(v.Y>.13f?.985f:v.Y> -4.90f?.285f:.135f));
                    else {spring=0;v.Y=Min(10,v.Y+.40f);}
                    prev=up;w+=v;
                    if(w.Y>=home.Y){w.Y=home.Y;v.Y=0;}
                }
                at[i]=w;
                float dx=Abs(w.X-home.X);
                if(dx>509)cost+=(dx-509)*.56f;
                if(w.Y<home.Y-241)cost+=(home.Y-241-w.Y)*.49f;
                if(i==5){
                    float d=Vector2.Distance(w,n.Center);
                    cost+=Max(0,d-(school==0?267:400))*.055f+dx*.006f;
                    if(orbit)cost+=.41f*Max(0,240-d);
                    if(!fly&&w.Y<home.Y-6)cost+=8;
                }
            }
            if(cost>=best)continue;
            foreach(var contour in visibleLace){
                cost+=contour.ThreadRisk(origin,at);
                if(cost>=best)break;
            }
            if(cost<best){best=cost;chosen=mx;press=lift0;}
        }
        return(chosen,press);
    }
    // Two distinct controls for a diagnostic contrast: "pass" holds still;
    // "see" obeys the same six action plan as the whole roster. "dance"
    // adds the elementary response to a visible figure as it is written.
    void ReadClockKeys(int k,int id,Player p,NPC n,Vector2 home,ref int x,ref bool up)
    {
        if(id!=19)return;
        if(dialWatch=="pass"){x=0;up=false;return;}
        if(!Track(id)||dialWatch=="see")return;
        if(k%5!=0)return;
        float y=home.Y-p.Center.Y;
        var v=p.velocity;
        bool low=y<85&&v.Y>-4,still=p.wingTime>7;
        foreach(var item in visibleLace){
            if(item.kind=="Sextile"){
                // An intact hexagram has an obvious, sheltered eye.
                if((dialWatch=="dance"||dialWatch=="weave")&&visibleLace.Count<=6){
                    if(k-dialStar>20)eyeOfStar=p.Center;
                    dialStar=k;
                    var rel=eyeOfStar-p.Center;
                    x=Math.Sign(rel.X-v.X*9);
                    up=rel.Y-v.Y*6< -60&&still;
                }
                return;
            }
            if(item.kind=="Cut"){
                var span=item.current[1]-item.current[0];
                Vector2 d=span.SafeNormalize(Vector2.UnitX);
                var line=p.Center-item.current[0];
                float side=Vector2.Dot(line,new Vector2(-d.Y,d.X));
                if(Abs(d.Y)>.81f){
                    if(Abs(side)<134)x=side*d.Y>0?-1:1;
                    up=false;
                }else if(Abs(side)<134){
                    if(low||side*d.X<0&&y<215&&still)up=true;
                    else if(y>155)up=false;
                    if(Abs(d.Y)>.23f)x=Math.Sign((up?1:-1)*d.Y*d.X);
                }
                return;
            }
        }
    }
    int dialStar=-999;
    Vector2 eyeOfStar;
}
