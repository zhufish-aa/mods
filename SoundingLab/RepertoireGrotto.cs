// SoundingLab only. The one entrance below deliberately does NOT call EmptyPier,
// place platforms, mutate rock, set water, assign targets or move the player on a cue.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    const string caveA="19.3.17.2.3.0.101.-1.R2.17",caveB="19.3.17.2.3.0.101.-1.R3.17";
    static bool GrottoRequested=>Environment.GetEnvironmentVariable("AFTERTIDES_CHOIR_GROTTO") is {Length:>0} v && v!="0";
    internal static bool InGrotto{get;private set;}
    internal static bool GrottoCode(string code)=>code==caveA||code==caveB;
    internal static string CaveHash{get;private set;}
    internal static int CaveColumn{get;private set;}
    static string RockReceipt(){
        using var ms=new MemoryStream();
        using(var b=new BinaryWriter(ms,Encoding.UTF8,true)){
            // Every material, slope, background and liquid in the three surveyed cells.
            // World lighting or atlas animation does not count as a change to the terrain.
            for(int y=438;y<512;y++)for(int x=1860;x<2004;x++){
                var tile=T.tile[x,y];
                b.Write(tile.HasTile);b.Write(tile.TileType);b.Write(tile.IsActuated);
                b.Write(tile.IsHalfBlock);b.Write((int)tile.Slope);b.Write(tile.WallType);
                b.Write(tile.LiquidAmount);b.Write(tile.LiquidType);
            }
        }
        return Convert.ToHexString(SHA256.HashData(ms.ToArray()));
    }
    void GrottoCombat(){
        Check(GrottoRequested&&!InGrotto&&T.worldName=="Driftglass22"&&ReefFixtureReady(),
              "Grotto: only the pristine isolated Driftglass22 profile");
        string layout=Environment.GetEnvironmentVariable("AFTERTIDES_CHOIR_GROTTO");
        CaveColumn=layout switch{"1" or "1914"=>1914,"1932"=>1932,"1949"=>1949,_=>0};
        string batch=Environment.GetEnvironmentVariable("AFTERTIDES_POST");
        string lane=Environment.GetEnvironmentVariable("AFTERTIDES_CHOIR_LANE");
        Check(CaveColumn!=0,"Grotto: invalid site");
        Check(batch==caveA+","+caveB,"Grotto: expected only the two Grotto commands");
        Check(lane is "mirror" or "oyster" or "wharf","Grotto: unknown trajectory");
        Check(
              Environment.GetEnvironmentVariable("AFTERTIDES_CHOIR_WATCH")=="1","Grotto: CHOIR_WATCH must be 1");
          Check(String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_TREK")),"Grotto: clear TREK before use");
          Check(String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_CRAFT")),"Grotto: clear CRAFT before use");
          Check(String.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_COURT_X")),"Grotto: clear COURT_X before use");
          Check(!T.player.Take(T.maxPlayers).Any(p=>p?.active==true),"Grotto: profile not isolated");
        var marker=new Point(CaveColumn,476);
        var home=marker.ToWorldCoordinates()+new Vector2(0,16);
        int wall=CaveColumn==1914?1920:CaveColumn==1932?1938:1943;
        Check(!Collision.SolidCollision(home-new Vector2(10,21),20,42)&&
              T.tile[CaveColumn,476].LiquidAmount==0 && T.tile[CaveColumn,477].LiquidAmount>0 &&
              T.tile[CaveColumn,477].LiquidType==LiquidID.Water&&!T.tile[CaveColumn,477].HasTile&&
              WorldGen.SolidTile(wall,474)&&WorldGen.SolidTile(wall,476),
              "Grotto: natural air, water and wall did not match survey");
        CaveHash=RockReceipt();
        Write($"GROTTO begin site={CaveColumn},476 home={home.X},{home.Y} wall={wall},474 type={T.tile[wall,474].TileType} amount={T.tile[CaveColumn,477].LiquidAmount} fingerprint={CaveHash}");
        try{
            InGrotto=true;
            T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);
            var collision=typeof(Player).GetMethod("Update_NPCCollision",(System.Reflection.BindingFlags)60)!.CreateDelegate<Action<Player>>();
            for(int j=0;j<T.combatText.Length;j++)T.combatText[j]??=new CombatText();
            Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
            LocalHands.Rig=true;T.screenWidth=W;T.screenHeight=H;
            OpenSea(home,collision,batch);
            var after=RockReceipt();
            Write($"GROTTO end fingerprint={after}");
            Check(after==CaveHash&&Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,"Grotto: rock/water or isolation changed");
        }finally{
            LocalHands.Rig=false;T.myPlayer=255;InGrotto=false;CaveColumn=0;CaveHash=null;
        }
    }
}

internal sealed partial class Repertoire
{
    readonly StringBuilder tideBook=Probe.InGrotto?new StringBuilder(26000):null;
    int dryWindows,actualSweeps;
    // The ordinary lamps have no command identifier. Read their actual live
    // rig; never set a field or silently infer a ray from the body velocity.
    const System.Reflection.BindingFlags ReadLamp=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
    static readonly System.Reflection.FieldInfo IsOpen=typeof(Aftertides.WakeFriend).GetField("visiblePier",ReadLamp);
    static readonly System.Reflection.FieldInfo IsLamp=typeof(Aftertides.WakeFriend).GetField("watchLive",ReadLamp);
    static readonly System.Reflection.FieldInfo ArmLamp=typeof(Aftertides.WakeFriend).GetField("wick",ReadLamp);
    static readonly System.Reflection.FieldInfo CapLamp=typeof(Aftertides.WakeFriend).GetField("lensTip",ReadLamp);
    static readonly System.Reflection.FieldInfo DimLamp=typeof(Aftertides.WakeFriend).GetField("shutters",ReadLamp);
    void CaveKeys(Vector2 xy,bool visible,ref bool left,ref bool right,ref int move,ref bool raise,ref Vector2 aim){
        Ensure(Probe.InGrotto&&slot==71&&mode==2,"grotto fixture");
        // Let gravity take the rider underwater and count one proper wing stroke out.
        // The three alternatives use exactly the same walking, launch and target.
        move=0;
        raise=(frame%112) is >=67 and <87;
        bool sight=visible&&Collision.CanHitLine(actor.Center,1,1,target.position,target.width,target.height);
        if(firstR<0){
            if(right&&!sight){left=right=false;lastMark=-600;commandTries--;return;}
            if(!right)return;
            firstR=frame;
            orderPoint=target.Center;
        }
        int elapsed=frame-firstR;
        if(elapsed>0&&right){right=false;commandTries--;}
        if(elapsed<95)left=false;
        if(elapsed>0&&elapsed<41)
            aim=orderPoint-actor.Center+new Vector2(lane=="oyster"?-188:lane=="wharf"?188:0,0);
    }
    void ObserveCave(){
        if(!Probe.InGrotto)return;
        bool los=Collision.CanHitLine(actor.Center,1,1,target.position,target.width,target.height);
        if(los)dryWindows++;
        foreach(var q in T.ActiveProjectiles){
            if(q.owner!=actor.whoAmI||q.ModProjectile is not Aftertides.WakeFriend live||!SameSlot(q)||
               !Know(q,out var owner)||!(bool)IsLamp.GetValue(live)||!(bool)IsOpen.GetValue(live))continue;
            var startPoint=(Vector2)ArmLamp.GetValue(live);
            var tipPoint=(Vector2)CapLamp.GetValue(live);
            float distance=Vector2.Distance(startPoint,tipPoint);
            var dir=(tipPoint-startPoint).SafeNormalize(Vector2.Zero);
            float closed=-1;
            int cells=(int)MathF.Ceiling(distance*2);
            for(int j=0;j<=cells;j++){
                float d=MathF.Min(distance,j*.5f);
                var endpoint=j==cells?tipPoint:startPoint+dir*d;
                if(Collision.SolidCollision(endpoint-new Vector2(3),6,6)||
                   !Collision.CanHitLine(startPoint-new Vector2(3),6,6,endpoint-new Vector2(3),6,6)){
                    closed=d;break;
                }
            }
            tideBook.AppendLine($"J\t{frame}\t{owner.BirthID}\t{q.identity}\t{DimLamp.GetValue(live)}\t{D(startPoint.X)}\t{D(startPoint.Y)}\t{D(tipPoint.X)}\t{D(tipPoint.Y)}\t{D(distance)}\t{D(closed)}");
        }
        var p=actor.Center.ToTileCoordinates();
        var tile=T.tile[p.X,p.Y];
        tideBook.AppendLine($"I\t{frame}\t{p.X}\t{p.Y}\t{tile.LiquidAmount}\t{Bit(actor.wet)}\t{actor.breath}\t{Bit(los)}\t{Bit(actor.HasMinionAttackTargetNPC)}\t{Bit(request)}\t{Bit(readyTick)}\t{D(actor.slotsMinions)}\t{D(target.Center.X)}\t{D(target.Center.Y)}");
    }
    void CastOnWall(Projectile body,Signal s){
        // The comparison uses the actual post-AI endpoints. Independently march up to
        // the nominal reach, sample material and ask the engine whether body/hand see
        // the opponent. No inferred intersections are logged as hits.
        if(!Probe.InGrotto)return;
        if(s.Beat==18){
            var bulb=body.Center;
            bool clear=!Collision.SolidCollision(bulb-new Vector2(3),6,6);
            bool room=!Collision.SolidCollision(bulb-new Vector2(9),18,18);
            bool fair=Collision.CanHitLine(bulb-new Vector2(3),6,6,bulb-new Vector2(3),6,6);
            tideBook.AppendLine($"L\t{frame}\t{body.identity}\t{D(bulb.X)}\t{D(bulb.Y)}\t{Bit(clear)}\t{Bit(room)}\t{Bit(fair)}");
        }
        if(s.Note==0)return;
        var vec=s.To-s.From;float extent=vec.Length();
        var dir=vec.SafeNormalize(Vector2.Zero);
        bool Valid(Vector2 at){
            var p=at-new Vector2(3);
            return !Collision.SolidCollision(p,6,6)&&Collision.CanHitLine(s.From-new Vector2(3),6,6,p,6,6);
        }
        float first=-1,firstSolid=-1;
        int x=-1,y=-1,material=-1;
        for(int j=0;j<=730;j++){
            float d=j*.5f;
            var point=s.From+dir*d;
            if(first<0&&!Valid(point))first=d;
            var k=point.ToTileCoordinates();
            if(firstSolid<0&&WorldGen.SolidTile(k.X,k.Y)){
                firstSolid=d;x=k.X;y=k.Y;material=T.tile[x,y].TileType;
            }
            if(first>=0&&firstSolid>=0)break;
        }
        bool seen=Collision.CanHitLine(body.Center,1,1,target.position,target.width,target.height);
        bool hand=Collision.CanHitLine(actor.Center,1,1,target.position,target.width,target.height);
        actualSweeps++;
        tideBook.AppendLine($"R\t{frame}\t{body.identity}\t{s.Beat}\t{s.Note}\t{D(s.From.X)}\t{D(s.From.Y)}\t{D(s.To.X)}\t{D(s.To.Y)}\t{D(extent)}\t{D(first)}\t{D(firstSolid)}\t{x}\t{y}\t{material}\t{Bit(Valid(s.From))}\t{Bit(Valid(s.To))}\t{Bit(seen)}\t{Bit(hand)}");
    }
    void SaveCave(string dir){
        if(!Probe.InGrotto)return;
        using var stream=new FileStream(Path.Combine(dir,"cave-"+stamp+".tsv"),FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var output=new StreamWriter(stream,new UTF8Encoding(false));
        output.WriteLine($"S\t{stamp}\t{key}\t{Probe.CaveColumn}\t{Probe.CaveHash}\t{T.worldName}\t{T.worldID}\t{lane}\t{mode}");
        output.Write(tideBook.ToString());
        output.WriteLine($"Z\t{stamp}\t{input.Count}\t{dryWindows}\t{actualSweeps}");
    }
}
