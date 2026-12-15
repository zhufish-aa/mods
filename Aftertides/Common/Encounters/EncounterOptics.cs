using System.ComponentModel;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace Aftertides;

public sealed class EncounterOptics : ModConfig
{
    public override ConfigScope Mode=>ConfigScope.ClientSide;
    [DefaultValue(false)] public bool OpenWaters;

    // Opt-in gates the observation as well as the draw. No game logic, metadata
    // on the server, or changes to another mod's NPC or projectile definitions.
    internal static bool On=>!Main.dedServ&&!Main.gameMenu&&(uint)Main.myPlayer<Main.maxPlayers&&
        ModContent.GetInstance<EncounterOptics>()?.OpenWaters==true;

    internal static bool ClearWater()
    {
        if(!On)return false;
        foreach(NPC n in Main.ActiveNPCs){
            if(n.boss||n.ModNPC is TideLord||
               ((uint)n.type<NPCID.Sets.ShouldBeCountedAsBoss.Length&&NPCID.Sets.ShouldBeCountedAsBoss[n.type]))
                return false;
        }
        return true;
    }
}
