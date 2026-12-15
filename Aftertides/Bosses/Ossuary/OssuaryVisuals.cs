using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// Clean 4-Layer UE5 Backdrop & Boss Aura visuals for Boss 18 (Ossuary Beacon).
/// ZERO legacy GPT Prism/Leap/Wake/Refuge clutter!
/// Features spinning Maritime Astrolabe seals, ground slam charge rings, and death supernova finale.
/// </summary>
public abstract partial class TideLord
{
    internal void OssuaryBackdrop(Vector2 camera)
    {
        Vector2 chest = C - camera;
        Vector2 lamp = BeaconPin() - camera;
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        // 1. Subtle majestic Maritime Astrolabe halo behind the skeletal lighthouse beast (scales with Act!)
        if (ossuaryDeath < 0 && op > 0.15f)
        {
            float auraR = Phase == 0 ? 220f : Phase == 1 ? 265f : 310f;
            Color sealTint = Phase >= 2 ? AbyssalCinema.SolarGold.Body : AbyssalCinema.AbyssalAzure.Body;
            AbyssalCinema.QueueCard("VFX/SoftGlow", lamp, new Vector2(auraR * 1.45f), 0f, AbyssalCinema.SolarGold.Edge, (0.20f + 0.08f * Phase) * op, false);
            AbyssalCinema.QueueCard("Ossuary/Astrolabe", lamp, new Vector2(auraR), t * (Phase >= 2 ? 0.55f : 0.30f), sealTint, (0.28f + 0.12f * Phase) * op, false);
            if (Phase >= 1)
                AbyssalCinema.QueueCard("Ossuary/Flare", lamp, new Vector2(96f + 18f * Sin(t * 6f)), t * 0.4f, AbyssalCinema.SolarGold.Core, (0.55f + 0.20f * Phase) * op, true);
        }

        // 2. State-specific architectural staging (Astrolabe charge seals — ZERO goofy radar ovals or arc sticks!)
        if (ossuaryState is OssuaryState.ReefPillars or OssuaryState.CataclysmPillars && ossuaryTick < 32)
        {
            float u = ossuaryTick / 32f;
            Vector2 floor = NPC.Bottom - camera;
            float sz = 290f * (1.15f - 0.35f * EaseOutExpo(u));
            AbyssalCinema.QueueCard("Ossuary/Astrolabe", floor, new Vector2(sz, sz * 0.36f), t * 2.6f, AbyssalCinema.SolarGold.Body, (0.40f + 0.55f * u) * op, true);
            AbyssalCinema.QueueCard("Ossuary/Flare", floor, new Vector2(180f * u, 72f * u), 0f, AbyssalCinema.SolarGold.Core, 0.85f * u * op, true);
        }
        else if (ossuaryState == OssuaryState.GrandApocalypse)
        {
            float env = Sin(PI * Unit(ossuaryTick / 210f));
            AbyssalCinema.RequestDim(0.28f * env);
            AbyssalCinema.QueueCard("Ossuary/Astrolabe", chest, new Vector2(460f * EaseOutExpo(ossuaryTick / 18f)), -t * 0.42f, AbyssalCinema.SolarGold.Body, 0.55f * env * op, false);
        }

        // 3. Death Supernova Finale (crisp expanding Astrolabe + blinding Fresnel flare!)
        if (ossuaryDeath >= 0)
        {
            float dt = Unit(ossuaryDeath / 90f);
            float burst = Sin(PI * dt);
            AbyssalCinema.QueueCard("Ossuary/Astrolabe", lamp, new Vector2(220f + 460f * EaseOutExpo(dt)), t * 2.2f, AbyssalCinema.AbyssalAzure.Body, burst * 0.90f, true);
            AbyssalCinema.QueueCard("Ossuary/Flare", lamp, new Vector2(160f + 420f * burst), -t * 1.4f, AbyssalCinema.SolarGold.Core, burst * 0.96f, true);
        }
    }
}
