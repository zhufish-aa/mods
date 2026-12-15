using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed partial class DeepReef
{
    internal static bool LiveSpring() => Present && Tracks[1].Count!=0 &&
        Tracks[1][0]==new Point(Source.X+11,Source.Y) &&
        InspectSpring().Need==Defect.Intact;

    internal static bool Current(int x,int y)
    {
        if (!Present || !Upwelling || !Extent.Contains(x,y)) return false;
        foreach (Rectangle path in Wells)
        {
            if (path.Width!=3 || !path.Contains(x,y)) continue;
            var vine = Main.tile[path.X+1,y];
            return vine.HasUnactuatedTile && vine.TileType==TileID.VineRope && WallBand(x,y)>=0;
        }
        return false;
    }

    internal static void Answer(bool final)
    {
        if (Main.netMode==NetmodeID.MultiplayerClient || !Present || !Main.hardMode) return;
        if (final)
        {
            if (Chorus || !Upwelling || !NPC.downedMoonlord) return;
            for (int i=0;i<3;i++) if (!Survives(Rib(i),2)) return;
            Chorus=true;
        }
        else
        {
            if (Upwelling || !LiveSpring()) return;
            Upwelling=true;
        }
        if (Main.netMode==NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
    }

    internal static bool SailBack(Player p, bool above)
    {
        if (!Chorus || !Present || Main.netMode==NetmodeID.MultiplayerClient ||
            Main.invasionType>0 || Main.pumpkinMoon || Main.snowMoon || Main.eclipse ||
            !Survives(Mouth,0) || !Survives(Rib(2),2) || Landfall.OnAnotherTrip(p) ||
            !WhaleRider.Quiet(p) || !p.controlDown || !WhaleRider.Standing(p,above ? Mouth : Rib(2))) return false;
        var where = World(above ? Rib(2) : Mouth) - new Vector2(0,13);
        if (!Landfall.SafeLanding(p,where)) return false;
        foreach (var n in Main.ActiveNPCs)
        {
            if (n.friendly || n.townNPC || n.damage<=0 || n.dontTakeDamage) continue;
            if (Vector2.DistanceSquared(n.Center,p.Center)<300*300 || Vector2.DistanceSquared(n.Center,where)<196*196) return false;
        }
        Vector2 goal = where + new Vector2(-p.width*.5f,21-p.height);
        if (Main.netMode==NetmodeID.Server)
        {
            if (Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected()!=true) return false;
            RemoteClient.CheckSection(p.whoAmI,goal,1);
        }
        p.velocity=Vector2.Zero;
        p.Teleport(goal,TeleportationStyleID.RodOfDiscord);
        p.fallStart=p.fallStart2=(int)(goal.Y/16);
        if (Main.netMode==NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.TeleportEntity,-1,-1,null,0,p.whoAmI,goal.X,goal.Y,TeleportationStyleID.RodOfDiscord);
            NetMessage.SendData(MessageID.PlayerControls,-1,-1,null,p.whoAmI);
        }
        return true;
    }
}

// Only the two durable discoveries are shared. Charging, gliding, diving,
// attending the song and requesting a return are per-player and transient.
// No item request or network message from a client can grant a stage.
public sealed class WhaleRider : ModPlayer
{
    // One authority for the actual input window and the controls shown
    // beside the pearl. World-pixel offsets are signed from the pearl.
    internal const float PearlHalfWidth=31f, PearlStart=-8f, PearlFloor=83f;
    internal const float WindFallSpeed=3f;
    internal int Held, Notes, Attending, Transit, Drift, FlashAge, Tone;
    internal bool Rising, Wind, Driven;
    internal Vector2 Echo;
    int spent, rest, left, block;
    // Capture simulation samples, not interpolated render positions. Moving
    // effects use this world path; a jump cut never draws through a wall.
    readonly Vector2[] wake = new Vector2[12];
    int samples;
    internal ReadOnlySpan<Vector2> Wake => wake.AsSpan(0,samples);
    internal bool CanPick => !Wind && spent==0;
    void Sample(Player p)
    {
        if(samples>0 && Vector2.DistanceSquared(p.Center,wake[0])>144*144)samples=0;
        if(!Rising && Drift==0 && !Driven)
            {samples=0;return;}
        for(int n=Math.Min(samples,wake.Length-1);n>0;n--)wake[n]=wake[n-1];
        wake[0]=p.Center;samples=Math.Min(samples+1,wake.Length);
    }
    bool jumped, needsRelease;
    internal static bool Quiet(Player p) =>
        p.active && !p.dead && !p.ghost && !p.hostile && !p.frozen && !p.stoned &&
        !p.webbed && p.gravDir>0 && !p.mount.Active && p.grapCount<=0 && !p.pulley &&
        !p.noItems && !Crossing.Running && !Busy();
    internal static bool Standing(Player p, Point spot) =>
        Math.Abs(p.Bottom.X-DeepReef.World(spot).X)<=30 && Math.Abs(p.Bottom.Y-(spot.Y+1)*16)<=5 &&
        Math.Abs(p.velocity.Y)<.3f && Math.Abs(p.velocity.X)<1f;
    static bool Free(Player p) => !(p.controlLeft || p.controlRight || p.controlUp || p.controlDown ||
        p.controlJump || p.controlHook || p.controlMount);
    static bool Own(Player p) => Main.netMode!=NetmodeID.MultiplayerClient || p.whoAmI==Main.myPlayer;
    static bool Local(Player p) => !Main.dedServ && p.whoAmI==Main.myPlayer;

    void Wipe()
    {
        Held=Notes=Attending=Transit=Drift=Tone=spent=rest=left=block=samples=0;
        Rising=Wind=Driven=jumped=needsRelease=false;
        FlashAge=90; Echo=Vector2.Zero;
    }
    public override void OnEnterWorld() => Wipe();
    public override void UpdateDead() => Wipe();
    public override void PlayerDisconnect() => Wipe();

    internal static void Ping(Player p, string sound, float volume=.47f)
    {
        if (!Local(p)) return;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Downsea/"+sound){ Volume=volume,MaxInstances=2 },p.Center);
    }

    void Touch(Vector2 where,int kind,string sound,bool beforeTick=false)
    {
        // Unfurl occurs in PreUpdateMovement. The same update's PostUpdate
        // increments age; its first rendered sample must be frame zero too.
        Echo = where; Tone = kind; FlashAge = beforeTick ? -1 : 0;
        Ping(Player,sound);
    }
    void Say(string cn,string en,Color tint)
    {
        if (Local(Player)) CombatText.NewText(Player.Hitbox,tint,L(cn,en));
    }
    public override void PreUpdateMovement()
    {
        Driven=false;
        var p=Player;
        if (!Own(p) || !DeepReef.Present || !DeepReef.Extent.Contains(p.Center.ToTileCoordinates()) || !Quiet(p)) return;
        int x=(int)(p.Center.X/16), y=(int)(p.Center.Y/16);
        if (Rising && Free(p) && DeepReef.LiveSpring() && Math.Abs(p.Center.X-DeepReef.World(DeepReef.Vent).X)<34)
        {
            float delta=DeepReef.World(DeepReef.Vent).X-p.Center.X;
            p.velocity.X=MathHelper.Lerp(p.velocity.X,Math.Clamp(delta*.12f,-2f,2f),.25f);
            p.velocity.Y=MathHelper.Lerp(p.velocity.Y,-6.6f,.36f);
            p.fallStart=(int)(p.position.Y/16);
            return;
        }
        // Never spend a pod or lift against a deliberate hook, drop or wing.
        if (p.controlHook || p.controlDown || p.grappling[0]>=0 || p.wings>0 && p.wingTime>0) return;
        if (DeepReef.Current(x,y) && p.controlJump)
        {
            Driven=true;
            p.velocity.Y=MathHelper.Lerp(p.velocity.Y,-6.5f,.23f);
            p.fallStart=(int)(p.position.Y/16);
            return;
        }
        if (Wind && !jumped && p.controlJump && p.velocity.Y>WindFallSpeed && !p.wet && DeepReef.ZoneAt(p.Center)>=0)
        {
            Wind=false; Drift=72;
            Touch(p.Center,0,"Unfurl",beforeTick:true);
        }
        if (Drift>0 && p.controlJump && !p.wet && DeepReef.ZoneAt(p.Center)>=0)
        {
            p.velocity.Y=Math.Min(1.46f,p.velocity.Y);
            p.fallStart=(int)(p.position.Y/16);
        }
    }

    public override void PostUpdate()
    {
        var p=Player;
        if (!Own(p) || !DeepReef.Present) return;
        if (FlashAge<90) FlashAge++;
        if (rest>0) rest--;
        if (spent>0) spent--;
        if (block>0) block--;
        if (!p.controlDown) needsRelease=false;
        if (Drift>0 && (!p.controlJump || p.velocity.Y<=0 || p.wet)) Drift=0;
        if (Drift>0) Drift--;
        jumped=p.controlJump;
        var loc=p.Center.ToTileCoordinates();
        if (!DeepReef.Extent.Contains(loc))
        {
            Held=Notes=Attending=Transit=Drift=samples=0;
            Rising=Wind=Driven=false;
            return;
        }
        if (!Quiet(p))
        {
            Rising=Driven=false; Held=Attending=Transit=Drift=samples=0;
            return;
        }
        Sample(p);
        if (CanPick && p.Center.Y<DeepReef.Midpoint.Y*16 && !p.wet && p.velocity.Y<-.3f &&
            !p.controlHook && !p.controlDown && p.grappling[0]<0)
        {
            foreach (Point pod in DeepReef.Signs(0))
            {
                var fruit=DeepReef.World(pod)-new Vector2(0,66);
                Vector2 gap=fruit-p.Center;
                if (Math.Abs(gap.X)>29 || Math.Abs(gap.Y)>29 || !DeepReef.HasPod(pod)) continue;
                Wind=true; spent=520;
                Touch(fruit,0,"Pod");
                Say("收好风种，落下时再按跳跃","Windseed: jump again while falling",new Color(255,194,114));
                break;
            }
        }

        Vector2 spring=DeepReef.World(DeepReef.Vent);
        var gapToSource = p.Center - spring;
        if (Main.hardMode && !DeepReef.Upwelling && Math.Abs(gapToSource.X)<=PearlHalfWidth &&
            gapToSource.Y>=-158 && gapToSource.Y<=PearlFloor && DeepReef.LiveSpring() && Free(p) &&
            !p.lavaWet && !p.honeyWet)
        {
            if (!Rising && p.wet && gapToSource.Y>=PearlStart)
            {
                if (++Held>=16)
                {
                    Held=16; Rising=true;
                    Touch(spring,1,"Lift");
                }
            }
            else if (Rising)
            {
                Held++;
                if (gapToSource.Y<=-120 && Held>=26)
                {
                    DeepReef.Answer(false);
                    Touch(p.Center,1,"Surface");
                    if (DeepReef.Upwelling) Say("藤井在倒流。按住跳跃向上","Vines now lift. Hold jump to rise",Color.Aquamarine);
                    Held=0; Rising=false;
                }
                else if (Held>180) { Held=0; Rising=false; }
            }
            else Held=0;
        }
        else { Held=0; Rising=false; }

        if (DeepReef.Upwelling && !DeepReef.Chorus && NPC.downedMoonlord)
        {
            var room=DeepReef.Whale; room.Inflate(5,6);
            if (!room.Contains(loc)) { Attending=Notes=left=0; return; }
            if (Notes>=3) { if (++left>120) { Notes=left=0; } return; }
            Point spot=DeepReef.Rib(Notes);
            if (!Standing(p,spot) || !DeepReef.Survives(spot,2)) { Attending=0; return; }
            if (++Attending<24+Notes*8) return;
            Attending=0;
            Touch(DeepReef.World(spot)-new Vector2(0,47+8*Notes),2,"Rib"+Notes);
            Notes++;
            if (Notes==3)
            {
                DeepReef.Answer(true);
                if (DeepReef.Chorus) Say("鲸歌已通。按住下键，听风根回应","Hold down here to answer the Windroots",new Color(187,210,255));
            }
        }
        if (!DeepReef.Chorus || needsRelease || block!=0 || !p.controlDown ||
            p.controlUseItem || p.controlJump || p.controlLeft || p.controlRight)
        {
            Transit=0; return;
        }
        bool above=Standing(p,DeepReef.Mouth);
        if (!above && !Standing(p,DeepReef.Rib(2))) { Transit=0; return; }
        if (++Transit<60) return;
        Transit=0; needsRelease=true; block=150;
        if (Main.netMode==NetmodeID.MultiplayerClient) return;
        if (DeepReef.SailBack(p,above)) Touch(p.Center,2,"Surface");
        else if (rest==0) { rest=90; Say("两头都要留下安全落脚处","Keep both landings clear of danger",Color.SandyBrown); }
    }
}
