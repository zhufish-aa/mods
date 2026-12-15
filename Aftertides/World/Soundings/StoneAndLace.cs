using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.Drawing;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Aftertides;

public sealed class BreathingKarst : ModBiome
{
    public override string BestiaryIcon => "Aftertides/Assets/Soundings/Gateway";
    public override string BackgroundPath => "Aftertides/Assets/Soundings/Inlet";
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeMedium;
    public override int Music => Main.dedServ || Main.gameMenu || Crossing.Running || Atlas.Busy() || Main.invasionType > 0
        ? -1 : MusicLoader.GetMusicSlot(Mod, "Assets/Soundings/Music/AirPocket");
    public override bool IsBiomeActive(Player player) => KarstWorld.Inside(player.Center) ||
        !Main.dedServ && player.whoAmI == Main.myPlayer && KarstWorld.HomePond;
}

public sealed class BrineLace : ModWall
{
    public override string Texture => "Aftertides/Assets/Soundings/BrineLace";
    public override void SetStaticDefaults()
    {
        Main.wallHouse[Type] = false;
        AddMapEntry(new Color(29, 59, 77), CreateMapEntryName());
        DustType = DustID.Stone;
    }

    internal static Vector2 Screen(int i, int j) => new Vector2(i * 16, j * 16) - Main.screenPosition +
        (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));

    public override bool PreDraw(int i, int j, SpriteBatch batch)
    {
        // The painting is a physical layer of walls. Mining, replacing, painting
        // or hiding a wall also removes that piece of the view. No screen overlay.
        var t = Main.tile[i, j];
        if (!KarstWorld.Present || t.WallColor != 0 || t.IsWallInvisible) return true;
        var local = KarstWorld.Local(i, j);
        bool approach = KarstPlan.At(local.X, local.Y) == ' ';
        bool mirror = KarstWorld.Mirror;
        Vector2 spot = Screen(i, j);
        var src = new Rectangle(local.X * 8, local.Y * 8, 8, 8);
        if (approach && !KarstWorld.Approach(i, j, out src, out mirror)) return true;
        Color light = t.IsWallFullbright ? Color.White :
            Color.Lerp(new Color(191, 200, 212), Color.White, Lighting.GetColor(i, j).G / 255f);
        if (Crossing.Running && !t.IsWallFullbright)
            light = Color.Lerp(light, new Color(102, 122, 145), .56f);
        string mural = approach ? "Soundings/Counterweight" :
            KarstMotion.Alternate(local, ref src) ? "Soundings/Breathwork" : "Soundings/Panorama";
        batch.Draw(Ink.Art(mural), spot, src, light, 0, Vector2.Zero,
            2f, mirror ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        return false;
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        if (!KarstWorld.Present) return;
        var t = Main.tile[i, j];
        if (t.HasUnactuatedTile && Main.tileBlockLight[t.TileType] || t.IsWallInvisible) return;
        var local = KarstWorld.Local(i, j);
        bool kiln = local.X > 100 && local.Y >= 39 && local.Y < 73;
        bool trees = local.X < 73 && local.Y < 36;
        float k = KarstWorld.Restored ? .29f : .22f;
        // Faint fill leaves held torches useful. The roof and unmined rock stay dark.
        if (kiln) { r = k; g = k * .68f; b = k * .55f; }
        else if (trees) { r = k * .65f; g = k; b = k * .72f; }
        else { r = k * .49f; g = k * .86f; b = k; }
    }

    public override void PostDraw(int i, int j, SpriteBatch batch)
    {
        if (!KarstWorld.Present) return;
        var t = Main.tile[i, j];
        if (t.WallColor != 0 || t.IsWallInvisible || t.HasTile) return;
        // A trickle of fry, not a particle field. Returning both schools makes
        // the little family groups permanent, including on subsequent visits.
        if (!KarstWorld.Restored || Crossing.Running || t.LiquidAmount < 200 || (i * 5 + j * 7) % 73 != 0 || Glass.Quiet) return;
        var p = Screen(i, j);
        float time = Main.GlobalTimeWrappedHourly + .41f * i;
        for (int k = 0; k < 3; k++)
        {
            float phase = time * .94f + k * .67f;
            float x = 21 * MathF.Sin(phase), y = 7 * MathF.Cos(phase * 1.7f) - k * 3;
            int u = i + (int)MathF.Floor((8 + x) / 16f), v = j + (int)MathF.Floor((8 + y) / 16f);
            if (!KarstWorld.Water(u, v)) continue;
            var src = new Rectangle(k == 1 ? 36 : 0, ((int)(time * 7) & 7) * 22, 36, 22);
            batch.Draw(Ink.Art("Soundings/Fry"), p + new Vector2(8 + x, 8 + y), src, Color.White * .68f,
                .08f * MathF.Sin(phase), new Vector2(18, 11), k == 2 ? .35f : .46f,
                MathF.Cos(phase) < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        }
    }
}

public abstract class KarstRock : ModTile
{
    public abstract int Kind { get; }
    public override string Texture => "Aftertides/Assets/Soundings/" + Name;
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = Main.tileBlockLight[Type] = Main.tileLighted[Type] = true;
        MineResist = Kind == 4 ? 1.25f : .81f;
        MinPick = 0; DustType = Kind == 4 ? DustID.GemSapphire : DustID.Stone;
        HitSound = SoundID.Tink;
        if (Kind == 4)
        {
            Main.tileSpelunker[Type] = true; Main.tileOreFinderPriority[Type] = 176;
            Main.tileShine[Type] = 690;
        }
        Color tint = Kind switch
        {
            1 => new Color(136, 82, 63), 2 => new Color(163, 86, 64),
            3 => new Color(133, 144, 166), 4 => new Color(118, 224, 205),
            _ => new Color(75, 128, 134)
        };
        AddMapEntry(tint, CreateMapEntryName());
    }

    static bool Exposed(int i, int j)
    {
        var t = Main.tile[i, j];
        return !t.HasUnactuatedTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType];
    }

    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY,
        ref int height, ref short tileFrameX, ref short tileFrameY)
    {
        if (!WorldGen.InWorld(i, j, 2)) return;
        int mask = (Exposed(i, j - 1) ? 1 : 0) | (Exposed(i, j + 1) ? 2 : 0) |
            (Exposed(i - 1, j) ? 4 : 0) | (Exposed(i + 1, j) ? 8 : 0);
        tileFrameX = (short)(18 * (i & 7));
        tileFrameY = (short)(18 * ((j & 3) + mask * 4));
    }

    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        if (Kind == 4)
        {
            float k = .42f + ((i * 7 + j * 11) & 7) * .012f;
            k += .14f * KarstWorld.Breath(i, j) * Glass.Flash;
            r = k * .60f; g = k; b = k * .92f;
        }
        else if (Kind == 2 && (i + 3 * j) % 5 == 1)
        {
            r = .39f; g = .17f; b = .077f;
        }
        else if (WorldGen.InWorld(i, j, 2) && Exposed(i, j - 1))
        {
            r = .20f; g = .27f; b = .32f;
        }
    }

    static bool FreeSprig(int i, int j, int sign)
    {
        for (int x = i - 1; x <= i + 1; x++)
        for (int y = 1; y <= 3; y++)
        {
            var t = Main.tile[x, j + y * sign];
            if (t.HasTile || t.WallColor != 0 || t.IsWallInvisible ||
                t.WallType != ModContent.WallType<BrineLace>()) return false;
        }
        return true;
    }

    public override void PostDraw(int i, int j, SpriteBatch batch)
    {
        if (!WorldGen.InWorld(i, j, 10)) return;
        var tile = Main.tile[i, j];
        if (tile.IsActuated || !TileDrawing.IsVisible(tile) || tile.TileColor != 0 ||
            tile.IsHalfBlock || (int)tile.Slope != 0) return;
        var p = BrineLace.Screen(i, j) + new Vector2(8, 0);
        if (Kind == 4 && KarstWorld.Water(i, j - 1))
        {
            float t = Main.GlobalTimeWrappedHourly;
            var bubble = Ink.Art("Soundings/Bubbles");
            int count = Glass.Quiet ? 1 : 2 + (int)(KarstWorld.Breath(i, j) * 3.2f);
            for (int n = 0; n < count; n++)
            {
                float u = (t * .46f + (i & 7) * .17f + n * .39f) % 1f;
                int rise = 1 + (int)(u * 7);
                bool clear = true;
                for (int z = 1; z <= rise; z++) if (!KarstWorld.Water(i, j - z)) { clear = false; break; }
                if (!clear) continue;
                var pos = p + new Vector2(-3 + 4 * MathF.Sin(9 * u + i), -6 - 112 * u);
                batch.Draw(bubble, pos, new Rectangle(0, 0, 6, 6), Color.White * (.84f - .55f * u));
            }
        }
        // Old worlds can grow a small shoal on a hand-built submerged ledge.
        // This is a pair of harmless sprites, not an NPC spawn in a player's house.
        if (Kind == 4 && KarstWorld.HomePond && KarstWorld.Restored && !Glass.Quiet &&
            !Crossing.Running && !KarstWorld.Inside(new Vector2(i * 16 + 8, j * 16 + 8)) &&
            KarstWorld.Water(i, j - 1) && KarstWorld.Water(i, j - 2))
        {
            var left = Main.tile[i - 1, j];
            if (!left.HasUnactuatedTile || left.TileType != Type)
            {
                float seconds = Main.GlobalTimeWrappedHourly + (i % 37) * .31f;
                for (int n = 0; n < 2; n++)
                {
                    float u = seconds * 1.1f + n * 2.3f;
                    float drift = 24 * MathF.Sin(u);
                    int x = i + (int)MathF.Floor((8 + drift) / 16f);
                    if (!KarstWorld.Water(x, j - 1 - n)) continue;
                    var fishBox = new Rectangle(n * 36, ((int)(seconds * 8) & 7) * 22, 36, 22);
                    batch.Draw(Ink.Art("Soundings/Fry"), p + new Vector2(drift, -8 - n * 16 + 2 * MathF.Sin(2 * u)),
                        fishBox, Color.White * .9f, 0, new Vector2(18, 11), .53f,
                        MathF.Cos(u) < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
                }
            }
        }
        if (!KarstWorld.Present) return;
        if (i == KarstWorld.Entrance.X - 3 && j == KarstWorld.Entrance.Y + 1 && !KarstWorld.Buried)
        {
            var src = new Rectangle(0, ((int)(Main.GlobalTimeWrappedHourly * 5) & 3) * 80, 64, 80);
            batch.Draw(Ink.Art("Soundings/Pennant"), p - new Vector2(32, 80), src, Color.White);
            return;
        }
        if ((i * 7 + j * 3) % 5 != 0) return;
        int dir = FreeSprig(i, j, -1) ? -1 : FreeSprig(i, j, 1) ? 1 : 0;
        if (dir == 0) return;
        int state = (i * 13 ^ j * 29 ^ (i >> 3)) & 7;
        var rect = new Rectangle(state * 48, (Kind + (dir < 0 ? 0 : 5)) * 48, 48, 48);
        Color light = Color.Lerp(Lighting.GetColor(i, j), Color.White, Kind == 4 ? .62f : .35f);
        batch.Draw(Ink.Art("Soundings/Festoon"), p + new Vector2(-24, dir < 0 ? -48 : 16), rect, light);
    }
}
public sealed class MarlBed : KarstRock { public override int Kind => 0; }
public sealed class RootBed : KarstRock { public override int Kind => 1; }
public sealed class ClinkerBed : KarstRock { public override int Kind => 2; }
public sealed class FluteBed : KarstRock { public override int Kind => 3; }
public sealed class BreathingSeam : KarstRock { public override int Kind => 4; }

public abstract class GillFurniture : ModTile
{
    public abstract int Part { get; }
    public override string Texture => "Aftertides/Assets/Soundings/" + Name;
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = Main.tileLighted[Type] = Main.tileNoAttach[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        var data = TileObjectData.newTile;
        data.Width = 3; data.Height = 4; data.Origin = new Point16(1, 3);
        data.CoordinateHeights = new[] { 16, 16, 16, 16 };
        data.CoordinateWidth = 16; data.CoordinatePadding = 2;
        data.DrawYOffset = 0; data.LavaDeath = false;
        data.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide, 3, 0);
        TileObjectData.addTile(Type);
        AnimationFrameHeight = 72;
        AddMapEntry(KarstWorld.Tone(Part), CreateMapEntryName());
        DustType = DustID.GoldCoin;
    }
    public override void AnimateTile(ref int frame, ref int frameCounter)
    {
        if (++frameCounter >= 8) { frameCounter = 0; frame = (frame + 1) & 7; }
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        var t = Main.tile[i, j];
        if (t.TileFrameX != 18 || t.TileFrameY != 18 || t.IsActuated) return;
        Vector3 light = KarstWorld.Tone(Part).ToVector3() * .96f;
        r = light.X; g = light.Y; b = light.Z;
    }
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;
    public override void MouseOver(int i, int j)
    {
        var p = Main.LocalPlayer;
        p.noThrow = 2; p.cursorItemIconEnabled = true; p.cursorItemIconID = -1;
        p.cursorItemIconText = KarstWorld.StationName(Part) + " · " + KarstWorld.Next(p);
    }
    public override bool RightClick(int i, int j)
    {
        KarstWorld.Tap(i, j);
        return true;
    }
}

public sealed class BroodBasket : GillFurniture { public override int Part => 0; }
public sealed class AerationWheel : GillFurniture { public override int Part => 1; }
public sealed class WakeLamp : GillFurniture { public override int Part => 2; }
