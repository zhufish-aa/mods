// Stable item identities, stats, and translations: Tools/wardrobe_catalog.py.
using Terraria.ModLoader;
namespace Aftertides;

public static partial class Wardrobe
{
    internal static readonly Cut[] Patterns = {
        new("AtelierBellbackGuardHelm", 4, 7, 5, 4, 8, 4),
        new("AtelierBellbackLookoutHelm", 3, 5, 4, 3, 9, 4),
        new("AtelierBellbackMageHelm", 2, 4, 4, 20, 9, 4),
        new("AtelierBellbackKeeperHelm", 2, 4, 3, 1, 8, 4),
        new("AtelierReedlightGuardHelm", 4, 6, 4, 5, 9, 5),
        new("AtelierReedlightLookoutHelm", 3, 5, 3, 4, 10, 5),
        new("AtelierReedlightMageHelm", 2, 4, 3, 30, 10, 5),
        new("AtelierReedlightKeeperHelm", 2, 4, 2, 1, 9, 5),
        new("AtelierGaleKiteGuardHelm", 3, 6, 4, 5, 9, 8),
        new("AtelierGaleKiteLookoutHelm", 2, 4, 4, 4, 10, 8),
        new("AtelierGaleKiteMageHelm", 2, 4, 2, 20, 10, 8),
        new("AtelierGaleKiteKeeperHelm", 2, 3, 2, 1, 9, 8),
        new("AtelierKilnMothGuardHelm", 6, 12, 8, 6, 13, 7),
        new("AtelierKilnMothLookoutHelm", 5, 9, 7, 5, 14, 7),
        new("AtelierKilnMothMageHelm", 4, 7, 5, 40, 15, 7),
        new("AtelierKilnMothKeeperHelm", 4, 6, 4, 2, 14, 7),
        new("AtelierCalderaGuardHelm", 6, 10, 7, 8, 15, 8),
        new("AtelierCalderaLookoutHelm", 4, 8, 6, 6, 16, 8),
        new("AtelierCalderaMageHelm", 4, 6, 4, 40, 17, 8),
        new("AtelierCalderaKeeperHelm", 3, 5, 4, 2, 16, 8),
        new("AtelierRimehartGuardHelm", 10, 19, 13, 10, 19, 12),
        new("AtelierRimehartLookoutHelm", 8, 15, 10, 8, 20, 12),
        new("AtelierRimehartMageHelm", 6, 12, 8, 50, 21, 12),
        new("AtelierRimehartKeeperHelm", 6, 10, 7, 3, 20, 12),
        new("AtelierNautarchGuardHelm", 11, 20, 13, 12, 21, 9),
        new("AtelierNautarchLookoutHelm", 8, 15, 11, 10, 22, 9),
        new("AtelierNautarchMageHelm", 7, 12, 8, 60, 23, 9),
        new("AtelierNautarchKeeperHelm", 6, 11, 7, 3, 22, 9),
        new("AtelierRootOracleGuardHelm", 12, 21, 14, 10, 20, 9),
        new("AtelierRootOracleLookoutHelm", 9, 16, 11, 8, 21, 9),
        new("AtelierRootOracleMageHelm", 7, 13, 9, 50, 22, 9),
        new("AtelierRootOracleKeeperHelm", 6, 12, 8, 3, 21, 9),
        new("AtelierSunScarabGuardHelm", 16, 29, 19, 14, 28, 11),
        new("AtelierSunScarabLookoutHelm", 12, 22, 15, 12, 29, 11),
        new("AtelierSunScarabMageHelm", 10, 18, 11, 80, 31, 11),
        new("AtelierSunScarabKeeperHelm", 8, 15, 11, 4, 30, 11),
        new("AtelierSkywhaleGuardHelm", 16, 30, 20, 12, 27, 13),
        new("AtelierSkywhaleLookoutHelm", 13, 23, 15, 10, 28, 13),
        new("AtelierSkywhaleMageHelm", 10, 18, 12, 80, 30, 13),
        new("AtelierSkywhaleKeeperHelm", 9, 16, 10, 5, 29, 13),
        new("AtelierWellIrisGuardHelm", 20, 35, 23, 16, 41, 13),
        new("AtelierWellIrisLookoutHelm", 15, 27, 18, 14, 43, 13),
        new("AtelierWellIrisMageHelm", 12, 22, 14, 100, 45, 13),
        new("AtelierWellIrisKeeperHelm", 10, 19, 13, 5, 45, 13),
        new("AtelierLanternSaintGuardHelm", 20, 37, 25, 14, 38, 13),
        new("AtelierLanternSaintLookoutHelm", 16, 28, 19, 12, 40, 13),
        new("AtelierLanternSaintMageHelm", 13, 23, 15, 90, 42, 13),
        new("AtelierLanternSaintKeeperHelm", 11, 20, 13, 5, 42, 13),
        new("AtelierChronorayGuardHelm", 19, 34, 23, 17, 40, 16),
        new("AtelierChronorayLookoutHelm", 15, 27, 17, 14, 42, 16),
        new("AtelierChronorayMageHelm", 12, 21, 14, 90, 44, 16),
        new("AtelierChronorayKeeperHelm", 10, 18, 13, 5, 44, 16),
        new("AtelierFugueGuardHelm", 22, 40, 26, 18, 52, 17),
        new("AtelierFugueLookoutHelm", 17, 31, 20, 15, 54, 17),
        new("AtelierFugueMageHelm", 14, 24, 16, 100, 56, 17),
        new("AtelierFugueKeeperHelm", 12, 22, 14, 6, 56, 17),
        new("AtelierRubyCourtGuardHelm", 22, 40, 28, 17, 53, 15),
        new("AtelierRubyCourtLookoutHelm", 18, 32, 20, 16, 55, 15),
        new("AtelierRubyCourtMageHelm", 14, 25, 17, 110, 57, 15),
        new("AtelierRubyCourtKeeperHelm", 12, 22, 15, 6, 57, 15),
        new("AtelierNoctilucaGuardHelm", 24, 44, 30, 18, 64, 18),
        new("AtelierNoctilucaLookoutHelm", 19, 34, 23, 16, 66, 18),
        new("AtelierNoctilucaMageHelm", 15, 27, 19, 130, 68, 18),
        new("AtelierNoctilucaKeeperHelm", 14, 24, 16, 7, 68, 18),
        new("AtelierMeridianGuardHelm", 24, 43, 29, 21, 66, 20),
        new("AtelierMeridianLookoutHelm", 18, 33, 23, 19, 68, 20),
        new("AtelierMeridianMageHelm", 15, 27, 18, 120, 70, 20),
        new("AtelierMeridianKeeperHelm", 13, 24, 16, 6, 70, 20),
        new("AtelierOssuaryGuardHelm", 26, 47, 31, 18, 63, 16),
        new("AtelierOssuaryLookoutHelm", 20, 36, 24, 16, 65, 16),
        new("AtelierOssuaryMageHelm", 16, 29, 20, 110, 67, 16),
        new("AtelierOssuaryKeeperHelm", 14, 26, 17, 6, 67, 16),
        new("AtelierSyzygyGuardHelm", 28, 50, 32, 22, 78, 21),
        new("AtelierSyzygyLookoutHelm", 21, 38, 26, 20, 80, 21),
        new("AtelierSyzygyMageHelm", 17, 31, 20, 130, 82, 21),
        new("AtelierSyzygyKeeperHelm", 15, 27, 18, 7, 82, 21),
        new("AtelierLastTideGuardHelm", 28, 51, 35, 22, 77, 21),
        new("AtelierLastTideLookoutHelm", 22, 40, 26, 20, 79, 21),
        new("AtelierLastTideMageHelm", 18, 32, 21, 140, 81, 21),
        new("AtelierLastTideKeeperHelm", 16, 28, 18, 8, 81, 21),
    };

    internal static readonly Accent[] Colors = {
        new(Arc.Near, 10, Boon.Armor, 3), // Breakwater
        new(Arc.Far, 12, Boon.Run, 9), // Skipper
        new(Arc.Line, 12, Boon.Mana, 10), // Bell Listener
        new(Arc.Marked, 12, Boon.Regen, 2), // Tidepool Nurse
        new(Arc.Front, 12, Boon.Anchor, 1), // Vigil
        new(Arc.Line, 14, Boon.Sense, 1), // Mist Pilot
        new(Arc.Far, 14, Boon.Cost, 14), // Wickbinder
        new(Arc.Back, 16, Boon.Sight, 1), // Reed Piper
        new(Arc.Air, 12, Boon.Soft, 1), // Torn Sail
        new(Arc.Moving, 13, Boon.Critical, 4), // Crosswind
        new(Arc.High, 15, Boon.Mana, 12), // Cloud Cutter
        new(Arc.Far, 13, Boon.Run, 12), // Kite Nest
        new(Arc.Near, 13, Boon.Cut, 5), // Gold Repairer
        new(Arc.Ring, 15, Boon.Critical, 5), // Chalk Kiln
        new(Arc.Cross, 17, Boon.Cost, 16), // Filament
        new(Arc.Marked, 16, Boon.Armor, 4), // Glazed Doll
        new(Arc.Weak, 18, Boon.Quick, 7), // Magma Guard
        new(Arc.Far, 14, Boon.Cut, 6), // Lava Scout
        new(Arc.Lean, 19, Boon.Mana, 18), // Earthbreath
        new(Arc.Near, 15, Boon.Regen, 3), // Hearthbearer
        new(Arc.Moving, 14, Boon.Anchor, 1), // Glacier Crier
        new(Arc.Front, 15, Boon.Critical, 6), // Snow Courier
        new(Arc.Moving, 16, Boon.Armor, 6), // Frost Scribe
        new(Arc.Back, 20, Boon.Sense, 1), // Hibernal
        new(Arc.Ring, 17, Boon.Quick, 8), // Balance Wheel
        new(Arc.High, 17, Boon.Cut, 9), // Brazen Pilot
        new(Arc.Line, 17, Boon.Mana, 20), // Orbit Smith
        new(Arc.Marked, 17, Boon.Anchor, 1), // Dockmaster
        new(Arc.Near, 16, Boon.Regen, 4), // Heartwood
        new(Arc.Back, 21, Boon.Run, 15), // Winged Seed
        new(Arc.Far, 16, Boon.Mana, 22), // Root Reader
        new(Arc.Cross, 20, Boon.Armor, 7), // Epiphyte
        new(Arc.Fall, 22, Boon.Armor, 8), // Sun Gate
        new(Arc.Low, 18, Boon.Critical, 7), // Shadow Chaser
        new(Arc.High, 18, Boon.Cost, 18), // Prominence
        new(Arc.Air, 16, Boon.Soft, 1), // Sunbearer
        new(Arc.Rise, 22, Boon.Anchor, 1), // Citadel
        new(Arc.Far, 17, Boon.Sail, 30), // Sky Post
        new(Arc.Air, 17, Boon.Mana, 26), // Cloudtenant
        new(Arc.Marked, 19, Boon.Sail, 36), // Dream Carrier
        new(Arc.Near, 19, Boon.Cut, 12), // Well Warden
        new(Arc.Far, 19, Boon.Critical, 8), // Double Iris
        new(Arc.Ring, 21, Boon.Cost, 20), // Kaleidoscope
        new(Arc.High, 21, Boon.Sense, 1), // Mirror Moth
        new(Arc.Front, 19, Boon.Regen, 5), // Votive
        new(Arc.Back, 24, Boon.Cut, 14), // Pilgrim
        new(Arc.Lean, 24, Boon.Mana, 30), // Cold Vespers
        new(Arc.Weak, 22, Boon.Armor, 9), // Soul Tender
        new(Arc.Moving, 19, Boon.Quick, 10), // Late Arrival
        new(Arc.Still, 23, Boon.Critical, 9), // Sandglass
        new(Arc.Cross, 23, Boon.Sail, 36), // Rewind
        new(Arc.Far, 20, Boon.Regen, 5), // Yesterday
        new(Arc.Near, 20, Boon.Anchor, 1), // Belfry
        new(Arc.Line, 22, Boon.Quick, 10), // First Chair
        new(Arc.Still, 24, Boon.Mana, 32), // Rest Weaver
        new(Arc.Marked, 22, Boon.Cut, 13), // Octet
        new(Arc.Ring, 22, Boon.Regen, 6), // Vermilion Guard
        new(Arc.Moving, 19, Boon.Critical, 9), // Masque
        new(Arc.Lean, 25, Boon.Cost, 21), // Coral Dancer
        new(Arc.Prime, 22, Boon.Run, 16), // Last Guest
        new(Arc.Rise, 25, Boon.Sail, 42), // Night Bloom
        new(Arc.Air, 20, Boon.Sight, 1), // Star Picker
        new(Arc.Low, 23, Boon.Mana, 34), // Uprain
        new(Arc.Cross, 25, Boon.Regen, 6), // Firefly
        new(Arc.Line, 23, Boon.Cut, 16), // True Pole
        new(Arc.Far, 21, Boon.Quick, 11), // Northwatch
        new(Arc.Cross, 25, Boon.Critical, 10), // Uncharted
        new(Arc.Marked, 23, Boon.Sail, 42), // Guide Tern
        new(Arc.Hurt, 27, Boon.Armor, 11), // Pallbearer
        new(Arc.Line, 23, Boon.Sight, 1), // Lightkeeper
        new(Arc.Weak, 25, Boon.Mana, 36), // Landfall Elegy
        new(Arc.Near, 23, Boon.Anchor, 1), // Nameless
        new(Arc.Air, 21, Boon.Quick, 12), // Twin Tide
        new(Arc.High, 24, Boon.Critical, 10), // New Moon
        new(Arc.Low, 24, Boon.Cost, 22), // Equinox
        new(Arc.Moving, 22, Boon.Sail, 48), // Homeward
        new(Arc.Near, 24, Boon.Armor, 12), // Heart of the Sea
        new(Arc.Far, 24, Boon.Cut, 18), // Ocean Letter
        new(Arc.Ring, 26, Boon.Mana, 40), // River Weaver
        new(Arc.Marked, 25, Boon.Regen, 7), // Where Rivers End
    };

    internal static readonly (int span, int rest)[] Timing = {
        (120, 180), // Afterbell
        (180, 180), // Lamplight
        (150, 180), // New Tack
        (180, 240), // Join the Cracks
        (180, 180), // Uncap
        (180, 240), // Unbroken Trail
        (240, 240), // Escapement
        (240, 240), // Running Roots
        (240, 240), // High Noon
        (240, 240), // Sound and Rise
        (240, 240), // Refocus
        (240, 240), // Passing Flame
        (240, 240), // Second Self
        (240, 240), // Answering Voice
        (300, 240), // Coral Waltz
        (300, 240), // Rainfall Inverted
        (300, 240), // Chart a Bearing
        (300, 300), // Keep the Light
        (300, 240), // Confluence
        (360, 240), // Many Rivers
    };

    static int PieceType(int serial) => serial switch {
        0 => ModContent.ItemType<AtelierBellbackGuardHelm>(),
        1 => ModContent.ItemType<AtelierBellbackGuardCoat>(),
        2 => ModContent.ItemType<AtelierBellbackGuardBoots>(),
        3 => ModContent.ItemType<AtelierBellbackLookoutHelm>(),
        4 => ModContent.ItemType<AtelierBellbackLookoutCoat>(),
        5 => ModContent.ItemType<AtelierBellbackLookoutBoots>(),
        6 => ModContent.ItemType<AtelierBellbackMageHelm>(),
        7 => ModContent.ItemType<AtelierBellbackMageCoat>(),
        8 => ModContent.ItemType<AtelierBellbackMageBoots>(),
        9 => ModContent.ItemType<AtelierBellbackKeeperHelm>(),
        10 => ModContent.ItemType<AtelierBellbackKeeperCoat>(),
        11 => ModContent.ItemType<AtelierBellbackKeeperBoots>(),
        12 => ModContent.ItemType<AtelierReedlightGuardHelm>(),
        13 => ModContent.ItemType<AtelierReedlightGuardCoat>(),
        14 => ModContent.ItemType<AtelierReedlightGuardBoots>(),
        15 => ModContent.ItemType<AtelierReedlightLookoutHelm>(),
        16 => ModContent.ItemType<AtelierReedlightLookoutCoat>(),
        17 => ModContent.ItemType<AtelierReedlightLookoutBoots>(),
        18 => ModContent.ItemType<AtelierReedlightMageHelm>(),
        19 => ModContent.ItemType<AtelierReedlightMageCoat>(),
        20 => ModContent.ItemType<AtelierReedlightMageBoots>(),
        21 => ModContent.ItemType<AtelierReedlightKeeperHelm>(),
        22 => ModContent.ItemType<AtelierReedlightKeeperCoat>(),
        23 => ModContent.ItemType<AtelierReedlightKeeperBoots>(),
        24 => ModContent.ItemType<AtelierGaleKiteGuardHelm>(),
        25 => ModContent.ItemType<AtelierGaleKiteGuardCoat>(),
        26 => ModContent.ItemType<AtelierGaleKiteGuardBoots>(),
        27 => ModContent.ItemType<AtelierGaleKiteLookoutHelm>(),
        28 => ModContent.ItemType<AtelierGaleKiteLookoutCoat>(),
        29 => ModContent.ItemType<AtelierGaleKiteLookoutBoots>(),
        30 => ModContent.ItemType<AtelierGaleKiteMageHelm>(),
        31 => ModContent.ItemType<AtelierGaleKiteMageCoat>(),
        32 => ModContent.ItemType<AtelierGaleKiteMageBoots>(),
        33 => ModContent.ItemType<AtelierGaleKiteKeeperHelm>(),
        34 => ModContent.ItemType<AtelierGaleKiteKeeperCoat>(),
        35 => ModContent.ItemType<AtelierGaleKiteKeeperBoots>(),
        36 => ModContent.ItemType<AtelierKilnMothGuardHelm>(),
        37 => ModContent.ItemType<AtelierKilnMothGuardCoat>(),
        38 => ModContent.ItemType<AtelierKilnMothGuardBoots>(),
        39 => ModContent.ItemType<AtelierKilnMothLookoutHelm>(),
        40 => ModContent.ItemType<AtelierKilnMothLookoutCoat>(),
        41 => ModContent.ItemType<AtelierKilnMothLookoutBoots>(),
        42 => ModContent.ItemType<AtelierKilnMothMageHelm>(),
        43 => ModContent.ItemType<AtelierKilnMothMageCoat>(),
        44 => ModContent.ItemType<AtelierKilnMothMageBoots>(),
        45 => ModContent.ItemType<AtelierKilnMothKeeperHelm>(),
        46 => ModContent.ItemType<AtelierKilnMothKeeperCoat>(),
        47 => ModContent.ItemType<AtelierKilnMothKeeperBoots>(),
        48 => ModContent.ItemType<AtelierCalderaGuardHelm>(),
        49 => ModContent.ItemType<AtelierCalderaGuardCoat>(),
        50 => ModContent.ItemType<AtelierCalderaGuardBoots>(),
        51 => ModContent.ItemType<AtelierCalderaLookoutHelm>(),
        52 => ModContent.ItemType<AtelierCalderaLookoutCoat>(),
        53 => ModContent.ItemType<AtelierCalderaLookoutBoots>(),
        54 => ModContent.ItemType<AtelierCalderaMageHelm>(),
        55 => ModContent.ItemType<AtelierCalderaMageCoat>(),
        56 => ModContent.ItemType<AtelierCalderaMageBoots>(),
        57 => ModContent.ItemType<AtelierCalderaKeeperHelm>(),
        58 => ModContent.ItemType<AtelierCalderaKeeperCoat>(),
        59 => ModContent.ItemType<AtelierCalderaKeeperBoots>(),
        60 => ModContent.ItemType<AtelierRimehartGuardHelm>(),
        61 => ModContent.ItemType<AtelierRimehartGuardCoat>(),
        62 => ModContent.ItemType<AtelierRimehartGuardBoots>(),
        63 => ModContent.ItemType<AtelierRimehartLookoutHelm>(),
        64 => ModContent.ItemType<AtelierRimehartLookoutCoat>(),
        65 => ModContent.ItemType<AtelierRimehartLookoutBoots>(),
        66 => ModContent.ItemType<AtelierRimehartMageHelm>(),
        67 => ModContent.ItemType<AtelierRimehartMageCoat>(),
        68 => ModContent.ItemType<AtelierRimehartMageBoots>(),
        69 => ModContent.ItemType<AtelierRimehartKeeperHelm>(),
        70 => ModContent.ItemType<AtelierRimehartKeeperCoat>(),
        71 => ModContent.ItemType<AtelierRimehartKeeperBoots>(),
        72 => ModContent.ItemType<AtelierNautarchGuardHelm>(),
        73 => ModContent.ItemType<AtelierNautarchGuardCoat>(),
        74 => ModContent.ItemType<AtelierNautarchGuardBoots>(),
        75 => ModContent.ItemType<AtelierNautarchLookoutHelm>(),
        76 => ModContent.ItemType<AtelierNautarchLookoutCoat>(),
        77 => ModContent.ItemType<AtelierNautarchLookoutBoots>(),
        78 => ModContent.ItemType<AtelierNautarchMageHelm>(),
        79 => ModContent.ItemType<AtelierNautarchMageCoat>(),
        80 => ModContent.ItemType<AtelierNautarchMageBoots>(),
        81 => ModContent.ItemType<AtelierNautarchKeeperHelm>(),
        82 => ModContent.ItemType<AtelierNautarchKeeperCoat>(),
        83 => ModContent.ItemType<AtelierNautarchKeeperBoots>(),
        84 => ModContent.ItemType<AtelierRootOracleGuardHelm>(),
        85 => ModContent.ItemType<AtelierRootOracleGuardCoat>(),
        86 => ModContent.ItemType<AtelierRootOracleGuardBoots>(),
        87 => ModContent.ItemType<AtelierRootOracleLookoutHelm>(),
        88 => ModContent.ItemType<AtelierRootOracleLookoutCoat>(),
        89 => ModContent.ItemType<AtelierRootOracleLookoutBoots>(),
        90 => ModContent.ItemType<AtelierRootOracleMageHelm>(),
        91 => ModContent.ItemType<AtelierRootOracleMageCoat>(),
        92 => ModContent.ItemType<AtelierRootOracleMageBoots>(),
        93 => ModContent.ItemType<AtelierRootOracleKeeperHelm>(),
        94 => ModContent.ItemType<AtelierRootOracleKeeperCoat>(),
        95 => ModContent.ItemType<AtelierRootOracleKeeperBoots>(),
        96 => ModContent.ItemType<AtelierSunScarabGuardHelm>(),
        97 => ModContent.ItemType<AtelierSunScarabGuardCoat>(),
        98 => ModContent.ItemType<AtelierSunScarabGuardBoots>(),
        99 => ModContent.ItemType<AtelierSunScarabLookoutHelm>(),
        100 => ModContent.ItemType<AtelierSunScarabLookoutCoat>(),
        101 => ModContent.ItemType<AtelierSunScarabLookoutBoots>(),
        102 => ModContent.ItemType<AtelierSunScarabMageHelm>(),
        103 => ModContent.ItemType<AtelierSunScarabMageCoat>(),
        104 => ModContent.ItemType<AtelierSunScarabMageBoots>(),
        105 => ModContent.ItemType<AtelierSunScarabKeeperHelm>(),
        106 => ModContent.ItemType<AtelierSunScarabKeeperCoat>(),
        107 => ModContent.ItemType<AtelierSunScarabKeeperBoots>(),
        108 => ModContent.ItemType<AtelierSkywhaleGuardHelm>(),
        109 => ModContent.ItemType<AtelierSkywhaleGuardCoat>(),
        110 => ModContent.ItemType<AtelierSkywhaleGuardBoots>(),
        111 => ModContent.ItemType<AtelierSkywhaleLookoutHelm>(),
        112 => ModContent.ItemType<AtelierSkywhaleLookoutCoat>(),
        113 => ModContent.ItemType<AtelierSkywhaleLookoutBoots>(),
        114 => ModContent.ItemType<AtelierSkywhaleMageHelm>(),
        115 => ModContent.ItemType<AtelierSkywhaleMageCoat>(),
        116 => ModContent.ItemType<AtelierSkywhaleMageBoots>(),
        117 => ModContent.ItemType<AtelierSkywhaleKeeperHelm>(),
        118 => ModContent.ItemType<AtelierSkywhaleKeeperCoat>(),
        119 => ModContent.ItemType<AtelierSkywhaleKeeperBoots>(),
        120 => ModContent.ItemType<AtelierWellIrisGuardHelm>(),
        121 => ModContent.ItemType<AtelierWellIrisGuardCoat>(),
        122 => ModContent.ItemType<AtelierWellIrisGuardBoots>(),
        123 => ModContent.ItemType<AtelierWellIrisLookoutHelm>(),
        124 => ModContent.ItemType<AtelierWellIrisLookoutCoat>(),
        125 => ModContent.ItemType<AtelierWellIrisLookoutBoots>(),
        126 => ModContent.ItemType<AtelierWellIrisMageHelm>(),
        127 => ModContent.ItemType<AtelierWellIrisMageCoat>(),
        128 => ModContent.ItemType<AtelierWellIrisMageBoots>(),
        129 => ModContent.ItemType<AtelierWellIrisKeeperHelm>(),
        130 => ModContent.ItemType<AtelierWellIrisKeeperCoat>(),
        131 => ModContent.ItemType<AtelierWellIrisKeeperBoots>(),
        132 => ModContent.ItemType<AtelierLanternSaintGuardHelm>(),
        133 => ModContent.ItemType<AtelierLanternSaintGuardCoat>(),
        134 => ModContent.ItemType<AtelierLanternSaintGuardBoots>(),
        135 => ModContent.ItemType<AtelierLanternSaintLookoutHelm>(),
        136 => ModContent.ItemType<AtelierLanternSaintLookoutCoat>(),
        137 => ModContent.ItemType<AtelierLanternSaintLookoutBoots>(),
        138 => ModContent.ItemType<AtelierLanternSaintMageHelm>(),
        139 => ModContent.ItemType<AtelierLanternSaintMageCoat>(),
        140 => ModContent.ItemType<AtelierLanternSaintMageBoots>(),
        141 => ModContent.ItemType<AtelierLanternSaintKeeperHelm>(),
        142 => ModContent.ItemType<AtelierLanternSaintKeeperCoat>(),
        143 => ModContent.ItemType<AtelierLanternSaintKeeperBoots>(),
        144 => ModContent.ItemType<AtelierChronorayGuardHelm>(),
        145 => ModContent.ItemType<AtelierChronorayGuardCoat>(),
        146 => ModContent.ItemType<AtelierChronorayGuardBoots>(),
        147 => ModContent.ItemType<AtelierChronorayLookoutHelm>(),
        148 => ModContent.ItemType<AtelierChronorayLookoutCoat>(),
        149 => ModContent.ItemType<AtelierChronorayLookoutBoots>(),
        150 => ModContent.ItemType<AtelierChronorayMageHelm>(),
        151 => ModContent.ItemType<AtelierChronorayMageCoat>(),
        152 => ModContent.ItemType<AtelierChronorayMageBoots>(),
        153 => ModContent.ItemType<AtelierChronorayKeeperHelm>(),
        154 => ModContent.ItemType<AtelierChronorayKeeperCoat>(),
        155 => ModContent.ItemType<AtelierChronorayKeeperBoots>(),
        156 => ModContent.ItemType<AtelierFugueGuardHelm>(),
        157 => ModContent.ItemType<AtelierFugueGuardCoat>(),
        158 => ModContent.ItemType<AtelierFugueGuardBoots>(),
        159 => ModContent.ItemType<AtelierFugueLookoutHelm>(),
        160 => ModContent.ItemType<AtelierFugueLookoutCoat>(),
        161 => ModContent.ItemType<AtelierFugueLookoutBoots>(),
        162 => ModContent.ItemType<AtelierFugueMageHelm>(),
        163 => ModContent.ItemType<AtelierFugueMageCoat>(),
        164 => ModContent.ItemType<AtelierFugueMageBoots>(),
        165 => ModContent.ItemType<AtelierFugueKeeperHelm>(),
        166 => ModContent.ItemType<AtelierFugueKeeperCoat>(),
        167 => ModContent.ItemType<AtelierFugueKeeperBoots>(),
        168 => ModContent.ItemType<AtelierRubyCourtGuardHelm>(),
        169 => ModContent.ItemType<AtelierRubyCourtGuardCoat>(),
        170 => ModContent.ItemType<AtelierRubyCourtGuardBoots>(),
        171 => ModContent.ItemType<AtelierRubyCourtLookoutHelm>(),
        172 => ModContent.ItemType<AtelierRubyCourtLookoutCoat>(),
        173 => ModContent.ItemType<AtelierRubyCourtLookoutBoots>(),
        174 => ModContent.ItemType<AtelierRubyCourtMageHelm>(),
        175 => ModContent.ItemType<AtelierRubyCourtMageCoat>(),
        176 => ModContent.ItemType<AtelierRubyCourtMageBoots>(),
        177 => ModContent.ItemType<AtelierRubyCourtKeeperHelm>(),
        178 => ModContent.ItemType<AtelierRubyCourtKeeperCoat>(),
        179 => ModContent.ItemType<AtelierRubyCourtKeeperBoots>(),
        180 => ModContent.ItemType<AtelierNoctilucaGuardHelm>(),
        181 => ModContent.ItemType<AtelierNoctilucaGuardCoat>(),
        182 => ModContent.ItemType<AtelierNoctilucaGuardBoots>(),
        183 => ModContent.ItemType<AtelierNoctilucaLookoutHelm>(),
        184 => ModContent.ItemType<AtelierNoctilucaLookoutCoat>(),
        185 => ModContent.ItemType<AtelierNoctilucaLookoutBoots>(),
        186 => ModContent.ItemType<AtelierNoctilucaMageHelm>(),
        187 => ModContent.ItemType<AtelierNoctilucaMageCoat>(),
        188 => ModContent.ItemType<AtelierNoctilucaMageBoots>(),
        189 => ModContent.ItemType<AtelierNoctilucaKeeperHelm>(),
        190 => ModContent.ItemType<AtelierNoctilucaKeeperCoat>(),
        191 => ModContent.ItemType<AtelierNoctilucaKeeperBoots>(),
        192 => ModContent.ItemType<AtelierMeridianGuardHelm>(),
        193 => ModContent.ItemType<AtelierMeridianGuardCoat>(),
        194 => ModContent.ItemType<AtelierMeridianGuardBoots>(),
        195 => ModContent.ItemType<AtelierMeridianLookoutHelm>(),
        196 => ModContent.ItemType<AtelierMeridianLookoutCoat>(),
        197 => ModContent.ItemType<AtelierMeridianLookoutBoots>(),
        198 => ModContent.ItemType<AtelierMeridianMageHelm>(),
        199 => ModContent.ItemType<AtelierMeridianMageCoat>(),
        200 => ModContent.ItemType<AtelierMeridianMageBoots>(),
        201 => ModContent.ItemType<AtelierMeridianKeeperHelm>(),
        202 => ModContent.ItemType<AtelierMeridianKeeperCoat>(),
        203 => ModContent.ItemType<AtelierMeridianKeeperBoots>(),
        204 => ModContent.ItemType<AtelierOssuaryGuardHelm>(),
        205 => ModContent.ItemType<AtelierOssuaryGuardCoat>(),
        206 => ModContent.ItemType<AtelierOssuaryGuardBoots>(),
        207 => ModContent.ItemType<AtelierOssuaryLookoutHelm>(),
        208 => ModContent.ItemType<AtelierOssuaryLookoutCoat>(),
        209 => ModContent.ItemType<AtelierOssuaryLookoutBoots>(),
        210 => ModContent.ItemType<AtelierOssuaryMageHelm>(),
        211 => ModContent.ItemType<AtelierOssuaryMageCoat>(),
        212 => ModContent.ItemType<AtelierOssuaryMageBoots>(),
        213 => ModContent.ItemType<AtelierOssuaryKeeperHelm>(),
        214 => ModContent.ItemType<AtelierOssuaryKeeperCoat>(),
        215 => ModContent.ItemType<AtelierOssuaryKeeperBoots>(),
        216 => ModContent.ItemType<AtelierSyzygyGuardHelm>(),
        217 => ModContent.ItemType<AtelierSyzygyGuardCoat>(),
        218 => ModContent.ItemType<AtelierSyzygyGuardBoots>(),
        219 => ModContent.ItemType<AtelierSyzygyLookoutHelm>(),
        220 => ModContent.ItemType<AtelierSyzygyLookoutCoat>(),
        221 => ModContent.ItemType<AtelierSyzygyLookoutBoots>(),
        222 => ModContent.ItemType<AtelierSyzygyMageHelm>(),
        223 => ModContent.ItemType<AtelierSyzygyMageCoat>(),
        224 => ModContent.ItemType<AtelierSyzygyMageBoots>(),
        225 => ModContent.ItemType<AtelierSyzygyKeeperHelm>(),
        226 => ModContent.ItemType<AtelierSyzygyKeeperCoat>(),
        227 => ModContent.ItemType<AtelierSyzygyKeeperBoots>(),
        228 => ModContent.ItemType<AtelierLastTideGuardHelm>(),
        229 => ModContent.ItemType<AtelierLastTideGuardCoat>(),
        230 => ModContent.ItemType<AtelierLastTideGuardBoots>(),
        231 => ModContent.ItemType<AtelierLastTideLookoutHelm>(),
        232 => ModContent.ItemType<AtelierLastTideLookoutCoat>(),
        233 => ModContent.ItemType<AtelierLastTideLookoutBoots>(),
        234 => ModContent.ItemType<AtelierLastTideMageHelm>(),
        235 => ModContent.ItemType<AtelierLastTideMageCoat>(),
        236 => ModContent.ItemType<AtelierLastTideMageBoots>(),
        237 => ModContent.ItemType<AtelierLastTideKeeperHelm>(),
        238 => ModContent.ItemType<AtelierLastTideKeeperCoat>(),
        239 => ModContent.ItemType<AtelierLastTideKeeperBoots>(),
        _ => 0
    };
}

[AutoloadEquip(EquipType.Head)]
public sealed class AtelierBellbackGuardHelm : TidalRaiment { public override int Serial => 0; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierBellbackGuardCoat : TidalRaiment { public override int Serial => 1; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierBellbackGuardBoots : TidalRaiment { public override int Serial => 2; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierBellbackLookoutHelm : TidalRaiment { public override int Serial => 3; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierBellbackLookoutCoat : TidalRaiment { public override int Serial => 4; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierBellbackLookoutBoots : TidalRaiment { public override int Serial => 5; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierBellbackMageHelm : TidalRaiment { public override int Serial => 6; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierBellbackMageCoat : TidalRaiment { public override int Serial => 7; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierBellbackMageBoots : TidalRaiment { public override int Serial => 8; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierBellbackKeeperHelm : TidalRaiment { public override int Serial => 9; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierBellbackKeeperCoat : TidalRaiment { public override int Serial => 10; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierBellbackKeeperBoots : TidalRaiment { public override int Serial => 11; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierReedlightGuardHelm : TidalRaiment { public override int Serial => 12; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierReedlightGuardCoat : TidalRaiment { public override int Serial => 13; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierReedlightGuardBoots : TidalRaiment { public override int Serial => 14; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierReedlightLookoutHelm : TidalRaiment { public override int Serial => 15; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierReedlightLookoutCoat : TidalRaiment { public override int Serial => 16; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierReedlightLookoutBoots : TidalRaiment { public override int Serial => 17; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierReedlightMageHelm : TidalRaiment { public override int Serial => 18; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierReedlightMageCoat : TidalRaiment { public override int Serial => 19; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierReedlightMageBoots : TidalRaiment { public override int Serial => 20; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierReedlightKeeperHelm : TidalRaiment { public override int Serial => 21; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierReedlightKeeperCoat : TidalRaiment { public override int Serial => 22; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierReedlightKeeperBoots : TidalRaiment { public override int Serial => 23; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierGaleKiteGuardHelm : TidalRaiment { public override int Serial => 24; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierGaleKiteGuardCoat : TidalRaiment { public override int Serial => 25; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierGaleKiteGuardBoots : TidalRaiment { public override int Serial => 26; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierGaleKiteLookoutHelm : TidalRaiment { public override int Serial => 27; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierGaleKiteLookoutCoat : TidalRaiment { public override int Serial => 28; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierGaleKiteLookoutBoots : TidalRaiment { public override int Serial => 29; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierGaleKiteMageHelm : TidalRaiment { public override int Serial => 30; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierGaleKiteMageCoat : TidalRaiment { public override int Serial => 31; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierGaleKiteMageBoots : TidalRaiment { public override int Serial => 32; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierGaleKiteKeeperHelm : TidalRaiment { public override int Serial => 33; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierGaleKiteKeeperCoat : TidalRaiment { public override int Serial => 34; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierGaleKiteKeeperBoots : TidalRaiment { public override int Serial => 35; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierKilnMothGuardHelm : TidalRaiment { public override int Serial => 36; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierKilnMothGuardCoat : TidalRaiment { public override int Serial => 37; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierKilnMothGuardBoots : TidalRaiment { public override int Serial => 38; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierKilnMothLookoutHelm : TidalRaiment { public override int Serial => 39; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierKilnMothLookoutCoat : TidalRaiment { public override int Serial => 40; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierKilnMothLookoutBoots : TidalRaiment { public override int Serial => 41; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierKilnMothMageHelm : TidalRaiment { public override int Serial => 42; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierKilnMothMageCoat : TidalRaiment { public override int Serial => 43; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierKilnMothMageBoots : TidalRaiment { public override int Serial => 44; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierKilnMothKeeperHelm : TidalRaiment { public override int Serial => 45; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierKilnMothKeeperCoat : TidalRaiment { public override int Serial => 46; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierKilnMothKeeperBoots : TidalRaiment { public override int Serial => 47; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierCalderaGuardHelm : TidalRaiment { public override int Serial => 48; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierCalderaGuardCoat : TidalRaiment { public override int Serial => 49; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierCalderaGuardBoots : TidalRaiment { public override int Serial => 50; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierCalderaLookoutHelm : TidalRaiment { public override int Serial => 51; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierCalderaLookoutCoat : TidalRaiment { public override int Serial => 52; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierCalderaLookoutBoots : TidalRaiment { public override int Serial => 53; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierCalderaMageHelm : TidalRaiment { public override int Serial => 54; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierCalderaMageCoat : TidalRaiment { public override int Serial => 55; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierCalderaMageBoots : TidalRaiment { public override int Serial => 56; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierCalderaKeeperHelm : TidalRaiment { public override int Serial => 57; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierCalderaKeeperCoat : TidalRaiment { public override int Serial => 58; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierCalderaKeeperBoots : TidalRaiment { public override int Serial => 59; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRimehartGuardHelm : TidalRaiment { public override int Serial => 60; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRimehartGuardCoat : TidalRaiment { public override int Serial => 61; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRimehartGuardBoots : TidalRaiment { public override int Serial => 62; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRimehartLookoutHelm : TidalRaiment { public override int Serial => 63; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRimehartLookoutCoat : TidalRaiment { public override int Serial => 64; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRimehartLookoutBoots : TidalRaiment { public override int Serial => 65; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRimehartMageHelm : TidalRaiment { public override int Serial => 66; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRimehartMageCoat : TidalRaiment { public override int Serial => 67; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRimehartMageBoots : TidalRaiment { public override int Serial => 68; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRimehartKeeperHelm : TidalRaiment { public override int Serial => 69; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRimehartKeeperCoat : TidalRaiment { public override int Serial => 70; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRimehartKeeperBoots : TidalRaiment { public override int Serial => 71; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNautarchGuardHelm : TidalRaiment { public override int Serial => 72; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNautarchGuardCoat : TidalRaiment { public override int Serial => 73; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNautarchGuardBoots : TidalRaiment { public override int Serial => 74; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNautarchLookoutHelm : TidalRaiment { public override int Serial => 75; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNautarchLookoutCoat : TidalRaiment { public override int Serial => 76; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNautarchLookoutBoots : TidalRaiment { public override int Serial => 77; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNautarchMageHelm : TidalRaiment { public override int Serial => 78; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNautarchMageCoat : TidalRaiment { public override int Serial => 79; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNautarchMageBoots : TidalRaiment { public override int Serial => 80; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNautarchKeeperHelm : TidalRaiment { public override int Serial => 81; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNautarchKeeperCoat : TidalRaiment { public override int Serial => 82; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNautarchKeeperBoots : TidalRaiment { public override int Serial => 83; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRootOracleGuardHelm : TidalRaiment { public override int Serial => 84; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRootOracleGuardCoat : TidalRaiment { public override int Serial => 85; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRootOracleGuardBoots : TidalRaiment { public override int Serial => 86; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRootOracleLookoutHelm : TidalRaiment { public override int Serial => 87; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRootOracleLookoutCoat : TidalRaiment { public override int Serial => 88; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRootOracleLookoutBoots : TidalRaiment { public override int Serial => 89; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRootOracleMageHelm : TidalRaiment { public override int Serial => 90; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRootOracleMageCoat : TidalRaiment { public override int Serial => 91; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRootOracleMageBoots : TidalRaiment { public override int Serial => 92; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRootOracleKeeperHelm : TidalRaiment { public override int Serial => 93; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRootOracleKeeperCoat : TidalRaiment { public override int Serial => 94; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRootOracleKeeperBoots : TidalRaiment { public override int Serial => 95; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSunScarabGuardHelm : TidalRaiment { public override int Serial => 96; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSunScarabGuardCoat : TidalRaiment { public override int Serial => 97; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSunScarabGuardBoots : TidalRaiment { public override int Serial => 98; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSunScarabLookoutHelm : TidalRaiment { public override int Serial => 99; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSunScarabLookoutCoat : TidalRaiment { public override int Serial => 100; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSunScarabLookoutBoots : TidalRaiment { public override int Serial => 101; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSunScarabMageHelm : TidalRaiment { public override int Serial => 102; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSunScarabMageCoat : TidalRaiment { public override int Serial => 103; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSunScarabMageBoots : TidalRaiment { public override int Serial => 104; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSunScarabKeeperHelm : TidalRaiment { public override int Serial => 105; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSunScarabKeeperCoat : TidalRaiment { public override int Serial => 106; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSunScarabKeeperBoots : TidalRaiment { public override int Serial => 107; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSkywhaleGuardHelm : TidalRaiment { public override int Serial => 108; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSkywhaleGuardCoat : TidalRaiment { public override int Serial => 109; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSkywhaleGuardBoots : TidalRaiment { public override int Serial => 110; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSkywhaleLookoutHelm : TidalRaiment { public override int Serial => 111; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSkywhaleLookoutCoat : TidalRaiment { public override int Serial => 112; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSkywhaleLookoutBoots : TidalRaiment { public override int Serial => 113; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSkywhaleMageHelm : TidalRaiment { public override int Serial => 114; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSkywhaleMageCoat : TidalRaiment { public override int Serial => 115; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSkywhaleMageBoots : TidalRaiment { public override int Serial => 116; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSkywhaleKeeperHelm : TidalRaiment { public override int Serial => 117; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSkywhaleKeeperCoat : TidalRaiment { public override int Serial => 118; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSkywhaleKeeperBoots : TidalRaiment { public override int Serial => 119; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierWellIrisGuardHelm : TidalRaiment { public override int Serial => 120; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierWellIrisGuardCoat : TidalRaiment { public override int Serial => 121; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierWellIrisGuardBoots : TidalRaiment { public override int Serial => 122; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierWellIrisLookoutHelm : TidalRaiment { public override int Serial => 123; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierWellIrisLookoutCoat : TidalRaiment { public override int Serial => 124; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierWellIrisLookoutBoots : TidalRaiment { public override int Serial => 125; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierWellIrisMageHelm : TidalRaiment { public override int Serial => 126; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierWellIrisMageCoat : TidalRaiment { public override int Serial => 127; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierWellIrisMageBoots : TidalRaiment { public override int Serial => 128; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierWellIrisKeeperHelm : TidalRaiment { public override int Serial => 129; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierWellIrisKeeperCoat : TidalRaiment { public override int Serial => 130; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierWellIrisKeeperBoots : TidalRaiment { public override int Serial => 131; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLanternSaintGuardHelm : TidalRaiment { public override int Serial => 132; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLanternSaintGuardCoat : TidalRaiment { public override int Serial => 133; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLanternSaintGuardBoots : TidalRaiment { public override int Serial => 134; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLanternSaintLookoutHelm : TidalRaiment { public override int Serial => 135; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLanternSaintLookoutCoat : TidalRaiment { public override int Serial => 136; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLanternSaintLookoutBoots : TidalRaiment { public override int Serial => 137; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLanternSaintMageHelm : TidalRaiment { public override int Serial => 138; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLanternSaintMageCoat : TidalRaiment { public override int Serial => 139; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLanternSaintMageBoots : TidalRaiment { public override int Serial => 140; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLanternSaintKeeperHelm : TidalRaiment { public override int Serial => 141; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLanternSaintKeeperCoat : TidalRaiment { public override int Serial => 142; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLanternSaintKeeperBoots : TidalRaiment { public override int Serial => 143; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierChronorayGuardHelm : TidalRaiment { public override int Serial => 144; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierChronorayGuardCoat : TidalRaiment { public override int Serial => 145; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierChronorayGuardBoots : TidalRaiment { public override int Serial => 146; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierChronorayLookoutHelm : TidalRaiment { public override int Serial => 147; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierChronorayLookoutCoat : TidalRaiment { public override int Serial => 148; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierChronorayLookoutBoots : TidalRaiment { public override int Serial => 149; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierChronorayMageHelm : TidalRaiment { public override int Serial => 150; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierChronorayMageCoat : TidalRaiment { public override int Serial => 151; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierChronorayMageBoots : TidalRaiment { public override int Serial => 152; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierChronorayKeeperHelm : TidalRaiment { public override int Serial => 153; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierChronorayKeeperCoat : TidalRaiment { public override int Serial => 154; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierChronorayKeeperBoots : TidalRaiment { public override int Serial => 155; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierFugueGuardHelm : TidalRaiment { public override int Serial => 156; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierFugueGuardCoat : TidalRaiment { public override int Serial => 157; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierFugueGuardBoots : TidalRaiment { public override int Serial => 158; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierFugueLookoutHelm : TidalRaiment { public override int Serial => 159; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierFugueLookoutCoat : TidalRaiment { public override int Serial => 160; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierFugueLookoutBoots : TidalRaiment { public override int Serial => 161; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierFugueMageHelm : TidalRaiment { public override int Serial => 162; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierFugueMageCoat : TidalRaiment { public override int Serial => 163; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierFugueMageBoots : TidalRaiment { public override int Serial => 164; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierFugueKeeperHelm : TidalRaiment { public override int Serial => 165; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierFugueKeeperCoat : TidalRaiment { public override int Serial => 166; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierFugueKeeperBoots : TidalRaiment { public override int Serial => 167; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRubyCourtGuardHelm : TidalRaiment { public override int Serial => 168; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRubyCourtGuardCoat : TidalRaiment { public override int Serial => 169; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRubyCourtGuardBoots : TidalRaiment { public override int Serial => 170; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRubyCourtLookoutHelm : TidalRaiment { public override int Serial => 171; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRubyCourtLookoutCoat : TidalRaiment { public override int Serial => 172; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRubyCourtLookoutBoots : TidalRaiment { public override int Serial => 173; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRubyCourtMageHelm : TidalRaiment { public override int Serial => 174; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRubyCourtMageCoat : TidalRaiment { public override int Serial => 175; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRubyCourtMageBoots : TidalRaiment { public override int Serial => 176; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierRubyCourtKeeperHelm : TidalRaiment { public override int Serial => 177; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierRubyCourtKeeperCoat : TidalRaiment { public override int Serial => 178; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierRubyCourtKeeperBoots : TidalRaiment { public override int Serial => 179; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNoctilucaGuardHelm : TidalRaiment { public override int Serial => 180; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNoctilucaGuardCoat : TidalRaiment { public override int Serial => 181; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNoctilucaGuardBoots : TidalRaiment { public override int Serial => 182; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNoctilucaLookoutHelm : TidalRaiment { public override int Serial => 183; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNoctilucaLookoutCoat : TidalRaiment { public override int Serial => 184; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNoctilucaLookoutBoots : TidalRaiment { public override int Serial => 185; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNoctilucaMageHelm : TidalRaiment { public override int Serial => 186; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNoctilucaMageCoat : TidalRaiment { public override int Serial => 187; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNoctilucaMageBoots : TidalRaiment { public override int Serial => 188; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierNoctilucaKeeperHelm : TidalRaiment { public override int Serial => 189; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierNoctilucaKeeperCoat : TidalRaiment { public override int Serial => 190; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierNoctilucaKeeperBoots : TidalRaiment { public override int Serial => 191; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierMeridianGuardHelm : TidalRaiment { public override int Serial => 192; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierMeridianGuardCoat : TidalRaiment { public override int Serial => 193; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierMeridianGuardBoots : TidalRaiment { public override int Serial => 194; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierMeridianLookoutHelm : TidalRaiment { public override int Serial => 195; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierMeridianLookoutCoat : TidalRaiment { public override int Serial => 196; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierMeridianLookoutBoots : TidalRaiment { public override int Serial => 197; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierMeridianMageHelm : TidalRaiment { public override int Serial => 198; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierMeridianMageCoat : TidalRaiment { public override int Serial => 199; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierMeridianMageBoots : TidalRaiment { public override int Serial => 200; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierMeridianKeeperHelm : TidalRaiment { public override int Serial => 201; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierMeridianKeeperCoat : TidalRaiment { public override int Serial => 202; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierMeridianKeeperBoots : TidalRaiment { public override int Serial => 203; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierOssuaryGuardHelm : TidalRaiment { public override int Serial => 204; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierOssuaryGuardCoat : TidalRaiment { public override int Serial => 205; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierOssuaryGuardBoots : TidalRaiment { public override int Serial => 206; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierOssuaryLookoutHelm : TidalRaiment { public override int Serial => 207; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierOssuaryLookoutCoat : TidalRaiment { public override int Serial => 208; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierOssuaryLookoutBoots : TidalRaiment { public override int Serial => 209; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierOssuaryMageHelm : TidalRaiment { public override int Serial => 210; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierOssuaryMageCoat : TidalRaiment { public override int Serial => 211; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierOssuaryMageBoots : TidalRaiment { public override int Serial => 212; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierOssuaryKeeperHelm : TidalRaiment { public override int Serial => 213; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierOssuaryKeeperCoat : TidalRaiment { public override int Serial => 214; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierOssuaryKeeperBoots : TidalRaiment { public override int Serial => 215; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSyzygyGuardHelm : TidalRaiment { public override int Serial => 216; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSyzygyGuardCoat : TidalRaiment { public override int Serial => 217; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSyzygyGuardBoots : TidalRaiment { public override int Serial => 218; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSyzygyLookoutHelm : TidalRaiment { public override int Serial => 219; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSyzygyLookoutCoat : TidalRaiment { public override int Serial => 220; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSyzygyLookoutBoots : TidalRaiment { public override int Serial => 221; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSyzygyMageHelm : TidalRaiment { public override int Serial => 222; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSyzygyMageCoat : TidalRaiment { public override int Serial => 223; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSyzygyMageBoots : TidalRaiment { public override int Serial => 224; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierSyzygyKeeperHelm : TidalRaiment { public override int Serial => 225; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierSyzygyKeeperCoat : TidalRaiment { public override int Serial => 226; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierSyzygyKeeperBoots : TidalRaiment { public override int Serial => 227; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLastTideGuardHelm : TidalRaiment { public override int Serial => 228; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLastTideGuardCoat : TidalRaiment { public override int Serial => 229; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLastTideGuardBoots : TidalRaiment { public override int Serial => 230; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLastTideLookoutHelm : TidalRaiment { public override int Serial => 231; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLastTideLookoutCoat : TidalRaiment { public override int Serial => 232; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLastTideLookoutBoots : TidalRaiment { public override int Serial => 233; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLastTideMageHelm : TidalRaiment { public override int Serial => 234; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLastTideMageCoat : TidalRaiment { public override int Serial => 235; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLastTideMageBoots : TidalRaiment { public override int Serial => 236; }
[AutoloadEquip(EquipType.Head)]
public sealed class AtelierLastTideKeeperHelm : TidalRaiment { public override int Serial => 237; }
[AutoloadEquip(EquipType.Body)]
public sealed class AtelierLastTideKeeperCoat : TidalRaiment { public override int Serial => 238; }
[AutoloadEquip(EquipType.Legs)]
public sealed class AtelierLastTideKeeperBoots : TidalRaiment { public override int Serial => 239; }
