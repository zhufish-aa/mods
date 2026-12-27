using System;
using System.Linq;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    // Test post-Moon mobility with ordinary player inputs. No velocity,
    // wing time, immunity or position writes. None of these policies can
    // read enemy state, projectile coordinates, or the random seed.
    static void AirKit(int route,int ticks)
    {
        sailor.armor[3]=new Item(ItemID.TerrasparkBoots);
        sailor.armor[4]=new Item(ItemID.AnkhShield);
        sailor.armor[5]=new Item(route==3?ItemID.WingsVortex:
            route==2?ItemID.WingsSolar:ItemID.LongRainbowTrailWings);
        sailor.armor[6]=new Item(ItemID.Tabi);
        sailor.armor[7]=new Item(ItemID.EmpressFlightBooster);
        sailor.AddBuff(ModContent.BuffType<FollowingWind>(),ticks+500);
        if(route==4)sailor.mount.SetMount(MountID.WitchBroom,sailor);
    }
    static void FreeFlight(int direction,int t,int route,int offset,int origin,ref int run,ref bool flap)
    {
        int frame=t+offset;
        int length=route switch {0=>310,1=>176,2=>110,3=>233,4=>164,5=>132,6=>170,_=>202};
        int tick=frame%length;
        int side=(frame/length%2==0?1:-1)*direction;
        float dy=origin-sailor.Bottom.Y;
        run=side;
        bool tap=route==5;
        if(tap && tick is 2 or 3)run=0;
        float altitude=route switch {
            0=>224,
            1=>tick<length/2?462:91,
            2=>t%192<99?619:62,
            3=>262,
            4=>250+197*MathF.Sin(t*.033f),
            5=>tick<length/2?76:459,
            6=>tick<length/2?641:132,
            _=>360+308*MathF.Cos(t*.041f)
        };
        float delta=altitude-dy+sailor.velocity.Y*4;
        sailor.controlUp=route==4 ? delta>13:route is 1 or 6 && delta>147;
        sailor.controlDown=route==4 ? delta< -13:route is 0 or 3 && delta<27 && delta> -100;
        flap=route==4 ? t<24 || delta>18 : delta>0 || sailor.controlDown || t<8;
    }
    // Keep both the spawn coordinates and the player inputs identical to
    // the long pier. Only alter terrain in the throwaway test world.
    void FlightTerrain(int layout)
    {
        if(layout==0)return;
        Check(layout is 1 or 2 && !T.autoSave,"disposable air fixture");
        const int width=800;
        int top=Math.Max(6,pier-119), low=Math.Min(T.maxTilesY-6,pier+107);
        Check(low>=pier+100 && top<=pier-80 && anchor>width && anchor+width<T.maxTilesX,"flight arena bounds");
        int platforms=0;
        for(int x=anchor-width;x<=anchor+width;x++)
        for(int y=top;y<=low;y++) {
            var tile=T.tile[x,y];
            tile.ClearEverything();
            if(layout==1 && y<=pier && y>=pier-48 && (pier-y)%12==0) {
                tile.ResetToType(TileID.Platforms);
                tile.TileFrameX=18;
                tile.TileFrameY=0;
                ++platforms;
            }
        }
        Check(platforms==(layout==1?5*(width*2+1):0),"platform count");
        Log($"Arena {layout} x {anchor-width}..{anchor+width} y {top}..{low}, start {pier}, one-way platforms {platforms}");
    }
    bool InFlightArena(Vector2 start) =>
        Math.Abs(sailor.Center.X-start.X)<780*16 && sailor.Bottom.Y<start.Y+85*16 &&
        sailor.Top.Y>Math.Max(6,pier-119)*16+24;
    void AirRoutes()
    {
        int terrain=ReadNum("ARENA",0);
        bool progression=ReadNum("PROGRESSION",0)>0;
        if(progression)Check(terrain!=2 && Actors.All(i=>i>=6 && i<=10),"finite wings need a landing surface");
        FlightTerrain(terrain);
        int length=ReadNum("LENGTH",1740);
        bool probe=ReadNum("TRACE",0)>0;
        int stride=Math.Max(1,ReadNum("INTERVAL",60));
        int lo=ReadNum("START",0),hi=ReadNum("STOP",7);
        foreach(int serial in Actors)foreach(int phase in Phases(serial))
        foreach(int side in new[]{1,-1})for(int route=lo;route<=hi;route++) {
            if(progression && route==4)continue; // no endless-flight mount
            var n=FightAt(serial,side,phase);
            if(!progression)AirKit(route,length);
            using var field=ReadNum("FIELD",0)>0?new Airspace(root+"/build/airspace",serial,phase,side,route):null;
            int state=0,peak=0,maxPause=0,outside=0,fly=0,rushes=0,skim=0;
            float far=0,rise=0,vx=0,vy=0;
            float moved=0;
            var begin=sailor.Bottom;
            int since=0;
            var report=new List<string>();
            for(int t=0;t<length;t++) {
                int walk=0;bool jump=false;
                int shift=ReadNum("OFFSET",0);
                FreeFlight(side,t,route,shift,(int)begin.Y,ref walk,ref jump);
                // Use the accessories from Outfit. Release jump on landing
                // to let ordinary wings recharge. Never refill them here.
                if(progression && t>0 && sailor.velocity.Y==0 && sailor.controlJump)jump=false;
                Keys(walk,jump);
                int old=hurt.Count;
                // Only for measuring pressure over a complete loop. Healing
                // never resets immunity and isn't used for combat footage.
                if(sailor.statLife<238)sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true);
                Bounds();
                if(terrain>0)Check(InFlightArena(begin),"player outside flight fixture");
                Check(n.active && !sailor.dead && float.IsFinite(n.Center.X+n.Center.Y),
                    $"Lost the target: {serial} p{phase} side{side} route{route} t{t} {sailor.Center} {n.Center}");
                if(t<73)continue;
                int bullets=0;
                field?.Start(t);
                foreach(var q in T.ActiveProjectiles) {
                    if(q.ModProjectile is not StormHazard h)continue;
                    bool armed=h.CanDamage()!=false;
                    field?.Measure(q,h,sailor,armed);
                    if(!armed)continue;
                    if(Math.Abs(q.Center.X-sailor.Center.X)<836 && Math.Abs(q.Center.Y-sailor.Center.Y)<493)++bullets;
                    if(h.Colliding(q.Hitbox,new Rectangle((int)sailor.Center.X-70,(int)sailor.Center.Y-81,140,162))==true)skim++;
                }
                field?.Save(State(n,"MoveIndex"));
                peak=Math.Max(peak,bullets);
                if(bullets>0)state++;
                if(sailor.Bottom.Y<begin.Y-8)fly++;
                if(sailor.dashDelay<0)rushes++;
                float gap=Vector2.Distance(n.Center,sailor.Center);
                far=Math.Max(far,gap);
                if(gap>874)outside++;
                vx=Math.Max(vx,Math.Abs(sailor.velocity.X));
                vy=Math.Max(vy,Math.Abs(sailor.velocity.Y));
                rise=Math.Max(rise,begin.Y-sailor.Bottom.Y);
                moved+=sailor.velocity.Length();
                since++;
                maxPause=Math.Max(maxPause,since);
                if(hurt.Count>old) {
                    report.Add(t+"."+State(n,"MoveIndex"));
                    since=0;
                }
                if(probe && side==1 && t%stride==0)Log($"AirTrace {serial} phase{phase} route{route} t{t} move{State(n,"MoveIndex")} frame{State(n,"Frame")} dx{n.Center.X-sailor.Center.X:F1} dy{n.Center.Y-sailor.Center.Y:F1} vx{sailor.velocity.X:F2} vy{sailor.velocity.Y:F2} reserve{sailor.wingTime:F1} dash{sailor.dashDelay} mount{sailor.mount.Active}");
            }
            string oil=serial==12 && field!=null?" "+field.Oil:"";
            Log($"AirRoute {serial} p{phase} s{side} r{route} hits {hurt.Count} lull {maxPause} fly {fly} dash {rushes} peak {peak} close {skim} active {state} far {far:F0} off {outside} vx {vx:F1} vy {vy:F1} climb {rise:F0} path {moved:F0} reserve {sailor.wingTime:F0}{oil} times {string.Join(",",report)}");
        }
    }
}
