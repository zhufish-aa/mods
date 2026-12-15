using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

// Observer only. Never spawns or removes enemies, awards credit, modifies AI,
// edits life or applies damage. The current trial must actually hit the
// passage's own shades with an item that can be obtained BEFORE this route.
public sealed class PassageWitness : GlobalNPC
{
    internal sealed class Meter
    {
        internal readonly int Route;
        internal readonly int Tool;
        internal int Spawned, Hits, Killed, Damage, ContactTicks, Frames;
        internal Meter(int route, int tool)
        {
            Route = route;
            Tool = tool;
        }

        internal bool Ours(NPC target) => target.ModNPC is UndertowShade && (int)target.ai[3] == Route;
    }

    internal static Meter Live;
    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        if (Live?.Ours(npc) == true)
            Live.Spawned++;
    }

    public override void OnHitByProjectile(NPC npc, Projectile shot, NPC.HitInfo hit, int damageDone)
    {
        if (Live?.Ours(npc) != true || shot.owner != 0 || !shot.friendly || shot.ModProjectile is not Spark ||
           (int)shot.ai[0] != Live.Tool || damageDone <= 0)
            return;
        Live.Hits++;
        Live.Damage += damageDone;
    }

    public override void OnKill(NPC npc)
    {
        if (Live?.Ours(npc) == true)
            Live.Killed++;
    }
}

public sealed partial class Probe
{
    sealed partial class Trek
    {
        PassageWitness.Meter witness;
        Action<Player> contact;
        // Previous ranged boss drop, no refit from the run under test.
        void IssueKit(int routeIndex)
        {
            int source = routeIndex switch
            {
                4 => 2,
                9 => 6,
                11 => 10,
                17 => 14,
                19 => 18,
                _ => -1
            };
            if (source < 0)
                return;
            Check(Voyage.Cleared(source) && source < routeIndex, "available pre-passage gift");
            var tool = actor.inventory[3] = new Item(host.Id("Tool", source));
            Check(tool.ModItem is Gift && tool.DamageType == DamageClass.Ranged && tool.useAmmo == 0, "unmodified prior gift");
            (int head, int body, int feet) = routeIndex switch
            {
                4 => (ItemID.NecroHelmet, ItemID.NecroBreastplate, ItemID.NecroGreaves),
                9 => (ItemID.ShroomiteHeadgear, ItemID.ShroomiteBreastplate, ItemID.ShroomiteLeggings),
                _ => (ItemID.VortexHelmet, ItemID.VortexBreastplate, ItemID.VortexLeggings)
            };
            actor.armor[0] = new Item(head);
            actor.armor[1] = new Item(body);
            actor.armor[2] = new Item(feet);
            witness = new PassageWitness.Meter(routeIndex, source);
            var method = typeof(Player).GetMethod("Update_NPCCollision", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                null, Type.EmptyTypes, null);
            Check(method != null && method.ReturnType == typeof(void), "engine contact callback not found");
            contact = method.CreateDelegate<Action<Player>>();
            Write($"TREK-KIT #{routeIndex + 1:00} actual earlier gift #{source + 1:00} {tool.ModItem.Name}, vanilla armor={head}/{body}/{feet}. No immunity, health scaling, healing commands or temporary invulnerability fixture.");
        }

        // Aim at the currently visible target. LocalHands gives Terraria's
        // ItemCheck owner status for this player's normal use input only.
        void Aim()
        {
            var foe = T.npc.Where(n => n.active && witness.Ours(n) &&
                Math.Abs(n.Center.X - actor.Center.X) < W * .48f && Math.Abs(n.Center.Y - actor.Center.Y) < H * .48f)
                .OrderBy(n => Vector2.DistanceSquared(n.Center, actor.Center)).FirstOrDefault();
            if (foe == null)
                return;
            witness.ContactTicks++;
            var delta = foe.Center - actor.Center;
            float lead = Math.Clamp(delta.Length() / Math.Max(10f, actor.HeldItem.shootSpeed), 1, 11);
            var cursor = delta + foe.velocity * lead;
            T.mouseX = (int)Math.Clamp(cursor.X + W / 2, 1, W - 2);
            T.mouseY = (int)Math.Clamp(cursor.Y + H / 2, 1, H - 2);
            actor.controlUseItem = tick % 3 != 0;
        }

        void UseCombatEngine()
        {
            witness.Frames++;
            int prevOwner = T.myPlayer, prevNet = T.netMode;
            try
            {
                foreach (var npc in T.ActiveNPCs)
                    if (witness.Ours(npc))
                        npc.UpdateNPC(npc.whoAmI);
                // Player.Update is the server mirror; run the local-only body
                // collision callback once and let Terraria apply any hurt.
                T.myPlayer = 0;
                T.netMode = NetmodeID.SinglePlayer;
                contact(actor);
                T.netMode = prevNet;
                for (int j = 0; j < T.maxProjectiles; j++)
                {
                    var projectile = T.projectile[j];
                    if (!projectile.active)
                        continue;
                    if (projectile.hostile)
                        T.netMode = NetmodeID.SinglePlayer;
                    projectile.Update(j);
                    T.netMode = prevNet;
                }
            }
            finally
            {
                T.myPlayer = prevOwner;
                T.netMode = prevNet;
            }

            Check(!actor.dead && actor.statLife > 0 && !LocalHands.Sunk, "pilot lost to a shade");
        }

        void GuardedPassage(int i)
        {
            Check(witness != null && PassageWitness.Live == null && !LocalHands.Rig && !LocalHands.Sunk &&
                  string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("AFTERTIDES_POST")),
                  "combat harness must be exclusive and lethal");
            int owner = T.myPlayer, net = T.netMode, mx = T.mouseX, my = T.mouseY, selected = actor.selectedItem;
            string chain = LocalHands.Chain;
            int history = LocalHands.Count;
            try
            {
                actor.selectedItem = 3;
                LocalHands.Count = 0;
                LocalHands.Chain = "";
                PassageWitness.Live = witness;
                LocalHands.Rig = true;
                Write($"TREK-DUEL #{i + 1:00} hp={actor.statLife} armor={actor.statDefense} damage={actor.GetWeaponDamage(actor.HeldItem)}");
                Passage(i);
                actor.controlUseItem = false;
                // Let remaining projectiles expire. Do not clear a live shot to
                // make the subsequent pilot's environment look clean.
                bool Flying() => T.projectile.Any(p => p.active && p.owner == 0 && p.friendly);
                for (int n = 0; n < 440 && Flying(); n++)
                    Pulse();
                Write($"TREK-DUEL-END #{i + 1:00} spawned={witness.Spawned} kills={witness.Killed} hits={witness.Hits} realDamage={witness.Damage} bodyHits={LocalHands.Count} hp={actor.statLife} visible={witness.ContactTicks}/{witness.Frames}");
                Check(witness.Spawned > 0 && witness.Spawned == witness.Killed && witness.Hits >= witness.Killed &&
                    witness.Damage > 0 && witness.ContactTicks > 0 && !Flying() && !T.npc.Any(n => n.active && n.ModNPC is UndertowShade),
                    "real kills from the declared gift and clean departure");
            }
            finally
            {
                actor.controlUseItem = false;
                actor.selectedItem = selected;
                LocalHands.Rig = false;
                PassageWitness.Live = null;
                LocalHands.Chain = chain;
                LocalHands.Count = history;
                T.myPlayer = owner;
                T.netMode = net;
                T.mouseX = mx;
                T.mouseY = my;
            }
        }
    }
}
