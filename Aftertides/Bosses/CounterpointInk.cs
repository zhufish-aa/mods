using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;
using static System.MathF;

namespace Aftertides;

// The world marks go behind the combatants, never into the projectile layer. The
// narrow staff is a UI layer: it stays above the boss bar at different camera zooms.
// Both paths also work when the conductor is outside the NPC draw rectangle.
public sealed class CounterpointInk : ModSystem
{
    private static readonly Color Brass = new(255, 221, 141), Mint = new(132, 249, 214),
        Milk = new(240, 255, 236);
    private static readonly SoundStyle Wood = Voice("Nock", .30f), GlassNote = Voice("Answer", .32f), Return = Voice("Home", .41f);
    private static SoundStyle Voice(string name, float volume) =>
        new("Aftertides/Assets/Counterpoint/" + name) {
            Volume = volume, PitchVariance = 0f, MaxInstances = 1,
            SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
        };

    internal static void Cue(int index, in Counterphrase s)
    {
        if (Main.dedServ || s.Player != Main.myPlayer || s.Part == Fret.Missed || Main.gameMenu) return;
        if (s.Part == Fret.Won) SoundEngine.PlaySound(Return);
        else if (s.Part is Fret.Land or Fret.Bend or Fret.Mirror or Fret.Reprise || s.Beat > 0)
            SoundEngine.PlaySound(GlassNote with { Pitch = s.Beat == 2 ? .17f : 0 });
        else SoundEngine.PlaySound(Wood with { Pitch = -.24f + .055f * (index % 5) });
    }

    internal static void Tap(in Counterphrase s)
    {
        if (!Main.dedServ && s.Player == Main.myPlayer && !Main.gameMenu)
            SoundEngine.PlaySound(Wood with { Pitch = .18f, Volume = .24f });
    }

    private static TideLord Listener(bool inspect)
    {
        foreach (var npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is not TideLord lord) continue;
            var s = lord.Phrase;
            if (!s.Playing || (uint)s.Player >= Main.maxPlayers) continue;
            if (inspect || s.Player == Main.myPlayer) return lord;
        }
        return null;
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || !(Main.expertMode || Main.masterMode)) return;
        var lord = Listener(false);
        if (lord == null || Main.LocalPlayer.dead || Main.LocalPlayer.ghost) return;
        // Physical inlays and direction glyphs only. The material and all
        // particle work are submitted independently by Surge.Backdrop.
        var batch = Main.spriteBatch;
        var g = batch.GraphicsDevice;
        var blend = g.BlendState;
        var depth = g.DepthStencilState;
        var raster = g.RasterizerState;
        var texture = g.Textures[0];
        var filter = g.SamplerStates[0];
        var indices = g.Indices;
        var input = g.GetVertexBuffers();
        try
        {
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
                DepthStencilState.None, RasterizerState.CullNone, null, Main.Transform);
            try { World(batch, Main.screenPosition, lord); }
            finally { batch.End(); }
        }
        finally
        {
            g.BlendState = blend; g.DepthStencilState = depth; g.RasterizerState = raster;
            g.Textures[0] = texture; g.SamplerStates[0] = filter;
            g.Indices = indices; g.SetVertexBuffers(input);
        }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (Main.dedServ || !(Main.expertMode || Main.masterMode)) return;
        int i = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
        if (i < 0) i = layers.Count;
        layers.Insert(i, new LegacyGameInterfaceLayer("Aftertides: Counterpoint", Staff, InterfaceScaleType.UI));
    }

    private static bool Staff()
    {
        if (Main.gameMenu || Main.hideUI || Main.mapFullscreen || Main.playerInventory ||
            Main.LocalPlayer.dead || Main.LocalPlayer.ghost || Main.LocalPlayer.mouseInterface) return true;
        var lord = Listener(false);
        if (lord != null) DrawStaff(Main.spriteBatch, Main.screenWidth, Main.screenHeight, lord);
        return true;
    }

    // Also usable by an offscreen FNA batch with no active client and no font.
    internal static void Paint(SpriteBatch batch, Vector2 screen, int width, int height)
    {
        var lord = Listener(true);
        if (lord == null) return;
        World(batch, screen, lord);
        DrawStaff(batch, width, height, lord);
    }

    private static void Inlay(SpriteBatch b, int id, Vector2 p, int age, float size, float alpha = 1)
    {
        int frame = (age / 6) & 7;
        Rectangle src = new((id % 5) * 48, (id / 5 * 8 + frame) * 48, 48, 48);
        b.Draw(Ink.Art("Counterpoint/Inlays"), p, src, Color.White * alpha, 0, new Vector2(24), size, SpriteEffects.None, 0);
    }

    private static void Stamp(SpriteBatch b, int id, Vector2 p, float angle, float size, float alpha = 1)
    {
        b.Draw(Ink.Art("Counterpoint/Breaths"), p, new Rectangle(id * 32, 0, 32, 32),
            Color.White * alpha, angle, new Vector2(16), size, SpriteEffects.None, 0);
    }

    private static void Direction(SpriteBatch b, Vector2 p, Vector2 axis, float scale, float alpha)
    {
        bool hush = axis == Vector2.Zero;
        Stamp(b, hush ? 1 : 0, p, hush ? 0 : axis.ToRotation(), scale, alpha);
    }

    internal static bool InDanger(TideLord lord, Vector2 centre)
    {
        // A mint ring is NOT a promise of safety. Fade its face whenever the
        // existing boss contact or an actual active damage shape occupies it.
        var s = lord.Phrase;
        var player = Main.player[s.Player];
        Vector2 half = player.Size * .5f;
        if (lord.CoversCue(centre, half)) return true;
        Rectangle body = new((int)(centre.X - half.X), (int)(centre.Y - half.Y), player.width, player.height);
        foreach (var p in Main.ActiveProjectiles)
        {
            if (!p.hostile || p.damage <= 0 || (int)p.ai[0] != lord.NPC.whoAmI ||
                p.ModProjectile is not (Echo or CantataNote)) continue;
            var note = p.ModProjectile;
            if (note.CanDamage() == false) continue;
            if (note.Colliding(p.Hitbox, body) ?? p.Hitbox.Intersects(body)) return true;
        }
        return false;
    }

    private static void Destination(SpriteBatch b, TideLord boss, Vector2 world, Vector2 screen, Vector2 from, bool landing)
    {
        bool dim = InDanger(boss, world);
        float opacity = dim ? .29f : .98f;
        Vector2 p = world - screen;
        int age = boss.Phrase.Age;
        float scale = .63f + .32f * VFXEasing.EaseOutBack(age/14f);
        if (landing) Stamp(b, 4, p, 0, scale, opacity);
        else Inlay(b, boss.Index, p, age, scale, opacity);
        Vector2 delta = p - from;
        if (!dim && delta.LengthSquared() > 215 * 215)
        {
            var d = delta.SafeNormalize(Vector2.UnitX);
            Direction(b, from + d * 61, d, .82f, .9f);
        }
    }

    private static void Door(SpriteBatch b, TideLord boss, Vector2 screen, int branch)
    {
        var s = boss.Phrase;
        s.Gate(boss.Index, branch, s.Age, out Vector2 centre, out Vector2 normal, out float half);
        float alpha = InDanger(boss, centre) ? .35f : .95f;
        Vector2 p = centre - screen, tangent = new(-normal.Y, normal.X);
        for (int k = -1; k <= 1; k += 2)
        {
            Vector2 post = p + tangent * (k * half);
            Stamp(b, 3, post, (tangent * -k).ToRotation(), .86f, alpha);
        }
        Direction(b, p, normal, 1.04f, alpha);
        Vector2 player = Main.player[s.Player].Center - screen;
        if (Vector2.DistanceSquared(player, p) > 235 * 235 ||
            !s.Fork(boss.Index) && Vector2.Dot(player - p, normal) > 18)
        {
            Vector2 back = (p - normal * 45 - player).SafeNormalize(Vector2.UnitX);
            Stamp(b, 5, player + back * 58, back.ToRotation(), .74f, alpha);
        }
    }

    private static void World(SpriteBatch b, Vector2 screen, TideLord lord)
    {
        var s = lord.Phrase;
        int id = lord.Index, age = s.Age;
        Vector2 p = Main.player[s.Player].Center - screen;
        switch (s.Part)
        {
            case Fret.Catch:
                Destination(b, lord, s.FloatAt(id, age), screen, p, false);
                return;
            case Fret.Land:
                Inlay(b, id, p - new Vector2(0, 47 * s.Gravity), age, .56f, .93f);
                Destination(b, lord, s.Landing(id), screen, p, true);
                return;
            case Fret.Gate:
            case Fret.Bend:
                Door(b, lord, screen, 1);
                if (s.Fork(id)) Door(b, lord, screen, -1);
                return;
            case Fret.Write:
            {
                Vector2 origin = s.Origin - screen;
                float radius = id == 12 ? 117 : 78;
                if (id == 12) Destination(b, lord, s.Origin, screen, p, true);
                else Stamp(b, 4, origin, 0, .68f, .86f);
                if (id is 11 or 13)
                    for (int k = -1; k <= 1; k += 2)
                        Direction(b, origin + new Vector2(k * radius, 0), new Vector2(k, 0), .75f, .77f);
                return;
            }
            case Fret.Mirror:
            case Fret.Reprise:
                if (id == 12 && s.Part == Fret.Mirror)
                {
                    Destination(b, lord, s.Axis, screen, p, true);
                    return;
                }
                DrawAction(b, p, s.Answer(id), 1, s.Gravity, 0);
                return;
            case Fret.Sing:
                float remain = s.Downbeat(id) - age;
                DrawAction(b, p, s.Note(id, s.Beat), remain <= 15 ? 1f : .74f, s.Gravity, Math.Clamp(remain, 0, 34));
                return;
            case Fret.Won:
            {
                float f = VFXEasing.EaseOutExpo(age/47f);
                Vector2 at = s.Origin - screen - new Vector2(0, s.Gravity * (47 + f * 39));
                float fade = 1 - VFXEasing.EaseInOutQuint((age-19)/28f);
                Stamp(b, 2, at, 0, 1.1f - f * .14f, fade);
                return;
            }
        }
    }

    private static void DrawAction(SpriteBatch b, Vector2 p, Vector2 dir, float opacity, int gravity, float beats)
    {
        var n = dir == Vector2.Zero ? new Vector2(0, -gravity) : dir;
        var at = p + n * (65 + .38f * beats);
        Direction(b, at, dir, .95f, opacity);
    }

    private static string Hint(int id, in Counterphrase s)
    {
        if (s.Part == Fret.Won) return Atlas.L("对位合拍 · 返奏", "Counterpoint returned");
        if (s.Part == Fret.Missed) return Atlas.L("略过这一句", "Phrase passed");
        if (s.Part == Fret.Sing)
            return s.Note(id, s.Beat) == Vector2.Zero
                ? Atlas.L("休止拍 · 暂停横移", "Rest: hold your X")
                : Atlas.L("亮拍时顺箭移动", "Move on the beat");
        if (s.Part == Fret.Land) return Atlas.L("带到下一枚菱印", "Carry it to the diamond");
        if (s.Part == Fret.Bend) return Atlas.L("顺箭穿第二道门", "Take the second gate");
        if (s.Part == Fret.Reprise)
            return id switch
            {
                10 => Atlas.L("倒影再转直角", "Turn the echo"),
                11 => Atlas.L("再换一次灯手", "Switch hands again"),
                12 => Atlas.L("沿来路再出发", "Repeat your dash"),
                13 => Atlas.L("休止后反向横移", "Now reverse"),
                _ => Atlas.L("再转四分之一圈", "Another quarter turn")
            };
        if (s.Part == Fret.Write)
            return id switch
            {
                10 => Atlas.L("先向任意方向游开", "Swim in any direction"),
                11 => Atlas.L("先向左或右移灯", "Move the lamp sideways"),
                12 => Atlas.L("游离脚下的刻印", "Leave a footprint"),
                13 => Atlas.L("先横移，预备休止", "Move sideways first"),
                _ => Atlas.L("先走一步，备转身", "Move, then turn")
            };
        return id switch
        {
            0 => Atlas.L("跃起接住盐铃", "Catch the salt bell"),
            1 => Atlas.L("迎住垂下的苇灯", "Meet the falling lamp"),
            2 => Atlas.L("截住逆风的纸鸢", "Intercept the kite"),
            4 => Atlas.L("接住弹起的焰珠", "Catch the ember"),
            5 => Atlas.L("顺霜线穿门", "Overtake the frost gate"),
            6 => Atlas.L("穿过移动的缺齿", "Cross the moving cog"),
            7 => Atlas.L("任选一侧顺箭穿门", "Cross either branch"),
            8 => Atlas.L("顺着转动的箭穿门", "Cross with the dial"),
            9 => Atlas.L("乘上升气流穿门", "Rise through the gate"),
            10 => Atlas.L("沿倒影折返", "Reverse your drift"),
            11 => Atlas.L("向另一只手移灯", "Switch hands"),
            12 => Atlas.L("回到刻印", "Return to the mark"),
            13 => Atlas.L("休止 · 暂停横移", "Pause sideways motion"),
            _ => Atlas.L("跟箭转四分之一圈", "Turn a quarter circle")
        };
    }

    private static void DrawStaff(SpriteBatch b, int w, int h, TideLord lord)
    {
        var s = lord.Phrase;
        int id = lord.Index;
        float z = Math.Clamp((w - 30) / 336f, .66f, 1f);
        float opacity = s.Finished ? VFXEasing.EaseInOutQuint((s.Limit(id) - s.Age + 1) / 12f) : 1;
        Vector2 p = new((int)(w * .5f - 168 * z), h - 100 - 50 * z);
        b.Draw(Ink.Art("Counterpoint/Staff"), p, null, Color.White * opacity, 0, Vector2.Zero, z, SpriteEffects.None, 0);
        Inlay(b, id, p + new Vector2(35, 25) * z, s.Age, .70f * z, opacity);
        bool melody = s.Part == Fret.Sing;
        int steps = melody ? s.Count(id) : s.Finished ? 1 : s.Master ? 2 : 1;
        int played = s.Part is Fret.Land or Fret.Bend or Fret.Reprise ? 1 : 0;
        if (s.Part == Fret.Won) played = 1;
        for (int j = 0; j < steps; ++j)
        {
            var q = p + new Vector2(293 - (steps - j - 1) * 25, 22) * z;
            if (j < (melody ? s.Beat : played)) Stamp(b, 2, q, 0, .65f * z, opacity);
            else if (melody)
            {
                Vector2 axis = s.Note(id, j);
                axis.Y *= s.Gravity; // HUD is not flipped by inverted gravity.
                bool live = j == s.Beat;
                float n = live && s.Downbeat(id) - s.Age <= 15 ? .97f : .78f;
                Direction(b, q, axis, n * z, (live ? 1f : .5f) * opacity);
            }
            else if ((s.Part is Fret.Mirror or Fret.Reprise) && j == played && !(id == 12 && s.Part == Fret.Mirror))
            {
                Vector2 a = s.Answer(id); a.Y *= s.Gravity;
                Direction(b, q, a, .75f * z, opacity);
            }
            else Stamp(b, 4, q, 0, .56f * z, opacity * (j == played ? .98f : .41f));
        }
        Vector2 left = p + new Vector2(63, 39) * z;
        float fraction = 1f - (s.Age - 1) / (float)s.Limit(id);
        Color tint = Mint;
        if (melody)
        {
            int delta = s.Downbeat(id) - s.Age;
            fraction = 1f - Math.Clamp(delta / 45f, 0, 1);
            tint = delta <= 15 ? Brass : Mint;
            var goal = left + new Vector2(162 * z, 0);
            Stamp(b, 3, goal, PI*.5f, .42f*z, opacity*.86f);
        }
        else if (s.Part == Fret.Won) { fraction = 1; tint = Brass; }
        else if (s.Part == Fret.Missed) fraction = 0;
        Vector2 right = left + new Vector2(244 * z * fraction, 0);
        // The engraved lower edge of the actual staff is the time rail.
        // Its moving inlay is one silhouette, never a resized one-pixel line.
        if (fraction > .02f)
        {
            float pulse = Glass.Quiet ? 0 : .04f * Sin(s.Age*.29f);
            b.Draw(Ink.Art("Counterpoint/Breaths"), right, new Rectangle(4*32, 0, 32, 32),
                tint*opacity, 0, new Vector2(16), (.51f+pulse)*z, SpriteEffects.None, 0);
        }
        if (FontAssets.MouseText?.Value == null) return;
        string text = Hint(id, s);
        float width = Max(FontAssets.MouseText.Value.MeasureString(text).X, 1);
        float scale = Min(.79f, (239 - steps * 25) / width) * z;
        Utils.DrawBorderString(b, text, p + new Vector2(63, 21) * z, (s.Finished ? Brass : Milk) * opacity, scale, 0, .5f);
    }
}
