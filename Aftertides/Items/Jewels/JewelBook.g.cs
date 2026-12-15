// The score lives in Tools/jewel_ledger.txt. Rebuild with Tools/jewel_book.py.
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

public static partial class JewelBook
{
    public static int For(int boss, int school)
    {
        if ((uint)boss >= 20 || (uint)school >= 4) return 0;
        return (boss * 4 + school) switch {
            0 => ModContent.ItemType<JewelBrineCastanet>(),
            1 => ModContent.ItemType<JewelBellBuoy>(),
            2 => ModContent.ItemType<JewelBrassThimble>(),
            3 => ModContent.ItemType<JewelTwinPincer>(),
            4 => ModContent.ItemType<JewelWickPin>(),
            5 => ModContent.ItemType<JewelLanternKnot>(),
            6 => ModContent.ItemType<JewelOilLens>(),
            7 => ModContent.ItemType<JewelReedCage>(),
            8 => ModContent.ItemType<JewelFletchingRing>(),
            9 => ModContent.ItemType<JewelHorizonReel>(),
            10 => ModContent.ItemType<JewelGustVane>(),
            11 => ModContent.ItemType<JewelBrokenPennon>(),
            12 => ModContent.ItemType<JewelCrazedBangle>(),
            13 => ModContent.ItemType<JewelKilnBrooch>(),
            14 => ModContent.ItemType<JewelGoldLacquer>(),
            15 => ModContent.ItemType<JewelPorcelainShuttle>(),
            16 => ModContent.ItemType<JewelFumaroleButton>(),
            17 => ModContent.ItemType<JewelLavaPlummet>(),
            18 => ModContent.ItemType<JewelCinderLocket>(),
            19 => ModContent.ItemType<JewelBasaltCradle>(),
            20 => ModContent.ItemType<JewelRimeComb>(),
            21 => ModContent.ItemType<JewelHoarfrostSpur>(),
            22 => ModContent.ItemType<JewelAntlerTorc>(),
            23 => ModContent.ItemType<JewelSnowshoeSeal>(),
            24 => ModContent.ItemType<JewelRatchetCoil>(),
            25 => ModContent.ItemType<JewelGreenEscapement>(),
            26 => ModContent.ItemType<JewelDialGem>(),
            27 => ModContent.ItemType<JewelLostCog>(),
            28 => ModContent.ItemType<JewelKnottedProp>(),
            29 => ModContent.ItemType<JewelRedSamara>(),
            30 => ModContent.ItemType<JewelPropaguleDrop>(),
            31 => ModContent.ItemType<JewelPneumatophore>(),
            32 => ModContent.ItemType<JewelSunMask>(),
            33 => ModContent.ItemType<JewelPenumbraClip>(),
            34 => ModContent.ItemType<JewelNacreCorona>(),
            35 => ModContent.ItemType<JewelMoonCarapace>(),
            36 => ModContent.ItemType<JewelPortKey>(),
            37 => ModContent.ItemType<JewelJettyPendant>(),
            38 => ModContent.ItemType<JewelCloudCistern>(),
            39 => ModContent.ItemType<JewelTowline>(),
            40 => ModContent.ItemType<JewelDeepIris>(),
            41 => ModContent.ItemType<JewelPlumbBob>(),
            42 => ModContent.ItemType<JewelWellPrism>(),
            43 => ModContent.ItemType<JewelBlindPearl>(),
            44 => ModContent.ItemType<JewelVotiveChain>(),
            45 => ModContent.ItemType<JewelUnlitCenser>(),
            46 => ModContent.ItemType<JewelAshReliquary>(),
            47 => ModContent.ItemType<JewelPalmOfWax>(),
            48 => ModContent.ItemType<JewelRewindBrooch>(),
            49 => ModContent.ItemType<JewelSandglassCuff>(),
            50 => ModContent.ItemType<JewelBorrowedSecond>(),
            51 => ModContent.ItemType<JewelRayTailRing>(),
            52 => ModContent.ItemType<JewelPedalStep>(),
            53 => ModContent.ItemType<JewelPipeReed>(),
            54 => ModContent.ItemType<JewelBlueFermata>(),
            55 => ModContent.ItemType<JewelDuetPin>(),
            56 => ModContent.ItemType<JewelRoseSpats>(),
            57 => ModContent.ItemType<JewelCourtRibbon>(),
            58 => ModContent.ItemType<JewelThornCoronet>(),
            59 => ModContent.ItemType<JewelDanceCard>(),
            60 => ModContent.ItemType<JewelSiltOpal>(),
            61 => ModContent.ItemType<JewelLilyPad>(),
            62 => ModContent.ItemType<JewelPearlStamen>(),
            63 => ModContent.ItemType<JewelPollenSkiff>(),
            64 => ModContent.ItemType<JewelBlindSextant>(),
            65 => ModContent.ItemType<JewelDeadReckoning>(),
            66 => ModContent.ItemType<JewelAxisPendant>(),
            67 => ModContent.ItemType<JewelCardinalChain>(),
            68 => ModContent.ItemType<JewelIvoryShutter>(),
            69 => ModContent.ItemType<JewelLensStack>(),
            70 => ModContent.ItemType<JewelFogsEye>(),
            71 => ModContent.ItemType<JewelKeepsakeUrn>(),
            72 => ModContent.ItemType<JewelSolsticeClasp>(),
            73 => ModContent.ItemType<JewelEquinoxScale>(),
            74 => ModContent.ItemType<JewelOrbitClasp>(),
            75 => ModContent.ItemType<JewelMoonfishFob>(),
            76 => ModContent.ItemType<JewelEstuaryRing>(),
            77 => ModContent.ItemType<JewelReturningKeel>(),
            78 => ModContent.ItemType<JewelSeaInGlass>(),
            79 => ModContent.ItemType<JewelHarborChoir>(),
            _ => 0
        };
    }

    internal static readonly JewelPlan[] Scores = {
        // Bellback
        new(180, JewelGift.Wane, 36, 120, 300, "Jewels/JewelBrineCastanet",
            "3 秒内：8 格内击中，贴近 2 格再打它；两击都在 4 格内则隔半秒也可。2 秒内伤害由 +36% 渐退至零。", "3s: Hit within 8 tiles, then 2 tiles closer; or hit that foe twice within 4 tiles, 0.5s apart. 2s: damage fades from +36% to 0."),
        new(180, JewelGift.Thread, 18, 120, 300, "Jewels/JewelBellBuoy",
            "3 秒内：两次击中同一敌人，第二次拉远至少 5 格。2 秒内仅对收尾目标伤害 +18%。", "3s: Hit the same foe again from 5 tiles farther away. 2s: +18% damage only to the finishing target."),
        new(180, JewelGift.Rill, 13, 150, 300, "Jewels/JewelBrassThimble",
            "3 秒内：初击后耗 6 法力，再从至少 8 格外命中。2.5 秒内伤害 +13%，返还初击后魔法实耗的三分之一，最多 16 点。", "3s: Spend 6 mana between hits; land the second from at least 8 tiles. 2.5s: +13% damage; refund a third of spell costs after your opener, up to 16."),
        new(240, JewelGift.Bond, 26, 150, 300, "Jewels/JewelTwinPincer",
            "4 秒内：先击未指定的敌人，再指定它并命中。2.5 秒内对指定敌人伤害 +26%，其余敌人加成减半。", "4s: Hit an unmarked foe, designate it and hit it again. 2.5s: +26% damage to marked foes; half bonus otherwise."),
        // Reedlight
        new(180, JewelGift.Guard, 14, 150, 360, "Jewels/JewelWickPin",
            "3 秒内：先击上方敌人，再于下降中命中它。2.5 秒内伤害 +14%，下次非玩家造成的伤害减 18%。", "3s: Hit a foe above you, then strike it on your descent. 2.5s: +14% damage; take 18% less damage on the next non-PvP hit."),
        new(180, JewelGift.Post, 24, 150, 330, "Jewels/JewelLanternKnot",
            "3 秒内：先击下方超过 3 格的敌人，升高至少 1 格再击中它。2.5 秒内距收尾站位 7 格内时伤害 +24%。", "3s: Hit a foe over 3 tiles below; rise at least 1 tile and hit it again. 2.5s: +24% damage within 7 tiles of your finishing position."),
        new(180, JewelGift.Rise, 40, 150, 300, "Jewels/JewelOilLens",
            "3 秒内：初击后升高 4 格再命中，法力至少一半。2.5 秒内伤害由零渐升至 +40%。", "3s: Climb 4 tiles between hits; finish with at least half mana. 2.5s: damage rises from 0 to +40%."),
        new(180, JewelGift.Thread, 19, 150, 300, "Jewels/JewelReedCage",
            "3 秒内：命中头顶至少 5 格的敌人，满 1 秒后趁它仍在上方再击。2.5 秒内仅对收尾目标伤害 +19%。", "3s: Hit a foe at least 5 tiles above; hit it overhead again after 1s. 2.5s: +19% damage only to the finishing target."),
        // GaleKite
        new(180, JewelGift.Wind, 18, 120, 300, "Jewels/JewelFletchingRing",
            "3 秒内：横跑迎敌时命中，向反方向移动再击。2 秒内伤害 +18%，移速 +18%。", "3s: Run toward a foe on hit, then move the other way and strike. 2s: +18% damage and +18% movement speed."),
        new(180, JewelGift.Trail, 26, 180, 330, "Jewels/JewelHorizonReel",
            "3 秒内：两击间横移至少 8 格，第二击仍在横跑。3 秒内距收尾站位越远，伤害越高；10 格达 +26%。", "3s: Move 8 tiles sideways between hits; finish at a run. 3s: damage grows with distance from your finish, up to +26% at 10 tiles."),
        new(180, JewelGift.Glass, 30, 150, 300, "Jewels/JewelGustVane",
            "3 秒内：上升时命中，下落时击中另一侧的敌人。2.5 秒内伤害 +30%，受非玩家伤害即碎。", "3s: Hit on the rise; hit across your other flank on the fall. 2.5s: +30% damage until you take non-PvP damage."),
        new(180, JewelGift.Post, 24, 180, 360, "Jewels/JewelBrokenPennon",
            "3 秒内：横跑时命中，停稳后再击中同一敌人。3 秒内距收尾站位 7 格内时伤害 +24%。", "3s: Land a summon hit while running, then a stationary one on that foe. 3s: +24% damage within 7 tiles of your finishing position."),
        // KilnMoth
        new(180, JewelGift.Glass, 26, 150, 330, "Jewels/JewelCrazedBangle",
            "3 秒内：无伤至少 1 秒后再击，两次与敌人的距离相差不超过 2 格。2.5 秒内伤害 +26%，受非玩家伤害即碎。", "3s: Hit again after 1s without taking damage; keep range within 2 tiles of the first hit. 2.5s: +26% damage until you take non-PvP damage."),
        new(180, JewelGift.Breach, 15, 120, 300, "Jewels/JewelKilnBrooch",
            "3 秒内：先与敌人错开超过 3 格高度，再切到它上下 3 格内命中。2 秒内伤害 +15%，无视目标 20% 防御。", "3s: Hit the same foe outside then inside a 3-tile height tolerance. 2s: +15% damage and ignore 20% of enemy defense."),
        new(240, JewelGift.Rill, 24, 150, 300, "Jewels/JewelGoldLacquer",
            "4 秒内：法力至少一半时命中，降到一半以下再击。2.5 秒内伤害 +24%，返还初击后魔法实耗的三分之一，最多 16 点。", "4s: Hit with at least half mana; land another below half. 2.5s: +24% damage; refund a third of spell costs after your opener, up to 16."),
        new(180, JewelGift.Spill, 32, 180, 330, "Jewels/JewelPorcelainShuttle",
            "3 秒内：命中后换个敌人打，或等它左右换边再击。3 秒内转攻其他敌人伤害 +32%，对收尾目标加成减半。", "3s: Change foes or hit the first foe across your other flank. 3s: +32% damage to other enemies; half bonus on the finishing target."),
        // Caldera
        new(180, JewelGift.Breach, 17, 150, 330, "Jewels/JewelFumaroleButton",
            "3 秒内：移动时先击下方敌人，停稳后再击。2.5 秒内伤害 +17%，无视目标 20% 防御。", "3s: Strike below you in motion; stop and hit again. 2.5s: +17% damage and ignore 20% of enemy defense."),
        new(210, JewelGift.Wane, 42, 150, 330, "Jewels/JewelLavaPlummet",
            "3.5 秒内：先击逼近的敌人，待它后撤再击。2.5 秒内伤害由 +42% 渐退至零。", "3.5s: Catch an approaching foe and hit it as it withdraws. 2.5s: damage fades from +42% to 0."),
        new(180, JewelGift.Rise, 44, 180, 360, "Jewels/JewelCinderLocket",
            "3 秒内：先击 10 格内敌人，再耗 12 法力，从更远处命中。3 秒内伤害由零渐升至 +44%。", "3s: Hit within 10 tiles, spend 12 mana, then hit from farther away. 3s: damage rises from 0 to +44%."),
        new(180, JewelGift.Pool, 28, 150, 300, "Jewels/JewelBasaltCradle",
            "3 秒内：命中后等 0.75 秒，再击中距初击点 7 格内的同一敌人。2.5 秒内击中收尾点 9 格内的敌人时伤害 +28%。", "3s: Hit one foe, wait 0.75s, then hit it within 7 tiles of your first impact. 2.5s: +28% damage to foes within 9 tiles of the finishing impact."),
        // Rimehart
        new(180, JewelGift.Guard, 23, 150, 300, "Jewels/JewelRimeComb",
            "3 秒内：击中至少相隔 10 格的敌人，再于 6 格内截住它。2.5 秒内伤害 +23%，下次非玩家造成的伤害减 18%。", "3s: Strike at 10 tiles or more, then intercept that foe within 6. 2.5s: +23% damage; take 18% less damage on the next non-PvP hit."),
        new(180, JewelGift.Bell, 31, 180, 360, "Jewels/JewelHoarfrostSpur",
            "3 秒内：横跑时命中，离起点至少 5 格后停稳再击。3 秒内下一击伤害 +31%，每 0.3 秒重新就绪。", "3s: Hit on the run; come to a stop at least 5 tiles away and hit. 3s: next hit deals +31% damage; rearms every 0.3s."),
        new(180, JewelGift.Rill, 20, 150, 360, "Jewels/JewelAntlerTorc",
            "3 秒内：静止时起击，横向跑离敌人时再击。2.5 秒内伤害 +20%，返还初击后魔法实耗的三分之一，最多 16 点。", "3s: Open at rest, then strike while running away from a foe. 2.5s: +20% damage; refund a third of spell costs after your opener, up to 16."),
        new(240, JewelGift.Thread, 28, 150, 330, "Jewels/JewelSnowshoeSeal",
            "4 秒内：两击落在同一敌人左右两侧，你自己横移不足 4 格。2.5 秒内仅对收尾目标伤害 +28%。", "4s: Hit one foe across both flanks, shifting less than 4 tiles sideways yourself. 2.5s: +28% damage only to the finishing target."),
        // Nautarch
        new(120, JewelGift.Beat, 42, 180, 360, "Jewels/JewelRatchetCoil",
            "2 秒内：至少隔半秒再击同一敌人，且距离没有拉远。3 秒内每秒前半拍伤害 +42%，后半拍休止。", "2s: Hit the same foe at least 0.5s later without losing ground. 3s: +42% damage in the first half of each second only."),
        new(180, JewelGift.Bell, 33, 180, 360, "Jewels/JewelGreenEscapement",
            "3 秒内：两击间至少半秒没有命中，再从 12 格外打中。3 秒内下一击伤害 +33%，每 0.3 秒重新就绪。", "3s: Leave a half-second gap in hits, then strike from over 12 tiles. 3s: next hit deals +33% damage; rearms every 0.3s."),
        new(90, JewelGift.Breach, 16, 120, 300, "Jewels/JewelDialGem",
            "1.5 秒内：初击后再耗 15 法力并击中同一敌人。2 秒内伤害 +16%，无视目标 20% 防御。", "1.5s: Spend 15 more mana and hit the same foe within 1.5s. 2s: +16% damage and ignore 20% of enemy defense."),
        new(240, JewelGift.Glass, 33, 180, 390, "Jewels/JewelLostCog",
            "4 秒内：先击指定目标，满 1 秒后趁它不再被指定时再击。3 秒内伤害 +33%，受非玩家伤害即碎。", "4s: Hit a designated foe, then hit it unmarked at least 1s later. 3s: +33% damage until you take non-PvP damage."),
        // RootOracle
        new(180, JewelGift.Post, 27, 180, 360, "Jewels/JewelKnottedProp",
            "3 秒内：击中 12 格内的敌人，隔 0.75 秒在起点 5 格内再击。3 秒内距收尾站位 7 格内时伤害 +27%。", "3s: Hit within 12 tiles; hit again after 0.75s within 5 tiles of your origin. 3s: +27% damage within 7 tiles of your finishing position."),
        new(180, JewelGift.Spill, 34, 180, 360, "Jewels/JewelRedSamara",
            "3 秒内：击中相距 8 格的两个敌人，或在同一敌人移位 12 格后再击。3 秒内转攻其他敌人伤害 +34%，对收尾目标加成减半。", "3s: Hit two foes 8 tiles apart or hit one again after it travels 12 tiles. 3s: +34% damage to other enemies; half bonus on the finishing target."),
        new(180, JewelGift.Rill, 17, 180, 360, "Jewels/JewelPropaguleDrop",
            "3 秒内：初击后耗 12 法力，留在起点 4 格内再打它。3 秒内伤害 +17%，返还初击后魔法实耗的三分之一，最多 16 点。", "3s: Spend 12 mana, then hit the same foe within 4 tiles of your starting spot. 3s: +17% damage; refund a third of spell costs after your opener, up to 16."),
        new(180, JewelGift.Trail, 31, 180, 360, "Jewels/JewelPneumatophore",
            "3 秒内：召唤先击指定目标，再离开起点 10 格并命中它。3 秒内距收尾站位越远，伤害越高；10 格达 +31%。", "3s: Hit a designated foe; move 10 tiles from your origin and hit it again. 3s: damage grows with distance from your finish, up to +31% at 10 tiles."),
        // SunScarab
        new(180, JewelGift.Beat, 48, 180, 360, "Jewels/JewelSunMask",
            "3 秒内：击中比你高出 3 格以上的敌人，升到它上方再打。3 秒内每秒前半拍伤害 +48%，后半拍休止。", "3s: Hit a foe over 3 tiles above you, then hit from above it. 3s: +48% damage in the first half of each second only."),
        new(270, JewelGift.Glass, 32, 180, 360, "Jewels/JewelPenumbraClip",
            "4.5 秒内：依次从 16 格外、8 格内、再从 16 格外命中。3 秒内伤害 +32%，受非玩家伤害即碎。", "4.5s: Hit beyond 16 tiles, within 8, then beyond 16 again. 3s: +32% damage until you take non-PvP damage."),
        new(240, JewelGift.Rise, 50, 180, 360, "Jewels/JewelNacreCorona",
            "4 秒内：法力不足一半时命中，回到一半以上再击。3 秒内伤害由零渐升至 +50%。", "4s: Hit below half mana, recover to at least half and hit. 3s: damage rises from 0 to +50%."),
        new(180, JewelGift.Bond, 30, 180, 360, "Jewels/JewelMoonCarapace",
            "3 秒内：先命中未指定的敌人，再击中上方的指定目标。3 秒内对指定敌人伤害 +30%，其余敌人加成减半。", "3s: Hit an unmarked foe, then a marked one above you. 3s: +30% damage to marked foes; half bonus otherwise."),
        // Skywhale
        new(180, JewelGift.Flight, 20, 180, 360, "Jewels/JewelPortKey",
            "3 秒内：下降时命中，比初击时高出至少 4 格再打它。3 秒内伤害 +20%，非骑乘时补回至多 0.3 秒翅膀飞行时间。", "3s: Hit on descent; then hit that foe at least 4 tiles higher up. 3s: +20% damage; unmounted, restore up to 0.3s of spent wing time."),
        new(180, JewelGift.Wane, 48, 180, 360, "Jewels/JewelJettyPendant",
            "3 秒内：两次在升降中击中下方敌人，期间横移至少 12 格。3 秒内伤害由 +48% 渐退至零。", "3s: Hit twice moving vertically above foes; shift sideways 12 tiles. 3s: damage fades from +48% to 0."),
        new(180, JewelGift.Rill, 21, 150, 330, "Jewels/JewelCloudCistern",
            "3 秒内：在敌人上方起击，下降至少 4 格并再耗 18 法力后命中。2.5 秒内伤害 +21%，返还初击后魔法实耗的三分之一，最多 16 点。", "3s: Open above a foe; descend 4 tiles, spend 18 mana and hit. 2.5s: +21% damage; refund a third of spell costs after your opener, up to 16."),
        new(180, JewelGift.Wind, 22, 180, 360, "Jewels/JewelTowline",
            "3 秒内：先打 20 格外的敌人，靠近至它 14 格内再击。3 秒内伤害 +22%，移速 +18%。", "3s: Hit from beyond 20 tiles; hit that foe again from within 14. 3s: +22% damage and +18% movement speed."),
        // WellIris
        new(180, JewelGift.Pier, 25, 180, 360, "Jewels/JewelDeepIris",
            "3 秒内：先与敌人横隔 6 格以上，靠近到横距 2 格内再打它。3 秒内目标与你左右或上下差 5 格内，伤害 +25%。", "3s: Hit from over 6 tiles to one side, then within 2 tiles of that foe’s vertical. 3s: +25% damage within 5 tiles of either axis through you."),
        new(180, JewelGift.Trail, 32, 180, 360, "Jewels/JewelPlumbBob",
            "3 秒内：两次击中同一敌人，横距从 3 格内拉到 10 格外。3 秒内距收尾站位越远，伤害越高；10 格达 +32%。", "3s: Hit within 3 tiles of a foe’s vertical; strike that foe again over 10 tiles aside. 3s: damage grows with distance from your finish, up to +32% at 10 tiles."),
        new(180, JewelGift.Breach, 22, 180, 360, "Jewels/JewelWellPrism",
            "3 秒内：击中上方敌人，再耗 16 法力，趁它移到下方再击。3 秒内伤害 +22%，无视目标 20% 防御。", "3s: Hit a foe overhead; spend 16 mana and hit it below you. 3s: +22% damage and ignore 20% of enemy defense."),
        new(180, JewelGift.Pool, 32, 180, 330, "Jewels/JewelBlindPearl",
            "3 秒内：两次击中同一指定目标，期间它纵向位移至少 6 格。3 秒内击中收尾点 9 格内的敌人时伤害 +32%。", "3s: Hit your marked foe before and after it moves 6 tiles vertically; keep it marked on both hits. 3s: +32% damage to foes within 9 tiles of the finishing impact."),
        // LanternSaint
        new(240, JewelGift.Guard, 24, 180, 360, "Jewels/JewelVotiveChain",
            "4 秒内：击中 8 格内的敌人，无伤至少 1.25 秒后在 10 格内再打它。3 秒内伤害 +24%，下次非玩家造成的伤害减 18%。", "4s: Hit within 8 tiles; avoid harm for 1.25s, then hit that foe within 10. 3s: +24% damage; take 18% less damage on the next non-PvP hit."),
        new(180, JewelGift.Glass, 30, 180, 360, "Jewels/JewelUnlitCenser",
            "3 秒内：先击 10 格内的敌人，受伤后或退到 20 格外再打它。3 秒内伤害 +30%，受非玩家伤害即碎。", "3s: Hit within 10 tiles; hit that foe again after taking damage or beyond 20 tiles. 3s: +30% damage until you take non-PvP damage."),
        new(180, JewelGift.Rill, 20, 180, 330, "Jewels/JewelAshReliquary",
            "3 秒内：以不足一半的法力起击，再耗 10 法力，无伤命中。3 秒内伤害 +20%，返还初击后魔法实耗的三分之一，最多 16 点。", "3s: Open below half mana; spend 10 mana and hit without taking damage. 3s: +20% damage; refund a third of spell costs after your opener, up to 16."),
        new(300, JewelGift.Bond, 36, 180, 360, "Jewels/JewelPalmOfWax",
            "5 秒内：击中指定目标，再打未指定的敌人，最后再击中原指定目标。3 秒内对指定敌人伤害 +36%，其余敌人加成减半。", "5s: Hit a marked foe, an unmarked one, then the first foe marked again. 3s: +36% damage to marked foes; half bonus otherwise."),
        // Chronoray
        new(240, JewelGift.Post, 34, 180, 360, "Jewels/JewelRewindBrooch",
            "4 秒内：打中后离开 6 格再击，回到起点 3 格内收尾。3 秒内距收尾站位 7 格内时伤害 +34%。", "4s: Hit, hit again 6 tiles away, then return within 3 tiles of your origin and hit. 3s: +34% damage within 7 tiles of your finishing position."),
        new(90, JewelGift.Wane, 48, 180, 360, "Jewels/JewelSandglassCuff",
            "1.5 秒内：初击后 1 至 1.5 秒内再击中同一敌人。3 秒内伤害由 +48% 渐退至零。", "1.5s: Hit one foe, then hit it again between 1 and 1.5s later. 3s: damage fades from +48% to 0."),
        new(210, JewelGift.Rise, 52, 180, 360, "Jewels/JewelBorrowedSecond",
            "3.5 秒内：两击间至少耗 20 法力，最后半秒不命中再出手。3 秒内伤害由零渐升至 +52%。", "3.5s: Spend 20 mana between hits; leave 0.5s without a hit before finishing. 3s: damage rises from 0 to +52%."),
        new(300, JewelGift.Thread, 32, 180, 360, "Jewels/JewelRayTailRing",
            "5 秒内：击中敌人后，等它移开 6 格再击；回到原处 4 格内时再打它。3 秒内仅对收尾目标伤害 +32%。", "5s: Hit a foe after it moves 6 tiles from your first hit, then within 4 of its starting spot. 3s: +32% damage only to the finishing target."),
        // Fugue
        new(240, JewelGift.Beat, 56, 180, 360, "Jewels/JewelPedalStep",
            "4 秒内：下落时命中，静止时再击，最后在上升中命中。3 秒内每秒前半拍伤害 +56%，后半拍休止。", "4s: Strike on descent, strike at rest, finish on the rise. 3s: +56% damage in the first half of each second only."),
        new(180, JewelGift.Bell, 40, 180, 360, "Jewels/JewelPipeReed",
            "3 秒内：初击后留出 0.75 秒不命中，再打中同一敌人。3 秒内下一击伤害 +40%，每 0.3 秒重新就绪。", "3s: Leave 0.75s without a hit before striking the same foe again. 3s: next hit deals +40% damage; rearms every 0.3s."),
        new(150, JewelGift.Rise, 56, 180, 360, "Jewels/JewelBlueFermata",
            "2.5 秒内：初击后 0.5 至 1 秒命中一次，满 1.5 秒后再收音一击。3 秒内伤害由零渐升至 +56%。", "2.5s: Hit, sound a note at 0.5–1s, then hit after 1.5s. 3s: damage rises from 0 to +56%."),
        new(240, JewelGift.Spill, 42, 180, 360, "Jewels/JewelDuetPin",
            "4 秒内：命中指定目标，隔半秒再打它；换敌收尾，或从初击算满 2 秒再击。3 秒内转攻其他敌人伤害 +42%，对收尾目标加成减半。", "4s: Hit your mark, hit it again after 0.5s, then switch foes or finish after 2s. 3s: +42% damage to other enemies; half bonus on the finishing target."),
        // RubyCourt
        new(240, JewelGift.Guard, 25, 180, 360, "Jewels/JewelRoseSpats",
            "4 秒内：先从 10 格外命中，切到 7 格内再打，最后击中另一侧敌人。3 秒内伤害 +25%，下次非玩家造成的伤害减 18%。", "4s: Hit from over 10 tiles, hit within 7, then strike across your other flank. 3s: +25% damage; take 18% less damage on the next non-PvP hit."),
        new(240, JewelGift.Breach, 20, 180, 360, "Jewels/JewelCourtRibbon",
            "4 秒内：击中敌人后，在上升和下落时各再打中它一次。3 秒内伤害 +20%，无视目标 20% 防御。", "4s: Hit one foe, then hit it rising and again falling. 3s: +20% damage and ignore 20% of enemy defense."),
        new(270, JewelGift.Glass, 35, 180, 360, "Jewels/JewelThornCoronet",
            "4.5 秒内：横跑起击，反向横跑再击，最后于起点 5 格内命中。3 秒内伤害 +35%，受非玩家伤害即碎。", "4.5s: Run on hit, reverse your run and hit, then strike within 5 tiles of your origin. 3s: +35% damage until you take non-PvP damage."),
        new(270, JewelGift.Thread, 33, 180, 360, "Jewels/JewelDanceCard",
            "4.5 秒内：先击未指定敌人，再指定它并命中，最后比初击近 5 格再打它。3 秒内仅对收尾目标伤害 +33%。", "4.5s: Hit an unmarked foe, mark and hit it, then hit it 5 tiles closer than at the start. 3s: +33% damage only to the finishing target."),
        // Noctiluca
        new(240, JewelGift.Flight, 25, 180, 360, "Jewels/JewelSiltOpal",
            "4 秒内：静止时起击，上升时命中，再击中脚下 4 格外的敌人。3 秒内伤害 +25%，非骑乘时补回至多 0.3 秒翅膀飞行时间。", "4s: Strike at rest, again while rising, then hit a foe over 4 tiles below. 3s: +25% damage; unmounted, restore up to 0.3s of spent wing time."),
        new(240, JewelGift.Post, 33, 180, 360, "Jewels/JewelLilyPad",
            "4 秒内：命中后拉远至少 8 格再击，停稳后收尾。3 秒内距收尾站位 7 格内时伤害 +33%。", "4s: Hit, hit again 8 tiles farther from the foe, then finish at rest. 3s: +33% damage within 7 tiles of your finishing position."),
        new(240, JewelGift.Rill, 25, 180, 360, "Jewels/JewelPearlStamen",
            "4 秒内：法力过半起击，再耗 24 法力，最后在法力不足一半时命中。3 秒内伤害 +25%，返还初击后魔法实耗的三分之一，最多 16 点。", "4s: Start above half mana; spend 24 more mana and hit below half. 3s: +25% damage; refund a third of spell costs after your opener, up to 16."),
        new(240, JewelGift.Spill, 44, 180, 360, "Jewels/JewelPollenSkiff",
            "4 秒内：初击后无伤满 1 秒再击；换敌收尾，或等原敌离开原位 10 格再打。3 秒内转攻其他敌人伤害 +44%，对收尾目标加成减半。", "4s: Hit, avoid harm for 1s and hit, then change foes or hit the first 10 tiles from its origin. 3s: +44% damage to other enemies; half bonus on the finishing target."),
        // Meridian
        new(180, JewelGift.Pier, 29, 180, 360, "Jewels/JewelBlindSextant",
            "3 秒内：先击中横距 4 格内、高差超过 3 格的敌人，再把高差缩到 3 格内命中。3 秒内目标与你左右或上下差 5 格内，伤害 +29%。", "3s: Open within 4 tiles sideways but over 3 vertically; hit that foe within 3 vertically. 3s: +29% damage within 5 tiles of either axis through you."),
        new(240, JewelGift.Trail, 36, 180, 360, "Jewels/JewelDeadReckoning",
            "4 秒内：初击后横移 9 格再击，最后在与起点高差至少 6 格处命中。3 秒内距收尾站位越远，伤害越高；10 格达 +36%。", "4s: Hit, shift 9 tiles sideways and hit, then strike 6 tiles above or below your start. 3s: damage grows with distance from your finish, up to +36% at 10 tiles."),
        new(210, JewelGift.Pool, 35, 180, 360, "Jewels/JewelAxisPendant",
            "3.5 秒内：先与敌人错开超过 1 格高度，等它上下换边再击，自己横移不超 4 格。3 秒内击中收尾点 9 格内的敌人时伤害 +35%。", "3.5s: Hit over 1 tile above or below; hit across that foe’s height, shifting at most 4 tiles sideways. 3s: +35% damage to foes within 9 tiles of the finishing impact."),
        new(300, JewelGift.Bond, 37, 180, 360, "Jewels/JewelCardinalChain",
            "5 秒内：初击后先打指定目标，再击中与初击方向呈对角的敌人。3 秒内对指定敌人伤害 +37%，其余敌人加成减半。", "5s: Land a summon hit, hit a designated foe, then strike in the quadrant opposite the opening. 3s: +37% damage to marked foes; half bonus otherwise."),
        // Ossuary
        new(240, JewelGift.Guard, 26, 180, 360, "Jewels/JewelIvoryShutter",
            "4 秒内：先击后退的敌人，待它迎面逼近时在 9 格内再击。3 秒内伤害 +26%，下次非玩家造成的伤害减 18%。", "4s: Strike a withdrawing foe, then intercept it approaching within 9 tiles. 3s: +26% damage; take 18% less damage on the next non-PvP hit."),
        new(240, JewelGift.Beat, 56, 180, 360, "Jewels/JewelLensStack",
            "4 秒内：先击横距 8 格外的敌人，再击横距 3 格内，最后击中另一侧。3 秒内每秒前半拍伤害 +56%，后半拍休止。", "4s: Hit over 8 tiles to one side, within 3 of your vertical, then on the opposite flank. 3s: +56% damage in the first half of each second only."),
        new(180, JewelGift.Breach, 23, 180, 360, "Jewels/JewelFogsEye",
            "3 秒内：命中 18 格外的敌人，耗 20 法力，靠近至少 6 格再打它。3 秒内伤害 +23%，无视目标 20% 防御。", "3s: Hit beyond 18 tiles, spend 20 mana, then hit the same foe at least 6 tiles closer. 3s: +23% damage and ignore 20% of enemy defense."),
        new(240, JewelGift.Wind, 27, 180, 360, "Jewels/JewelKeepsakeUrn",
            "4 秒内：命中后等 0.75 秒，留在起点 5 格内击中指定目标，再离起点 7 格命中。3 秒内伤害 +27%，移速 +18%。", "4s: Hit, wait 0.75s, hit a mark within 5 tiles of your starting position, then hit 7 tiles away. 3s: +27% damage and +18% movement speed."),
        // Syzygy
        new(240, JewelGift.Wane, 58, 180, 360, "Jewels/JewelSolsticeClasp",
            "4 秒内：迎着敌人横跑命中，退开时再打，最后在 9 格内再打它。3 秒内伤害由 +58% 渐退至零。", "4s: Run toward and hit a foe, hit it while withdrawing, then hit it within 9 tiles. 3s: damage fades from +58% to 0."),
        new(240, JewelGift.Thread, 32, 180, 360, "Jewels/JewelEquinoxScale",
            "4 秒内：击中逼近的敌人，等它移到另一侧退离时再击。3 秒内仅对收尾目标伤害 +32%。", "4s: Hit a closing foe, then hit it retreating on your opposite flank. 3s: +32% damage only to the finishing target."),
        new(240, JewelGift.Flight, 26, 180, 360, "Jewels/JewelOrbitClasp",
            "4 秒内：初击后升高超过 4 格再击，最后在起点高度或更低处命中。3 秒内伤害 +26%，非骑乘时补回至多 0.3 秒翅膀飞行时间。", "4s: Hit, rise over 4 tiles and hit, then finish at or below your starting height. 3s: +26% damage; unmounted, restore up to 0.3s of spent wing time."),
        new(300, JewelGift.Bond, 38, 180, 360, "Jewels/JewelMoonfishFob",
            "5 秒内：先击 15 格外的指定目标，再在 10 格内命中它，最后拉到 15 格外再击。3 秒内对指定敌人伤害 +38%，其余敌人加成减半。", "5s: Hit a mark beyond 15 tiles, hit it within 10, then hit it beyond 15 again. 3s: +38% damage to marked foes; half bonus otherwise."),
        // LastTide
        new(300, JewelGift.Guard, 27, 180, 360, "Jewels/JewelEstuaryRing",
            "5 秒内：初击后发动回潮再打它，或绕到另一侧击中它，再回到原侧收尾。3 秒内伤害 +27%，下次非玩家造成的伤害减 18%。", "5s: Hit one foe again after Countertide, or hit it across your other flank and back. 3s: +27% damage; take 18% less damage on the next non-PvP hit."),
        new(300, JewelGift.Trail, 38, 180, 360, "Jewels/JewelReturningKeel",
            "5 秒内：命中后发动回潮再击，或先移出 12 格命中再回到起点 4 格内击中。3 秒内距收尾站位越远，伤害越高；10 格达 +38%。", "5s: Hit, use Countertide and hit; or hit 12 tiles from your start then hit back within 4. 3s: damage grows with distance from your finish, up to +38% at 10 tiles."),
        new(300, JewelGift.Rill, 26, 180, 360, "Jewels/JewelSeaInGlass",
            "5 秒内：初击后发动回潮再击，或耗 30 法力命中，再于法力过半时击中。3 秒内伤害 +26%，返还初击后魔法实耗的三分之一，最多 16 点。", "5s: Hit, use Countertide and hit; or spend 30 mana and hit, then strike above half mana. 3s: +26% damage; refund a third of spell costs after your opener, up to 16."),
        new(300, JewelGift.Spill, 46, 180, 360, "Jewels/JewelHarborChoir",
            "5 秒内：初击后发动回潮再击，或依次命中指定目标和未指定目标。3 秒内转攻其他敌人伤害 +46%，对收尾目标加成减半。", "5s: Hit, use Countertide and hit; or follow your opener with marked then unmarked hits. 3s: +46% damage to other enemies; half bonus on the finishing target."),
    };

    internal static bool Opener(int slot, in JewelNote a) => slot switch {
        0 => a.R <= 8, // 潮声响板
        1 => true, // 守浪浮铃
        2 => true, // 汐银指套
        3 => !a.Marked, // 双螯搭扣
        4 => a.Dy < 0, // 挑灯簪
        5 => a.Dy > 3, // 垂灯结
        6 => true, // 灯油透镜
        7 => a.Dy <= -5, // 夜巡苇笼
        8 => a.Run && a.In, // 折羽戒
        9 => true, // 放线辘
        10 => a.Up, // 半帆风信
        11 => a.Run, // 折翼燕旗
        12 => true, // 开片手钏
        13 => Abs(a.Dy) > 3, // 离釉胸针
        14 => a.Full, // 漆金瓷泪
        15 => true, // 白瓷梭
        16 => a.Dy > 0 && !a.Still, // 涌火扣
        17 => a.Closing, // 岩浆垂星
        18 => a.R <= 10, // 余炭怀坠
        19 => true, // 玄武岩摇篮
        20 => a.R >= 10, // 留霜栉
        21 => a.Run, // 霜迹靴刺
        22 => a.Still, // 雾凇项圈
        23 => true, // 初雪蹄印
        24 => true, // 止逆棘圈
        25 => true, // 铜绿擒纵器
        26 => true, // 角分刻石
        27 => a.Marked, // 失齿小星
        28 => a.R <= 12, // 支柱根绳
        29 => true, // 逐水翼果
        30 => true, // 胎生珠
        31 => a.Marked, // 探潮气根
        32 => a.Dy < -3, // 餮日面饰
        33 => a.R > 16, // 半影领夹
        34 => !a.Full, // 珠母日冕
        35 => !a.Marked, // 晦甲扣
        36 => a.Down, // 浮港钥匙
        37 => !a.Level && a.Dy > 0, // 临渊栈桥
        38 => a.Dy > 0, // 蓄雨瓮
        39 => a.R > 20, // 系城缆
        40 => Abs(a.Dx) > 6, // 井心虹膜
        41 => Abs(a.Dx) <= 3, // 量深石
        42 => a.Dy < 0, // 井口棱镜
        43 => a.Marked, // 合瞳珠
        44 => a.R <= 8, // 守烛链
        45 => a.R <= 10, // 未燃香炉
        46 => !a.Full, // 落灰圣匣
        47 => a.Marked, // 双掌蜡印
        48 => true, // 倒走胸表
        49 => true, // 迟潮袖扣
        50 => true, // 借来的秒针
        51 => true, // 回针尾环
        52 => a.Down, // 踏音环
        53 => true, // 止音簧
        54 => true, // 青蓝延音
        55 => a.Marked, // 交替唱针
        56 => a.R > 10, // 刺玫舞扣
        57 => true, // 绯绸颈结
        58 => a.Run, // 棘冠花押
        59 => !a.Marked, // 欠一支舞
        60 => a.Still, // 泥中月
        61 => true, // 藏露叶盘
        62 => a.Rich, // 夜明花蕊
        63 => true, // 授粉舟
        64 => Abs(a.Dx) <= 4 && Abs(a.Dy) > 3, // 无字六分仪
        65 => true, // 推航砝码
        66 => Abs(a.Dy) > 1, // 漂移轴坠
        67 => true, // 四方绳结
        68 => a.Leaving, // 白骨灯扉
        69 => Abs(a.Dx) > 8, // 叠光灯片
        70 => a.R > 18, // 雾中灯眼
        71 => true, // 无名者的骨瓮
        72 => a.In && a.Run, // 至日对扣
        73 => a.Closing, // 两分鱼鳞
        74 => true, // 双弧珠链
        75 => a.Marked && a.R > 15, // 随月鱼佩
        76 => true, // 万河归玦
        77 => true, // 归帆龙骨
        78 => true, // 掌中沧海
        79 => true, // 归川合音
        _ => false
    };

    internal static JewelStep Answer(int slot, in JewelNote a, in JewelNote b, int g, int gap, int paid,
        bool same, bool hurt, bool reply, bool turned) => slot switch {
        // Bellback
        0 => Beat(same && (b.R <= a.R - 2 || (a.R <= 4 && b.R <= 4 && g >= 30))), // 潮声响板
        1 => Beat(same && b.R >= a.R + 5), // 守浪浮铃
        2 => Beat(paid >= 6 && b.R >= 8), // 汐银指套
        3 => Beat(same && b.Marked), // 双螯搭扣
        // Reedlight
        4 => Beat(same && b.Down), // 挑灯簪
        5 => Beat(same && b.Py <= a.Py - 1), // 垂灯结
        6 => Beat(b.Py <= a.Py - 4 && b.Full), // 灯油透镜
        7 => Beat(same && g >= 60 && b.Dy < 0), // 夜巡苇笼
        // GaleKite
        8 => Beat(Abs(b.Vx) >= 1 && a.Vx * b.Vx < 0), // 折羽戒
        9 => Beat(Abs(b.Px - a.Px) >= 8 && b.Run), // 放线辘
        10 => Beat(b.Down && a.Dx * b.Dx < 0), // 半帆风信
        11 => Beat(same && b.Still), // 折翼燕旗
        // KilnMoth
        12 => Beat(!hurt && g >= 60 && Abs(b.R - a.R) <= 2), // 开片手钏
        13 => Beat(same && Abs(b.Dy) <= 3), // 离釉胸针
        14 => Beat(!b.Full), // 漆金瓷泪
        15 => Beat(!same || a.Dx * b.Dx < 0), // 白瓷梭
        // Caldera
        16 => Beat(b.Still), // 涌火扣
        17 => Beat(same && b.Leaving), // 岩浆垂星
        18 => Beat(paid >= 12 && b.R > a.R), // 余炭怀坠
        19 => Beat(same && g >= 45 && a.Shift(b) <= 7), // 玄武岩摇篮
        // Rimehart
        20 => Beat(same && b.R <= 6), // 留霜栉
        21 => Beat(b.Still && a.Walk(b) >= 5), // 霜迹靴刺
        22 => Beat(b.Out && b.Run), // 雾凇项圈
        23 => Beat(same && a.Dx * b.Dx < 0 && Abs(b.Px - a.Px) < 4), // 初雪蹄印
        // Nautarch
        24 => Beat(same && g >= 30 && b.R <= a.R), // 止逆棘圈
        25 => Beat(gap >= 30 && b.R > 12), // 铜绿擒纵器
        26 => Beat(same && paid >= 15), // 角分刻石
        27 => Beat(same && g >= 60 && !b.Marked), // 失齿小星
        // RootOracle
        28 => Beat(g >= 45 && a.Walk(b) <= 5), // 支柱根绳
        29 => Beat((same && a.Shift(b) >= 12) || (!same && a.Shift(b) >= 8)), // 逐水翼果
        30 => Beat(same && paid >= 12 && a.Walk(b) <= 4), // 胎生珠
        31 => Beat(same && a.Walk(b) >= 10), // 探潮气根
        // SunScarab
        32 => Beat(same && b.Dy > 0), // 餮日面饰
        33 => turned ? Beat(b.R > 16) : Turn(b.R <= 8), // 半影领夹
        34 => Beat(b.Full), // 珠母日冕
        35 => Beat(b.Marked && b.Dy < 0), // 晦甲扣
        // Skywhale
        36 => Beat(same && b.Py <= a.Py - 4), // 浮港钥匙
        37 => Beat(!b.Level && b.Dy > 0 && Abs(b.Px - a.Px) >= 12), // 临渊栈桥
        38 => Beat(b.Py >= a.Py + 4 && paid >= 18), // 蓄雨瓮
        39 => Beat(same && b.R <= 14), // 系城缆
        // WellIris
        40 => Beat(same && Abs(b.Dx) <= 2), // 井心虹膜
        41 => Beat(same && Abs(b.Dx) > 10), // 量深石
        42 => Beat(same && b.Dy > 0 && paid >= 16), // 井口棱镜
        43 => Beat(same && b.Marked && Abs(b.Ty - a.Ty) >= 6), // 合瞳珠
        // LanternSaint
        44 => Beat(same && !hurt && g >= 75 && b.R <= 10), // 守烛链
        45 => Beat(same && (hurt || b.R > 20)), // 未燃香炉
        46 => Beat(!hurt && paid >= 10), // 落灰圣匣
        47 => turned ? Beat(same && b.Marked) : Turn(!b.Marked), // 双掌蜡印
        // Chronoray
        48 => turned ? Beat(a.Walk(b) <= 3) : Turn(a.Walk(b) >= 6), // 倒走胸表
        49 => Beat(same && g >= 60), // 迟潮袖扣
        50 => Beat(paid >= 20 && gap >= 30), // 借来的秒针
        51 => turned ? Beat(same && a.Shift(b) <= 4) : Turn(same && a.Shift(b) >= 6), // 回针尾环
        // Fugue
        52 => turned ? Beat(b.Up) : Turn(b.Still), // 踏音环
        53 => Beat(same && gap >= 45), // 止音簧
        54 => turned ? Beat(g >= 90) : Turn(g >= 30 && g <= 60), // 青蓝延音
        55 => turned ? Beat(!same || g >= 120) : Turn(same && g >= 30), // 交替唱针
        // RubyCourt
        56 => turned ? Beat(a.Dx * b.Dx < 0) : Turn(b.R <= 7), // 刺玫舞扣
        57 => turned ? Beat(same && b.Down) : Turn(same && b.Up), // 绯绸颈结
        58 => turned ? Beat(a.Walk(b) <= 5) : Turn(b.Run && a.Vx * b.Vx < 0), // 棘冠花押
        59 => turned ? Beat(same && b.R <= a.R - 5) : Turn(same && b.Marked), // 欠一支舞
        // Noctiluca
        60 => turned ? Beat(b.Dy > 4) : Turn(b.Up), // 泥中月
        61 => turned ? Beat(b.Still) : Turn(b.R >= a.R + 8), // 藏露叶盘
        62 => Beat(paid >= 24 && !b.Full), // 夜明花蕊
        63 => turned ? Beat(!same || a.Shift(b) >= 10) : Turn(!hurt && g >= 60), // 授粉舟
        // Meridian
        64 => Beat(same && Abs(b.Dy) <= 3), // 无字六分仪
        65 => turned ? Beat(Abs(b.Py - a.Py) >= 6) : Turn(Abs(b.Px - a.Px) >= 9), // 推航砝码
        66 => Beat(same && a.Dy * b.Dy < 0 && Abs(b.Px - a.Px) <= 4), // 漂移轴坠
        67 => turned ? Beat(a.Dx * b.Dx < 0 && a.Dy * b.Dy < 0) : Turn(b.Marked), // 四方绳结
        // Ossuary
        68 => Beat(same && b.Closing && b.R <= 9), // 白骨灯扉
        69 => turned ? Beat(a.Dx * b.Dx < 0) : Turn(Abs(b.Dx) <= 3), // 叠光灯片
        70 => Beat(same && paid >= 20 && b.R <= a.R - 6), // 雾中灯眼
        71 => turned ? Beat(a.Walk(b) >= 7) : Turn(g >= 45 && b.Marked && a.Walk(b) <= 5), // 无名者的骨瓮
        // Syzygy
        72 => turned ? Beat(same && b.R <= 9) : Turn(same && b.Out && Abs(b.Vx) >= 1), // 至日对扣
        73 => Beat(same && b.Leaving && a.Dx * b.Dx < 0), // 两分鱼鳞
        74 => turned ? Beat(b.Py >= a.Py) : Turn(b.Py < a.Py - 4), // 双弧珠链
        75 => turned ? Beat(same && b.R > 15) : Turn(same && b.R <= 10), // 随月鱼佩
        // LastTide
        76 => reply && same ? JewelStep.Open : turned ? Beat(same && a.Dx * b.Dx > 0) : Turn(same && a.Dx * b.Dx < 0), // 万河归玦
        77 => reply ? JewelStep.Open : turned ? Beat(a.Walk(b) <= 4) : Turn(a.Walk(b) >= 12), // 归帆龙骨
        78 => reply ? JewelStep.Open : turned ? Beat(b.Rich) : Turn(paid >= 30), // 掌中沧海
        79 => reply ? JewelStep.Open : turned ? Beat(!b.Marked) : Turn(b.Marked), // 归川合音
        _ => JewelStep.Wait
    };
}

// Bellback
public sealed class JewelBrineCastanet : TideJewel { public override int Slot => 0; }
public sealed class JewelBellBuoy : TideJewel { public override int Slot => 1; }
public sealed class JewelBrassThimble : TideJewel { public override int Slot => 2; }
public sealed class JewelTwinPincer : TideJewel { public override int Slot => 3; }
// Reedlight
public sealed class JewelWickPin : TideJewel { public override int Slot => 4; }
public sealed class JewelLanternKnot : TideJewel { public override int Slot => 5; }
public sealed class JewelOilLens : TideJewel { public override int Slot => 6; }
public sealed class JewelReedCage : TideJewel { public override int Slot => 7; }
// GaleKite
public sealed class JewelFletchingRing : TideJewel { public override int Slot => 8; }
public sealed class JewelHorizonReel : TideJewel { public override int Slot => 9; }
public sealed class JewelGustVane : TideJewel { public override int Slot => 10; }
public sealed class JewelBrokenPennon : TideJewel { public override int Slot => 11; }
// KilnMoth
public sealed class JewelCrazedBangle : TideJewel { public override int Slot => 12; }
public sealed class JewelKilnBrooch : TideJewel { public override int Slot => 13; }
public sealed class JewelGoldLacquer : TideJewel { public override int Slot => 14; }
public sealed class JewelPorcelainShuttle : TideJewel { public override int Slot => 15; }
// Caldera
public sealed class JewelFumaroleButton : TideJewel { public override int Slot => 16; }
public sealed class JewelLavaPlummet : TideJewel { public override int Slot => 17; }
public sealed class JewelCinderLocket : TideJewel { public override int Slot => 18; }
public sealed class JewelBasaltCradle : TideJewel { public override int Slot => 19; }
// Rimehart
public sealed class JewelRimeComb : TideJewel { public override int Slot => 20; }
public sealed class JewelHoarfrostSpur : TideJewel { public override int Slot => 21; }
public sealed class JewelAntlerTorc : TideJewel { public override int Slot => 22; }
public sealed class JewelSnowshoeSeal : TideJewel { public override int Slot => 23; }
// Nautarch
public sealed class JewelRatchetCoil : TideJewel { public override int Slot => 24; }
public sealed class JewelGreenEscapement : TideJewel { public override int Slot => 25; }
public sealed class JewelDialGem : TideJewel { public override int Slot => 26; }
public sealed class JewelLostCog : TideJewel { public override int Slot => 27; }
// RootOracle
public sealed class JewelKnottedProp : TideJewel { public override int Slot => 28; }
public sealed class JewelRedSamara : TideJewel { public override int Slot => 29; }
public sealed class JewelPropaguleDrop : TideJewel { public override int Slot => 30; }
public sealed class JewelPneumatophore : TideJewel { public override int Slot => 31; }
// SunScarab
public sealed class JewelSunMask : TideJewel { public override int Slot => 32; }
public sealed class JewelPenumbraClip : TideJewel { public override int Slot => 33; }
public sealed class JewelNacreCorona : TideJewel { public override int Slot => 34; }
public sealed class JewelMoonCarapace : TideJewel { public override int Slot => 35; }
// Skywhale
public sealed class JewelPortKey : TideJewel { public override int Slot => 36; }
public sealed class JewelJettyPendant : TideJewel { public override int Slot => 37; }
public sealed class JewelCloudCistern : TideJewel { public override int Slot => 38; }
public sealed class JewelTowline : TideJewel { public override int Slot => 39; }
// WellIris
public sealed class JewelDeepIris : TideJewel { public override int Slot => 40; }
public sealed class JewelPlumbBob : TideJewel { public override int Slot => 41; }
public sealed class JewelWellPrism : TideJewel { public override int Slot => 42; }
public sealed class JewelBlindPearl : TideJewel { public override int Slot => 43; }
// LanternSaint
public sealed class JewelVotiveChain : TideJewel { public override int Slot => 44; }
public sealed class JewelUnlitCenser : TideJewel { public override int Slot => 45; }
public sealed class JewelAshReliquary : TideJewel { public override int Slot => 46; }
public sealed class JewelPalmOfWax : TideJewel { public override int Slot => 47; }
// Chronoray
public sealed class JewelRewindBrooch : TideJewel { public override int Slot => 48; }
public sealed class JewelSandglassCuff : TideJewel { public override int Slot => 49; }
public sealed class JewelBorrowedSecond : TideJewel { public override int Slot => 50; }
public sealed class JewelRayTailRing : TideJewel { public override int Slot => 51; }
// Fugue
public sealed class JewelPedalStep : TideJewel { public override int Slot => 52; }
public sealed class JewelPipeReed : TideJewel { public override int Slot => 53; }
public sealed class JewelBlueFermata : TideJewel { public override int Slot => 54; }
public sealed class JewelDuetPin : TideJewel { public override int Slot => 55; }
// RubyCourt
public sealed class JewelRoseSpats : TideJewel { public override int Slot => 56; }
public sealed class JewelCourtRibbon : TideJewel { public override int Slot => 57; }
public sealed class JewelThornCoronet : TideJewel { public override int Slot => 58; }
public sealed class JewelDanceCard : TideJewel { public override int Slot => 59; }
// Noctiluca
public sealed class JewelSiltOpal : TideJewel { public override int Slot => 60; }
public sealed class JewelLilyPad : TideJewel { public override int Slot => 61; }
public sealed class JewelPearlStamen : TideJewel { public override int Slot => 62; }
public sealed class JewelPollenSkiff : TideJewel { public override int Slot => 63; }
// Meridian
public sealed class JewelBlindSextant : TideJewel { public override int Slot => 64; }
public sealed class JewelDeadReckoning : TideJewel { public override int Slot => 65; }
public sealed class JewelAxisPendant : TideJewel { public override int Slot => 66; }
public sealed class JewelCardinalChain : TideJewel { public override int Slot => 67; }
// Ossuary
public sealed class JewelIvoryShutter : TideJewel { public override int Slot => 68; }
public sealed class JewelLensStack : TideJewel { public override int Slot => 69; }
public sealed class JewelFogsEye : TideJewel { public override int Slot => 70; }
public sealed class JewelKeepsakeUrn : TideJewel { public override int Slot => 71; }
// Syzygy
public sealed class JewelSolsticeClasp : TideJewel { public override int Slot => 72; }
public sealed class JewelEquinoxScale : TideJewel { public override int Slot => 73; }
public sealed class JewelOrbitClasp : TideJewel { public override int Slot => 74; }
public sealed class JewelMoonfishFob : TideJewel { public override int Slot => 75; }
// LastTide
public sealed class JewelEstuaryRing : TideJewel { public override int Slot => 76; }
public sealed class JewelReturningKeel : TideJewel { public override int Slot => 77; }
public sealed class JewelSeaInGlass : TideJewel { public override int Slot => 78; }
public sealed class JewelHarborChoir : TideJewel { public override int Slot => 79; }
