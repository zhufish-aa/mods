using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

internal static class StormStage
{
    internal static bool Presents => !Main.dedServ;
    internal static void Play(string file,Vector2 at,float gain=1)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/"+file) {
            MaxInstances=3, PitchVariance=.023f, Volume=gain
        },at);
    }
    internal static EffectInstance Emit(string key,Vector2 at,EffectRenderLayer layer,int priority,int seed)
    {
        if (!EffectManager.CanRun) return null;
        var effect=EffectManager.Play(key,at,layer,priority,seed);
        if (Glass.Flash<1) effect.SetColor(new Color(198,204,214,196));
        return effect;
    }
    internal static EffectInstance Fx(string key,Vector2 at,float angle=0,float size=1,
        EffectRenderLayer layer=EffectRenderLayer.FrontProjectiles, int mirror=1)
        => Emit(key,at,layer,7,unchecked((int)Main.GameUpdateCount+(int)at.X*29))?
            .SetScale(new Vector3(size*mirror,size,1)).SetRotation(angle);

    internal static void Hit(string key,string sound,Vector2 at,Vector2 direction,float size=1,float force=2,float volume=.84f)
    {
        Fx(key,at,direction.ToRotation(),size);
        Play(sound,at,volume);
        if (force>0 && Glass.Flash>.65f) AbyssalCinema.Punch(at,direction,force,8,960);
    }
    internal static void Hurt(Vector2 at,int number,NPC.HitInfo hit,bool defeated)
    {
        if (Glass.Quiet && !defeated) return;
        float side=hit.HitDirection<0 ? -1 : 1;
        float reach=Atlas.Data[number].Width*.28f;
        bool armour=number is 0 or 3 or 6 or 8;
        var pos=defeated ? at : at-new Vector2(side*reach,0);
        if (defeated) {
            Fx(armour ? "Harbour/Shatter" : "Harbour/Spall",pos,-PI*.5f,1.32f);
            if (Glass.Flash>.65f) AbyssalCinema.Punch(pos,-Vector2.UnitY,3,10,1250);
        } else Fx(armour ? "Harbour/Dent" : "Harbour/Point",pos,side>0?PI:0,hit.Crit?.61f:.37f);
    }
    internal static void Contact(Player p,Player.HurtInfo hit,Vector2 incoming,int number)
    {
        if (hit.Damage<=0 || p.whoAmI!=Main.myPlayer || Main.dedServ) return;
        var d=incoming.SafeNormalize(Vector2.UnitY);
        var pos=p.Center-d*p.Size*.4f;
        Play(number is 0 or 3 or 6 ? "Harbour/Rivet" : "Harbour/Nick",pos,.43f);
        if (!Glass.Quiet) Fx("Harbour/Point",pos,d.ToRotation(),.55f,EffectRenderLayer.FrontPlayers);
    }
}
