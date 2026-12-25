using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// An impact outlives the projectile that caused it. Capture only motion data at
// collision time; submit in one world pass. Rendering never consumes the combat RNG.
internal static class WakeImpacts
{
    readonly record struct Stamp(Vector2 at,Vector2 v,int gear,int code,int serial,uint birth,float scale,int victim);
    static readonly Stamp[] queue=new Stamp[128];
    static uint soundTick;
    static int next;
    // Headless rendering in SoundingLab opts in explicitly. A normal dedicated
    // server has neither texture access, an event stream nor a sound driver here.
    static bool replay;
    internal static void Replay(bool on){replay=on;}
    internal static void Reset(){Array.Clear(queue);next=0;soundTick=0;replay=false;}
    internal static void Add(Vector2 at,Vector2 velocity,int gear,bool critical,int code=0,int victim=-1)
    {
        if(Main.dedServ&&!replay)return;
        uint now=Main.GameUpdateCount;
        if(code==0&&!Main.dedServ&&unchecked(now-soundTick)>=10){
            soundTick=now;
            SoundEngine.PlaySound(Soundboard.Touch(gear/4) with{Pitch=critical?.13f:0},at);
        }
        // Adjacent petals and split sparks can contact the same target together.
        // Coalesce only the visual stamps, never the damage or immunity logic.
        for(int i=1;i<=queue.Length;i++){
            ref var prev=ref queue[(next-i+queue.Length)%queue.Length];
            uint age=unchecked(now-prev.birth);
            if(prev.scale>0&&age>7)break;
            if(prev.scale<=0||prev.gear!=gear)continue;
            bool nearby=Vector2.DistanceSquared(at,prev.at)<37*37;
            bool sameTarget=victim>=0&&prev.victim==victim;
            if(!sameTarget&&(!nearby||age>2))continue;
            bool primary=code==0&&prev.code!=0;
            if(primary||critical&&prev.scale<1.2f)prev=new(at,velocity,gear,primary?code:prev.code,prev.serial,prev.birth,critical?1.22f:prev.scale,victim);
            return;
        }
        int k=next;
        next=(k+1)%queue.Length;
        queue[k]=new(at,velocity,gear,code,k,now,critical?1.22f:1,victim);
    }
    internal static void Submit(Vector2 camera)
    {
        uint now=Main.GameUpdateCount;
        for(int i=0;i<queue.Length;i++){
            ref readonly Stamp s=ref queue[i];
            if(s.scale<=0)continue;
            uint age=unchecked(now-s.birth);
            if(age>34){queue[i]=default;continue;}
            var center=s.at-camera;
            if(!TideFX.InRange(center,155))continue;
            if(s.code==0&&s.victim>=0&&s.gear is 10 or 13){
                TideFX.Prism(s.gear==10?"Shot_GaleHit":"Shot_GlazeHit",(int)age,center,
                    s.v.SafeNormalize(Vector2.UnitX),new Vector2(s.scale));
                continue;
            }
            // Only genuine fan/loom/familiar contacts. Misses, weather, every enemy
            // pass and all other players' classes retain their original draw.
            bool answer=s.code==0&&s.victim>=0&&(s.gear is (12 or 44)||((uint)s.gear<80&&(s.gear&3)==3));
            using var pocket=new TideFX.Courtesy(answer,impact:true);
            float contracted=answer&&CuePocket.Current?
                s.scale*(1-.24f*CuePocket.Amount(center)):s.scale;
            if(answer&&s.gear==27){WakeFriend.SounderReply(center,s.v,(int)age,contracted,0x1190000+11*s.serial);continue;}
            if(s.gear==0)BellHornStroke.Wash(center,s.v,(int)age,s.code,s.scale,0x1170000+11*s.serial);
            else TideCut.After(center,s.v,(int)age,s.gear,s.code,contracted,0x1190000+11*s.serial);
        }
    }
}

// One bell peal. The room between its returning shell and the player stays clear:
// a wake is born on the moving rim, not drawn from the wielder to the projectile.
internal static class BellHornStroke
{
    static readonly Spectrum amber=new(new(63,18,39),new(255,109,44),new(255,243,173));
    static readonly Spectrum gilt=new(new(63,34,44),new(254,179,57),new(255,253,210));
    static readonly Spectrum lacquer=new(new(44,18,54),new(246,68,108),new(255,222,164));
    static Vector2 U(float a)=>new(Cos(a),Sin(a));
    static Vector2 N(Vector2 v)=>new(-v.Y,v.X);
    static void Brush(Sigil m,Vector2 p,float w,float h,float a,Spectrum tone,float weight,float phase,float burn=0,bool polar=false,bool mirror=false)
        =>TideFX.Stamp(m,p,new Vector2(w,h),a,tone,weight,phase,burn,polar,mirror);
    internal static void Paint(Projectile p,int age,Vector2 initial)
    {
        var camera=Main.screenPosition;
        var at=p.Center-camera;
        var axis=(age<6?initial:p.velocity).SafeNormalize(Vector2.UnitX);
        var perp=N(axis);float r=axis.ToRotation(),spin=p.rotation,flow=age*.032f;
        int key=0x1130000+p.whoAmI*17;
        float charge=EaseInCubic(age*.2f);
        bool back=age>=34;
        var art=Ink.Art("Gear/"+Atlas.Rewards[0].Key);
        float squeeze=age<6?.45f+.32f*charge:.78f+.09f*Sin(Min(age-6,7)*.45f);
        Main.spriteBatch.Draw(art,at,null,Color.White*(age<6?.55f+.45f*charge:1),spin,art.Size()*.5f,squeeze,SpriteEffects.None,0);
        if(age<6){
            float distance=31-21*charge;
            Brush(Sigil.SmokePuff,at,44,24,r,lacquer,.29f,flow);
            for(int i=-1;i<=1;i+=2){
                var v=axis*distance*.4f+perp*(i*distance);
                Brush(Sigil.SlashArc,at+v,22+10*charge,12+i*2,r+i*1.29f,amber,.25f+.57f*charge,flow*i,.13f,true,i<0);
                Brush(Sigil.Foam,at+v*.71f,13,7,r+i*1.31f,gilt,.67f,flow*i);
            }
            if(age==1)TideFX.Spray(key,at+axis*22,-axis*3,Sigil.Foam,amber,2,1.7f,7,7);
            return;
        }
        int flight=age-6;
        float fire=EaseOutBack((flight+1)/6f);
        float peak=EaseOutExpo((flight+1)/10f);
        // Never use the zero-initialized history or splice distant snapshots
        // when an owner first comes into network range.
        Span<Vector2> wet=stackalloc Vector2[12];
        Span<Vector2> gilded=stackalloc Vector2[12];
        wet[0]=at-axis*6;gilded[0]=at+perp*8;
        int count=1;
        for(int j=0;j<p.oldPos.Length&&j<flight&&count<wet.Length;j++){
            var v=p.oldPos[j];
            if(v==Vector2.Zero)break;
            var q=v+p.Size*.5f-camera;
            float d=Vector2.DistanceSquared(q,wet[count-1]);
            if(d>48*48)break;
            if(d<1)continue;
            var side=N((wet[count-1]-q).SafeNormalize(axis));
            wet[count]=q;
            gilded[count]=q+side*(8.5f*Cos(spin*.38f-.74f*count)+1.7f);
            ++count;
        }
        if(count>1){
            TideFX.Trail(wet[..count],(back?18:22)*peak,back?lacquer:gilt,.91f,flow*.82f,.055f);
            TideFX.Trail(gilded[..count],6.9f,back?gilt:lacquer,.73f,-flow*1.39f,.13f);
        }
        // Opposed sprays turn with the cast bell. Leave an unlit opening
        // between them so the copper silhouette remains readable in the swirl.
        var heel=U(spin-.28f);
        Brush(Sigil.SlashArc,at+heel*9,39*fire,52*fire,spin,amber,.83f,flow,.105f,true);
        Brush(Sigil.SlashArc,at-heel*11,24*fire,36*fire,spin+PI+.29f,gilt,.64f,-flow,.14f,true);
        if(flight<4)TideFX.Flash(at-axis*(flight*11+9),46,amber,flight,.85f);
        if(flight==0)TideFX.Spray(key+1,at,-axis*1.28f,Sigil.Foam,lacquer,8,5.3f,16,9,.13f);
        if((flight&3)==0)TideFX.Spray(key+2,at+heel*11,N(heel)*2-p.velocity*.09f,Sigil.SharpSpark,gilt,2,1.8f,10,5,.08f);
        if(age>=34&&age<47){
            float u=(age-34)/13f,bloom=EaseOutExpo(u);
            Brush(Sigil.Crest,at-axis*13,38+28*bloom,46-18*u*u,r-.35f+u,lacquer,.87f,-flow,.78f*u*u,true);
            if(age==34)TideFX.Spray(key+3,at,axis,Sigil.Foam,amber,10,5,16,10,.16f);
        }
    }
    internal static void Wash(Vector2 at,Vector2 velocity,int age,int action,float weight,int key)
    {
        var axis=velocity.SafeNormalize(Vector2.UnitX);
        var perpendicular=N(axis);
        float a=axis.ToRotation(),v=age/20f,t=age*.049f;
        if(action==1){ // Caught, never confusable with making contact.
            if(age>12)return;
            float fade=EaseInCubic(age/12f);
            Brush(Sigil.TornRing,at,22+35*EaseOutExpo(v),21-9*fade,a+.14f+v,amber,.51f,t,fade,true);
            if(age<2)TideFX.Spray(key+6,at,axis*.32f,Sigil.Foam,lacquer,3,3.9f,13,6,.11f);
            return;
        }
        if(age>=20)return;
        float push=EaseOutExpo((age+1)/14f),burn=EaseInCubic(v),echo=EaseOutBack((age-2)/12f);
        Vector2 heel=at-axis*(5+5*push);
        Brush(Sigil.SmokePuff,heel-new Vector2(0,5+v*17),72*push*weight,52*push,a-.1f,lacquer,.38f,-t,burn);
        Brush(Sigil.Fissure,at,36*push,80*push*weight,a+.18f,gilt,.72f,t,v*v);
        Brush(Sigil.SlashArc,at+axis*5,76*weight*push,77*push,a+.29f-1.22f*v,gilt,.73f,-t,burn,true);
        Brush(Sigil.TornRing,at,88*weight*push,53*push,a-.57f+.38f*v,lacquer,.55f,t,.04f+.72f*v*v,true);
        if(age>=3)Brush(Sigil.Crest,heel+perpendicular*9,73*echo,37*echo,a-1.4f-.25f*v,gilt,.81f,-t,burn,true);
        if(age<3){
            TideFX.Flash(at,74*weight,gilt,age,.79f);
            TideFX.Spray(key,at,axis*1.8f,Sigil.SharpSpark,gilt,8,8.1f,18,8,.08f);
            TideFX.Spray(key+1,at,-axis*.41f-new Vector2(0,1.2f),Sigil.Foam,amber,10,5.9f,19,9,.18f);
            TideFX.Spray(key+2,at,axis*2.2f,Sigil.Shard,lacquer,4,6.5f,19,9,.19f);
        }
    }
}
