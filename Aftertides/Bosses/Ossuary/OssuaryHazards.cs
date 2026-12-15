using Microsoft.Xna.Framework;
using System;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

public sealed partial class GreatCircle
{
    // Same dimensions as the Gothic Bone-Rib Cathedral Sanctuary in Source/refuge.py.
    const float ShadeWidth=176, ArchHeight=148, ArchRise=82, CurtainWidth=1680, CurtainHeight=1280;

    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        if(owner!=17||!SurgeFragments.Watches(target.whoAmI))return;
        Vector2 direction=Longbow?Bow(age,1)-Bow(age,0):Projectile.velocity;
        SurgeFragments.Spawn(target.Center,direction.SafeNormalize(course),owner,SurgeFragments.Hit,Host);
    }

    void ShoreHazard(Vector2 camera,int t)
    {
        if(Instrument==SunMark.Shelter){
            TideFX.Prism("Refuge",age+call,dock-camera,Vector2.UnitX,Vector2.One);
            return;
        }
        if(Longbow){
            var origin=Bow(t,0)-camera;
            var line=Bow(t,1)-camera-origin;
            var axis=line.SafeNormalize(course);
            float progress=t/(float)(life-1);
            int frame=Warning?45*(age+call)/call:Live?45+(int)Round(67*progress):113+age-life;
            var scale=new Vector2(line.Length()/2075,-Sign(turn)*Gauge/60f);
            bool lantern=Instrument==SunMark.Lantern;
            if(lantern)TideFX.Prism("Votive",age+call,origin,Vector2.UnitX,Vector2.One);
            for(int lag=2;lag<=5;lag+=3){
                int birth=age-lag;
                if(birth<0||birth>=life)continue;
                var prior=(Bow(birth,1)-camera-origin).SafeNormalize(axis);
                float speed=Unit(Abs(Vector2.Dot(From(axis),prior))*13);
                TideFX.Prism("Spark",lag,origin,prior,scale,speed);
            }
            TideFX.Prism(lantern?"Beacon":"Sweep",frame,origin,axis,scale);
            return;
        }
        var point=Figure(t)-camera;
        if(!TideFX.InRange(point,208))return;
        if(Instrument==SunMark.Groundburst){
            var foot=dock+new Vector2(0,18);
            float head=t*(15.1f-.025f*t);
            Span<Vector2> floor=stackalloc Vector2[19];
            floor[0].Y=point.Y+18+camera.Y-foot.Y;
            for(int i=1;i<floor.Length;i++){
                var at=foot+course*Max(0,head-12*i);
                floor[i].Y=TideLord.ShoreFloor(at).Y-foot.Y;
            }
            TideFX.Prism("Wake",age,foot-camera,course,new Vector2(1,VoiceId),1,floor,head);
            return;
        }
        bool fish=Instrument==SunMark.Shoal;
        if(Warning){
            TideFX.Prism(fish?"ShoalTell":"Tell",(age+call)*20/call,point,course,Vector2.One);
            return;
        }
        var dir=(Figure(t)-Figure(t-1)).SafeNormalize(course);
        if(!Live){
            TideFX.Prism("Spent",age-life,point,dir,Vector2.One);
            return;
        }
        // Flight history can be reconstructed exactly without a history buffer.
        // Preserve the width of the head while accelerating the tail.
        Span<Vector2> offset=stackalloc Vector2[9];
        int seed=Math.Abs(VoiceId*13+release);
        float spread=.91f+seed%5*.047f;
        for(int i=1;i<offset.Length;i++){
            float u=i*spread;
            int j=(int)u;
            var past=Vector2.Lerp(Figure(t-j),Figure(t-j-1),u-j);
            offset[i]=(past-camera-point+dir*(12*i))*Unit((i-1)*.55f);
        }
        int pose=(age+seed)%(fish?20:18);
        TideFX.Prism(fish?"Fish":"Coal",pose,point,dir,new Vector2(1,.96f+seed%4*.024f),.91f+.03f*(seed%4),offset);
    }
}
