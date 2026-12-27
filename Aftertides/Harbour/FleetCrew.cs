using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.HarbourWorld;
using static Terraria.ModLoader.ModContent;
using static System.MathF;

namespace Aftertides;

internal enum Crew : byte { Box, Lamp, Tea, Fish, Kite, Brass, Boat, Cutlass, Cannon, Bearer }

public abstract class FleetFoe : ModNPC
{
    internal abstract Crew Kind { get; }
    internal Watch Side => Kind < Crew.Fish ? Watch.Fog : Kind <= Crew.Boat ? Watch.Rain : Watch.Lights;
    bool Walking => Kind is Crew.Box or Crew.Tea;
    bool Marksman => Kind is Crew.Brass or Crew.Boat or Crew.Cannon or Crew.Bearer;
    int Windup => Kind switch { Crew.Boat => 48, Crew.Cannon => 38, Crew.Cutlass => 26, Crew.Fish => 22, _ => 32 };
    int Lunge => Kind switch { Crew.Lamp or Crew.Kite => 31, Crew.Fish => 23, Crew.Cutlass => 16, Crew.Bearer => 45, _ => 12 };
    int Stage => (int)NPC.ai[0];
    int Age => (int)NPC.ai[1];
    Vector2 Aim { get => new(NPC.ai[2],NPC.ai[3]); set { NPC.ai[2]=value.X; NPC.ai[3]=value.Y; } }
    internal static int TypeOf(Crew c) => c switch {
        Crew.Box => NPCType<CargoHermit>(), Crew.Lamp => NPCType<LanternMedusa>(),
        Crew.Tea => NPCType<ShardDoll>(), Crew.Fish => NPCType<Kitefish>(), Crew.Kite => NPCType<SailVulture>(),
        Crew.Brass => NPCType<BrassMariner>(), Crew.Boat => NPCType<FloatBattery>(),
        Crew.Cutlass => NPCType<WakeSailor>(), Crew.Cannon => NPCType<WakeGunner>(), _ => NPCType<NightBearer>()
    };

    public override string Texture => "Aftertides/Assets/Harbour/" + Name;
    public override void SetStaticDefaults() => Main.npcFrameCount[Type] = 6;
    public override void SetDefaults()
    {
        (NPC.width,NPC.height,NPC.lifeMax,NPC.damage,NPC.defense) = Kind switch {
            Crew.Box => (40,31,104,19,9), Crew.Lamp => (31,34,64,22,3), Crew.Tea => (28,38,85,25,7),
            Crew.Fish => (38,23,185,44,15), Crew.Kite => (44,34,285,54,19), Crew.Brass => (30,40,354,46,26),
            Crew.Boat => (58,49,498,56,28), Crew.Cutlass => (32,45,550,73,30),
            Crew.Cannon => (38,49,660,71,33), _ => (34,49,722,62,37)
        };
        NPC.noGravity = NPC.noTileCollide = !Walking;
        NPC.lavaImmune = true;
        NPC.aiStyle = -1;
        NPC.value = Item.buyPrice(silver: Side == Watch.Fog ? 3 : Side == Watch.Rain ? 7 : 14);
        NPC.knockBackResist = Kind == Crew.Boat ? .16f : .45f;
        NPC.HitSound = Kind is Crew.Tea or Crew.Brass or Crew.Boat ? SoundID.NPCHit4 : SoundID.NPCHit1;
        NPC.DeathSound = Side == Watch.Lights ? SoundID.NPCDeath6 : SoundID.NPCDeath1;
    }

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary."+Name));
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        if (Side == Watch.Fog) {
            loot.Add(ItemDropRule.Common(ItemType<BrineShell>(),1,1,2));
            if (Kind == Crew.Box) loot.Add(ItemDropRule.Common(ItemType<InletCrate>(),5));
        } else if (Side == Watch.Rain) {
            loot.Add(ItemDropRule.Common(ItemType<HangingDew>(),1,1,2));
            loot.Add(ItemDropRule.Common(ItemType<SonorousCopper>(),3,1,3));
        } else {
            loot.Add(ItemDropRule.Common(ItemType<GhostTimber>(),1,1,3));
            loot.Add(ItemDropRule.Common(Soundings.Spool(1),5));
        }
    }
    public override void OnKill()
    {
        if (!Authority || Side != Season || NPC.SpawnedFromStatue) return;
        if (Side == Watch.Lights && Main.rand.NextBool(2)) {
            int known = Fisheries.Mark(1);
            if (known >= 0) Item.NewItem(NPC.GetSource_Loot(),NPC.Hitbox,Heritage.Seal(known),Main.rand.Next(1,3));
        }
        int value = Kind switch { Crew.Box => 3, Crew.Boat => 5, Crew.Bearer => 4, _ => 2 };
        if (Side == Watch.Rain && InSky(NPC.Center)) {
            value += 2;
            Item.NewItem(NPC.GetSource_Loot(),NPC.Hitbox,ItemType<HangingDew>());
        }
        Score(Side,value);
    }

    public override bool CanHitPlayer(Player p, ref int slot) => Season == Side && !Paused && OnDeck(p) &&
        Stage == 2 && !Marksman && Collision.CanHitLine(NPC.Center,1,1,p.Center,1,1);

    void Begin(int next)
    {
        NPC.ai[0] = next;
        NPC.ai[1] = 0;
        if (Authority) NPC.netUpdate = true;
    }
    void Glide(Vector2 destination,float speed)
    {
        Vector2 v = destination - NPC.Center;
        NPC.velocity = Vector2.Lerp(NPC.velocity,v.SafeNormalize(Vector2.Zero)*Min(speed,v.Length()*.082f),.11f);
    }
    bool Position(Player p, Vector2 d)
    {
        var n = NPC;
        float range = d.Length(), t = .065f*Age + n.whoAmI*2.4f;
        if (Abs(d.X) > 3) n.direction = n.spriteDirection = Math.Sign(d.X);
        if (Walking) {
            n.velocity.X = MathHelper.Lerp(n.velocity.X,n.direction*(Kind == Crew.Box ? 1.65f : 2.45f),.14f);
            if (n.collideY && (n.collideX || d.Y < -46 && Abs(d.X) < 160)) n.velocity.Y = -6f;
            return range < (Kind == Crew.Box ? 105 : 150) && Abs(d.Y) < 70;
        }
        switch (Kind) {
            case Crew.Fish:
                Glide(p.Center + new Vector2(-202*n.direction,48*Sin(t)),6.6f);
                return range < 315 && Abs(d.Y) < 90;
            case Crew.Kite:
            case Crew.Lamp:
                Glide(p.Center + new Vector2((Kind == Crew.Kite ? 140 : 40)*Sin(t*.5f),Kind == Crew.Kite ? -235 : -142),
                    Kind == Crew.Kite ? 7 : 3.6f);
                return d.Y > 75 && range < (Kind == Crew.Kite ? 340 : 215);
            case Crew.Cutlass:
                Glide(p.Center+new Vector2(-80*n.direction,-12+18*Sin(t)),5.6f);
                return range < 175;
            case Crew.Bearer:
                Glide(p.Center+new Vector2(-165*n.direction,-190+35*Sin(t)),4.5f);
                return range < 365;
            default:
                float h = Kind == Crew.Boat ? -215 : Kind == Crew.Brass ? -110 : -56;
                Glide(p.Center+new Vector2(-325*n.direction,h+42*Sin(t)),Kind == Crew.Boat ? 3.9f : 5.4f);
                return range < 490;
        }
    }

    // Measure the loaded and extended sockets separately. In particular
    // the harpoon advances nine pixels when the marine releases the stock.
    Vector2 Socket(bool raised)
    {
        Vector2 offset=Kind switch {
            Crew.Boat => raised ? new(19,28) : new(15,29),
            Crew.Bearer => raised ? new(19,-7) : new(21,-12),
            Crew.Brass => raised ? new(26,4) : new(35,2),
            Crew.Cannon => raised ? new(23,-8) : new(26,-5),
            Crew.Cutlass => new(20,0),
            _ => Vector2.Zero
        };
        return NPC.Center+new Vector2(NPC.direction*offset.X,offset.Y).RotatedBy(NPC.rotation);
    }
    Vector2 Muzzle => Socket(false);

    public override void OnHitPlayer(Player target, Player.HurtInfo hit)
    {
        if (Stage!=2 || Marksman) return;
        // A ground unit sheds a few chips. A smaller, softer impulse for
        // the fast air units keeps overlapping waves easy to read.
        (string cue,string sound,float size)=Kind switch {
            Crew.Tea => ("Shatter","Shiver",.54f),
            Crew.Cutlass => ("Point","Nick",.69f),
            Crew.Box => ("Dent","Rivet",.58f),
            _ => ("Fang","Bite",.55f)
        };
        Foredeck.Contact(NPC,target,hit,Aim,cue,sound,size,.29f);
    }

    void Strike()
    {
        if (Marksman) {
            if (Kind != Crew.Bearer) {
                var shot = Kind == Crew.Brass ? Ammo.Spear : Ammo.Shell;
                float speed = Kind == Crew.Brass ? 11.5f : 8.5f;
                HarbourShot.Fire(NPC,Muzzle,Aim*speed,shot);
                NPC.velocity = -Aim*3.2f;
            }
        } else {
            float speed = Kind switch {
                Crew.Box => 6.6f, Crew.Tea => 8, Crew.Lamp => 8.4f, Crew.Fish => 14,
                Crew.Kite => 12.5f, _ => 13
            };
            if (Kind==Crew.Cutlass) DeckSound.Play("Dart",NPC.Center,.34f);
            if (Walking) NPC.velocity = new Vector2(Aim.X*speed,Kind == Crew.Box ? -1.2f : -3.6f);
            else NPC.velocity = Aim * speed;
        }
    }

    int recoil, away;
    public override void HitEffect(NPC.HitInfo hit)
    {
        if (Main.dedServ || hit.Damage <= 0) return;
        recoil = 4;
        away = Math.Sign(hit.HitDirection);
    }

    public override void AI()
    {
        if (recoil > 0) recoil--;
        var n = NPC;
        if (Season != Side || Paused || Othersea.Active) { Dismiss(n); return; }
        if ((!n.HasValidTarget || !OnDeck(Main.player[n.target]) || Stage == 0 && Age%40==0) &&
            !Target(n,true)) { Dismiss(n); return; }
        Player p = Main.player[n.target];
        Vector2 d = p.Center - n.Center;
        if (d.LengthSquared() > 1680*1680) { Dismiss(n); return; }
        if (Kind == Crew.Bearer || Kind == Crew.Lamp) Lighting.AddLight(n.Center,.57f,.39f,.12f);
        n.ai[1]++;
        switch (Stage) {
            case 0:
                if (Position(p,d) && Age > 24 && Collision.CanHitLine(n.Center,1,1,p.Center,1,1)) {
                    Aim = (p.Center - (Marksman ? Muzzle : n.Center) + p.velocity*(Marksman ? 9 : 3))
                        .SafeNormalize(new Vector2(n.direction,0));
                    Begin(1);
                } else if (Age > 680) Dismiss(n);
                break;
            case 1:
                n.velocity.X *= .81f;
                if (!Walking) n.velocity.Y *= .81f;
                if (Age >= Windup) { Strike(); Begin(2); }
                break;
            case 2:
                if (Kind == Crew.Bearer && Age is 1 or 16 or 31)
                    HarbourShot.Fire(n,Muzzle,Aim.RotatedBy((Age-16)*.012)*6.8f,Ammo.Flame);
                if (Marksman) n.velocity *= .91f;
                if (Age >= Lunge || Walking && n.collideX) Begin(3);
                break;
            default:
                n.velocity.X *= .85f;
                if (!Walking) n.velocity.Y *= .85f;
                if (Age >= (Marksman ? 55 : 40)) Begin(0);
                break;
        }
        n.rotation = Walking ? 0 : Math.Clamp(n.velocity.X*.023f,-.25f,.25f);
    }
    public override void FindFrame(int frameHeight)
    {
        int f = Stage switch {
            0 when Kind == Crew.Fish || Kind == Crew.Kite || Kind == Crew.Lamp => Math.Abs(Age/6)%6,
            0 => (Math.Abs(Age/8)%4) switch { 0 or 2 => 0, 1 => 1, _ => 2 },
            1 => 3,
            2 => 4, _ => Age < 12 ? 5 : 0
        };
        NPC.frame.Y = f*frameHeight;
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color c)
    {
        var art = Ink.Art("Harbour/"+Name);
        var src = new Rectangle(0,NPC.frame.Y,art.Width,art.Height/6);
        var pos = (Walking ? NPC.Bottom-new Vector2(0,src.Height*.5f) : NPC.Center)-screen;
        var tint = Color.Lerp(c,Color.White,Side == Watch.Lights ? .66f : .24f);
        var side = NPC.spriteDirection < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (recoil>0 && !Glass.Quiet) pos.X+=away*recoil*.65f;
        b.Draw(art,pos,src,tint,NPC.rotation,src.Size()*.5f,1,side,0);
        if (recoil>0) b.Draw(art,pos,src,new Color(255,234,207,0)*(recoil*.17f*Glass.Flash),NPC.rotation,
            src.Size()*.5f,1,side,0);
        if (Stage == 1) HarbourShot.Cue(b,Socket(true)-screen,Aim,Age/(float)Windup,
            Marksman && Kind!=Crew.Bearer,Side);
        return false;
    }
}
public sealed class CargoHermit : FleetFoe { internal override Crew Kind => Crew.Box; }
public sealed class LanternMedusa : FleetFoe { internal override Crew Kind => Crew.Lamp; }
public sealed class ShardDoll : FleetFoe { internal override Crew Kind => Crew.Tea; }
public sealed class Kitefish : FleetFoe { internal override Crew Kind => Crew.Fish; }
public sealed class SailVulture : FleetFoe { internal override Crew Kind => Crew.Kite; }
public sealed class BrassMariner : FleetFoe { internal override Crew Kind => Crew.Brass; }
public sealed class FloatBattery : FleetFoe { internal override Crew Kind => Crew.Boat; }
public sealed class WakeSailor : FleetFoe { internal override Crew Kind => Crew.Cutlass; }
public sealed class WakeGunner : FleetFoe { internal override Crew Kind => Crew.Cannon; }
public sealed class NightBearer : FleetFoe { internal override Crew Kind => Crew.Bearer; }
