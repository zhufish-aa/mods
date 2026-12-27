using System;
using System.IO;
using Terraria.ID;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// One-way platforms above a marked player are transparent to the dive.
// A deck or beam of solid blocks always takes the hit first.
internal static class HarbourFloor
{
    static bool Platform(int x,int y)
    {
        if(!WorldGen.InWorld(x,y,1))return false;
        var tile=Main.tile[x,y];
        return tile.HasUnactuatedTile && TileID.Sets.Platforms[tile.TileType] &&
            tile.TileFrameY==0 && !tile.IsHalfBlock && (int)tile.Slope==0;
    }

    internal static bool Support(int x,int y) => WorldGen.SolidTile(x,y) || Platform(x,y);

    // Sweep the footprint exactly where it crosses a platform's top. Both
    // the actor's centre and the leading edge can be over an open hatch.
    internal static bool Cross(int minRow,Vector2 bottom,int width,Vector2 delta,out float stop)
    {
        stop=delta.Y;
        if (delta.Y<=0 || minRow<=0 || bottom.Y+delta.Y<minRow*16)return false;
        int row=Math.Max(minRow,(int)Ceiling((bottom.Y-.005f)/16));
        for(;row*16<=bottom.Y+delta.Y;row++){
            float distance=Math.Max(0,row*16-bottom.Y);
            float x=bottom.X+delta.X*(distance/delta.Y);
            int left=(int)((x-width*.5f)/16),right=(int)((x+width*.5f-.01f)/16);
            for(int i=left;i<=right;i++) if(Platform(i,row)){
                stop=distance;
                return true;
            }
        }
        return false;
    }
}

public abstract partial class SeaWarden
{
    Vector2 cutStart;
    // Latched once at the beginning of the warning, not re-targeted per
    // update. Dropping through the marked platform is a deliberate dodge.
    ushort deckRow;
    bool UsesDeck => Kind is KeeperKind.Clock or KeeperKind.Cruiser or KeeperKind.Captain;
    public override void SendExtraAI(BinaryWriter writer)
    {
        if(UsesDeck)writer.Write(deckRow);
        // The low two bits select the exchange. The next two encode
        // whether this approach cuts ahead to the left or to the right.
        if(Pass!=0)writer.Write((byte)((int)course | (crossing<0?4:crossing>0?8:0)));
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        if(UsesDeck)deckRow=reader.ReadUInt16();
        if(Pass!=0){
            byte value=reader.ReadByte();
            course=(value&3)<=(byte)Course.Intercept ? (Course)(value&3) : Course.Opening;
            crossing=UsesDeck ? (value&12) switch { 4=>-1,8=>1,_=>0 } : 0;
        }
    }

    static readonly int[] WaterOffsets={8,-16,29,-38,47,73,-80,99,-107,131,-149};
    Vector2 WaterLane(Player target,Vector2 first)
    {
        int side=first.X<target.Center.X?-1:1;
        for(int i=0;i<2;i++,side=-side)
        for(int j=0;j<6;j++) {
            float reach=280-26*j;
            for(int k=0;k<(Counter?WaterOffsets.Length:5);k++) {
                int offset=WaterOffsets[k];
                var at=target.Center+new Vector2(reach*side,offset);
                if(!Clear(at) || target.wet && Main.tile[(int)at.X/16,(int)at.Y/16].LiquidAmount<96)continue;
                if(Counter && !Collision.CanHitLine(at,1,1,target.Center,1,1))continue;
                if(Pattern==Move.Pursuit) {
                    // A clear ray for a jet may be only one tile high.
                    // A returning eel needs room for the whole body.
                    var forward=(target.Center-at).SafeNormalize(Vector2.UnitX);
                    bool open=true;
                    for(int d=16;d<=Min(192,reach);d+=16)
                        if(!Clear(at+forward*d)){open=false;break;}
                    if(open)return at;
                    continue;
                }
                Vector2 tip=at-new Vector2(64*side,6);
                if(Counter && !Collision.CanHitLine(at,1,1,tip,1,1))continue;
                if(!Collision.CanHitLine(tip,1,1,target.Center,1,1))continue;
                bool blocked=false;
                for(float d=0;d<1;d+=14/(reach-64)) {
                    Vector2 sample=Vector2.Lerp(tip,target.Center,d);
                    if(!Collision.SolidCollision(sample-new Vector2(11),22,22))continue;
                    blocked=true;break;
                }
                if(!blocked)return at;
            }
        }
        return Vector2.Zero;
    }

    // Keep the mouth clear while recoiling between shots. The line
    // test must include the head tilt used on the next drawing tick.
    Vector2 JetDrift(Vector2 movement)
    {
        var n=NPC;
        Vector2 v=Collision.TileCollision(n.position,movement,n.width,n.height,true,true);
        if(!Counter)return v;
        bool Open(Vector2 move){
            var at=n.Center+move;
            float tilt=Math.Clamp(move.Y*facing*.043f,-.72f,.72f);
            var tip=at+new Vector2(64*facing,-6).RotatedBy(tilt);
            return Clear(at) && Collision.CanHitLine(at,1,1,tip,1,1) &&
                !Collision.SolidCollision(tip-new Vector2(10),20,20);
        }
        if(Open(v))return v;
        v.Y=0;
        return Open(v)?v:Vector2.Zero;
    }

    // Each pass crosses the arena in a different way. The trajectories
    // below use the committed heading. The bell is the only moving mark:
    // each toll samples the player once and gives a fresh warning.
    void Volley(int tick)
    {
        var n=NPC;
        void Glide(float x,float y) {
            var goal=new Vector2(x*facing,y);
            var v=Vector2.Lerp(n.velocity,goal,.27f);
            n.velocity=Collision.TileCollision(n.position,v,n.width,n.height,true,true);
        }
        switch(Pattern) {
            case Move.Pistol:
                // A descending lateral pass. The middle shot leads by the
                // direction of the hand, the other two cover a jump or run.
                Glide(3.6f,1.75f);
                if (tick is 0 or 14 or 28 || LastStand && tick==38) {
                    float pitch=tick switch {0=>-.2f,14=>0,28=>.22f,_=>-.085f};
                    HarbourShot.Fire(n,Mouth,Dir.RotatedBy(facing*pitch)*(tick==38?15:12.7f),Ammo.Flame);
                    n.velocity-=Dir*3.1f;
                }
                break;
            case Move.Broadside:
                // Hull momentum and muzzle velocity are independent. The
                // recoiling carriage elevates between each pair of rounds.
                Glide(4.8f,2.38f);
                if(tick is 0 or 17 or 34 or 51) {
                    HarbourShot.Fire(n,Mouth,TubeAxis*(11.1f+.056f*tick),Ammo.Shell,salvo:tick/17);
                    n.velocity-=TubeAxis*5.9f;
                }
                break;
            case Move.Drop:
                // The stern clears a sector before the depth charges burst.
                // Full pockets between the charges remain traversable.
                if (Counter) {
                    // Bank down the first half of the run, climb clear of
                    // the last detonation. The carriage never steers a mine.
                    n.velocity.Y=2.6f*Cos(PI*tick/(Active-1));
                    n.velocity=Collision.TileCollision(n.position,n.velocity,n.width,n.height,true,true);
                }
                if (tick%(LastStand?10:13)==0 && Abs(n.velocity.X)>2)
                    HarbourShot.Fire(n,n.Bottom,new Vector2(n.velocity.X*.14f,3.4f),Ammo.Weight,
                        salvo:deckRow,airburst:Pursuing);
                break;
            case Move.Siege:
                if (tick is 0 or 31) {
                    HarbourShot.Fire(n,Mouth,TubeAxis*14.5f,Ammo.Canister,salvo:tick==0?0:1);
                    n.velocity=-TubeAxis*9;
                }
                break;
            case Move.Toll:
                Glide(2.7f,1.85f);
                if(tick is 0 or 18 or 36) {
                    HarbourShot.Fire(n,Mouth,TubeAxis*(10f+tick*.114f),Ammo.Spear);
                    n.velocity-=TubeAxis*3;
                }
                break;
            case Move.Chime:
                Glide(6.5f,-.68f);
                if (tick is 0 or 21 or 42 || LastStand && tick==61) {
                    var target=Main.player[n.target];
                    var at=target.Center;
                    float travel=System.Math.Clamp(target.velocity.X*14,-84f,84f);
                    // The runner's first and third chimes mark the place
                    // the stride would reach at discharge. A reversal or
                    // a brake leaves the full 36-tick warning intact.
                    if(crossing!=0 && crossing*target.velocity.X>2.5f && tick is 0 or 42)
                        at.X+=System.Math.Clamp(target.velocity.X*37,-353,353);
                    else at.X+=travel+(tick switch {0=>-119,21=>119,42=>0,_=>174})*facing;
                    StrikeLane.Ring(n,at);
                    DeckSound.Play("Bell",n.Bottom,tick==0?.61f:.42f);
                    Foredeck.Play("Sounding",n.Bottom,Vector2.UnitY,.94f);
                    n.velocity.Y=-4.3f;
                }
                break;
            case Move.Jet:
                n.velocity=JetDrift(n.velocity);
                // Two oblique vents bracket a much faster central water jet.
                // The open mouth and turn are held through its last release.
                if (tick is 0 or 11 or 23 || LastStand && tick==34) {
                    float angle=tick switch {0=>-.27f,11=>.23f,23=>0,_=>-.15f};
                    HarbourShot.Fire(n,Mouth,Dir.RotatedBy(angle*facing)*(tick==23?17:11),Ammo.Spout);
                    var v=-Dir*(tick==23?4.2f:1.72f);
                    if(Counter)v.Y+=(Pursuing?-1:1)*(tick<11?3:tick==11?1.8f:-2.3f);
                    n.velocity=JetDrift(v);
                }
                break;
        }
    }

    // Terraria's sight test pads a horizontal ray by the rows above and
    // below. At ankle height that can mistake the deck itself for a wall.
    // Walk the actual contact strip, stopping at a bulkhead or open hatch.
    static bool ContinuousDeck(Vector2 from,Vector2 to)
    {
        float span=Abs(to.X-from.X);
        for(int j=0;j<=(int)span+7;j+=8) {
            float x=from.X+Math.Sign(to.X-from.X)*Min(j,span);
            int i=(int)(x/16),k=(int)((from.Y+1)/16);
            // Include the two one-block steps between the salt shelves.
            // A tall creature can touch down with its centre over the
            // lower tread while its leading foot rests on the upper one.
            if (!WorldGen.InWorld(i,k,20) || (!HarbourFloor.Support(i,k) &&
                !HarbourFloor.Support(i,k+1) && !HarbourFloor.Support(i,k+2)) ||
                Collision.SolidCollision(new Vector2(x-2,from.Y-12),4,11))return false;
        }
        return true;
    }

    void Land(Vector2 at)
    {
        if(!HarbourWorld.Authority)return;
        switch(Pattern) {
            case Move.Dive:
                // The two files spread out from the actual point of impact.
                // Never place an isolated fire beyond a gap or a bulkhead.
                foreach(int side in new[]{1,-1})
                    for(int i=0;i<(LastStand?4:3);i++) {
                        Vector2 site=at+Vector2.UnitX*((51+94*i)*side);
                        if(!ContinuousDeck(at,site))break;
                        StrikeLane.Plant(NPC,site,Hazard.Balefire,i*7,side);
                    }
                break;
            case Move.Vault:
                int toward=Main.player[NPC.target].Center.X<at.X?-1:1;
                for(int i=0;i<4;i++){
                    var p=at+Vector2.UnitX*(toward*(54+44*i));
                    if(!ContinuousDeck(at,p))break;
                    StrikeLane.Plant(NPC,p,Hazard.Deck,i*6,toward);
                }
                break;
            case Move.Rush:
                // An embedded shell makes two separated salt teeth. The
                // 78px opening between them is a safe place to punish it.
                for(int i=0;i<(LastStand?3:2);i++){
                    var p=at-Vector2.UnitX*(facing*(63+104*i));
                    if(!ContinuousDeck(at,p))break;
                    StrikeLane.Plant(NPC,p,Hazard.Crystal,i*6,-facing);
                }
                break;
        }
    }
}
