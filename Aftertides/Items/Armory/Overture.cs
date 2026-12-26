using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;

namespace Aftertides;

// Leave all of the authored contact geometry in WakeTrace / WakeSpells intact.
// One effect per cast, plus short world-space impacts on confirmed hits only.
public sealed partial class WakeTrace
{
    EffectInstance overture;
    int lastContact = -10;
    internal static bool IsOverture(int slot) => slot is 26 or 36 or 52 or 66;

    void PlayOverture()
    {
        if (!EffectManager.CanRun) return;
        Vector2 pivot = Slot is 26 or 66 ? Focus : Origin;
        if (overture == null) {
            string key = Slot switch {
                26 => "Escapement", 36 => "CloudGate",
                52 => beat == 2 ? "Cadenza" : "Downbeat",
                _ => "MeridianWake"
            };
            overture = EffectManager.Play("Overture/" + key, pivot,
                EffectRenderLayer.FrontProjectiles, 6, FluxSeed(), Frame - 1);
        }
        // The brass cams always close on world X first. The second
        // conductor stroke is reflected around the player's aim line.
        overture.SetPosition(pivot).SetRotation(Slot == 26 ? 0 : angle);
        if (Slot == 52) overture.SetScale(new Vector3(1, turn, 1));
        float weight = Projectile.owner == Main.myPlayer ? 1 : .74f;
        overture.SetColor(new Color(255,255,255,(int)(255*weight*Opacity)));
    }

    internal bool OvertureContact(Vector2 point, float tilt)
    {
        if (overture?.IsAlive() != true) return false;
        if (Frame - lastContact < 3) return true;
        lastContact = Frame;
        string key = Slot switch {
            26 => "Swarf", 36 => "Tilebreak", 52 => "Aftertone", _ => "Northfall"
        };
        return EffectManager.Play("Overture/" + key, point, EffectRenderLayer.FrontProjectiles,
            9, FluxSeed(Frame)).SetRotation(tilt).IsAlive();
    }
}
