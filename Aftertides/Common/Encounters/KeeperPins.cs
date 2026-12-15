// Generated from the exact same deformations as the keeper cels by Warden.mjs.
// Coordinates face forward for either direction; avoid integer frame lag.
using Microsoft.Xna.Framework;

namespace Aftertides;

internal readonly record struct KeeperPins(Vector2 First,Vector2 Second,Vector2 Lure)
{
    internal static KeeperPins At(int kind,int cell)=>Table[(kind<<4)|cell];
    static readonly KeeperPins[] Table={
        new(new(20,-4),new(-18,-2),new(0,0)), // Briner rest
        new(new(20,-2),new(-16,-3),new(0,0)),
        new(new(18,-3),new(-15,-1),new(0,0)),
        new(new(19,-5),new(-17,0),new(0,0)),
        new(new(14,9),new(-2,9),new(0,0)), // Briner wind
        new(new(14,9),new(-2,9),new(0,0)),
        new(new(13,9),new(-2,9),new(0,0)),
        new(new(13,8),new(-2,9),new(0,0)),
        new(new(23,-7),new(-22,-4),new(0,0)), // Briner strike
        new(new(23,-4),new(-20,-6),new(0,0)),
        new(new(21,-6),new(-19,-3),new(0,0)),
        new(new(21,-8),new(-21,-2),new(0,0)),
        new(new(16,7),new(-6,8),new(0,0)), // Briner recoil
        new(new(16,8),new(-6,8),new(0,0)),
        new(new(15,8),new(-6,8),new(0,0)),
        new(new(15,6),new(-6,8),new(0,0)),
        new(new(20,-13),new(-20,-13),new(0,0)), // WingLamp rest
        new(new(20,-11),new(-20,-11),new(0,0)),
        new(new(18,-13),new(-18,-13),new(0,0)),
        new(new(18,-15),new(-18,-16),new(0,0)),
        new(new(10,-14),new(-10,-14),new(0,0)), // WingLamp wind
        new(new(10,-13),new(-9,-13),new(0,0)),
        new(new(8,-13),new(-8,-14),new(0,0)),
        new(new(9,-14),new(-8,-15),new(0,0)),
        new(new(19,4),new(-18,4),new(0,0)), // WingLamp strike
        new(new(19,6),new(-18,6),new(0,0)),
        new(new(18,5),new(-17,4),new(0,0)),
        new(new(18,3),new(-17,2),new(0,0)),
        new(new(13,12),new(-13,10),new(0,0)), // WingLamp recoil
        new(new(13,14),new(-12,12),new(0,0)),
        new(new(12,13),new(-11,11),new(0,0)),
        new(new(12,11),new(-12,9),new(0,0)),
        new(new(6,-16),new(-5,-16),new(0,0)), // GlassBell rest
        new(new(6,-15),new(-6,-15),new(0,0)),
        new(new(6,-15),new(-5,-15),new(0,0)),
        new(new(5,-15),new(-5,-15),new(0,0)),
        new(new(7,-14),new(-5,-13),new(0,0)), // GlassBell wind
        new(new(7,-14),new(-5,-12),new(0,0)),
        new(new(7,-13),new(-5,-12),new(0,0)),
        new(new(6,-13),new(-5,-12),new(0,0)),
        new(new(3,-11),new(-3,-12),new(0,0)), // GlassBell strike
        new(new(3,-12),new(-3,-13),new(0,0)),
        new(new(3,-12),new(-3,-13),new(0,0)),
        new(new(3,-11),new(-4,-13),new(0,0)),
        new(new(15,-10),new(5,-11),new(0,0)), // GlassBell recoil
        new(new(15,-10),new(6,-11),new(0,0)),
        new(new(15,-9),new(5,-10),new(0,0)),
        new(new(14,-9),new(5,-11),new(0,0)),
        new(new(-1,-13),new(-8,-7),new(19,-8)), // BlackAngler rest
        new(new(0,-12),new(-8,-7),new(21,-10)),
        new(new(-1,-11),new(-8,-6),new(19,-11)),
        new(new(-2,-12),new(-8,-7),new(18,-10)),
        new(new(3,-13),new(-7,-8),new(15,-7)), // BlackAngler wind
        new(new(4,-13),new(-7,-8),new(16,-8)),
        new(new(3,-12),new(-7,-8),new(15,-9)),
        new(new(3,-13),new(-7,-8),new(14,-8)),
        new(new(0,-10),new(-6,-6),new(22,-7)), // BlackAngler strike
        new(new(1,-9),new(-6,-5),new(23,-8)),
        new(new(0,-8),new(-6,-5),new(22,-10)),
        new(new(-1,-9),new(-7,-5),new(20,-8)),
        new(new(0,-14),new(-7,-8),new(19,8)), // BlackAngler recoil
        new(new(1,-13),new(-7,-8),new(20,8)),
        new(new(0,-12),new(-7,-7),new(18,5)),
        new(new(-1,-13),new(-8,-8),new(17,6)),
    };
}
