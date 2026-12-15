using System;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides;

// Do not use a second audio mixer: tML owns fades, pause, volume and slots.
// The three original 160 s performances share a harmonic plan, but Terraria
// may start a new track at its own origin. We do not promise sample locking.
public sealed class DownseaMusic : ModSceneEffect
{
    public override SceneEffectPriority Priority => SceneEffectPriority.BiomeHigh;
    public override float GetWeight(Player player) => .76f;
    public override bool IsSceneEffectActive(Player p)
    {
        if (Main.dedServ || Main.gameMenu || p == null || p.whoAmI!=Main.myPlayer ||
            !p.active || p.dead || p.ghost || Main.invasionType>0 || Crossing.Running || Atlas.Busy() ||
            ModContent.GetInstance<Songbook>().IsSceneEffectActive(p)) return false;
        return p.GetModPlayer<ShelfListener>().Playing>=0;
    }

    internal static string Entry(int layer) => layer switch {
        0 => "Music/InverseRoots", 1 => "Music/InverseSea", 2 => "Music/InverseWhale", _ => null
    };

    public override int Music {
        get {
            if (Main.dedServ || Main.gameMenu || Main.myPlayer>=Main.maxPlayers) return -1;
            string path=Entry(Main.LocalPlayer.GetModPlayer<ShelfListener>().Playing);
            return path==null ? -1 : MusicLoader.GetMusicSlot(Mod,path);
        }
    }
}

// Player-owned hysteresis, never static state across worlds. Scene queries
// can run more than once per game tick. Do not advance the clock there.
public sealed class ShelfListener : ModPlayer
{
    public int Playing { get; private set; } = -1;
    int sample, next=-1, dwell;
    public override void OnEnterWorld() => Rewind();
    public override void UpdateDead() => Rewind();
    public override void PlayerDisconnect() => Rewind();
    void Rewind() { Playing=next=-1; sample=dwell=0; }

    internal void Sample(int band)
    {
        if ((uint)band>2) band=-1;
        if (next!=band) { next=band; dwell=0; }
        // Arrival 12t, a crossing 270t, gaps shorter than 30t keep the current tune.
        if (Playing==band) { dwell=0; return; }
        if (++dwell < (band<0 ? 10 : Playing<0 ? 4 : 90)) return;
        Playing=band;
        dwell=0;
    }

    public override void PostUpdate()
    {
        if (Main.dedServ || Player.whoAmI!=Main.myPlayer || Main.gameMenu || !Player.active || Player.dead || Player.ghost) return;
        if (++sample<3) return;
        sample=0;
        Sample(DeepReef.ZoneAt(Player.Center));
    }
}
