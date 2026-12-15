using Microsoft.Xna.Framework;

namespace Aftertides;

// A chart pin, not a promise of free ground. The host still runs LayQuays
// at departure. Do not read Main.tile here: multiplayer map users cannot
// assume the sky at the other side of the world has streamed in yet.
public static class RelayLandfall
{
    public static int Shore(int route) => route switch
    {
        1 or 15 => 1, // the lanterns, then the same garden in bloom
        2 => 0,       // a torn sail on Swallowmast
        11 => 2,      // a vigil between the whale's ribs
        12 => 3,      // history retraced under the chart of stars
        _ => -1
    };

    public static bool Destination(int route, out Vector2 standing)
    {
        Point o = IsletPost.Origin(Shore(route));
        standing = default;
        if (o == default) return false;
        // Centre the default 20×42 traveller between the bells. The counter
        // itself is nonsolid. An existing build is never changed or repaired.
        standing = new Vector2(o.X * 16f + 72f, o.Y * 16f + 107f);
        return true;
    }
}
