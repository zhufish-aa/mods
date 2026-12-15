using System;
using Microsoft.Xna.Framework;
using Terraria;
using static Aftertides.VFXEasing;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    internal static Color ClockGrade(Color original,int stage)
    {
        float eclipse=stage==0?0f:1f;
        float shade=1;
        float dawn=0;
        foreach(var n in Main.ActiveNPCs){
            if(n.ModNPC is not TideLord {Index:19} lord)continue;
            eclipse=lord.MiranePhase==0?0f:1f;
            if(lord.MiraneDying)dawn=EaseInOutQuint((lord.MiraneDeathAge-36)/80f);
            shade=1f-AbyssalCinema.DimCurrent*0.42f;
            break;
        }
        var wash=Vector3.Lerp(new Vector3(.64f,.67f,1),new Vector3(.23f,.26f,.35f),eclipse);
        return new Color(Vector3.Lerp(original.ToVector3()*wash*shade,new Vector3(1,.85f,.76f),dawn*Glass.Flash));
    }
}
