using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Reflection;
using static Aftertides.Wildlife.Species;

namespace Aftertides;

// The index is also the bit in the player's field journal. Append new species.
internal static class Wildlife
{
    internal enum Species { Frog, Scorpion, Owl, Moth, Cap, Hound, Warden, Eel, Skate }
    internal readonly record struct Animal(string Key, int Width, int Height, int Life, int Damage,
        int Defense, int Supply, int Charge, int Strike, int Rest, int Habitat);

    internal static readonly Animal[] Book={
        new(nameof(MossCrown),42,30,3100,76,24,ItemID.SwiftnessPotion,26,55,35,Jungle),
        new(nameof(AmberSting),46,26,3900,89,38,ItemID.MiningPotion,32,21,44,Dunes),
        new(nameof(HoarfrostOwl),36,38,3350,86,26,ItemID.FeatherfallPotion,30,34,48,Ice),
        new(nameof(MirrorMoth),32,28,2650,70,18,ItemID.ShinePotion,23,42,48,Hallow),
        new(nameof(Bellcap),34,34,2950,72,24,ItemID.SpelunkerPotion,33,15,65,Shroom),
        new(nameof(BriarHound),50,32,4100,91,28,ItemID.HunterPotion,24,30,45,Blood),
        new(nameof(KilnWarden),38,42,4500,87,40,ItemID.ObsidianSkinPotion,39,16,70,Temple),
        new(nameof(TideFang),52,26,3550,81,26,ItemID.GillsPotion,28,39,52,Ocean),
        new(nameof(DuskRay),62,32,4400,83,28,0,0,0,0,Ocean)
    };
    internal static int Id(Species k)=>k switch{
        Frog=>ModContent.NPCType<MossCrown>(), Scorpion=>ModContent.NPCType<AmberSting>(),
        Owl=>ModContent.NPCType<HoarfrostOwl>(), Moth=>ModContent.NPCType<MirrorMoth>(),
        Cap=>ModContent.NPCType<Bellcap>(), Hound=>ModContent.NPCType<BriarHound>(),
        Warden=>ModContent.NPCType<KilnWarden>(), Eel=>ModContent.NPCType<TideFang>(),
        Skate=>ModContent.NPCType<DuskRay>(), _=>throw new ArgumentOutOfRangeException(nameof(k))
    };
    internal static bool Refuge(Vector2 point){
        if(!Here)return Othersea.Nearest(point,590)>=0;
        for(int k=1;k<=Bands;k++)
            if(Lit(k)&&Sites[k]!=default&&Vector2.DistanceSquared(point,Centre(k))<420*420)return true;
        return false;
    }
    // Use the prospective spawn, not the nearest map pin. A mine can cross
    // several habitats without the player ever reaching a seed.
    internal static void Populate(IDictionary<int,float> pool,NPCSpawnInfo info){
        if(!Othersea.Active)return;
        pool.Clear();
        int x=info.SpawnTileX,y=info.SpawnTileY;
        if(!WorldGen.InWorld(x,y,5)||info.PlayerSafe||info.PlayerInTown||Atlas.Busy())return;
        var foot=new Vector2(x*16+8,y*16);
        if(Refuge(info.Player.Center)||Refuge(foot))return;
        void Add(Species k,float weight){
            var def=Book[(int)k];
            // Skip large bodies when the chosen ledge has too little headroom.
            Vector2 corner=foot-new Vector2(def.Width*.5f,def.Height);
            if(k!=Skate&&Collision.SolidCollision(corner,def.Width,def.Height))return;
            int type=Id(k);
            // Encourage mixed encounters locally, even with only three slots.
            foreach(var npc in Main.ActiveNPCs)
                if(npc.type==type&&Vector2.DistanceSquared(npc.Center,foot)<1400*1400)weight*=.2f;
            pool[type]=weight;
        }
        if(!Here){
            Add(Skate,4);
            if(y<480){Add(Moth,4);Add(Owl,3);}
            else if(y>920){Add(Eel,5);Add(Warden,3);}
            else {Add(Scorpion,3);Add(Eel,4);}
            return;
        }
        var at=foot-new Vector2(0,20);
        int region=OtherseaArt.RegionAt(at);
        bool cave=OtherseaArt.Interior(OtherseaArt.SceneAt(region,at.ToTileCoordinates()));
        switch(region){
            case Forest: Add(Frog,4);if(cave)Add(Cap,6);else Add(Moth,5);break;
            case Jungle: Add(Frog,7);if(cave)Add(Cap,5);else Add(Moth,3);break;
            case Dunes: Add(Scorpion,8);if(cave)Add(Warden,4);else Add(Hound,2);break;
            case Ice: Add(Owl,7);if(cave)Add(Cap,3);else Add(Hound,3);break;
            case Ocean: Add(Eel,7);Add(Scorpion,3);if(!cave)Add(Skate,2);break;
            case Rock: Add(Cap,4);Add(Scorpion,3);Add(Warden,2);break;
            case Shroom: Add(Cap,8);Add(Moth,4);break;
            case Ember: Add(Warden,5);Add(Scorpion,3);Add(Hound,3);break;
            case Hallow: Add(Moth,7);if(cave)Add(Warden,4);else Add(Owl,3);break;
            case Rot: Add(Hound,7);Add(cave?Cap:Moth,3);break;
            case Blood: Add(Hound,7);Add(cave?Eel:Scorpion,3);break;
            case Fort: Add(Warden,7);Add(Hound,4);break;
            case Reflection.Cloud: Add(Owl,5);Add(Moth,4);Add(Eel,2);break;
            case Wood: Add(cave?Warden:Moth,5);Add(cave?Cap:Frog,3);break;
            case Temple: Add(Warden,7);Add(Frog,3);break;
        }
    }
}
