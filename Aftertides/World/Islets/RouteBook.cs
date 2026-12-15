using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class IsletPost
{
    // Adjacent letters form a question/answer pair; the westbound child in
    // volume I and the old postbird of volume IV have followed the same ship.
    internal static string NameOf(int shore) => shore switch
    {
        0 => Atlas.L("燕帆驿", "Swallowmast"),
        1 => Atlas.L("苇灯驿", "Reedglass"),
        2 => Atlas.L("眠鲸驿", "Slumberwhale"),
        _ => Atlas.L("星轨驿", "Asterwheel")
    };

    internal static string AddressName(int tune) =>
        NameOf(tune / 2) + ((tune & 1) == 0 ? Atlas.L("·朝笺", " · Day") : Atlas.L("·夜笺", " · Night"));

    internal static string Letter(int tune) => tune switch
    {
        0 => Atlas.L("爹，船走后我在桅杆上系了红绳。燕子认得，您呢？",
            "Pa, I tied a red cord to the mast after you sailed. The swallows know it. Will you?"),
        1 => Atlas.L("认得。第一只燕子追上船时，脚上就系着半截。",
            "I will. The first swallow to catch us wore half of it around one foot."),
        2 => Atlas.L("我学着娘把芦苇编成灯。第一盏漏了，第二盏也漏了。",
            "Ma showed me how to braid a lantern out of reeds. The first one leaked. So did the second."),
        3 => Atlas.L("海上看得清。那两个小窟窿，正好漏出一双眼睛。",
            "I can see it at sea. Through those two little holes, a pair of eyes is watching."),
        4 => Atlas.L("听说你们住到鲸背上去了。它翻身的时候，屋里的碗怎么办？",
            "They say you live on the back of a whale now. What happens to the bowls when she turns?"),
        5 => Atlas.L("都倒扣着。每只碗里藏一口气，好留给回家的路。",
            "We keep them upside down. Each holds a breath of air for the journey home."),
        6 => Atlas.L("爹，我也出海了。今晚要从哪一颗星下转弯？",
            "Pa, I have a ship of my own now. Which star do I turn at tonight?"),
        _ => Atlas.L("我已靠岸。别找星星，跟着那只脚上系红绳的老燕子。",
            "I'm ashore now. Forget the stars. Follow the old swallow with the red string.")
    };

    internal static Color Tint(int shore) => shore switch
    {
        0 => new Color(255, 215, 119), 1 => new Color(177, 247, 186),
        2 => new Color(156, 232, 255), _ => new Color(233, 181, 255)
    };

    internal static int Station(int shore) => shore switch
    {
        0 => ModContent.TileType<SwallowmastPost>(), 1 => ModContent.TileType<ReedglassPost>(),
        2 => ModContent.TileType<SlumberwhalePost>(), _ => ModContent.TileType<AsterwheelPost>()
    };

    internal static int Masonry(int shore) => shore switch
    {
        0 => ModContent.TileType<KeelBlock>(), 1 => ModContent.TileType<GardenBlock>(),
        2 => ModContent.TileType<ScrimshawBlock>(), _ => ModContent.TileType<StarvaultBlock>()
    };

    internal static int Diorama(int shore) => shore switch
    {
        0 => ModContent.TileType<SailDisplay>(), 1 => ModContent.TileType<ReedDisplay>(),
        2 => ModContent.TileType<WhaleDisplay>(), _ => ModContent.TileType<OrbitDisplay>()
    };

    internal static int Miniature(int shore) => shore switch
    {
        0 => ModContent.ItemType<BottledSail>(), 1 => ModContent.ItemType<BottledReeds>(),
        2 => ModContent.ItemType<BottledWhale>(), _ => ModContent.ItemType<BottledOrbit>()
    };

    internal static int Ingredient(int shore) => shore switch
    {
        0 => ItemID.Cobweb, 1 => ItemID.Daybloom, 2 => ItemID.Coral, _ => ItemID.FallenStar
    };

    static int Cargo(int shore) => shore switch
    {
        0 => ModContent.ItemType<SoundingSilk>(), 1 => ModContent.ItemType<LanternGlass>(),
        2 => ModContent.ItemType<OrbitAmber>(), _ => ModContent.ItemType<SeabedInk>()
    };

    // The route book favours missing letters over later chapter deliveries.
    // Works on clients without reading faraway tile sections, and on worlds
    // with no sky locations. Does not consume the player's item to give a hint.
    public static string Hint(Player player)
    {
        int phase = Main.dayTime ? 0 : 1;
        string prefix = Atlas.L($"邮戳 {Stamps}/8 · ", $"Post {Stamps}/8 · ");
        int x = (int)(player.Center.X / 16), y = (int)(player.Center.Y / 16);
        for (int pass = 0; pass < 2; pass++)
        {
            int nearest = -1, missing = -1, best = int.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                int tune = i * 2 + phase;
                if (pass == 0 ? Has(tune) : !MissingParcel(tune)) continue;
                if (addresses[i] == default) { if (missing < 0) missing = i; continue; }
                int dx = addresses[i].X + 4 - x, dy = addresses[i].Y + 5 - y;
                int dist = dx * dx + dy * dy;
                if (dist < best) { best = dist; nearest = i; }
            }
            string label = pass == 0 ? "" : Atlas.L("取件 ", "Parcel: ");
            if (nearest >= 0)
            {
                int dx = addresses[nearest].X + 4 - x, dy = addresses[nearest].Y + 5 - y;
                if (best < 7 * 7) return prefix + NameOf(nearest) + Atlas.L(" · 右键听铃", " · Right-click to listen");
                string a = dx < 0 ? Atlas.L("西", "W") : Atlas.L("东", "E");
                string b = dy < 0 ? Atlas.L("上", "up ") : Atlas.L("下", "down ");
                return prefix + label + NameOf(nearest) + $" {a}{Math.Abs(dx)} {b}{Math.Abs(dy)}";
            }
            if (missing >= 0)
                return prefix + Atlas.L("工作台制作", "Craft at work bench: ") + NameOf(missing);
        }
        if (Stamps == 8)
        {
            for (int i = 0; i < 4; i++)
                if (MissingParcel(i * 2 + 1 - phase))
                    return prefix + (Main.dayTime ? Atlas.L("夜间还有包裹", "Night parcels waiting") :
                        Atlas.L("白天还有包裹", "Day parcels waiting"));
            return prefix + Atlas.L("信燕已归巢", "The swallow is home");
        }
        return prefix + (Main.dayTime ? Atlas.L("入夜再访，收夜笺", "Visit at night for replies") :
            Atlas.L("天亮再访，收朝笺", "Visit in daylight for letters"));
    }
}

