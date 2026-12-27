using Microsoft.Xna.Framework;
using Terraria;
namespace Aftertides;

// A real, damageable NPC on the flight path. This intentionally has no
// contact damage. The boss paints and sweeps the copper shell, including
// when the lamp changes owner between NPC.Update and Projectile.Update.
public sealed class ProcessionFlame : StormEscort
{
    public override string Texture=>"Aftertides/Assets/Stormtide/LanternSaint";
    protected override void Setup()
    {
        NPC.width=38;NPC.height=40;
        NPC.lifeMax=1;NPC.defense=0;
        NPC.trapImmune=true;
    }
    public override void ApplyDifficultyAndPlayerScaling(int n,float balance,float bossAdjustment)
        =>NPC.lifeMax=1;
    protected override void Act(TideLord lord)
    {
        if(lord.Storm is not AshBearer saint || !saint.FlyingLamp || saint.Count!=Port) {
            Expose(false);
            NPC.velocity=Vector2.Zero;
            if(Host)Dismiss();
            return;
        }
        NPC.velocity=saint.Lantern-Here;
        Expose(true);
    }
    protected override bool Deflect(TideLord lord)
    {
        if(lord.Storm is not AshBearer saint || !saint.FlyingLamp || saint.Count!=Port)return false;
        NPC.life=1;
        Expose(false);
        NPC.velocity=Vector2.Zero;
        saint.Answer(saint.Lantern);
        NPC.netUpdate=Host;
        return true;
    }
    private protected override void Paint(StormPen pen,TideLord lord) { }
}
