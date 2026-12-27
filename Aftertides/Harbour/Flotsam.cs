using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed partial class HarbourWorld
{
    // Don't place tiles to represent drifting loot. A lost crate is an
    // ephemeral actor; furniture, sand, slopes and user wiring stay intact.
    static bool Surface(Player p,int radius,int side,out Point ground)
    {
        int x = p.Center.ToTileCoordinates().X + radius * side;
        int origin = Math.Clamp(p.Center.ToTileCoordinates().Y, 38, (int)Main.worldSurface);
        ground = default;
        if (x < 32 || x >= Main.maxTilesX-32) return false;
        for (int y = Math.Max(33,origin-32); y <= Math.Min((int)Main.worldSurface+24,origin+50); y++) {
            if (!WorldGen.SolidTile(x,y) || !CanStand(x,y) || Main.wallHouse[Main.tile[x,y-1].WallType]) continue;
            if (Main.tile[x,y].TileType == TileID.Spikes || Main.tile[x,y].TileType == TileID.WoodenSpikes) continue;
            if (Collision.SolidCollision(new Vector2(x*16-18,y*16-48),52,48)) continue;
            ground = new Point(x,y);
            return true;
        }
        return false;
    }

    static bool ScatterBox(Player p)
    {
        if (p == null) return false;
        int count = 0, close = 0, active = 0;
        foreach (NPC n in Main.ActiveNPCs) {
            active++;
            if (n.ModNPC is not DriftParcel) continue;
            if (Vector2.DistanceSquared(n.Center,p.Center) < 1280*1280) ++close;
            count++;
        }
        if (count >= 10 || close >= 4 || active > Main.maxNPCs-15) return false;
        for (int k=0;k<20;++k) {
            if (!Surface(p,Main.rand.Next(6,38),Main.rand.NextBool() ? 1 : -1,out var s)) continue;
            bool clear = true;
            foreach (var npc in Main.ActiveNPCs)
                if (npc.ModNPC is DriftParcel && Vector2.DistanceSquared(npc.Center,s.ToWorldCoordinates()) < 130*130) clear = false;
            if (!clear) continue;
            int slot = NPC.NewNPC(new EntitySource_Misc("Aftertides:Flotsam"),s.X*16+8,s.Y*16-6,
                NPCType<DriftParcel>(),0,Main.rand.Next(1,32000));
            if ((uint)slot >= Main.maxNPCs) return false;
            Main.npc[slot].netUpdate = true;
            return true;
        }
        return false;
    }

    static void Pry(Player p,int slot,int seal)
    {
        if (Season != Watch.Fog || Paused || !Authority || (uint)slot >= Main.maxNPCs || !Live(p)) return;
        var npc = Main.npc[slot];
        if (!npc.active || npc.ModNPC is not DriftParcel || (int)npc.ai[0] != seal || !DriftParcel.InReach(npc,p)) return;
        npc.active = false;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,slot);
        var src = npc.GetSource_Loot();
        void Take(int type,int count = 1) => Item.NewItem(src,npc.Hitbox,type,count);
        Take(ItemType<SaltAzurite>(),Main.rand.Next(3,8));
        Take(ItemType<BrineShell>(),Main.rand.Next(2,5));
        Take(Main.rand.Next(4) switch {
            0 => ItemType<ReturnDraught>(), 1 => ItemType<TailwindDraught>(),
            2 => ItemType<EchoDraught>(), _ => ItemID.SpelunkerPotion
        });
        switch (Main.rand.Next(7)) {
            case 0: Take(ItemType<TideFloat>()); break;
            case 1: Take(ItemType<InletCrate>()); break;
            case 2: Take(ItemType<CloudDown>(),4); break;
            case 3: Take(ItemType<TideLine>()); break;
            default: Take(ItemID.SilverCoin,Main.rand.Next(17,39)); break;
        }
        Discover();
        Score(Watch.Fog,6);
        OpenedAt(p,npc.Center);
    }

    static void Deploy(Player p,int order)
    {
        if (p == null) return;
        int side = Main.rand.NextBool() ? 1 : -1;
        if (Season == Watch.Lights) side = p.Center.X < Main.maxTilesX*8 ? -1 : 1;
        int distance = Main.rand.Next(34,52)+order*4;
        if (!WorldGen.InWorld((int)(p.Center.X/16)+distance*side, (int)(p.Center.Y/16), 34)) side = -side;
        Crew kind = Season switch {
            Watch.Fog => (Crew)Main.rand.Next(3),
            Watch.Rain when order == 1 => Main.rand.NextBool(3) ? Crew.Boat : Crew.Fish,
            Watch.Rain => (Crew)Main.rand.Next(3,7),
            _ when order == 0 => Wave == 3 && Main.rand.NextBool(2) ? Crew.Bearer : Crew.Cutlass,
            _ when order == 1 => Wave == 1 ? Crew.Cutlass : Crew.Cannon,
            _ => order == 2 ? Crew.Bearer : Crew.Cutlass
        };
        Vector2 at;
        if (kind is Crew.Box or Crew.Tea) {
            if (Surface(p,distance,side,out Point q)) at = q.ToWorldCoordinates(8,-3);
            else { at = p.Center; kind = Crew.Lamp; }
        } else at = p.Center;
        if (at == p.Center) {
            at.X = Math.Clamp(p.Center.X+side*distance*16,600,Main.maxTilesX*16-600);
            at.Y = Math.Max(620,p.Center.Y - (kind == Crew.Cutlass ? 18 : Main.rand.Next(64,265)));
            for (int i = 0; i < 12 && Collision.SolidCollision(at-new Vector2(32,60),64,62); i++) at.Y -= 24;
            if (at.Y < 535 || Collision.SolidCollision(at-new Vector2(32,60),64,62)) return;
        }
        foreach (var player in Main.ActivePlayers)
            if (Live(player) && Vector2.DistanceSquared(player.Center,at) < 278*278) return;
        int id = NPC.NewNPC(new EntitySource_Misc("Aftertides:Flotilla"),(int)at.X,(int)at.Y,FleetFoe.TypeOf(kind),0,
            0, -order*8, 0, 0,p.whoAmI);
        if ((uint)id < Main.maxNPCs) Main.npc[id].netUpdate = true;
    }

    // Use an explicit despawn packet for late joiners. NPC.netUpdate alone is
    // skipped by Terraria for an inactive NPC.
    internal static void Dismiss(NPC n)
    {
        if (!Authority) return;
        n.active = false;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,n.whoAmI);
    }
}

public sealed class DriftParcel : ModNPC
{
    public override string Texture => "Aftertides/Assets/Harbour/DriftParcel";
    public override void SetStaticDefaults()
    {
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers { Hide = true });
        NPCID.Sets.CantTakeLunchMoney[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = 34; NPC.height = 30;
        NPC.aiStyle = -1;
        NPC.lifeMax = 1;
        NPC.dontTakeDamage = true;
        NPC.friendly = true;
        NPC.chaseable = false;
        NPC.npcSlots = 0;
    }
    public override bool CanChat() => false;
    public override bool CheckActive() => false;
    public override bool? CanBeHitByProjectile(Projectile p) => false;
    public override bool CanBeHitByNPC(NPC n) => false;
    internal static bool InReach(NPC n,Player p) => Vector2.DistanceSquared(p.Center,n.Center) <= 124*124 &&
        Collision.CanHitLine(p.Center,1,1,n.Center,1,1);

    public override void AI()
    {
        if (HarbourWorld.Season != Watch.Fog || ++NPC.localAI[0] > 60*70) { HarbourWorld.Dismiss(NPC); return; }
        NPC.velocity.X *= .8f;
        if (Main.dedServ) return;
        Lighting.AddLight(NPC.Center,.65f,.42f,.16f);
        var p = Main.LocalPlayer;
        if (!Main.gameMenu && InReach(NPC,p) && NPC.Hitbox.Contains(Main.MouseWorld.ToPoint())) {
            p.cursorItemIconID = ItemType<InletCrate>();
            p.cursorItemIconEnabled = true;
            p.noThrow = 2;
        }
    }
}

public sealed partial class HarbourPlayer
{
    public override void ProcessTriggers(TriggersSet triggers)
    {
        if (HarbourWorld.Season != Watch.Fog || Main.dedServ || Main.mapFullscreen || Main.playerInventory ||
            Player.mouseInterface || !Main.mouseRight || !Main.mouseRightRelease || Main.drawingPlayerChat || Player.dead) return;
        foreach (var n in Main.ActiveNPCs) {
            if (n.ModNPC is not DriftParcel || !n.Hitbox.Contains(Main.MouseWorld.ToPoint()) || !DriftParcel.InReach(n,Player)) continue;
            Main.mouseRightRelease = false;
            HarbourWorld.Request(Player,Dispatch.Sign,n.whoAmI,(int)n.ai[0]);
            break;
        }
    }
}
