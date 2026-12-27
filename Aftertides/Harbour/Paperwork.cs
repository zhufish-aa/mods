using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;
using static Terraria.ModLoader.ModContent;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed class DiveChart : HarbourItem
{
    public override void SetDefaults()
    {
        Item.width = 32; Item.height = 30; Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(silver:20);
    }
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<BrineShell>(3).AddIngredient(ItemID.Silk,2)
        .AddIngredient(ItemID.FallenStar).AddTile(TileID.WorkBenches).Register();
}

public sealed class SurveyBeacon : HarbourItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver:17);
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 24;
        Item.UseSound = SoundID.MenuTick;
    }
    public override bool? UseItem(Player p)
    {
        if (Main.dedServ || p.whoAmI != Main.myPlayer) return true;
        var h = p.GetModPlayer<HarbourPlayer>();
        var target = h.BountyDay == HarbourWorld.Day && !Othersea.Active ? h.BountyAt : default;
        string title = HarbourWorld.JobName;
        if (target == default) {
            float closest = float.MaxValue;
            for (int i = 0; i < (int)ChartPoint.Count; ++i) {
                var k = (ChartPoint)i;
                var q = HarbourWorld.Site(k);
                if (q == default || HarbourWorld.Claimed(k)) continue;
                float d = Vector2.DistanceSquared(q.ToWorldCoordinates(),p.Center);
                if (d >= closest) continue;
                closest = d; target = q; title = ChartPins.Caption(k);
            }
        }
        Main.NewText(target == default ?
            L("指针停了。守潮螺上还有旧航线。","The needle is still. The watch conch remembers other routes.") :
            KarstWorld.Bearing(p,target,title), new Color(152,222,232));
        return true;
    }
}

public sealed class Undelivered : HarbourItem
{
    public override void SetDefaults()
    {
        Item.width = 28; Item.height = 22; Item.rare = ItemRarityID.Green;
        Item.useTime = Item.useAnimation = 28;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.UseSound = SoundID.MenuTick;
        Item.value = Item.sellPrice(silver:7);
    }
    public override bool? UseItem(Player p)
    {
        if (!Main.dedServ && p.whoAmI == Main.myPlayer) {
            string text = Reflection.Here ?
                L("「我回过家。灶上的汤还温着，窗里却没人看得见我。」","“I went home. The soup was still warm. Nobody at the window could see me.”") :
                Othersea.Active ? L("「别把信投进海里，妈妈。鲸背上也有邮筒。」","“Don't throw the letters into the sea, Mum. There's a postbox on the whale.”") :
                NPC.downedMoonlord ? L("「邮船改走外海了。你来接我时，记得带灯。」","“The post travels outside now. Bring the lamp when you come for me.”") :
                NPC.downedPlantBoss ? L("「今晚又撞到岸了。船头没有留下刮痕，倒是月亮裂了一道。」","“Struck the shore again. Not a scratch on the bow. There's a crack in the moon.”") :
                Main.hardMode ? L("「给鲸背上那间小屋。地址写‘陆地往上’，他们认得。」","“For the child on the whale. Address it 'above the land'. They'll know.”") :
                L("「你那边也有两个月亮吗？我这里，一个在天上，一个在井里。」","“Have you got two moons too? One of ours is in the sky, and one in the well.”");
            Main.NewText(text,new Color(244,220,173));
        }
        return true;
    }
}

public sealed class BoatPaint : HarbourItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;
    public override void SetDefaults()
    {
        Stack(ItemRarityID.Blue,Item.sellPrice(silver:3));
        Item.consumable = true;
    }
    public override bool CanRightClick() => true;
    public override void RightClick(Player player)
    {
        var source = player.GetSource_OpenItem(Type);
        foreach (int paint in new[] { ItemID.DeepTealPaint,ItemID.SkyBluePaint,ItemID.OrangePaint })
            player.QuickSpawnItem(source,paint,40);
    }
}

public sealed class ChartPins : ModMapLayer
{
    internal static string Caption(ChartPoint k) => k switch {
        ChartPoint.Cabin => L("沉船 · 船长室","Wreck · captain's cabin"),
        ChartPoint.Salt => L("盐晶秘洞","Crystal grotto"),
        ChartPoint.Sky => L("悬潮礁 · 天池","Drift Reef · sky pool"),
        ChartPoint.Ruins => L("大陆废墟 · 镜鳞池","Mainland ruins · mirror pool"),
        ChartPoint.StarWest => L("西海 · 星潮渔场","Western star fishery"),
        ChartPoint.StarEast => L("东海 · 星潮渔场","Eastern star fishery"),
        >= ChartPoint.GoldOne => L("旧世金箱","Old-world coffer"),
        _ => L("碎月港 · 星潮渔场","Moonbreak · star fishery")
    };
    static void Pin(ref MapOverlayDrawContext map, ref string text, string icon, Vector2 at, string caption)
    {
        var hit = map.Draw(Ink.Art("Harbour/"+icon),at,Alignment.Center);
        if (hit.IsMouseOver) text = caption;
    }
    public override void Draw(ref MapOverlayDrawContext context,ref string text)
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        Player p = Main.LocalPlayer;
        var h = p.GetModPlayer<HarbourPlayer>();
        if (!Othersea.Active && h.BountyDay == HarbourWorld.Day && h.BountyAt != default)
            Pin(ref context,ref text,"SurveyBeacon",h.BountyAt.ToVector2(),HarbourWorld.JobName);
        if (!Main.mapFullscreen || !p.HasItem(ItemType<DiveChart>())) return;
        for (ChartPoint k = 0; k < ChartPoint.Count; ++k) {
            var q = HarbourWorld.Site(k);
            if (q == default || HarbourWorld.Claimed(k) || h.BountyDay == HarbourWorld.Day && q == h.BountyAt) continue;
            var icon = k switch {
                ChartPoint.Cabin => nameof(InletCrate), ChartPoint.Salt => nameof(SaltBlindfish),
                ChartPoint.Sky => nameof(CloudCarp), ChartPoint.Ruins => nameof(MirrorKoi),
                >= ChartPoint.GoldOne => nameof(MirrorCrate), _ => nameof(StarTang)
            };
            Pin(ref context,ref text,icon,q.ToVector2(),Caption(k));
        }
        if (!Othersea.Active || Reflection.Here) return;
        for (int i = 0; i < Othersea.Ports.Length; ++i) {
            if (Othersea.Claimed(i)) continue;
            Pin(ref context,ref text,"NorthCrate",Othersea.Vault(i)/16,
                Othersea.Ports[i].Name+L(" · 藏宝舱"," · vault"));
        }
    }
}
