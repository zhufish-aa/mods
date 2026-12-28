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
    internal enum Species {
        Frog, Scorpion, Owl, Moth, Cap, Hound, Warden, Eel, Skate,
        Boar, Mantis, Roller, Lynx, Crab, Mole, Jelly, Drake, Hart,
        Lamprey, Weaver, Bowman, Kite, Marten, Prowler, Gunner, Squid, Koi
    }
    // Non-positive habitat IDs refer to the three regions in the logbook.
    internal const int Harbour=0, Deep=-1, Sky=-2;
    internal static bool Airborne(Species kind)=>kind is Owl or Moth or Warden or Eel or Skate
        or Jelly or Lamprey or Kite or Squid or Koi;
    internal static bool Scout(Species kind)=>kind is Mole or Marten or Koi;
    internal static int Reagent(Species kind)=>Scout(kind)?0:
        kind is Eel or Skate or Crab or Jelly or Gunner or Squid
            ?ModContent.ItemType<PhosphorSac>():ModContent.ItemType<MirrorDust>();
    internal static string Habitat(int site)=>site>0?Land(site):Othersea.RegionName(-site);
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
        new(nameof(DuskRay),62,32,4400,83,28,0,0,0,0,Ocean),
        new(nameof(HazelBoar),54,36,4400,92,29,ItemID.IronskinPotion,32,35,55,Forest),
        new(nameof(OrchidBlade),40,46,3450,95,24,ItemID.HunterPotion,28,13,46,Jungle),
        new(nameof(DuneRoller),44,34,4150,86,36,ItemID.MiningPotion,31,38,53,Dunes),
        new(nameof(SnowLynx),50,32,3200,88,26,ItemID.WarmthPotion,26,36,42,Ice),
        new(nameof(ReefPorter),44,34,4100,76,44,ItemID.FlipperPotion,34,22,56,Ocean),
        new(nameof(GeodeMole),36,30,1300,0,12,0,26,44,58,Rock),
        new(nameof(MycelBell),30,40,2850,72,20,ItemID.ShinePotion,31,27,44,Shroom),
        new(nameof(CoalDrake),54,34,4900,96,35,ItemID.ObsidianSkinPotion,33,28,56,Ember),
        new(nameof(PrismHart),46,40,3800,85,30,ItemID.SwiftnessPotion,28,34,42,Hallow),
        new(nameof(GloomLamprey),44,28,3100,81,23,ItemID.HunterPotion,24,32,48,Rot),
        new(nameof(VeinSpinner),46,32,3600,82,27,ItemID.RegenerationPotion,30,22,52,Blood),
        new(nameof(VaultBow),34,50,4250,94,33,ItemID.ArcheryPotion,36,22,55,Fort),
        new(nameof(StormFalcon),40,30,3600,89,26,ItemID.FeatherfallPotion,25,31,45,Reflection.Cloud),
        new(nameof(KeyMarten),36,26,1200,0,12,0,22,42,52,Wood),
        new(nameof(SunProwler),54,36,4950,97,39,ItemID.EndurancePotion,32,32,57,Temple),
        new(nameof(DeckGunner),38,46,4200,87,30,ItemID.WaterWalkingPotion,36,23,55,Harbour),
        new(nameof(TrenchSquid),34,44,3700,80,24,ItemID.GillsPotion,30,25,56,Deep),
        new(nameof(PostKoi),44,28,1350,0,12,0,24,38,55,Sky),
    };
    internal static int Id(Species k)=>k switch{
        Frog=>ModContent.NPCType<MossCrown>(), Scorpion=>ModContent.NPCType<AmberSting>(),
        Owl=>ModContent.NPCType<HoarfrostOwl>(), Moth=>ModContent.NPCType<MirrorMoth>(),
        Cap=>ModContent.NPCType<Bellcap>(), Hound=>ModContent.NPCType<BriarHound>(),
        Warden=>ModContent.NPCType<KilnWarden>(), Eel=>ModContent.NPCType<TideFang>(),
        Skate=>ModContent.NPCType<DuskRay>(),
        Boar=>ModContent.NPCType<HazelBoar>(),
        Mantis=>ModContent.NPCType<OrchidBlade>(),
        Roller=>ModContent.NPCType<DuneRoller>(),
        Lynx=>ModContent.NPCType<SnowLynx>(),
        Crab=>ModContent.NPCType<ReefPorter>(),
        Mole=>ModContent.NPCType<GeodeMole>(),
        Jelly=>ModContent.NPCType<MycelBell>(),
        Drake=>ModContent.NPCType<CoalDrake>(),
        Hart=>ModContent.NPCType<PrismHart>(),
        Lamprey=>ModContent.NPCType<GloomLamprey>(),
        Weaver=>ModContent.NPCType<VeinSpinner>(),
        Bowman=>ModContent.NPCType<VaultBow>(),
        Kite=>ModContent.NPCType<StormFalcon>(),
        Marten=>ModContent.NPCType<KeyMarten>(),
        Prowler=>ModContent.NPCType<SunProwler>(),
        Gunner=>ModContent.NPCType<DeckGunner>(),
        Squid=>ModContent.NPCType<TrenchSquid>(),
        Koi=>ModContent.NPCType<PostKoi>(),
        _=>throw new ArgumentOutOfRangeException(nameof(k))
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
        if(Moonfall.Running||Whalesong.Active)return;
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
                if(npc.type==type&&Vector2.DistanceSquared(npc.Center,foot)<1400*1400){
                    if(Scout(k))return;
                    weight*=.2f;
                }
            pool[type]=weight;
        }
        if(!Here){
            Add(Skate,4);
            if(y<480){Add(Koi,7);Add(Kite,4);Add(Owl,2);}
            else if(y>920){Add(Squid,8);Add(Eel,5);Add(Jelly,2);}
            else {Add(Gunner,7);Add(Crab,4);Add(Eel,2);}
            return;
        }
        var at=foot-new Vector2(0,20);
        int region=OtherseaArt.RegionAt(at);
        bool cave=OtherseaArt.Interior(OtherseaArt.SceneAt(region,at.ToTileCoordinates()));
        // Local specialists stay available underground too. Some native sites
        // (notably a ruined homestead) may have no outdoor surface at all.
        Add(Native(region),7);
        if(cave&&region is Forest or Dunes or Ice or Wood or Jungle)Add(Mole,3);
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
    internal static Species Native(int region)=>region switch{
        Forest=>Boar, Jungle=>Mantis, Dunes=>Roller, Ice=>Lynx, Ocean=>Crab,
        Rock=>Mole, Shroom=>Jelly, Ember=>Drake, Hallow=>Hart, Rot=>Lamprey,
        Blood=>Weaver, Fort=>Bowman, Reflection.Cloud=>Kite, Wood=>Marten, Temple=>Prowler,
        _=>throw new ArgumentOutOfRangeException(nameof(region))
    };
}
