using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Aftertides.Effects;

namespace Aftertides;

internal enum Ammo { Salt, Spear, Shell, Weight, Flame, Canister, Shot, Spout }

internal static class Foredeck
{
    // The damaging body remains visible even on clients without the native
    // renderer. Effects are short detached impulses, never the collision test.
    internal static EffectInstance Emit(string name, Vector2 p, EffectRenderLayer layer, int priority, int seed)
    {
        var effect = EffectManager.Play("Harbour/"+name,p,layer,priority,seed);
        // Preserve the area and duration of every cue. Attenuate its local
        // highlights at the handle, including the additive particles.
        if (Glass.Flash < 1) effect.SetColor(new Color(199,204,210,190));
        return effect;
    }

    internal static bool Play(string name, Vector2 p, Vector2 v, float scale = 1)
    {
        if (Main.dedServ || !EffectManager.CanRun) return false;
        var layer = name is "Broadside" or "Hurl" or "Sounding" or "Bay"
            ? EffectRenderLayer.BehindProjectiles : EffectRenderLayer.FrontProjectiles;
        var fx = Emit(name,p,layer,7,unchecked((int)Main.GameUpdateCount));
        return fx.SetScale(scale).SetRotation(v.ToRotation()).IsAlive();
    }

    // OnHitPlayer has run the player's actual immunity, dodge and defence.
    // Put the small material response on the overlapping part of the armour.
    internal static void Contact(NPC source, Player target, Player.HurtInfo hit, Vector2 axis,
        string name, string sound, float size, float gain)
    {
        if (hit.Damage<=0 || target.whoAmI!=Main.myPlayer) return;
        var touch=Rectangle.Intersect(source.Hitbox,target.Hitbox);
        if (touch.Width<1 || touch.Height<1) return;
        Vector2 at=touch.Center.ToVector2();
        DeckSound.Play(sound,at,gain);
        if (!EffectManager.CanRun || Glass.Quiet) return;
        Vector2 relative=source.velocity-target.velocity;
        Vector2 forward=(relative.LengthSquared()>.1f ? relative : axis)
            .SafeNormalize(source.spriteDirection<0 ? -Vector2.UnitX : Vector2.UnitX);
        // Blunt materials ricochet. The blade travels through the contact.
        if (name is "Shatter" or "Dent") forward=-forward;
        Emit(name,at,EffectRenderLayer.FrontPlayers,8,unchecked((int)Main.GameUpdateCount))
            .SetRotation(forward.ToRotation()).SetScale(size);
    }

    internal static EffectInstance Follow(NPC owner,string name,Vector2 at,int facing,float angle)
    {
        if (Main.dedServ || !EffectManager.CanRun || Glass.Quiet) return null;
        return Emit(name,at,EffectRenderLayer.FrontProjectiles,8,owner.whoAmI)
            .AttachToNPC(owner,at-owner.Center).SetScale(new Vector3(facing,1,1)).SetRotation(angle);
    }

    internal static void Scuff(Vector2 origin,int facing,string material="Skid")
    {
        if (Main.dedServ || !EffectManager.CanRun || Glass.Quiet) return;
        Emit(material,origin,EffectRenderLayer.BehindProjectiles,4,unchecked((int)Main.GameUpdateCount))
            .SetScale(new Vector3(facing,1,1));
    }

    internal static void Flash(Vector2 at, Vector2 v, bool cold, float size)
    {
        if (Main.dedServ) return;
        if (Play(cold ? "Gas" : "Blackpowder",at,v,size)) return;
        var dir = v.SafeNormalize(Vector2.UnitX);
        for (int k = -1; k <= 1; ++k) {
            var d = Dust.NewDustPerfect(at,cold ? DustID.IceTorch : DustID.Torch,
                dir.RotatedBy(.23f*k) * (3.3f-Math.Abs(k))*size,0,default,.94f);
            d.noGravity = true;
        }
    }
}

public sealed class HarbourShot : ModProjectile
{
    // Send the release type with the shot. A crowded server may have
    // recycled the gun's NPC slot by the time the first packet arrives.
    enum Fuse { Secondary=-1, Standard, Windlass, Battery, Bell, Ghost, Chute, Siege, Jet, Airburst }
    // Four low bits identify the family. Higher bits carry the battery
    // ordinal or the marked deck row for falling depth charges.
    Fuse Release => (Fuse)((int)Projectile.ai[2]&15);
    int Salvo => (int)Projectile.ai[2]>>4;
    EffectInstance pilot;
    Ammo Kind => (Ammo)(int)Projectile.ai[0];
    public override string Texture => "Aftertides/Assets/Harbour/Shell";
    public override void SetDefaults()
    {
        Projectile.width = Projectile.height = 14;
        Projectile.hostile = true;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 130;
        Projectile.penetrate = 1;
        Projectile.tileCollide = Projectile.ignoreWater = true;
    }

    internal static void Fire(NPC gun, Vector2 at, Vector2 velocity, Ammo type, bool primary = true, int salvo = 0,bool airburst = false)
    {
        if (!HarbourWorld.Authority || !Collision.CanHitLine(gun.Center,1,1,at,1,1)) return;
        int power = (int)MathF.Round(gun.damage / (Main.masterMode ? 6f : Main.expertMode ? 4f : 2f));
        Watch side = gun.ModNPC is FleetFoe actor ? actor.Side :
            gun.ModNPC is SeaWarden { Finale: true } ? HarbourWorld.Season : Watch.Calm;
        Fuse fuse = !primary ? Fuse.Secondary : (gun.ModNPC,type) switch {
            (Beachcomber, Ammo.Weight) => Fuse.Windlass, (Sailbreak, Ammo.Shell) => Fuse.Battery,
            (Sailbreak, Ammo.Canister) => Fuse.Siege, (EstuaryMoray,Ammo.Spout) => Fuse.Jet,
            (Sailbreak, Ammo.Weight) => airburst ? Fuse.Airburst : Fuse.Chute, (BelfrySkiff, Ammo.Spear) => Fuse.Bell, (ShorelessCaptain, Ammo.Flame) => Fuse.Ghost,
            _ => Fuse.Standard
        };
        Projectile.NewProjectile(gun.GetSource_FromAI(), at, velocity, ModContent.ProjectileType<HarbourShot>(),
            Math.Max(1,power), 2, Main.myPlayer, (int)type, (int)side, (int)fuse | (salvo<<4));
    }

    // Hostile player hits run only on the hurt client. Terraria's vanilla
    // 'penetrate' counter is not decremented for a modded hostile round.
    // Consume it there, then let the server retire the same shot for peers.
    static int nextSerial;
    ushort serial;
    Dictionary<int,uint> crossed;
    public override void OnSpawn(IEntitySource source)
    {
        if (Kind==Ammo.Canister) Projectile.Resize(24,24);
        else if (Kind==Ammo.Spout) Projectile.Resize(20,20);
        else if (Kind==Ammo.Shot) Projectile.Resize(12,12);
        if (Main.netMode==NetmodeID.Server) serial=(ushort)(nextSerial=nextSerial%32767+1);
    }
    public override void SendExtraAI(BinaryWriter writer) => writer.Write(serial);
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        ushort id=reader.ReadUInt16();
        if (Main.netMode==NetmodeID.MultiplayerClient) serial=id;
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        if (info.Damage<=0 || target.whoAmI!=Main.myPlayer || Projectile.penetrate==0) return;
        if (Main.netMode==NetmodeID.MultiplayerClient && serial>0)
            HarbourWorld.Request(target,Dispatch.Impact,Projectile.identity,serial);
        Projectile.penetrate=0;
    }

    void Track()
    {
        // A server projectile can be several ticks ahead of its copy.
        // Retain only contacts in the actual lane. No positions, damage
        // or player identities are supplied in the acknowledgement.
        var lane=Projectile.Hitbox;
        lane.Inflate(9,9);
        foreach(var player in Main.ActivePlayers) {
            if (!HarbourWorld.Live(player) || !lane.Intersects(player.Hitbox) || !CanHitPlayer(player)) continue;
            (crossed??=new())[player.whoAmI]=Main.GameUpdateCount;
        }
    }
    internal static void Confirm(Player source,int identity,int token)
    {
        if (Main.netMode!=NetmodeID.Server || (uint)identity>=Main.maxProjectiles || token<=0) return;
        var p=Main.projectile[identity];
        if (!p.active || p.identity!=identity || p.owner!=Main.maxPlayers || p.ModProjectile is not HarbourShot shot ||
            shot.serial!=token || shot.crossed==null || !shot.crossed.TryGetValue(source.whoAmI,out uint frame) ||
            unchecked(Main.GameUpdateCount-frame)>24) return;
        p.Kill();
    }

    public override bool? CanHitNPC(NPC n) => false;
    public override bool CanHitPlayer(Player player) =>
        (Projectile.ai[1] == 0 || HarbourWorld.OnDeck(player) && !HarbourWorld.Paused) &&
        Collision.CanHitLine(Projectile.Center,1,1,player.Center,1,1);

    static Color Tint(Ammo k) => k switch {
        Ammo.Spear or Ammo.Spout => new Color(103,231,255), Ammo.Salt => new Color(186,197,255),
        Ammo.Flame => new Color(75,255,175), _ => new Color(255,166,78)
    };

    public override void AI()
    {
        var p = Projectile;
        if (Othersea.Active || p.ai[1] != 0 && ((int)HarbourWorld.Season != (int)p.ai[1] || HarbourWorld.Paused) ||
            p.ai[1] == 0 && Atlas.Busy()) { pilot?.Stop(); p.active=false; return; }
        if (Main.netMode==NetmodeID.Server) Track();
        p.rotation = p.velocity.ToRotation();
        if (Kind == Ammo.Weight) p.velocity.Y += .18f;
        if(Release==Fuse.Airburst && StrikeLane.Suspend(p,Salvo)){
            // Transfer the live round into the fixed, timed fuse. No
            // impact flash or hit sound until it actually explodes.
            p.timeLeft=0;
            p.Kill();
            return;
        }
        if (Kind==Ammo.Canister && p.localAI[0]==13) {
            // Time fuse, not a homing missile. A direct hit or a wall
            // before this point consumes the round without a second fan.
            if(HarbourWorld.Authority) {
                var axis=p.velocity.SafeNormalize(Vector2.UnitX);
                for(int j=-2; j<=2; j++) {
                    var v=axis.RotatedBy(j*.245f)*(12.7f-1.6f*Math.Abs(j));
                    Projectile.NewProjectile(p.GetSource_FromThis(),p.Center,v,p.type,
                        Math.Max(1,p.damage*4/5),p.knockBack,p.owner,(int)Ammo.Shot,p.ai[1],-1);
                }
            }
            p.Kill();return;
        }
        if(p.localAI[0]==0 && (Kind==Ammo.Shot || Release==Fuse.Battery) && !Glass.Quiet &&
            EffectManager.CanRun)
            pilot=Foredeck.Emit("Tracer",p.Center,EffectRenderLayer.BehindProjectiles,6,p.identity)
                .AttachToProjectile(p,default,true).SetScale(Kind==Ammo.Shot?.81f:1.08f);
        if (p.localAI[0]++ == 0 && p.ai[2] >= 0 && !Main.dedServ) {
            // A fan of five mineral fragments has one shared release.
            if(Release is Fuse.Siege or Fuse.Jet) {
                bool siege=Release==Fuse.Siege;
                Foredeck.Play(siege?"LongNine":"Vent",p.Center,p.velocity);
                if(EffectManager.CanRun)
                    pilot=Foredeck.Emit(siege?"Case":"Spindrift",p.Center,EffectRenderLayer.FrontProjectiles,
                        8,p.identity).AttachToProjectile(p,default,true);
            }
            else if (Release==Fuse.Battery) Foredeck.Play("Broadside",p.Center,p.velocity);
            else if (Release==Fuse.Windlass) Foredeck.Play("Hurl",p.Center,p.velocity);
            else if (Release is Fuse.Chute or Fuse.Airburst) Foredeck.Play("Bay",p.Center,p.velocity);
            else if (Release==Fuse.Bell) Foredeck.Play("Sounding",p.Center,p.velocity);
            else if (Kind==Ammo.Flame) {
                // The flame travels over its own coal. BehindProjectiles
                // left the outline of a metal round across the flame's neck.
                bool captain=Release==Fuse.Ghost;
                if (EffectManager.CanRun && (captain || !Glass.Quiet))
                    pilot=Foredeck.Emit("Revenant",p.Center,EffectRenderLayer.FrontProjectiles,
                        captain ? 8 : 5,p.identity).AttachToProjectile(p,default,true).SetScale(captain ? 1 : .76f);
            }
            else if (Kind != Ammo.Weight) Foredeck.Flash(p.Center,p.velocity,Kind is Ammo.Spear or Ammo.Salt,.48f);
            if (Release==Fuse.Siege) DeckSound.Play("LongNine",p.Center,.95f);
            else if (Release==Fuse.Jet) DeckSound.Play("Spout",p.Center,.57f);
            else if (Release==Fuse.Battery) {
                (string file,float gain)=Salvo switch {
                    1 => ("Gundeck",.72f), 2 => ("Bombard",.57f), 3 => ("Report",.77f),
                    _ => ("Bombard",.66f)
                };
                DeckSound.Play(file,p.Center,gain);
            }
            else if (Release==Fuse.Windlass) DeckSound.Play("Cast",p.Center,.61f);
            else DeckSound.Play(Kind switch {
                Ammo.Salt => "Shiver", Ammo.Spear => "Valve", Ammo.Shell => "Snap",
                Ammo.Weight => "Latch", _ => "Wisp"
            },p.Center,Kind == Ammo.Weight ? .27f : .39f);
        }
        if (Main.dedServ) return;
        var col = Tint(Kind);
        Lighting.AddLight(p.Center,col.ToVector3()*(.45f*Glass.Flash));
        if (Kind == Ammo.Flame && (pilot==null || !pilot.IsAlive()) && p.timeLeft%3 == 0) {
            var d = Dust.NewDustPerfect(p.Center,DustID.GreenTorch,-p.velocity*.11f);
            d.noGravity = true;
        }
    }

    public override bool TileCollideStyle(ref int width,ref int height,ref bool fallThrough,ref Vector2 hitboxCenterFrac)
    {
        var p=Projectile;
        if (Release is Fuse.Chute or Fuse.Airburst)
            fallThrough=!HarbourFloor.Cross(Salvo,p.Bottom,p.width,p.velocity,out _);
        return true;
    }

    Vector2 normal;
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        Vector2 v=Projectile.velocity;
        if(Release is Fuse.Chute or Fuse.Airburst && Kind==Ammo.Weight && oldVelocity.Y>0 && v.Y!=oldVelocity.Y)
            StrikeLane.Plant(Projectile,Projectile.Bottom,Hazard.Powder,0,oldVelocity.X<0?-1:1);
        normal = new Vector2(v.X!=oldVelocity.X ? -Math.Sign(oldVelocity.X) : 0,
            v.Y!=oldVelocity.Y ? -Math.Sign(oldVelocity.Y) : 0).SafeNormalize(-Vector2.UnitY);
        return true;
    }
    public override void OnKill(int timeLeft)
    {
        pilot?.Stop();
        if (timeLeft <= 0 || Main.dedServ) return;
        Vector2 axis = normal == Vector2.Zero ? -Projectile.velocity.SafeNormalize(Vector2.UnitY) : normal;
        Vector2 at = Projectile.Center - normal*(Projectile.width*.45f);
        (string fx,float size) = Kind switch {
            Ammo.Canister => ("Shrapnel",1f), Ammo.Spout=>("Reef",.84f),
            Ammo.Salt => ("Shatter", .7f), Ammo.Spear => ("Shatter", .93f),
            Ammo.Weight => ("Tiller", .72f), Ammo.Flame => ("Snuff", .88f),
            Ammo.Shell when Release==Fuse.Battery => ("Spall",normal==Vector2.Zero ? 1f : .84f),
            _ => ("Chip", .65f)
        };
        if (Kind==Ammo.Canister)axis=-axis;
        Foredeck.Play(fx,at,axis,size);
        if (Kind==Ammo.Canister) DeckSound.Play("Case",at,.82f);
        else if(Kind==Ammo.Spout)DeckSound.Play("Reef",at,.45f);
        else if(Kind==Ammo.Shot && normal==Vector2.Zero)DeckSound.Play("Rivet",at,.49f);
        else if (Release==Fuse.Battery) DeckSound.Play("Spall",at,normal==Vector2.Zero ? .62f : .45f);
        else if (Projectile.ai[2]>=0) DeckSound.Play(Kind switch {
            Ammo.Salt or Ammo.Spear => "Shiver", Ammo.Weight => "Keel", Ammo.Flame => "Dart", _ => "Tack"
        },at,.29f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        var p = Projectile;
        string name = Kind switch {
            Ammo.Salt or Ammo.Flame or Ammo.Spout => "Shard", Ammo.Spear => "Bolt", _ => "Shell"
        };
        var tex = Ink.Art("Harbour/"+name);
        Vector2 at = p.Center-Main.screenPosition;
        var b = Main.spriteBatch;
        Color tint = Tint(Kind);
        Ink.Haze(b,at,tint,.5f*Glass.Flash,16);
        if (Kind == Ammo.Spout) {
            b.Draw(tex,at,null,new Color(149,247,255),p.rotation,tex.Size()*.5f,
                new Vector2(.94f,1.25f),SpriteEffects.FlipHorizontally,0);
        }
        else if (Kind == Ammo.Shot || Kind==Ammo.Canister) {
            float s=Kind==Ammo.Shot?.8f:1.61f;
            b.Draw(tex,at,null,Color.White,p.rotation,tex.Size()*.5f,s,SpriteEffects.None,0);
            Ink.Haze(b,at-p.velocity*.5f,tint,.79f*Glass.Flash,15*s);
        }
        else if (Kind == Ammo.Flame) {
            // Keep a readable 14px core even without native effects. The
            // thick end points forwards and lives inside the hitbox.
            b.Draw(tex,at,null,new Color(100,255,184),p.rotation,tex.Size()*.5f,
                new Vector2(.65f,1f),SpriteEffects.FlipHorizontally,0);
            Ink.Haze(b,at,tint,.48f*Glass.Flash,9);
        }
        else b.Draw(tex,at,null,Color.White,p.rotation,tex.Size()*.5f,1,SpriteEffects.None,0);
        return false;
    }

    internal static void Cue(SpriteBatch b, Vector2 at, Vector2 aim, float t, bool gun, Watch side)
    {
        Color c = side switch { Watch.Rain => new Color(95,219,255), Watch.Lights => new Color(109,255,189), _ => new Color(255,191,99) };
        float k = MathHelper.Clamp(t,0,1);
        if (gun && aim.LengthSquared() > .5f) {
            // A single short notch at the muzzle. No target reticle or screen-wide beam.
            Ink.Line(b,at,at+aim*(8+17*k),2f,Ink.Add(c,k*.78f));
        }
        Ink.Haze(b,at,c,k*.72f*Glass.Flash,9+12*k);
        if (k > .68f) Ink.Cross(b,at,Color.White,6+7*k,(k-.68f)*2.8f*Glass.Flash,0);
    }
}
