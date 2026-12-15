using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class KarstWorld
{
    static int wildlifeTick;
    static readonly Point[] Banks = {
        new(60, 31), new(94, 26), new(70, 71), new(155, 65), new(56, 107), new(115, 107)
    };

    static void TendWildlife()
    {
        if (++wildlifeTick < 150) return;
        wildlifeTick = 0;
        if (Crossing.Running || Atlas.Busy() || Main.invasionType > 0) return;
        int count = 0;
        foreach (var n in Main.ActiveNPCs) if (n.ModNPC is KarstResident) count++;
        if (count >= 6) return;
        foreach (var p in Main.ActivePlayers)
        {
            if (p.dead || p.ghost || !Inside(p.Center)) continue;
            float best = 665 * 665;
            bool fish = false;
            Vector2 site = Vector2.Zero;
            for (int k = 0; k < KarstPlan.Brine.Length + Banks.Length; k++)
            {
                bool swimming = k < KarstPlan.Brine.Length;
                var at = TileAt(swimming ? KarstPlan.Brine[k] : Banks[k - KarstPlan.Brine.Length]);
                var near = new Vector2(at.X * 16 + 8, at.Y * 16 + (swimming ? 8 : -13));
                float d = Vector2.DistanceSquared(near, p.Center);
                if (d > best) continue;
                bool occupied = false;
                foreach (var npc in Main.ActiveNPCs)
                    if (npc.ModNPC is KarstResident && Vector2.DistanceSquared(npc.Center, near) < 245 * 245)
                    { occupied = true; break; }
                if (occupied || Collision.SolidCollision(near - new Vector2(14, 11), 28, 22)) continue;
                if (swimming)
                {
                    if (!Water(at.X, at.Y) || !Water(at.X - 1, at.Y) || !Water(at.X + 1, at.Y)) continue;
                }
                else if (!HasShelf(at.X, at.Y)) continue;
                fish = swimming; site = near; best = d;
            }
            if (site == Vector2.Zero) continue;
            int type = fish ? ModContent.NPCType<BailerRay>() : ModContent.NPCType<SpindleCrab>();
            int idx = NPC.NewNPC(new EntitySource_WorldEvent(), (int)site.X, (int)site.Y + 11,
                type, 1, 0, 0, site.X, site.Y, p.whoAmI);
            if (idx >= 0 && idx < Main.maxNPCs && Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, idx);
            break;
        }
    }

    internal static bool HasShelf(int x, int y)
    {
        if (!WorldGen.InWorld(x, y, 5)) return false;
        var t = Main.tile[x, y];
        return t.HasUnactuatedTile && Main.tileSolid[t.TileType] && !Main.tileSolidTop[t.TileType] &&
            (int)t.Slope == 0 && !t.IsHalfBlock;
    }
}

// Life follows the tide without occupying a hostile spawn pool. The ray switches
// from patrolling its original basin to escorting a bather; the crab taps its
// high claw whenever someone approaches, then backs away along the ledge.
public abstract class KarstResident : ModNPC
{
    protected abstract bool Swimmer { get; }
    public override string Texture => "Aftertides/Assets/Soundings/" + Name;
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 8;
        NPCID.Sets.CantTakeLunchMoney[Type] = true;
    }
    public override void SetDefaults()
    {
        NPC.width = Swimmer ? 32 : 28; NPC.height = 22;
        NPC.damage = 0; NPC.lifeMax = 24; NPC.friendly = true;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.dontTakeDamage = true;
        NPC.knockBackResist = 0; NPC.aiStyle = -1; NPC.npcSlots = .03f;
        SpawnModBiomes = new[] { ModContent.GetInstance<BreathingKarst>().Type };
    }
    public override void SetBestiary(BestiaryDatabase db, BestiaryEntry e) =>
        e.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary." + Name));
    public override void FindFrame(int height)
    {
        float stride = MathF.Abs(NPC.velocity.X);
        NPC.frameCounter = (NPC.frameCounter + (Swimmer ? .12 : .085) + Math.Min(.16, stride * .05)) % 8;
        NPC.frame.Y = (int)NPC.frameCounter * height;
    }
    public override bool CheckActive() => false;
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;

    bool Valid(Vector2 center)
    {
        int x = (int)(center.X / 16), y = (int)(center.Y / 16);
        if (!WorldGen.InWorld(x, y, 5) || Collision.SolidCollision(center - new Vector2(14, 11), 28, 22)) return false;
        if (Swimmer) return KarstWorld.Water(x, y) && KarstWorld.Water(x - 1, y) && KarstWorld.Water(x + 1, y);
        return KarstWorld.HasShelf(x - 1, y + 1) && KarstWorld.HasShelf(x + 1, y + 1);
    }

    public override void AI()
    {
        bool authority = Main.netMode != NetmodeID.MultiplayerClient;
        float age = ++NPC.ai[0];
        Vector2 home = new(NPC.ai[2], NPC.ai[3]);
        if (authority && (int)age % 40 == 0 && age < 1910 &&
            (!Valid(home) || Atlas.Busy() || Crossing.Running))
        {
            age = NPC.ai[0] = 1910;
            NPC.netUpdate = true;
        }
        if (age >= 1910)
        {
            NPC.velocity *= .89f;
            NPC.Opacity = MathHelper.Clamp((1950 - age) / 40f, 0, 1);
            if (age >= 1950 && authority)
            {
                NPC.active = false; NPC.netUpdate = true;
                if (Main.netMode == NetmodeID.Server)
                    NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
            }
            return;
        }
        NPC.Opacity = MathHelper.Clamp(age / 34f, 0, 1);
        Vector2 aim = home;
        if (Swimmer)
        {
            aim += new Vector2(MathF.Sin(age * .024f) * 53, MathF.Sin(age * .041f) * 13);
            foreach (var p in Main.ActivePlayers)
            {
                if (!p.wet || p.dead || p.ghost || Vector2.DistanceSquared(p.Center, home) > 112 * 112) continue;
                var escort = p.Bottom + new Vector2(-24 * p.direction, -8);
                if (Valid(escort)) aim = escort;
                break;
            }
        }
        else
        {
            aim.X += MathF.Round(MathF.Sin(age * .019f)) * 57;
            foreach (var p in Main.ActivePlayers)
            {
                if (p.dead || p.ghost || Vector2.DistanceSquared(p.Center, home) > 95 * 95) continue;
                aim.X = home.X + (p.Center.X < home.X ? 1 : -1) * 53;
                break;
            }
        }
        var d = aim - NPC.Center;
        var speed = d.SafeNormalize(Vector2.Zero) * Math.Min(d.Length() * .09f, Swimmer ? 2.1f : 1.6f);
        NPC.velocity = Vector2.Lerp(NPC.velocity, speed, .19f);
        if (!Valid(NPC.Center + NPC.velocity))
        {
            var back = (home - NPC.Center).SafeNormalize(Vector2.Zero);
            NPC.velocity = Valid(NPC.Center + back) ? back : Vector2.Zero;
        }
        if (MathF.Abs(NPC.velocity.X) > .2f) NPC.spriteDirection = NPC.velocity.X < 0 ? 1 : -1;
        NPC.rotation = Swimmer ? NPC.velocity.Y * .07f : 0;
        if (!Main.dedServ)
        {
            float k = .18f + .035f * MathF.Sin(age * .075f);
            if (Swimmer) Lighting.AddLight(NPC.Center, .21f, .56f, .52f);
            else Lighting.AddLight(NPC.Center, k * 1.8f, k * 1.04f, k * .65f);
        }
    }
}
public sealed class BailerRay : KarstResident { protected override bool Swimmer => true; }
public sealed class SpindleCrab : KarstResident { protected override bool Swimmer => false; }
