using Aftertides.Effects;
using Microsoft.Xna.Framework;

namespace Aftertides;

public sealed partial class Echo
{
    EffectInstance pipe;
    bool pipeLive;
    int lastPipeAge;

    // Use exactly the origin, angle and clock of Echo.Colliding and CanDamage.
    // The jets for both difficulty settings are stopped by the projectile,
    // including on boss despawn. A late join or a corrected age seeks the model.
    void SyncPipe()
    {
        if (!EffectManager.CanRun) return;
        bool live = !Quiet;
        if (pipe == null || pipeLive != live || Age != lastPipeAge + 1) {
            pipe?.Stop();
            pipeLive = live;
            string key = live ? "ReedJet" : "ReedBreath";
            pipe = EffectManager.Play("Overture/" + key, Projectile.Center,
                EffectRenderLayer.FrontProjectiles, live ? 4 : 2,
                (Projectile.identity * 157 + 607) & int.MaxValue, live ? Age - Clock : Age - 1);
        }
        lastPipeAge = Age;
        pipe.SetPosition(Projectile.Center).SetRotation(Bearing());
    }

    public override void OnKill(int timeLeft) => pipe?.Stop();
}
