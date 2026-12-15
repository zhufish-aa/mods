using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed class HangingRiver : ModBiome
{
    public override string BestiaryIcon => "Aftertides/Assets/Cloudbank/Pin2";
    public override string BackgroundPath => "Aftertides/Assets/Cloudbank/Almanac";
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeLow;
    // A 168-tick bar at normal speed. This is a pacing relationship, not a
    // playback clock: the machines work identically with all audio muted.
    public override int Music => Main.dedServ || Main.gameMenu || Crossing.Running ||
        Main.invasionType > 0 || Atlas.Busy() ? -1 : MusicLoader.GetMusicSlot(Mod,"Assets/Cloudbank/Music/Upstream");
    public override bool IsBiomeActive(Player player) => Cloudbank.Visiting(player);
    public override void OnEnter(Player player)
    {
        if (Main.dedServ || Main.gameMenu || player.whoAmI != Main.myPlayer ||
            Cloudbank.Natural == default || Crossing.Running || Atlas.Busy()) return;
        var h = player.GetModPlayer<RainJourney>();
        if (h.Welcomed) return;
        h.Welcomed = true;
        string direction = Main.hardMode ? Cloudbank.Bearing(0,player)
            : Atlas.L("困难模式后从西帆渡送鲤。", "Launch from Sail Quay in Hardmode.");
        Main.NewText(Atlas.L("悬河埠 · 逆瀑中按上升起，按下穿过木台。", "Hanging River · Up to ride a current, Down through platforms. ")
            + direction, Cloudbank.Tint(1));
    }
}

public sealed partial class Cloudbank
{
    static int visitorClock;
    public override void PostUpdateNPCs()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || ++visitorClock < 150) return;
        visitorClock = 0;
        if (Atlas.Busy() || Main.invasionType > 0) return;
        int type = ModContent.NPCType<KiteKoi>();
        int total = NPC.CountNPCS(type);
        if (total >= (Returned ? 5 : 3)) return;
        foreach (var p in Main.ActivePlayers) {
            if (!Ready(p) || !Visiting(p)) continue;
            int nearest = -1;
            float best = 760*760;
            for (int k = 0; k < 5; k++) {
                if (berths[k] == default) continue;
                float d = Vector2.DistanceSquared(p.Center, Pier(berths[k]));
                if (d < best) { best = d; nearest = k; }
            }
            if (nearest < 0 || !Intact(berths[nearest], nearest, true)) continue;
            int residents = 0;
            foreach (var n in Main.ActiveNPCs)
                if (n.type == type && (int)n.ai[1] == nearest) residents++;
            if (residents >= (Returned ? 2 : 1)) continue;
            var origin = Pier(berths[nearest]) - new Vector2(0,128);
            int id = NPC.NewNPC(new EntitySource_WorldEvent(), (int)origin.X, (int)origin.Y,
                type, 1, 0, nearest, residents, 0, p.whoAmI);
            if (id < Main.maxNPCs) Main.npc[id].netUpdate = true;
            break;
        }
    }
}

// The resident belongs to a berth. After the first return a smaller fry
// joins it. Near a traveller they turn towards the next destination.
public sealed class KiteKoi : ModNPC
{
    public override string Texture => "Aftertides/Assets/Cloudbank/KiteKoi";
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 12;
        NPCID.Sets.CantTakeLunchMoney[Type] = true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, new NPCID.Sets.NPCBestiaryDrawModifiers {
            Scale = .83f, PortraitScale = .84f
        });
    }
    public override void SetDefaults()
    {
        NPC.width = 58; NPC.height = 29; NPC.lifeMax = 45;
        NPC.friendly = true; NPC.damage = 0; NPC.knockBackResist = 0;
        NPC.noGravity = true; NPC.noTileCollide = true; NPC.lavaImmune = true;
        NPC.dontTakeDamage = true; NPC.npcSlots = .1f; NPC.aiStyle = -1;
        SpawnModBiomes = new[]{ ModContent.GetInstance<HangingRiver>().Type };
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
        => entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary.KiteKoi"));
    public override bool CanHitPlayer(Player target, ref int cooldownSlot) => false;
    public override bool CheckActive() => false;
    public override void FindFrame(int frameHeight)
    {
        NPC.frameCounter = (NPC.frameCounter + .15 + Math.Abs(NPC.velocity.X)*.018) % 12;
        NPC.frame.Y = (int)NPC.frameCounter * frameHeight;
    }
    public override void AI()
    {
        bool host = Main.netMode != NetmodeID.MultiplayerClient;
        int k = (int)NPC.ai[1];
        Point d = Cloudbank.Berth(k);
        Vector2 port = Cloudbank.Pier(d);
        int age = (int)++NPC.ai[0];
        bool small = NPC.ai[2] > 0;
        if (host && age % 30 == 1) {
            int match = -1;
            float best = 878*878;
            foreach (var p in Main.ActivePlayers) {
                if (p.dead || p.ghost) continue;
                float dist = Vector2.DistanceSquared(p.Center,port);
                if (dist < best) { best = dist; match = p.whoAmI; }
            }
            if (d == default || Atlas.Busy() || !Cloudbank.Intact(d,k,true)) NPC.localAI[0] = 210;
            else if (match < 0) NPC.localAI[0] += 30;
            else {
                NPC.localAI[0] = 0;
                if (NPC.target != match) { NPC.target = match; NPC.netUpdate = true; }
            }
            if (NPC.localAI[0] >= 180) {
                NPC.active = false; NPC.netUpdate = true;
                if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
                return;
            }
        }
        if (d == default) return;
        float t = age * .022f + k*1.7f + (small ? .63f : 0);
        float radius = small ? 107 : 141;
        Vector2 home = port + new Vector2(MathF.Sin(t)*radius, -119 + MathF.Sin(2*t)*(small ? 23 : 36) + (small ? 34 : 0));
        if ((uint)NPC.target < Main.maxPlayers) {
            var p = Main.player[NPC.target];
            if (host) {
                int bearing = p.active && Vector2.DistanceSquared(p.Center,port) < 235*235
                    ? p.GetModPlayer<RainJourney>().Dock + 1 : 0;
                if (NPC.ai[3] != bearing) { NPC.ai[3] = bearing; NPC.netUpdate = true; }
            }
            int next = (int)NPC.ai[3] - 1;
            if (p.active && next >= 0 && next != k && Cloudbank.Berth(next) != default) {
                var lead = (Cloudbank.Pier(Cloudbank.Berth(next)) - p.Center).SafeNormalize(Vector2.UnitX);
                home = p.Center + lead*98 + new Vector2(0, -41 + MathF.Sin(t*2)*10);
            }
        }
        Vector2 v = home - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity, v.SafeNormalize(Vector2.Zero) * MathF.Min(8,v.Length()*.16f), .17f);
        if (MathF.Abs(NPC.velocity.X) > .2f) NPC.spriteDirection = NPC.velocity.X > 0 ? 1 : -1;
        NPC.rotation = NPC.spriteDirection * NPC.velocity.Y*.033f;
        NPC.Opacity = Math.Clamp(age / 45f,0,1);
        if (host && age % 120 == 0) NPC.netUpdate = true;
        if (!Main.dedServ) Lighting.AddLight(NPC.Center, new Vector3(.47f,.29f,.14f));
    }
    public override bool PreDraw(SpriteBatch b, Vector2 screen, Color light)
    {
        bool portrait = NPC.IsABestiaryIconDummy;
        Vector2 center = NPC.Center - screen;
        float scale = NPC.scale * (NPC.ai[2] > 0 ? .62f : 1);
        float opacity = portrait ? 1 : NPC.Opacity;
        if (!portrait && !Glass.Quiet) Ink.Haze(b,center,Cloudbank.Tint((int)NPC.ai[1]),.18f*opacity,42*scale);
        b.Draw(Ink.Art("Cloudbank/KiteKoi"),center,new Rectangle(0,NPC.frame.Y,100,56),
            Color.Lerp(light,Color.White,.65f)*opacity,NPC.rotation,new Vector2(50,28),scale,
            NPC.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None,0);
        return false;
    }
}
