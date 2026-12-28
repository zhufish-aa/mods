using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

// Each score owns the actor's animation, movement and decisions. Keep the
// canonical ModNPC, ai[1] phase, save IDs, rewards and world hooks.
public abstract partial class TideLord
{
    internal bool HasStorm => (uint)Index < 14;
    StormFight storm;
    internal StormFight Storm => storm ??= Index switch {
        0 => new BellDiver(this),
        1 => new ReedMother(this),
        2 => new SailHawk(this),
        3 => new KilnMistress(this),
        4 => new BlackGlass(this),
        5 => new Hoarfrost(this),
        6 => new Windlass(this),
        7 => new Heartwood(this),
        8 => new HighNoon(this),
        9 => new Cloudpass(this),
        10 => new SoundingGlass(this),
        11 => new AshBearer(this),
        12 => new SecondHand(this),
        13 => new Maestro(this),
        _ => throw new InvalidOperationException()
    };
    internal bool StormLive => escaping == 0 && Tick > 0 && NPC.active && NPC.life > 0;
    internal int StormStamp => storm?.Stamp ?? 0;
    internal void StepOnLand(float x, float speed, float grip, float hop = 0, float step = 9)
    {
        if (hop > 0) GroundLeap(hop);
        GroundWalk(x, speed, grip, step);
    }

    // Velocity alone cannot distinguish a genuine landing from a step up.
    // Late arrivals need the same next jump and the same blocked-foot count.
    internal void SendFooting(BinaryWriter w)
    {
        if(!FootTravel)return;
        w.Write(Grounded);w.Write(GroundImpact);w.Write(vault);
        w.Write(hoofStuck);w.Write(footAir);
    }
    internal void ReceiveFooting(BinaryReader r)
    {
        if(!FootTravel)return;
        Grounded=r.ReadBoolean();GroundImpact=r.ReadSingle();vault=r.ReadSingle();
        hoofStuck=r.ReadInt32();footAir=r.ReadInt32();
    }

    void ConductStorm()
    {
        var fight = Storm;
        if (Authority && Tick == 0) {
            NPC.ai[0] = -72;
            Mark = P;
            fight.Curtain(true);
            NPC.netUpdate = true;
        }
        if (Authority && Tick > 0 && NPC.life <= NPC.lifeMax * Threshold(Index, Phase)) {
            fight.Cancel();
            NPC.ai[0] = -48;
            NPC.ai[1]++;
            Mark = P;
            fight.Curtain(false);
            NPC.netUpdate = true;
        }
        if (!Main.dedServ && lastMusicStage != Phase) {
            int next = MusicLoader.GetMusicSlot(Mod, Songbook.Key(Index, Phase));
            if (next > 0) Music = next;
            lastMusicStage = Phase;
        }
        NPC.Opacity = Phase > 0 || Tick >= 0 ? 1 : Math.Clamp(1f + Tick / 72f, .04f, 1f);
        NPC.dontTakeDamage = Tick < -24 || Tick == 0;
        if (Tick == 0 || fight.Stamp == 0) return; // waiting for the encounter packet
        fight.Update(Tick);
        dash = contact = fight.Touch;
        NPC.spriteDirection = fight.Face;
        NPC.rotation = fight.Lean * fight.Face;
        if (!Main.dedServ)
            Lighting.AddLight(C, D.Pearl.ToVector3() * (.28f + .065f * Phase + .16f * Glass.Flash * fight.Charge));
        NPC.ai[0] = Tick == -1 ? 1 : Tick + 1;
        if (Authority && Tick % 90 == 0) NPC.netUpdate = true;
    }
}

internal abstract partial class StormFight
{
    protected readonly TideLord Lord;
    protected NPC Body => Lord.NPC;
    protected Player Target => Main.player[Body.target];
    protected int Number => Lord.Index;
    protected int Phase => (int)Body.ai[1];
    protected Vector2 C => Body.Center;
    protected Vector2 P => Target.Center;
    protected Vector2 D => P - C;
    protected Vector2 V => Target.velocity;
    protected Vector2 Speed { get => Body.velocity; set => Body.velocity = value; }
    protected Vector2 Mark {
        get => new(Body.ai[2], Body.ai[3]);
        private set { Body.ai[2] = value.X; Body.ai[3] = value.Y; }
    }
    protected Vector2 Seat, Aim;
    protected float Distance => D.Length();
    protected int Side => D.X >= 0 ? 1 : -1;
    protected bool Host => Main.netMode != NetmodeID.MultiplayerClient;
    protected bool Expert => Main.expertMode;
    protected bool Master => Main.masterMode;
    protected bool Land => Lord.OnTheRoad;
    protected float Impact => Lord.LastImpact;
    protected int Time, Turn, Act, Chain, Hand = 1;
    protected int Age { get; private set; }
    protected float Gait, Tilt;
    protected int Sprint, Air;
    protected bool Running => Math.Abs(Sprint) > 31;
    protected bool Flying => Air > 38;
    protected int RunTo => Sprint < 0 ? -1 : 1;
    protected int Mode => Master ? 2 : Expert ? 1 : 0;
    internal bool Touch { get; private set; }
    internal int Face { get; private protected set; } = 1;
    internal float Lean => Tilt;
    internal float Charge { get; private set; }
    internal float Exposure { get; private protected set; } = 1f;
    internal int Stamp { get; private set; }
    internal int MoveIndex => Act;
    internal int Frame => Time;
    internal int Count => Turn;
    internal virtual float Radius => Min(Body.width, Body.height) * .36f;
    int receivedPhase = -1, announced = -1, lastHurt = -1000, warmedStamp, warmed;
    int nextMove;
    // A parry belongs to this encounter, even when the hit that triggered
    // it crosses a threshold. Spend it on the next signature only.
    protected bool Countered;
    protected bool Reprieve {get;private set;}
    internal int ResumeMove => nextMove;
    // The opener changes the fighting stance for the rest of this health
    // band. Chasing a distant player must not undo it, nor spend a parry.
    internal int Form { get; private set; }
    // The new phase is already selected but Act, Chain and Time still
    // describe the outgoing motion. Save only a move, never an old lock,
    // target, hazard or shortened warning. A second threshold crossed
    // inside the same rest selects the newest phase opening.
    protected virtual int Reprise() => 0;
    protected abstract string[] Materials { get; }
    static int generation;
    protected StormFight(TideLord owner) { Lord = owner; }

    // Phase breaks and retreats destroy every still-active threat before
    // the next sequence can start. A reused NPC slot has a different stamp.
    internal void Curtain(bool arrival)
    {
        if (arrival) { nextMove = 0; Countered=false; }
        else if (Act > 0 || nextMove != 0) nextMove = Reprise();
        Reprieve=false;
        Form=0;
        if (arrival || Stamp == 0) {
            if (++generation <= 0) generation = 1;
            Stamp = generation;
        }
        Face = Hand = Side;
        Returning = false;
        Seat = C;
        Aim = new(Face,0);
        Turn = Chain = Act = Age = Time = Sprint = Air = 0;
        course = Vector2.Zero;
        Touch = false;
        Exposure = 1;
        lastHurt = -1000;
        Reset();
    }
    internal void Cancel()
    {
        Touch = false;
        Charge = 0;
        Release();
        if (!Host || Stamp == 0) return;
        foreach (var unit in Main.ActiveNPCs)
            if (unit.ModNPC is StormEscort e && e.Follows(Lord)) e.Dismiss();
        foreach (var q in Main.ActiveProjectiles)
            if (q.ModProjectile is StormHazard h && h.Belongs(Lord)) h.Clear();
    }
    internal void Update(int tick)
    {
        Charge = 0;
        Exposure = 1;
        Touch = false;
        Age = tick;
        if (Number>=10) SamplePlayer();
        if (!Main.dedServ && Stamp != warmedStamp) { warmedStamp = Stamp; warmed = 0; }
        if (!Main.dedServ && warmed < Materials.Length) {
            Effects.EffectManager.Preload("Stormtide/"+Materials[warmed++]);
        }
        if (!Main.dedServ && announced != Phase) {
            announced = Phase;
            if (Phase == 0) TideHud.Announce(Number);
            else if (tick < 0) TideHud.Shift(Number, Phase);
        }
        if (tick < 0) {
            Time = tick;
            Entry();
        } else {
            // Use sustained travel, not a one-tick velocity change. Once
            // committed, a sequence never homes its locked impact on a dodge.
            if (Abs(V.X) > (Number < 5 ? 2.65f : 5.9f)) {
                int sign = Math.Sign(V.X);
                Sprint = sign * Math.Min(240, Sprint * sign < 0 ? 1 : Math.Abs(Sprint) + 1);
            } else Sprint = (int)(Sprint * .86f);
            Air = Abs(V.Y) > .1f || Target.mount.Active ? Math.Min(240,Air+1) : Math.Max(0,Air-8);
            if (Time < 0 || Turn == 0) {
                int lead = nextMove != 0 ? nextMove : Opening();
                nextMove = 0;
                Begin(lead);
            }
            else Time++;
            if (Distance > 1830 || Returning) CatchUp();
            else Conduct();
        }
        Advance();
    }

    protected virtual void Reset() { }
    protected virtual void Release() { }
    protected virtual void Advance() { }
    protected virtual void Start() { }
    protected abstract int Opening();
    protected abstract void Conduct();
    protected abstract void Entry();
    protected abstract void Paint(StormPen brush);
    protected virtual void Write(BinaryWriter w) { }
    protected virtual void Read(BinaryReader r) { }
    protected bool Returning { get; private set; }
    void CatchUp()
    {
        if (!Returning) {
            Cancel();
            Returning = true;
            Sync();
        }
        if (Distance < 520) {
            Returning = false;
            Begin(AfterChase());
            Speed *= .22f;
        } else Glide(P - new Vector2(0,180), Number < 5 ? 20 : 38, .21f);
    }
    protected void Begin(int style)
    {
        // Once an attack is wound up it belongs to the original lane. At
        // the next wind-up a nearby active player can take the lead.
        if (Host && !Returning && Main.netMode==NetmodeID.Server) {
            int previous=Body.target;
            Body.TargetClosest(false);
            if (previous!=Body.target) { Sprint=Air=0; course=Vector2.Zero; }
        }
        if (Number>=10) {
            bool signature=style is 5 or 6;
            Reprieve=signature && Countered;
            if (signature) {
                Form=Phase;
                Countered=false;
            }
        }
        Act = style;
        Turn++;
        Time = 0;
        Seat = C;
        Hand = Side;
        Start();
        Sync();
    }
    protected void Commit(Vector2 location)
    {
        if (Host) {
            Mark = location;
            Body.netUpdate = true;
        }
    }
    protected void Sync() { if (Host) Body.netUpdate = true; }
    protected void Look(float dead = 18)
    {
        if (Abs(D.X) > dead) Face = Side;
    }
    protected void Arm(bool enable = true) => Touch = enable && !Returning && Age > 0;
    protected void Prime(float amount) => Charge = Unit(amount);
    protected void Open(float amount) => Exposure = amount;
    protected void Skate(float x, float pace, float grip = .62f, float leap = 0, float step = 9)
        => Lord.StepOnLand(x, pace, grip, leap, step);
    protected void Glide(Vector2 goal, float cap, float acceleration = .14f, float agility = .12f)
    {
        var gap = goal - C;
        Speed = Vector2.Lerp(Speed, UnitVector(gap) * Min(gap.Length() * agility,cap),acceleration);
    }
    protected void Brake(float drag = .85f) => Speed *= drag;
    protected static Vector2 UnitVector(Vector2 d) => d.SafeNormalize(Vector2.UnitY);
    protected static Vector2 Axis(float a) => new(Cos(a),Sin(a));
    protected static Vector2 X(float x,float y) => new(x,y);
    protected static Vector2 Mix(Vector2 a,Vector2 b,float q) => Vector2.Lerp(a,b,Unit(q));
    protected static float Unit(float t) => Math.Clamp(t,0,1);
    protected static float Ratio(float a,float b,float value) => Unit((value-a)/(b-a));
    protected static float Smooth(float u) { u = Unit(u); return u*u*(3-2*u); }
    protected float Ease(float a,float b) => Smooth(Ratio(a,b,Time));
    protected float Rise(float a,float b) => Ratio(a,b,Time);
    protected float Gate(float start,float up,float hold,float end) => Ease(start,up)-Ease(hold,end);
    protected Vector2 Local(float along,float down) => new(along*Face,down);
    protected Vector2 Lead(float frames,float limit,float fall = .4f)
        => P + X(Math.Clamp(V.X*frames,-limit,limit), Math.Clamp(V.Y*frames*fall,-limit*.45f,limit*.45f));

    internal void Draw(SpriteBatch batch,Vector2 camera,Color light)
    {
        var brush = new StormPen(batch, camera, Number, Face, Body.Opacity, Color.Lerp(light,Color.White,.78f));
        Paint(brush);
    }
    internal virtual void Protect(Vector2 camera)
        => CuePocket.Eye(C-camera,Radius+17,Touch ? .94f : .52f);
    internal virtual bool Collides(Vector2 point, Vector2 half)
        => Touch && StormMath.Test(point,half,C-Speed,C,Radius);
    internal virtual bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=b=C; r=0;
        return false;
    }
    internal virtual void Wound(NPC.HitInfo hit)
    {
        if (Main.dedServ || hit.Damage <= 0 || Age - lastHurt < 5 && Body.life > 0) return;
        lastHurt = Age;
        StormStage.Hurt(C,Number,hit,Body.life <= 0);
    }
    internal virtual void Contact(Player player,Player.HurtInfo info)
        => StormStage.Contact(player, info, Speed, Number);

    internal void Send(BinaryWriter w)
    {
        w.Write(Stamp); w.Write(Turn); w.Write((short)Time); w.Write((short)Act);
        w.Write((short)Chain); w.Write((sbyte)Face); w.Write((sbyte)Hand);
        w.Write(Seat.X); w.Write(Seat.Y); w.Write(Aim.X); w.Write(Aim.Y);
        w.Write((short)Sprint); w.Write((short)Air);
        w.Write(Tilt); w.Write(Gait); w.Write(Returning); w.Write(Touch);
        w.Write(Age); w.Write(Charge); w.Write(Exposure);
        Lord.SendFooting(w);
        if(Number>=10){ w.Write(course.X); w.Write(course.Y); w.Write((byte)nextMove); w.Write(Countered); w.Write(Reprieve); w.Write((byte)Form); }
        Write(w);
    }
    internal void Receive(BinaryReader r)
    {
        int stamp = r.ReadInt32();
        if (stamp != Stamp || receivedPhase != Phase) {
            Release();
            Reset();
            lastHurt = -1000;
            receivedPhase = Phase;
        }
        Stamp = stamp; Turn = r.ReadInt32(); Time = r.ReadInt16(); Act = r.ReadInt16();
        Chain = r.ReadInt16(); Face = r.ReadSByte(); Hand = r.ReadSByte();
        Seat = new(r.ReadSingle(),r.ReadSingle()); Aim = new(r.ReadSingle(),r.ReadSingle());
        Sprint = r.ReadInt16(); Air = r.ReadInt16();
        Tilt = r.ReadSingle(); Gait = r.ReadSingle(); Returning = r.ReadBoolean(); Touch = r.ReadBoolean();
        Age=r.ReadInt32(); Charge=r.ReadSingle(); Exposure=r.ReadSingle();
        Lord.ReceiveFooting(r);
        if(Number>=10){ course=new(r.ReadSingle(),r.ReadSingle()); nextMove=r.ReadByte(); Countered=r.ReadBoolean(); Reprieve=r.ReadBoolean(); Form=r.ReadByte(); }
        Read(r);
    }
}
