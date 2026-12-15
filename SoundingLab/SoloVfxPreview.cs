using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    void ClearSoloStage()
    {
        for (int i = 0; i < T.maxProjectiles; i++) T.projectile[i].active = false;
        Call(ProgramType("TideFX"), "Reset");
        Call(ProgramType("AbyssalCinema"), "Reset");
        Call(ProgramType("SurgeFragments"), "Replay", true);
    }

    void RenderSoloFrame(Vector2 camCenter, float globalTime, bool tickSim)
    {
        T.GlobalTimeWrappedHourly = globalTime;
        T.myPlayer = 0;
        T.screenWidth = W;
        T.screenHeight = H;
        T.screenPosition = new((int)(camCenter.X - W * 0.5f), (int)(camCenter.Y - H * 0.5f));

        if (tickSim)
        {
            Call(ProgramType("AbyssalCinema"), "TickDirector");
            for (int z = 0; z < T.maxProjectiles; z++)
            {
                var q = T.projectile[z];
                if (!q.active) continue;
                try { T.netMode = NetmodeID.SinglePlayer; q.Update(z); }
                finally { T.netMode = NetmodeID.Server; }
            }
        }

        device.SetRenderTarget(target);
        // Clean dark studio canvas so every additive & flow-field layer reads with zero background clutter
        device.Clear(new Color(9, 13, 22));
        Call(ProgramType("TidalRenderer"), "Back", device, Matrix.Identity, T.screenPosition);
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null);
        foreach (var p in T.ActiveProjectiles)
        {
            var white = Color.White;
            NativeShot(p, ref white);
        }
        batch.End();
        Call(ProgramType("AbyssalCinema"), "SubmitFront", T.screenPosition);
        Call(ProgramType("TideFX"), "Flush", device, Matrix.Identity);
        device.SetRenderTarget(null);
        Frame();
    }

    void SoloVfxShowcase()
    {
        if (device == null) throw new Exception("SoloVfxShowcase requires hidden FNA device (qa-image.flag)");
        int crescentType = ModContent.ProjectileType<OssuaryCrescent>();
        int spearType = ModContent.ProjectileType<OssuarySpear>();
        Vector2 origin = new(32000f, 3200f);

        // ==================== 1. STANDALONE OSSUARY CRESCENT PREVIEW ====================
        ClearSoloStage();
        OpenMovie("SoloPreview-OssuaryCrescent", 60);
        float gt = 0f;

        // Act A (0.0s - 3.5s, 210 frames @ 1x real-time 60fps): single pass, diagonal pass, 3-crescent fan
        for (int f = 0; f < 210; f++)
        {
            if (f == 6)
                Projectile.NewProjectile(null, origin + new Vector2(-460f, 0f), new Vector2(14.5f, 0f), crescentType, 80, 0f, 0, 265f);
            if (f == 68)
                Projectile.NewProjectile(null, origin + new Vector2(-420f, -210f), new Vector2(13.5f, 6.2f), crescentType, 80, 0f, 0, 280f);
            if (f == 128)
            {
                for (int k = -1; k <= 1; k++)
                {
                    Vector2 vel = new Vector2(13.5f, 0f).RotatedBy(k * 0.24f);
                    Projectile.NewProjectile(null, origin + new Vector2(-460f, k * 55f), vel, crescentType, 80, 0f, 0, 245f);
                }
            }
            gt += 1f / 60f;
            RenderSoloFrame(origin, gt, true);
        }

        // Act B (3.5s - 8.0s, 270 frames @ 0.33x smooth slow-motion camera-tracked hero close-up!)
        ClearSoloStage();
        int heroIdx = Projectile.NewProjectile(null, origin + new Vector2(-240f, 0f), new Vector2(11.0f, 0f), crescentType, 80, 0f, 0, 340f);
        Vector2 cam = origin + new Vector2(-120f, 0f);
        for (int f = 0; f < 270; f++)
        {
            bool simTick = (f % 3 == 0);
            gt += 1f / 180f; // Smooth 0.33x GPU UV flow between slow-mo ticks!
            if (heroIdx >= 0 && heroIdx < T.maxProjectiles && T.projectile[heroIdx].active)
                cam = Vector2.Lerp(cam, T.projectile[heroIdx].Center + new Vector2(30f, 0f), 0.14f);
            RenderSoloFrame(cam, gt, simTick);
        }
        FinishMovie();
        Write("SOLO PREVIEW DONE SoloPreview-OssuaryCrescent.mp4");

        // ==================== 2. STANDALONE OSSUARY SPEAR PREVIEW ====================
        ClearSoloStage();
        OpenMovie("SoloPreview-OssuarySpear", 60);
        gt = 0f;

        // Act A (0.0s - 3.5s, 210 frames @ 1x real-time 60fps): single lance, 7-lance curving fan volley
        for (int f = 0; f < 210; f++)
        {
            if (f == 6)
                Projectile.NewProjectile(null, origin + new Vector2(-480f, 0f), new Vector2(15.5f, 0f), spearType, 80, 0f, 0, 0f);
            if (f == 65)
            {
                for (int k = -3; k <= 3; k++)
                {
                    Vector2 vel = new Vector2(14.0f, 0f).RotatedBy(k * 0.16f);
                    Projectile.NewProjectile(null, origin + new Vector2(-460f, k * 28f), vel, spearType, 80, 0f, 0, -k * 0.008f);
                }
            }
            if (f == 135)
            {
                for (int k = -2; k <= 2; k++)
                {
                    Vector2 vel = new Vector2(14.5f, -3.5f).RotatedBy(k * 0.18f);
                    Projectile.NewProjectile(null, origin + new Vector2(-440f, 110f + k * 22f), vel, spearType, 80, 0f, 0, k * 0.009f);
                }
            }
            gt += 1f / 60f;
            RenderSoloFrame(origin, gt, true);
        }

        // Act B (3.5s - 8.0s, 270 frames @ 0.33x smooth slow-motion camera-tracked hero trio!)
        ClearSoloStage();
        int midSpear = -1;
        for (int k = -1; k <= 1; k++)
        {
            Vector2 vel = new Vector2(12.0f, 0f).RotatedBy(k * 0.14f);
            int idx = Projectile.NewProjectile(null, origin + new Vector2(-260f, k * 64f), vel, spearType, 80, 0f, 0, -k * 0.006f);
            if (k == 0) midSpear = idx;
        }
        cam = origin + new Vector2(-140f, 0f);
        for (int f = 0; f < 270; f++)
        {
            bool simTick = (f % 3 == 0);
            gt += 1f / 180f;
            if (midSpear >= 0 && midSpear < T.maxProjectiles && T.projectile[midSpear].active)
                cam = Vector2.Lerp(cam, T.projectile[midSpear].Center + new Vector2(20f, 0f), 0.14f);
            RenderSoloFrame(cam, gt, simTick);
        }
        FinishMovie();
        Write("SOLO PREVIEW DONE SoloPreview-OssuarySpear.mp4");
    }
}
