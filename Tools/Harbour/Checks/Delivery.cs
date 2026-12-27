// Two active server-side players, using the real Mod.HandlePacket entry
// point. Covers independent request clocks, stale choices and receipts.
// This is intentionally separate from a live two-client transport test.
using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    static void ParcelRequest(int sender, int who, int lot, int length=6,string action="Gift")
    {
        using var stream=new MemoryStream();
        using var w=new BinaryWriter(stream);
        w.Write((byte)156);w.Write(Convert.ToByte(Key("Dispatch",action)));
        w.Write((short)who);w.Write((short)lot);
        stream.SetLength(length);
        stream.Position=0;
        using var r=new BinaryReader(stream);
        Sys.Mod.HandlePacket(r,sender);
    }
    static void Deliveries(NPC mail)
    {
        const int guest=1;
        Player old=T.player[guest];
        int before=Loot<LetterPistol>();
        int price=(int)Invoke("Price",2);
        try {
            var p=T.player[guest]=new Player {whoAmI=guest,active=true,dead=false,ghost=false,
                name="Starboard",statLife=200,statLifeMax2=200};
            p.Center=mail.Center;
            p.inventory[50]=new Item(ItemID.GoldCoin,price*2);
            int id=mail.whoAmI;
            // Truncated or oversized packets and invalid senders cannot
            // consume the genuine request or charge either inventory.
            ParcelRequest(guest,id,2,5);
            ParcelRequest(guest,id,2,7);
            ParcelRequest(T.maxPlayers,id,2);
            ParcelRequest(-1,id,2);
            ParcelRequest(sailor.whoAmI,id,2);
            Check(before==Loot<LetterPistol>() && p.inventory[50].stack==price*2,"receipt and packet framing");
            ParcelRequest(guest,id,2);
            ParcelRequest(guest,id,2);
            Check(before+1==Loot<LetterPistol>() && p.inventory[50].stack==price,"distinct visitor payment");
            RoundTrip();
            ParcelRequest(guest,id,2);
            ParcelRequest(sailor.whoAmI,id,2);
            Check(before+1==Loot<LetterPistol>() && p.inventory[50].stack==price && sailor.inventory[50].stack==7,
                "saved mail receipts or duplicate charge");
            // Reusing a player slot is not reusing that person's order.
            p.name="Crosswind";
            RoundTrip();
            ParcelRequest(guest,id,0);
            ParcelRequest(guest,id,2);
            Check(p.inventory[50].stack==price && Loot<LetterPistol>()==before+1,"stale lot and request delay");
            RoundTrip();
            p.inventory[50].stack=price-1;
            ParcelRequest(guest,id,2);
            Check(p.inventory[50].stack==price-1 && Loot<LetterPistol>()==before+1,"insufficient fare");
            RoundTrip();
            p.inventory[50].stack=price;
            ParcelRequest(guest,id,2);
            Check(p.inventory[50].IsAir && Loot<LetterPistol>()==before+2,"retry after returning with fare");
            Log("Two inventories and receipt reload, stale lot, slot reuse, unaffordable order and retry passed.");
        } finally {
            T.player[guest]=old;
        }
    }
}
