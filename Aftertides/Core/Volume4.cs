// Generated from bilingual content ledger.
using Terraria.ModLoader;
namespace Aftertides;

[AutoloadBossHead]
public sealed class Noctiluca: TideLord { public override int Index=>15; protected override void Dance(){} }
public sealed class SeedStar: Gift { public override int Index=>15; }
public sealed class NightNectar: Token { public override int Index=>15; }
public sealed class NoctilucaCache: UndertowCache { public override int Index=>15; }
public sealed class NoctilucaShell: Souvenir { public override int Index=>15; }
public sealed class NoctilucaCall: Kindred { public override int Index=>15; }
public sealed class NoctilucaCarillon: Carillon { public override int Index=>15; }

[AutoloadBossHead]
public sealed class Meridian: TideLord { public override int Index=>16; protected override void Dance(){} }
public sealed class NorthStar: Gift { public override int Index=>16; }
public sealed class Compass: Token { public override int Index=>16; }
public sealed class MeridianCache: UndertowCache { public override int Index=>16; }
public sealed class MeridianShell: Souvenir { public override int Index=>16; }
public sealed class MeridianCall: Kindred { public override int Index=>16; }
public sealed class MeridianCarillon: Carillon { public override int Index=>16; }

[AutoloadBossHead]
public sealed class Ossuary: TideLord { public override int Index=>17; protected override void Dance(){} }
public sealed class Beacon: Gift { public override int Index=>17; }
public sealed class BeaconLens: Token { public override int Index=>17; }
public sealed class OssuaryCache: UndertowCache { public override int Index=>17; }
public sealed class OssuaryShell: Souvenir { public override int Index=>17; }
public sealed class OssuaryCall: Kindred { public override int Index=>17; }
public sealed class OssuaryCarillon: Carillon { public override int Index=>17; }

[AutoloadBossHead]
public sealed class Syzygy: TideLord { public override int Index=>18; protected override void Dance(){} }
public sealed class TwinTide: Gift { public override int Index=>18; }
public sealed class TwinCoin: Token { public override int Index=>18; }
public sealed class SyzygyCache: UndertowCache { public override int Index=>18; }
public sealed class SyzygyShell: Souvenir { public override int Index=>18; }
public sealed class SyzygyCall: Kindred { public override int Index=>18; }
public sealed class SyzygyCarillon: Carillon { public override int Index=>18; }

[AutoloadBossHead]
public sealed class LastTide: TideLord { public override int Index=>19; protected override void Dance(){} }
public sealed class TidalSoul: Gift { public override int Index=>19; }
public sealed class LastPearl: Token { public override int Index=>19; }
public sealed class LastTideCache: UndertowCache {
    public override int Index=>19;
    int sunbeam;
    internal int DawnAge=>sunbeam>0?90-sunbeam:-1;
    public override void NetSend(System.IO.BinaryWriter writer)=>writer.Write((byte)sunbeam);
    public override void NetReceive(System.IO.BinaryReader reader){
        byte phase=reader.ReadByte();
        if(Terraria.Main.netMode==Terraria.ID.NetmodeID.MultiplayerClient&&phase<=90)sunbeam=phase;
    }
    public override void OnSpawn(Terraria.DataStructures.IEntitySource source){
        if(source is Terraria.DataStructures.EntitySource_Parent {Entity:Terraria.NPC {ModNPC:LastTide}})
            sunbeam=90;
    }
    public override void Update(ref float gravity,ref float maxFallSpeed){
        if(sunbeam<=0)return;
        gravity=0;
        Item.velocity=Item.velocity*.52f;
        Item.velocity.Y=.072f*System.MathF.Cos(sunbeam*.094f);
        sunbeam--;
    }
}
public sealed class LastTideShell: Souvenir { public override int Index=>19; }
public sealed class LastTideCall: Kindred { public override int Index=>19; }
public sealed class LastTideCarillon: Carillon { public override int Index=>19; }
