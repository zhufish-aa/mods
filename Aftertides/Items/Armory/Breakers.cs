using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;

namespace Aftertides;

public abstract partial class WakeFigure
{
    // Boss gifts keep their original item IDs, recipes and atlas cells. Only
    // their attack controller uses WakeTrace.
    static WakeSpec GiftScore(int index, int duration)
    {
        var item = Atlas.Rewards[index];
        return new(item.Key,item.Power,item.Interval,item.Mana,duration,-1,"","");
    }
    static readonly WakeSpec tome = GiftScore(13,26), dawn = GiftScore(16,23);
    protected bool ValidFigure => SwellSlots.Has(Slot) || ShoalSlots.Has(Slot) || BreakwaterSlots.Has(Slot) || Slot is 54 or 64 || FlareSlots.Gift(Slot) || TempestSlots.Has(Slot) || WakeBook.Valid(Slot);
    internal WakeSpec Spec => Slot switch { 48 => hour, 73 => rail, 0 => glaive, 41 => longbow, 80 => BreakwaterSlots.Blade, 82 => BreakwaterSlots.Staff, 15 => lion, 25 => cannon, 70 => solar, 54 => tome, 64 => dawn, _ => ShoalSlots.Score(Slot) ?? TempestSlots.Score(Slot) ?? WakeBook.Arts[Slot] };

    protected void ImpactAudio(string file, Vector2 point, float gain)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Impact/" + file) {
            Volume = gain, PitchVariance = .035f, MaxInstances = 3,
            SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
        },point);
    }

    // Suppress stacked hit flashes and sounds in crowds. Cooldown uses world
    // time so it also works for a minion that loops or changes targets.
    ulong nextStrike;
    void BreakContact(Vector2 point, float tilt)
    {
        if (Main.GameUpdateCount < nextStrike) return;
        nextStrike = Main.GameUpdateCount + 3;
        string name = Slot switch {
            44 => "Clang", 56 => "Drain", 64 => "Rayburst", 54 => "Stardrop", _ => "Talon"
        };
        bool finish = this is WakeTrace trace && trace.FinalStroke;
        bool heavy = finish || Slot == 44 && Verse == 0;
        ImpactAudio(name,point,heavy ? .69f : Slot == 67 ? .39f : .53f);
        if (!Main.dedServ && heavy && Projectile.owner == Main.myPlayer && Glass.Flash > .7f && !Glass.Quiet)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point,Ray(tilt),
                Slot == 64 ? 2.18f : 1.55f,6f,7,850,"Aftertides.Breakers"));
        if (!EffectManager.CanRun) return;
        EffectManager.Play("Breakers/" + name,point,EffectRenderLayer.FrontProjectiles,9,
            Projectile.identity * 79 + Frame).SetRotation(tilt)
            .SetScale(Glass.Flash < .7f || Glass.Quiet ? .72f : finish ? 1.14f : 1);
    }
}

public sealed partial class WakeTrace
{
    readonly record struct StrokeKey(float Angle,float Radius,float Arm,float Lean,float Dip);
    internal static bool IsBreaker(int slot) => slot is 44 or 54 or 56 or 64;
    internal bool FinalStroke => Slot != 44 && !reprise && beat == 2;

    void BreakerLayer(ref EffectInstance fx, string name, int age, Vector2 pivot, float aim, Vector2 scale)
    {
        if (!EffectManager.CanRun) return;
        fx ??= EffectManager.Play("Breakers/" + name,pivot,EffectRenderLayer.FrontProjectiles,6,FluxSeed(),age);
        float alpha = Projectile.owner == Main.myPlayer ? 1 : .71f;
        if (Glass.Quiet) alpha *= .82f;
        fx.SetPosition(pivot).SetRotation(aim).SetScale(new Vector3(scale,1))
            .SetColor(new Color(255,255,255,(int)(255 * alpha * Opacity)));
    }

    void BreakerAttack(Player owner)
    {
        int t = Frame - 1;
        var (name, bars, keys, wind) = Slot switch {
            44 => ("Brimstone",BrimstonePath,BrimstoneKeys,"Chainwind"),
            56 when reprise => ("Bloodwheel",BloodwheelPath,BloodwheelKeys,"Hurl"),
            56 when beat == 0 => ("Hooklift",HookliftPath,HookliftKeys,"Sickle"),
            56 when beat == 1 => ("Rend",RendPath,RendKeys,"Rip"),
            56 => ("Reaping",ReapingPath,ReapingKeys,"Harvest"),
            64 when beat == 0 => ("Sunfall",SunfallPath,SunfallKeys,"Hew"),
            64 when beat == 1 => ("Sunsurge",SunsurgePath,SunsurgeKeys,"Vault"),
            64 => ("Daystar",DaystarPath,DaystarKeys,"Decimate"),
            54 when beat == 2 => ("Starfall",StarfallPath,FolioKeys,"Riffle"),
            _ => ("Bolide",BolidePath,FolioKeys,"Riffle")
        };
        if (t >= bars.Length) return;
        var key = keys[System.Math.Min(t,keys.Length-1)];
        var axis = Ray(angle + Facing*key.Angle);
        if (owner.itemAnimation > 0 && WakeGrip.Matches(owner.HeldItem,Slot))
            owner.GetModPlayer<WakeGrip>().Sample(Slot,Frame,axis,key.Radius-14,
                new Vector3(angle+Facing*key.Arm,Facing*key.Lean,key.Dip),
                Slot == 56 && reprise && t is >= 4 and < 16);
        if (t == 0) ImpactAudio(wind,Origin,FinalStroke ? .58f : .48f);
        if (Slot == 44 && t is 5 or 13) ImpactAudio(t == 5 ? "Whiplash" : "Winch",At(91),.50f);
        if (Slot == 64 && t == (beat == 0 ? 8 : beat == 1 ? 6 : 10)) ImpactAudio("Fault",At(137),FinalStroke ? .57f : .38f);
        if (Slot == 56 && reprise && t == 16) ImpactAudio("Winch",Origin,.26f);

        Vector2 pivot = Origin, scale = new(1,Facing);
        float aim = angle;
        if (Slot == 54) {
            // Gravity is world vertical even when casting overhead. Only the
            // pages move with the player after the casting point is chosen.
            pivot = Focus;
            aim = 0;
            scale = new(beat == 1 ? -Facing : Facing,1);
            if (t == 2) ImpactAudio("Descent",pivot,FinalStroke ? .59f : .41f);
            if (t < 12) BreakerLayer(ref jetAux,"Folio",t,owner.MountedCenter+axis*key.Radius,0,scale);
        }
        if (Slot == 56 && reprise)
            pivot = t < 4 ? Origin : Vector2.Lerp(anchor,Origin,Ease((t-10)/6f));
        JetTrace(bars,t,pivot,aim,scale,Vector2.Zero);
        BreakerLayer(ref jet,name,t,pivot,aim,scale);
    }
}

public sealed partial class WakeFriend
{
    EffectInstance bird;
    Vector2 approach;
    int flightSide, quarry = -1;
    void Falcon(Player p, NPC target, int tick)
    {
        bool chase = target != null;
        int t = chase ? Frame-1 : tick%24;
        int selected = target?.whoAmI ?? -1;
        if (t == 0 || selected != quarry || flightSide == 0) {
            if (chase && selected != quarry) {
                // Ease into the first bank from the actual position. The blend
                // ends before the first damaging sweep. Keep the same bank
                // across loops even if the owner crosses the target.
                flightSide = target.Center.X >= p.Center.X ? 1 : -1;
                approach = Projectile.Center - target.Center - FlightPath[0]*new Vector2(flightSide,1);
            } else approach = Vector2.Zero;
            quarry = selected;
            bird?.Stop();
            bird = null;
        }
        if (!chase) flightSide = p.direction;
        Vector2 pivot = chase ? target.Center : Projectile.Center;
        Vector2 scale = new(flightSide,1);
        if (chase) {
            pivot += approach * (1-Ease(t/6f));
            var next = pivot + FlightPath[t]*scale;
            Vector2 delta = next - Projectile.Center;
            Projectile.velocity = delta.SafeNormalize(Vector2.Zero)*Min(45,delta.Length());
            Projectile.Center = next;
            // Only the swept shoulder and claws do damage, never the wake.
            if (t is >= 7 and <= 13 or >= 21 and <= 28)
                Thread(pivot + FlightPath[t-1]*scale,next,36);
            if (t is 5 or 20) ImpactAudio("Stooped",next,.34f);
        }
        if (p.itemAnimation > 0 && WakeGrip.Matches(p.HeldItem,Slot)) {
            int age = System.Math.Max(0,p.itemAnimationMax-p.itemAnimation);
            float lift = -.24f-.89f*Sin(PI*Sat(age/14f));
            float a = p.direction < 0 ? PI-lift : lift;
            p.GetModPlayer<WakeGrip>().Sample(Slot,age+1,Ray(a),58,new Vector3(a,.16f*p.direction,2));
            if (age == 0 && Projectile.minionPos == 0) ImpactAudio("Falconry",p.Center,.42f);
        }
        if (!EffectManager.CanRun) return;
        bird ??= EffectManager.Play(chase ? "Breakers/Stooping" : "Breakers/Soaring",
            pivot,EffectRenderLayer.FrontProjectiles,6,Projectile.identity+tick-t,t);
        bird.SetPosition(pivot).SetScale(new Vector3(scale,1))
            .SetColor(new Color(255,255,255,Projectile.owner == Main.myPlayer ? 255 : 172));
    }
    protected override bool DrawCustomVFX(Vector2 camera,float ink,bool quiet) =>
        Slot == 67 && bird?.IsAlive() == true || AnimatedPet && familiar?.IsAlive() == true;
    public override void OnKill(int timeLeft) { bird?.Stop(); familiar?.Stop(); if(Crest.Pet(Slot))CrestRelease(); }
}
