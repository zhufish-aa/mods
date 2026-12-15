using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

// Local visual fragments only. Nothing in this pool is persisted or networked.
public sealed class SurgeFragments:ModSystem
{
    struct Fragment
    {
        internal Vector2 Origin,Velocity;
        internal int Kind,Boss,Life,Owner;
        internal uint Birth;
        internal bool Follow;
        internal readonly int Age=>(int)Math.Min(1000u,unchecked(Main.GameUpdateCount-Birth));
    }
    static readonly Fragment[] Pool=new Fragment[40];
    static readonly ulong[] LastImpact=new ulong[200];
    static readonly ulong[] LastCast=new ulong[200];
    static readonly SoundStyle?[] Casts=new SoundStyle?[20];
    static SoundStyle Cast(int id)=>Casts[id]??=new SoundStyle("Aftertides/Sounds/SurgeCast"+(id+1).ToString("D2")){
        Volume=.29f,PitchVariance=.027f,MaxInstances=1,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest
    };
    static int cursor;
    internal const int Fire=0,Break=1,Hit=2,Drop=3,Wound=4;
    // SoundingLab alternates myPlayer 255 and 0 as it advances an NPC and its
    // projectiles. Playback follows the designated actor, not the server slot.
    // No public configuration or network path switches this on. A regular
    // server records nothing, and even explicit headless playback emits no audio.
    static bool replay;
    static readonly int[] events=new int[5];
    internal static bool Observe=>!Main.dedServ||replay;
    internal static bool Watches(int who)=>Observe&&who==(replay?0:Main.myPlayer);
    internal static int ReplayCount(int kind)=>(uint)kind<events.Length?events[kind]:0;
    internal static void Replay(bool enabled)
    {
        if(!Main.dedServ&&!replay)return;
        Reset();
        replay=enabled&&Main.dedServ;
    }
    static void Reset()
    {
        Array.Clear(Pool);Array.Clear(LastImpact);Array.Clear(LastCast);
        Array.Clear(events);cursor=0;replay=false;
    }
    internal static void Spawn(Vector2 p,Vector2 velocity,int boss,int kind,int owner)
    {
        if(!Observe||Main.gameMenu&&!replay||(uint)kind>=events.Length)return;
        var watcher=replay?Main.player[0]:Main.LocalPlayer;
        if(watcher==null||Vector2.DistanceSquared(watcher.Center,p)>1600f*1600f)return;
        // A multi-lane beam has one point of origin but many projectile instances. Merge marks
        // in that small region while retaining distinct columns/origins elsewhere.
        if(kind==Hit&&(uint)owner<(uint)LastImpact.Length)
        {
            ulong time=Main.GameUpdateCount;
            if(LastImpact[owner]!=0&&time-LastImpact[owner]<8)return;
            LastImpact[owner]=time;
        }
        bool follow=false;
        if(kind==Wound){
            for(int j=0;j<Pool.Length;j++){
                ref readonly var wound=ref Pool[j];
                if(wound.Life<=0||wound.Kind!=Wound||wound.Owner!=owner||wound.Boss!=boss)continue;
                if(wound.Age<5)return;
                if(wound.Age<18)follow=true;
            }
        }
        if(kind==Fire)for(int i=0;i<Pool.Length;i++){
            ref Fragment old=ref Pool[i];
            if(old.Kind==Fire&&old.Boss==boss&&old.Life>0&&old.Age<4&&
               Vector2.DistanceSquared(p,old.Origin)<40*40)return;
        }
        if(!Main.dedServ&&!replay&&(kind is Fire or Break)&&(uint)owner<(uint)LastCast.Length&&
           Vector2.DistanceSquared(Main.LocalPlayer.Center,p)<1120f*1120f)
        {
            // One voice per boss, not per projectile: keep the rhythm behind the music.
            ulong now=Main.GameUpdateCount;
            if(LastCast[owner]==0||now-LastCast[owner]>=16)
            {
                LastCast[owner]=now;
                SoundEngine.PlaySound(Cast(boss) with { Volume=kind==Break?.20f:.29f },p);
            }
        }
        if(replay)events[kind]++;
        int slot=cursor;
        cursor=(cursor+1)%Pool.Length;
        Pool[slot]=new Fragment{Origin=p,Velocity=velocity.SafeNormalize(Vector2.UnitX),Boss=boss,Kind=kind,Owner=owner,Birth=Main.GameUpdateCount,
            Follow=follow,Life=kind switch{Break=>28,Drop=>49,Hit=>15,Wound=>follow?8:14,_=>17}};
    }
    public override void ClearWorld()=>Reset();
    public override void Unload()=>Reset();
    // Birth time is shared by playback and normal clients. No probe hook or
    // client PostUpdateEverything is needed to age effects between drawn frames.
    // No private SpriteBatch. These short-lived events bridge AI -> the shared
    // renderer. Hits on a boss are painted from its own fore-layer, not behind it.
    internal static void Submit(Vector2 camera)
    {
        for(int i=0;i<Pool.Length;i++){
            ref readonly var f=ref Pool[i];
            if(f.Life<=0||f.Kind is Wound or Hit||f.Age>=f.Life)continue;
            Surge.Fracture(f.Origin-camera,f.Velocity,f.Boss,f.Kind,f.Age,f.Life,i);
        }
    }
    // Draw once in the shared FOREGROUND before the player. A body slam
    // would otherwise hide the entire hit behind the creature touching us.
    // Only OnHitPlayer (and the equivalent isolated replay event) can enqueue
    // Hit. Proximity, current damage, off-axis grazes and telegraphs cannot.
    internal static void Impacts(Vector2 camera)
    {
        for(int i=0;i<Pool.Length;i++){
            ref readonly var f=ref Pool[i];
            if(f.Life<=0||f.Kind!=Hit||f.Age>=f.Life)continue;
            Surge.Fracture(f.Origin-camera,f.Velocity,f.Boss,f.Kind,f.Age,f.Life,i);
        }
    }
    // Preserve an actual upstream hit tint during the first two ticks,
    // without turning red arena light into a synthetic damage indicator.
    // Never use a stale mark from an NPC slot recently reused by a new boss.
    internal static Color Pigment(Color tint,int owner,int boss)
    {
        Color baseColor=Color.Lerp(tint,Color.White,.89f);
        int red=tint.R-Math.Max((int)tint.G,tint.B);
        if(red<7)return baseColor;
        for(int i=0;i<Pool.Length;i++){
            ref readonly var f=ref Pool[i];
            if(f.Kind!=Wound||f.Life<=0||f.Follow||f.Owner!=owner||f.Boss!=boss||f.Age>1)continue;
            float cue=Glass.Flash*(f.Age==0?1f:.64f)*Math.Clamp((red-6)/25f,0f,1f);
            // Hold luminance on dark terrain. Only keep the incoming
            // red-green/blue separation; never brighten beyond baseColor.
            float gain=Min(1,77f/Max(1,tint.R-Min((int)tint.G,tint.B)));
            Color accent=new(baseColor.R,(byte)Max(0,baseColor.G-(tint.R-tint.G)*gain),
                (byte)Max(0,baseColor.B-(tint.R-tint.B)*gain),baseColor.A);
            return Color.Lerp(baseColor,accent,cue);
        }
        return baseColor;
    }

    internal static void Wounds(int owner,int boss,Vector2 camera)
    {
        for(int i=0;i<Pool.Length;i++){
            ref readonly var f=ref Pool[i];
            if(f.Life<=0||f.Kind!=Wound||f.Owner!=owner||f.Boss!=boss||f.Age>=f.Life)continue;
            Surge.Fracture(f.Origin-camera,f.Velocity,f.Boss,f.Kind,f.Age,f.Life,i,f.Follow);
        }
    }
}

