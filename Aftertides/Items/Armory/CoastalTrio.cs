using Microsoft.Xna.Framework;
using Terraria;

namespace Aftertides;

public sealed partial class WakeTrace
{
    float Veil=>Opacity*(Projectile.owner==Main.myPlayer?1:.68f)*(Glass.Quiet?.78f:1);
    public override bool PreDraw(ref Color lightColor)
    {
        if(Slot==10&&crestDrawn)return false;
        if(Slot is 10 or 13){
            if(Frame<1)return false;
            if(Slot==10)DrawGale(reprise,Veil);
            else DrawGlaze(Frame<=FlightTicks,Veil);
            return false;
        }
        return base.PreDraw(ref lightColor);
    }
}
