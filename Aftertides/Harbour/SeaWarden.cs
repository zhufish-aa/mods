using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides.Effects;
using static Aftertides.HarbourWorld;
using static Terraria.ModLoader.ModContent;
using static System.MathF;

namespace Aftertides;

public abstract partial class SeaWarden : ModNPC
{
    internal abstract KeeperKind Kind { get; }
    internal bool Finale => Kind >= KeeperKind.Salvager;
    internal static int TypeOf(KeeperKind k) => k switch {
        KeeperKind.Pincer => NPCType<VaultClaw>(), KeeperKind.Spiral => NPCType<CrystalWhelk>(),
        KeeperKind.Clock => NPCType<BelfrySkiff>(), KeeperKind.Moray => NPCType<EstuaryMoray>(),
        KeeperKind.Salvager => NPCType<Beachcomber>(), KeeperKind.Cruiser => NPCType<Sailbreak>(),
        _ => NPCType<ShorelessCaptain>()
    };
    public override string Texture => "Aftertides/Assets/Harbour/"+Name;
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = Kind == KeeperKind.Captain ? 6 : 4;
        NPCID.Sets.CantTakeLunchMoney[Type] = true;
        NPCID.Sets.BossBestiaryPriority.Add(Type);
    }
    public override void SetDefaults()
    {
        (NPC.width,NPC.height,NPC.lifeMax,NPC.damage,NPC.defense) = Kind switch {
            KeeperKind.Pincer => (84,44,1850,31,12),
            KeeperKind.Spiral => (80,46,925,23,7),
            KeeperKind.Clock => (92,58,7150,54,28),
            KeeperKind.Moray => (128,40,8360,57,23),
            KeeperKind.Salvager => (123,63,2360,32,12),
            KeeperKind.Cruiser => (141,64,12600,62,29),
            _ => (65,74,22400,88,41)
        };
        NPC.aiStyle = -1;
        NPC.knockBackResist = 0;
        NPC.value = Item.buyPrice(gold: NPC.lifeMax > 3000 ? 5 : 1);
        NPC.noGravity = NPC.noTileCollide = NPC.lavaImmune = NPC.netAlways = true;
        NPC.npcSlots = 3;
        NPC.HitSound = Kind is KeeperKind.Moray or KeeperKind.Captain ? SoundID.NPCHit1 : SoundID.NPCHit4;
        NPC.DeathSound = Finale ? SoundID.NPCDeath14 : SoundID.NPCDeath6;
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary."+Name));

    public override void ModifyNPCLoot(NPCLoot loot)
    {
        void Give<T>(int low=1,int high=1) where T:ModItem => loot.Add(ItemDropRule.Common(ItemType<T>(),1,low,high));
        switch (Kind) {
            case KeeperKind.Pincer:
                Give<CrabSaddle>(); Give<BeachPack>(); Give<BrineShell>(6,11); break;
            case KeeperKind.Spiral:
                Give<CrystalPick>(); Give<SaltPurse>(); break;
            case KeeperKind.Clock:
                Give<KiteClasp>(); Give<UpwellingCoral>(3,6); Give<HangingDew>(7,11); break;
            case KeeperKind.Moray:
                Give<QuietMask>(); Give<PearlBlank>(2,3); Give<UpwellingCoral>(4,7); break;
            case KeeperKind.Salvager:
                Give<TideLine>(); Give<GlowJar>(); Give<ReefRod>(); Give<TideFloat>(); Give<BrineShell>(8,12); break;
            case KeeperKind.Cruiser:
                Give<SailingWing>(); Give<RainHarpoon>(); Give<SonorousCopper>(11,17); Give<HangingDew>(9,14); break;
            case KeeperKind.Captain:
                Give<GhostDinghy>(); Give<LegionCannon>(); Give<GhostTimber>(9,15);
                loot.Add(ItemDropRule.Common(Soundings.Spool(1),1,4,6)); break;
        }
    }
    public override void OnKill()
    {
        FinishGesture();
        CommanderDown(Kind);
        if (Kind == KeeperKind.Captain && Authority) {
            int mark = Fisheries.Mark(1);
            if (mark >= 0) Item.NewItem(NPC.GetSource_Loot(),NPC.Hitbox,Heritage.Seal(mark),4);
        }
    }

    // AI 2/3 hold a temporary berth only on an obstructed approach, then
    // the committed unit heading from the first frame of the windup.
    enum Move {
        Claw, Vault, Salt, Rush, Grapple, Lob,
        Toll, Chime, Plummet, Bite, Breach, Jet, Pursuit,
        Broadside, Drop, Siege, Thrust, Pistol, Cleave, Dive
    }
    enum Step { Approach, Warn, Strike, Recover }
    int Beat => (int)NPC.ai[0];
    // Latch the change in tempo between attacks. The player can never
    // lose an advertised dodge window by taking a boss across 50% life.
    bool LastStand => NPC.ai[0] - Beat >= .5f;
    int T => (int)NPC.ai[1];
    Vector2 Dir { get => new(NPC.ai[2],NPC.ai[3]); set { NPC.ai[2]=value.X; NPC.ai[3]=value.Y; } }
    Move Pattern => Counter ? Answer : Kind switch {
        KeeperKind.Pincer => Beat%(LastStand ? 2 : 3) == 1 ? Move.Vault : Move.Claw,
        KeeperKind.Spiral => Beat%2 == 0 ? Move.Salt : Move.Rush,
        KeeperKind.Clock => (Beat%3) switch { 0=>Move.Toll,1=>Move.Chime,_=>Move.Plummet },
        KeeperKind.Moray => (Beat%4) switch { 0=>Move.Bite,1=>Move.Pursuit,2=>Move.Jet,_=>Move.Breach },
        KeeperKind.Salvager => Beat%2 == 0 ? Move.Grapple : Move.Lob,
        KeeperKind.Cruiser => (Beat%3) switch { 0=>Move.Broadside, 1=>Move.Drop, _=>Move.Siege },
        _ => (Beat%4) switch { 0=>Move.Pistol,1=>Move.Thrust,2=>Move.Cleave,_=>Move.Dive }
    };
    int Setup => Pattern switch {
        Move.Cleave when Counter => Pursuing ? 20:29,
        Move.Thrust when Counter => 18,
        Move.Chime when Counter && !Pursuing => 31,
        Move.Bite => LastStand ? 24 : 32, Move.Pursuit=>17, Move.Jet=>30, Move.Breach=>32,
        Move.Thrust=>LastStand ? 24:31, Move.Cleave=>21, Move.Dive=>31,
        Move.Toll=>41, Move.Chime=>28, Move.Plummet=>32,
        Move.Drop=>39, Move.Broadside=>43, Move.Siege=>40,
        Move.Vault => 65, Move.Claw when LastStand => 41, _ => 54
    };
    int Warn => Pattern switch {
        Move.Bite=>25, Move.Pursuit=>17, Move.Jet=>27, Move.Breach=>22,
        Move.Thrust=>23, Move.Cleave=>25, Move.Dive=>31,
        Move.Broadside=>42, Move.Siege=>LastStand ? 37:45, Move.Drop=>25,
        Move.Toll=>31, Move.Chime=>20, Move.Plummet=>32,
        Move.Vault or Move.Grapple=>48, _=>37
    };
    int Active => Pattern switch {
        Move.Chime when Counter && !Pursuing => LastStand ? 44 : 24,
        Move.Toll=>44, Move.Chime=>LastStand ? 64:49, Move.Plummet=>24,
        Move.Broadside=>57, Move.Drop=>73, Move.Siege=>LastStand ? 47:26,
        Move.Pistol=>41, Move.Thrust=>16, Move.Cleave=>17, Move.Dive=>23,
        Move.Bite=>21, Move.Pursuit=>16, Move.Jet=>38, Move.Breach=>24,
        Move.Lob=>34, Move.Salt=>LastStand ? 39:18, Move.Claw=>18, _=>33
    };
    bool Body => Pattern is Move.Claw or Move.Vault or Move.Bite or Move.Pursuit or Move.Breach
        or Move.Thrust or Move.Cleave or Move.Dive or Move.Plummet or Move.Rush or Move.Grapple;
    Step Phase => T < Setup ? Step.Approach : T < Setup+Warn ? Step.Warn : T < Setup+Warn+Active ? Step.Strike : Step.Recover;
    int StrikeTime => T-Setup-Warn;
    int Recovery => Pattern switch {
        Move.Cleave when Counter => 8,
        Move.Dive when Pursuing => 12,
        Move.Thrust when Pursuing => 39,
        Move.Siege when Pursuing => 12,
        Move.Drop when Pursuing => 34,
        Move.Chime when Counter && !Pursuing => 31,
        Move.Plummet when Counter && !Pursuing => 17,
        Move.Breach when Counter => 10,
        Move.Pursuit when Counter => 39,
        Move.Pistol=>12, Move.Thrust=>7, Move.Cleave=>31, Move.Dive=>LastStand ? 33:47,
        Move.Bite=>7, Move.Pursuit=>14, Move.Jet=>12, Move.Breach=>37,
        Move.Toll=>13, Move.Chime=>8, Move.Plummet=>35,
        Move.Broadside=>14, Move.Drop=>16, Move.Siege=>40,
        Move.Grapple=>65, _=>47
    };
    int facing => NPC.spriteDirection < 0 ? -1 : 1;
    // Local sockets in the native sprite frames. They rotate around the very
    // same pivot as PreDraw. Keep the collision box independent of the art.
    Vector2 Mouth {
        get {
            if (Training) return Tip;
            Vector2 p = Kind switch {
                KeeperKind.Clock => new(43,-6), KeeperKind.Salvager => Pose==3 ? new(57,17) : new(57,-20),
                KeeperKind.Cruiser => new(74,-3), KeeperKind.Moray => new(64,-6),
                KeeperKind.Spiral => Pose==3 ? new(39,-2) : new(34,11), KeeperKind.Captain => new(28,5),
                _ => new(39,0)
            };
            return NPC.Center+new Vector2(p.X*facing,p.Y).RotatedBy(NPC.rotation);
        }
    }

    public override bool CanHitPlayer(Player p,ref int cooldownSlot) => Body && Phase == Step.Strike &&
        (!Finale || !Paused && Final && Kind == Commander) && Collision.CanHitLine(NPC.Center,1,1,p.Center,1,1);

    // Called by Terraria on the hurt client, after contact, dodge, defence
    // and immunity. Never infer a hit from animation time or distance.
    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        if (!Body || Phase!=Step.Strike) return;
        (string cue,string sound,float size,float gain) = Pattern switch {
            Move.Thrust or Move.Cleave or Move.Dive => ("Point","Nick",.98f,.51f),
            Move.Bite or Move.Pursuit or Move.Breach => ("Fang","Bite",.95f,.53f),
            Move.Rush => ("Shatter","Shiver",.76f,.38f),
            Move.Plummet => ("Dent","Rivet",.87f,.27f),
            Move.Grapple => ("Dent","Rivet",1.06f,.56f),
            Move.Claw => ("Dent","Rivet",.79f,.34f),
            _ => ("Dent","Rivet",.93f,.41f)
        };
        Foredeck.Contact(NPC,target,info,Dir,cue,sound,size,gain);
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers hit)
    {
        if (Phase == Step.Recover) hit.FinalDamage *= 1.20f;
        else if (Kind == KeeperKind.Spiral && Phase == Step.Warn) hit.FinalDamage *= .78f;
    }

    Vector2 LeadingEdge
    {
        get {
            if (Pattern is Move.Drop or Move.Chime) return NPC.Bottom;
            if (!Body) return Mouth;
            return NPC.Center+Dir*Min((NPC.width-5)*.5f/Max(.001f,Abs(Dir.X)),
                (NPC.height-4)*.5f/Max(.001f,Abs(Dir.Y)));
        }
    }
    bool Clear(Vector2 at) => WorldGen.InWorld((int)(at.X/16),(int)(at.Y/16),25) &&
        !Collision.SolidCollision(at-NPC.Size*.5f,NPC.width,NPC.height);

    bool Support(float x,float y,out float floor)
    {
        int tx = (int)x/16, ty = (int)y/16;
        for (int j = ty-2; j < ty+6; j++) {
            if (!WorldGen.InWorld(tx,j,8) || !WorldGen.SolidTile(tx,j) || WorldGen.SolidTile(tx,j-1)) continue;
            floor = 16*j-NPC.height*.5f;
            if (Clear(new Vector2(x,floor))) return true;
        }
        floor=y;
        return false;
    }

    Vector2 Landing(Player player,Vector2 goal,float side)
    {
        float y=player.Center.Y;
        if (Support(goal.X,y,out float floor)) return new Vector2(goal.X,floor);
        // A landing over a hatch or the middle of a pool can be completely
        // clear, yet leave the legs floating in mid-air. Try the adjacent
        // shelves, preferring more room for the player to dodge.
        for (int i=1; i<=6; i++) {
            for (int j=1; j>=-1; j-=2) {
                float x = goal.X + side*i*j*16;
                if ((x-player.Center.X)*side<82 || !Support(x,y,out var foot)) continue;
                var at=new Vector2(x,foot);
                if (Collision.CanHitLine(at,1,1,player.Center,1,1)) return at;
            }
        }
        return new Vector2(goal.X,y);
    }
    Vector2 Access(Player p, Vector2 first)
    {
        bool Suitable(Vector2 at) => Clear(at) && Collision.CanHitLine(at,1,1,p.Center,1,1);
        if(Pattern==Move.Jet || Counter && Pattern==Move.Pursuit) {
            // A centre-to-centre ray can clear an overhang that clips a
            // 20px water jet. Prefer a submerged, level passage with room
            // on both sides of the core. Cache only an actual destination.
            var previous=new Vector2(NPC.localAI[0],NPC.localAI[1]);
            if(previous!=Vector2.Zero && NPC.localAI[2]++<6)return previous;
            Vector2 vent=WaterLane(p,first);
            if (vent!=Vector2.Zero) {
                NPC.localAI[0]=vent.X;NPC.localAI[1]=vent.Y;NPC.localAI[2]=0;
                return vent;
            }
        }
        if (Suitable(first)) return first;
        var last = new Vector2(NPC.localAI[0],NPC.localAI[1]);
        // Even a completely sealed tunnel must not cost a full lane search
        // at 60 Hz. The final visibility check never uses a cached verdict.
        if (last != Vector2.Zero && ++NPC.localAI[2] < 10) return last;
        NPC.localAI[2] = 0;
        Vector2 d = first-p.Center;
        var best = p.Center + d.SafeNormalize(Vector2.UnitX)*95;
        float distance = float.PositiveInfinity;
        int side = Math.Sign(d.X);
        if (side==0) side=-facing;
        // Seek the nearest lane on the same side. Try the other side only
        // when the player's chosen landing is too close to a wall.
        for (int i=0;i<2;i++,side=-side) {
            float reach = Math.Clamp(Abs(d.X),112,430);
            for(int j=0;j<4;j++) {
                float x = p.Center.X+side*Math.Max(84,reach*(1-.23f*j));
                Support(x,p.Center.Y,out float y);
                for (int k=0;k<5;k++) {
                    Vector2 at = new(x,k switch {
                        0 => y, 1 => p.Center.Y-35, 2 => p.Center.Y-92,
                        3 => p.Center.Y+d.Y*.64f, _ => p.Center.Y+42
                    });
                    float cost=Vector2.DistanceSquared(first,at);
                    if (cost<distance && Suitable(at)) { best=at; distance=cost; }
                }
            }
            if (float.IsFinite(distance)) break;
        }
        NPC.localAI[0] = best.X;
        NPC.localAI[1] = best.Y;
        return best;
    }

    void Approach(Player player)
    {
        var n = NPC;
        Vector2 to = player.Center-n.Center;
        if (Abs(to.X) > 8) n.direction = n.spriteDirection = Math.Sign(to.X);
        float side = -facing, t = T*.095f + Beat;
        Vector2 offset = Pattern switch {
            Move.Salt => new(195*side,-30),
            Move.Rush => new(182*side,0),
            Move.Claw => new(108*side,0),
            Move.Vault => new(216*side,0),
            Move.Toll => new(324*side,-177+39*Sin(t)),
            Move.Chime => new(258*side,-216),
            Move.Plummet => new(64*side,-266),
            Move.Bite => new(222*side,82*Sin(t)),
            Move.Pursuit => new(181*side,-53),
            Move.Jet => new(280*side,12),
            Move.Breach => new(79*side,193),
            Move.Grapple => new(221*side,0),
            Move.Lob => new(365*side,-35),
            Move.Broadside => new(365*side,-182+31*Sin(t)),
            Move.Drop => new(309*side,-234),
            Move.Siege => new(345*side,-118),
            Move.Thrust => new(172*side,-82),
            Move.Cleave => new(190*side,-21),
            Move.Dive => new(96*side,-295),
            _ => new(300*side,-168)
        };
        if(Counter)offset=AttackStation(offset,side);
        if(Flanking)offset=PassAhead(offset,to.X);
        Vector2 goal = player.Center + offset;
        bool walking = Pattern is Move.Claw or Move.Vault or Move.Rush or Move.Salt or Move.Grapple or Move.Lob;
        if (walking)
            goal = Landing(player,goal,side);
        goal.Y = Math.Max(goal.Y,490);
        // Replaying the bob at the same phase against a low ceiling can
        // make an otherwise open swim lane unreachable. On a retry use a
        // stable, visible berth, not another pass of the oscillation.
        bool retry=Dir.LengthSquared()>4;
        if (retry && Vector2.DistanceSquared(Dir,player.Center)<540*540 &&
            Clear(Dir) && Collision.CanHitLine(Dir,1,1,player.Center,1,1))
            goal=Dir;
        else goal=Access(player,goal);
        float cap = Kind switch {
            KeeperKind.Captain => Pattern==Move.Dive ? 21 : 17,
            KeeperKind.Moray => Pattern==Move.Pursuit ? 18 : 15,
            KeeperKind.Cruiser => 13, KeeperKind.Clock => 16,
            KeeperKind.Pincer or KeeperKind.Spiral => 6, _=>8.7f
        };
        if (Flanking)cap=Kind==KeeperKind.Cruiser ? 26 : 29;
        Vector2 v = goal-n.Center;
        n.velocity = retry ? v.SafeNormalize(Vector2.Zero)*Min(cap,v.Length()*.32f) :
            Vector2.Lerp(n.velocity,v.SafeNormalize(Vector2.Zero)*Min(cap,v.Length()*.109f),.16f);
        // At large world coordinates the last fraction of a pixel can
        // round back to itself indefinitely. Seat only a verified berth.
        if (retry && v.LengthSquared()<.64f && Clear(goal)) {
            n.Center=goal;
            n.velocity=Vector2.Zero;
        }
        // A sub-pixel overshoot on the approach can put the keel just
        // inside a deck. TileCollision would then report a horizontal wall
        // on the first dash frame, even on completely flat ground.
        if (walking && Abs(n.Center.Y-goal.Y)<3 && Clear(new Vector2(n.Center.X,goal.Y))) {
            n.position.Y = goal.Y - n.height*.5f;
            n.velocity.Y = 0;
        }
        if (T==1)pursuitTicks=0;
        if (T != Setup-1) return;
        // Finish a long run-up before showing a wind-up. Abort the
        // chase if the runner brakes, a wall blocks the route or the
        // target is simply too fast. This phase is always harmless.
        if (Flanking && !retry && player.velocity.X*crossing>4.3f &&
            (v.X*crossing>67 || Pattern==Move.Cleave && Abs(v.Y)>15) && pursuitTicks++<46) {
            n.ai[1]=Setup-2;
            return;
        }
        if (!retry && (Pattern==Move.Jet || Counter && Pattern==Move.Pursuit) && Clear(goal) &&
            (Vector2.DistanceSquared(n.Center,goal)>42*42 || n.Center.Y<player.Center.Y-62)) {
            Dir=goal; n.ai[1]=Math.Max(1,Setup-18);
            if(Authority)n.netUpdate=true;
            return;
        }
        var origin = Body || Pattern is Move.Drop or Move.Chime ? n.Center :
            Pattern is Move.Toll or Move.Broadside or Move.Siege ? n.Center+Bearing : Mouth;
        if (!Clear(n.Center) || !Collision.CanHitLine(origin,1,1,player.Center,1,1)) {
            // Only reposition until both characters can see the entire windup.
            Dir=goal;
            n.ai[1]=Math.Max(1,Setup-18);
            if (Authority) n.netUpdate=true;
            return;
        }
        if(Pattern==Move.Jet)n.velocity=Vector2.Zero;
        if (Pattern is Move.Dive or Move.Plummet or Move.Drop && Authority)
            deckRow=(ushort)Math.Clamp((int)Ceiling(player.Center.Y/16),1,Main.maxTilesY-1);
        // The extra lead is visible for the full wind-up. A change of
        // direction after this sample reliably wrong-foots the attacker.
        Vector2 lead=player.velocity*(Body ? 4 : 13);
        if(Pursuing) {
            lead.X=Math.Clamp(player.velocity.X*(Body?14:22),-122,122);
            lead.Y=Math.Clamp(lead.Y,-61,61);
        }
        Vector2 aim=Flanking ? SightAhead(player,origin,lead) : player.Center+lead-origin;
        var facingNow = aim.SafeNormalize(new Vector2(facing,0));
        Dir = Pattern switch {
            Move.Drop or Move.Cleave => new Vector2(facing,0),
            Move.Chime => Vector2.UnitY,
            Move.Vault => new Vector2(facing,-.74f).SafeNormalize(Vector2.UnitX),
            Move.Claw or Move.Grapple or Move.Rush => new Vector2(facingNow.X,Math.Clamp(facingNow.Y,-.24f,.24f)).SafeNormalize(new Vector2(facing,0)),
            _ => facingNow
        };
        if (Authority) n.netUpdate = true;
    }

    EffectInstance gesture;
    void FinishGesture()
    {
        gesture?.Stop();
        gesture=null;
    }

    void Prepare()
    {
        // Only the last few ticks are bright. The full, quiet movement cue
        // remains visible at every quality level, even without Effekseer.
        int lead=Setup+Warn-T;
        if (lead==16 && Pattern is Move.Salt or Move.Pistol)
            gesture=Foredeck.Follow(NPC,Pattern==Move.Salt ? "Nacre" : "Pilot",Mouth,1,Dir.ToRotation());
        if (lead==23 && Pattern==Move.Siege)
            gesture=Foredeck.Follow(NPC,"Breech",Mouth,1,TubeAxis.ToRotation());
        if (lead==16 && Pattern is Move.Cleave or Move.Dive)
            gesture=Foredeck.Follow(NPC,"Hone",NPC.Center,facing,0);
        if (lead==Math.Min(18,Warn) && Pattern is Move.Bite or Move.Breach or Move.Jet or Move.Pursuit)
            gesture=Foredeck.Follow(NPC,"Gill",NPC.Center,facing,NPC.rotation);
    }

    // An oblique dive can cover more than a tile in one update. A single
    // TileCollision test may pick the side of the second row instead of
    // the top of the first. Resolve short steps before choosing the impact.
    Vector2 ChargeMotion(NPC actor,Vector2 velocity)
    {
        int parts=Math.Max(1,(int)Ceiling(Max(Abs(velocity.X),Abs(velocity.Y))/7.5f));
        Vector2 start=actor.position,v=velocity/parts;
        int width=actor.width,height=actor.height;
        Vector2 total=Vector2.Zero;
        for(int k=0;k<parts;k++){
            var pos=start+total;
            var step=Collision.TileCollision(pos,v,width,height,true,true);
            if(Collision.SolidCollision(pos+step,width,height) && !Collision.SolidCollision(pos,width,height)) {
                // Resolve a grazing diagonal at the first visible surface.
                // These are only axis-aligned terrain probes, not extra AI.
                step.X=ClearPart(pos,Vector2.UnitX,step.X);
                step.Y=ClearPart(pos+Vector2.UnitX*step.X,Vector2.UnitY,step.Y);
            }
            if (Pattern is Move.Dive or Move.Plummet &&
                HarbourFloor.Cross(deckRow,pos+new Vector2(width*.5f,height),width,step,out var stop))
                step.Y=stop;
            total+=step;
            if (Abs(step.X-v.X)>.001f)v.X=0;
            if (Abs(step.Y-v.Y)>.001f)v.Y=0;
        }
        return total;

        float ClearPart(Vector2 at,Vector2 axis,float span) {
            if(!Collision.SolidCollision(at+axis*span,width,height))return span;
            float low=0,high=1;
            for(int i=0;i<10;i++) {
                float f=(low+high)*.5f;
                if(Collision.SolidCollision(at+axis*(f*span),width,height))high=f;else low=f;
            }
            return low*span;
        }
    }

    void Attack()
    {
        int tick = StrikeTime;
        var n = NPC;
        if (tick == 0) {
            n.velocity = Dir*(Pattern switch {
                Move.Bite => 17.5f, Move.Pursuit => 22, Move.Breach => 18,
                Move.Thrust => 23, Move.Dive => 23, Move.Cleave => 23,
                Move.Plummet => 18, Move.Claw => 9, Move.Vault => 11, Move.Grapple => 8.2f,
                Move.Rush => 9.2f, Move.Drop => 9.8f, _ => 0
            });
            if (Pattern==Move.Vault) {
                n.velocity = new Vector2(8.25f*facing,-6.45f);
                // Only send dust off a plank the legs could actually reach.
                var touch = Collision.TileCollision(n.position,Vector2.UnitY*10,n.width,n.height,true,true);
                if (touch.Y < 10) Foredeck.Play("Tiller",n.Bottom+touch,-Vector2.UnitY,.49f);
            }
            if (Pattern==Move.Rush) {
                // The shell clears the lip in a low hop. Salt leaves the
                // leading shelf behind, never the creature's new position.
                n.velocity.Y -= 3.55f;
                var heel=n.Bottom-new Vector2(facing*11,0);
                var floor=Collision.TileCollision(heel-new Vector2(5,8),Vector2.UnitY*7,10,8,true,true);
                if (floor.Y<7) Foredeck.Scuff(heel+floor,facing,"Chalk");
            }
            FinishGesture();
            if (Pattern==Move.Plummet) gesture=Foredeck.Follow(n,"Clapper",n.Center,facing,n.rotation);
            if (Pattern==Move.Claw) gesture=Foredeck.Follow(n,"Nipper",n.Center,facing,0);
            if (Pattern==Move.Thrust) gesture=Foredeck.Follow(n,"Thrust",n.Center,1,Dir.ToRotation());
            if (Pattern==Move.Cleave) {
                cutStart=n.Center;
                gesture=Foredeck.Follow(n,"Draw",n.Center,facing,0);
            }
            if (Pattern==Move.Dive) gesture=Foredeck.Follow(n,"Plunge",n.Center,1,Dir.ToRotation());
            if (Pattern is Move.Bite or Move.Pursuit or Move.Breach) {
                Foredeck.Play("Breakaway",n.Center,Dir,Pattern==Move.Bite ? .88f : 1.12f);
                if (Pattern!=Move.Bite) gesture=Foredeck.Follow(n,"Ram",n.Center,1,Dir.ToRotation());
            }
            if (Body) DeckSound.Play(Pattern switch {
                Move.Bite or Move.Breach => "Undertow", Move.Pursuit => "Rake",
                Move.Cleave => "Draw", Move.Dive=>"Fall", Move.Claw or Move.Grapple => "Rigging",
                Move.Rush => "Shiver", Move.Plummet => "Fall", _ => "Dart"
            },n.Center,.57f);
            if (Authority) n.netUpdate = true;
        }
        if (Pattern==Move.Vault && tick>0) n.velocity.Y+=.48f;
        if (Pattern==Move.Rush && tick>0) n.velocity.Y+=.222f;
        if (!Body && Pattern != Move.Drop) n.velocity *= Pattern==Move.Siege?.72f:.86f;
        switch (Pattern) {
            case Move.Salt when tick == 0:
                // Gaps are wide enough to walk between two facets.
                for (int i=-2; i<=2; i++) HarbourShot.Fire(n,Mouth,Dir.RotatedBy(i*.29f)*5.3f,Ammo.Salt,i==0);
                break;
            case Move.Salt when LastStand && tick==25:
                for (int i=-1;i<=1;i++) HarbourShot.Fire(n,Mouth,Dir.RotatedBy(i*.37f)*7,Ammo.Salt,i==0);
                break;
            case Move.Toll: case Move.Chime: case Move.Jet:
            case Move.Pistol: case Move.Broadside: case Move.Siege: case Move.Drop:
                Volley(tick);
                break;
            case Move.Lob when tick is 0 or 24:
                HarbourShot.Fire(n,Mouth,Dir*(tick == 0 ? 7.8f : 10.1f) - new Vector2(0,4f),Ammo.Weight);
                break;
        }
        if (!Body) return;
        if (Pattern==Move.Claw && tick==6) DeckSound.Play("Snapjaw",Mouth,.69f);
        if (Pattern==Move.Grapple && tick%8==0) {
            var keel=n.Bottom-new Vector2(facing*n.width*.28f,0);
            var floor=Collision.TileCollision(keel-new Vector2(8,8),Vector2.UnitY*8,16,8,true,true);
            if (floor.Y<8) Foredeck.Scuff(keel+floor,facing);
        }
        var incoming = n.velocity;
        Vector2 actual=ChargeMotion(n,incoming);
        bool hitWall = Abs(actual.X-incoming.X)>.01f;
        bool grounded = incoming.Y>0 && actual.Y < incoming.Y-.01f;
        n.velocity = actual;
        bool landed=grounded && Pattern is Move.Plummet or Move.Vault or Move.Breach or Move.Rush or Move.Dive;
        if (Pattern==Move.Cleave && (tick==Active-1 || hitWall))
            StrikeLane.Sever(n,n.Center+actual,cutStart);
        if (!hitWall && !landed){
            if(tick==Active-1 && Pattern==Move.Plummet)TollAgain(n.Bottom+actual);
            return;
        }

        // Commit the clipped movement first. Otherwise a small air gap is
        // left under a floating body for the entire recovery.
        FinishGesture();
        n.position += actual;
        n.ai[1] = Setup + Warn + Active;
        bool stopOnWall=hitWall && !landed;
        Vector2 normal=stopOnWall ? new Vector2(-Math.Sign(incoming.X),0) : -Vector2.UnitY;
        var at=n.Center - normal*n.Size*.5f;
        n.velocity = stopOnWall ? normal*1.4f : Vector2.Zero;
        Impact(at,normal);
        if (landed) {
            Land(at);
            if(Pattern==Move.Plummet)TollAgain(at);
        }
        if (Authority) n.netUpdate = true;
    }

    void Impact(Vector2 at,Vector2 normal)
    {
        if (Pattern==Move.Dive) Foredeck.Play("Scuttle",at,normal);
        else if (Pattern==Move.Rush) Foredeck.Play("Shatter",at,normal,.96f);
        else if (Kind==KeeperKind.Moray) Foredeck.Play("Reef",at,normal);
        else Foredeck.Play("Tiller",at,normal,Pattern==Move.Plummet ? 1.13f : .84f);
        DeckSound.Play(Pattern switch {
            Move.Dive=>"Scuttle", Move.Rush => "Shiver", Move.Breach or Move.Bite or Move.Pursuit => "Reef",
            Move.Plummet => "Hammer", _ => "Keel"
        },at,.62f);
    }

    void Settle()
    {
        // The deceleration tail is still physical. In particular, never
        // let a grounded body drift into a plank after a charge runs out.
        var n=NPC;
        n.velocity*=.85f;
        bool hop=Pattern is Move.Rush or Move.Vault;
        if (hop) n.velocity.Y=Min(8,n.velocity.Y+.4f);
        var clipped=Collision.TileCollision(n.position,n.velocity,n.width,n.height,true,true);
        if (hop && n.velocity.Y>2.45f && clipped.Y<n.velocity.Y-.1f) {
            Impact(n.Bottom+clipped,-Vector2.UnitY);
            Land(n.Bottom+clipped);
        }
        n.velocity=clipped;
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
        if (Othersea.Active || Finale && (Paused || !Final || Kind != Commander) ||
            (!n.HasValidTarget || T == 0 || Finale && !OnDeck(Main.player[n.target]) ||
             Vector2.DistanceSquared(n.Center,Main.player[n.target].Center)>1900*1900) && !Target(n,Finale)) {
            FinishGesture();
            if (Finale) Remember(this);
            Dismiss(n);
            return;
        }
        var p = Main.player[n.target];
        if(Authority)Observe(p);
        // Advance before selecting both the attack and hit window. A player
        // cannot be struck on the final stationary warning frame.
        if (T==0 && Authority) {
            n.ai[0] = Beat + (n.life*2<=n.lifeMax ? .5f : 0);
            n.netUpdate=true;
        }
        n.ai[1]++;
        switch (Phase) {
            case Step.Approach: Approach(p); break;
            case Step.Warn:
                if (T==Setup) DeckSound.Play(Kind switch {
                    KeeperKind.Clock => "Bell", KeeperKind.Spiral => "Outcrop",
                    KeeperKind.Pincer or KeeperKind.Salvager => "Rigging", KeeperKind.Moray => "Undertow",
                    _ => "Latch"
                },LeadingEdge,.65f);
                Prepare();
                n.velocity *= .82f;
                if (Pattern==Move.Cleave) n.velocity.Y*=.27f;
                if (Pattern==Move.Siege && gesture!=null)
                    gesture.SetRotation(TubeAxis.ToRotation());
                if (Body && T >= Setup+Warn-10) n.velocity -= Dir*.31f;
                n.velocity = Collision.TileCollision(n.position,n.velocity,n.width,n.height,true,true);
                break;
            case Step.Strike: Attack(); break;
            default:
                if (gesture!=null) FinishGesture();
                Settle();
                if (StrikeTime >= Active+Recovery) {
                    if(Authority)Commit();
                    n.ai[0]=Beat+1; n.ai[1] = 0;
                    n.localAI[0]=n.localAI[1]=n.localAI[2]=0;
                    Dir = Vector2.Zero;
                    if (Authority) n.netUpdate = true;
                }
                break;
        }
        n.rotation = Kind switch {
            KeeperKind.Captain when Pattern is Move.Thrust or Move.Dive && Phase is Step.Strike or Step.Warn =>
                Math.Clamp(MathF.Atan2(Dir.Y*facing,Math.Max(.001f,Abs(Dir.X))),-.69f,.69f) *
                    (Phase==Step.Strike ? 1 : Math.Clamp((T-Setup)/(float)Warn,.0f,1)*.49f),
            KeeperKind.Spiral when Pattern==Move.Rush && Phase is Step.Strike or Step.Recover =>
                Math.Clamp(n.velocity.Y*facing*.066f,-.28f,.28f),
            KeeperKind.Moray => Math.Clamp(n.velocity.Y*facing*.043f,-.72f,.72f),
            KeeperKind.Cruiser or KeeperKind.Clock => Math.Clamp(n.velocity.X*.018f,-.18f,.18f),
            _ => 0
        };
        if (Kind == KeeperKind.Captain) Lighting.AddLight(n.Center,.08f,.44f,.34f);
    }

    internal int Pose => Training ? 2 : Kind == KeeperKind.Captain ? Phase switch {
        Step.Warn => Pattern==Move.Pistol || T < Setup+Math.Max(1,Warn-16) ? 3 : 4,
        Step.Strike => Pattern==Move.Pistol ? 3 : 5, Step.Recover => 0, _ => 1+T/7%2
    } : Phase switch {
        Step.Warn => 2, Step.Strike => Pattern switch {
            Move.Claw when StrikeTime>=6 => 0,
            Move.Rush when StrikeTime is <5 or >25 => 2,
            Move.Grapple => (StrikeTime/5)%2==0 ? 3 : 0,
            Move.Lob when StrikeTime is >=12 and <24 => 2,
            _ => 3
        }, Step.Recover => StrikeTime < Active+8 ? 1 : 0, _ => T/8%2
    };
    public override void FindFrame(int height) => NPC.frame.Y = Pose*height;
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color tint)
    {
        var tex = Ink.Art("Harbour/"+Name);
        var src = new Rectangle(0,0,tex.Width,tex.Height/Main.npcFrameCount[Type]);
        src.Y = Pose*src.Height;
        Vector2 at = (Kind is KeeperKind.Spiral or KeeperKind.Pincer ?
            NPC.Bottom - new Vector2(0,src.Height/2) : NPC.Center) - screen;
        if (Kind == KeeperKind.Spiral) at.Y-=Math.Abs(NPC.rotation)*20;
        Color lit = Color.Lerp(tint, Color.White, Kind == KeeperKind.Captain ? .75f : .36f);
        var side=facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        if (recoil>0 && !Glass.Quiet) at.X+=away*recoil*.36f;
        DrawHull(b,tex,src,at,lit,side);
        if (recoil>0) DrawHull(b,tex,src,at,new Color(255,233,202,0)*(recoil*.105f*Glass.Flash),side);
        if (Phase == Step.Warn)
            HarbourShot.Cue(b,LeadingEdge-screen,Pattern switch {
                    Move.Drop or Move.Chime => Vector2.UnitY,
                    Move.Broadside or Move.Siege or Move.Toll => TubeAxis,
                    Move.Lob => (Dir*7.8f-Vector2.UnitY*4).SafeNormalize(Dir),
                    _ => Dir
                },(T-Setup)/(float)Warn,Training,
                Finale ? Season : Kind is KeeperKind.Clock or KeeperKind.Moray ? Watch.Rain : Watch.Fog);
        return false;
    }
}

public sealed class VaultClaw : SeaWarden { internal override KeeperKind Kind => KeeperKind.Pincer; }
public sealed class CrystalWhelk : SeaWarden { internal override KeeperKind Kind => KeeperKind.Spiral; }
public sealed class BelfrySkiff : SeaWarden { internal override KeeperKind Kind => KeeperKind.Clock; }
public sealed class EstuaryMoray : SeaWarden { internal override KeeperKind Kind => KeeperKind.Moray; }
public sealed class Beachcomber : SeaWarden { internal override KeeperKind Kind => KeeperKind.Salvager; }
public sealed class Sailbreak : SeaWarden { internal override KeeperKind Kind => KeeperKind.Cruiser; }
public sealed class ShorelessCaptain : SeaWarden { internal override KeeperKind Kind => KeeperKind.Captain; }
