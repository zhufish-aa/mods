using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class WakeTrace
{
    EffectInstance undertow, spent;
    internal static bool Recast(int slot) => slot is 34 or 42 or 49 or 74 or 78;

    // These are the distances from the shoulder to the centre of each
    // weapon's muzzle. WakeGrip fits the held artwork to this exact endpoint.
    internal static float Muzzle(int slot) => slot switch {
        34 => 58, 42 => 59, 49 => 52, 74 => 61, 78 => 66, _ => 0
    };

    void UndertowAttack()
    {
        int t = Frame - 1;
        float barrel = Muzzle(Slot);
        Vector2 source = At(barrel);
        Vector2 pivot = source;
        float rotation = angle;
        int start = 0;
        string project;
        switch (Slot) {
            case 34 when reprise: {
                project = "FlameJet";
                float r = Jet[t];
                if (r > 18) {
                    Thread(source, source+D*r, 24);
                    Thread(source+D*(r*.5f), source+D*(r*.88f), 53);
                }
                Pin(source+D*r, .8f, angle);
                break;
            }
            case 34 when t < 12: {
                project = "Fireball";
                // Allow a close-range cast to detonate inside the staff's length.
                pivot = L(source, Focus, (t+1)/12f);
                Thread(L(source, Focus, t/12f), pivot, 25);
                Pin(pivot, .91f, angle);
                break;
            }
            case 34: {
                project = "Inferno";
                pivot = Focus;
                rotation = 0;
                start = 12;
                float r = 19 + 81*Ease((t-12)/9f);
                if (t <= 24) {
                    // A filled burst with no live edge after the fire dissipates.
                    for (int i=-4; i<=4; i++) {
                        float y = r*i/5;
                        float half = Sqrt(r*r-y*y);
                        var at = Focus+Vector2.UnitY*y;
                        Thread(at-Vector2.UnitX*half,at+Vector2.UnitX*half,r*.42f);
                    }
                }
                Pin(Focus, 1.05f, angle);
                break;
            }
            case 42: {
                // A world-vertical strike advances along the ground. The three
                // real bolt paths also drive the client effect, including flips.
                project = "Thunder";
                pivot = Focus;
                rotation = 0;
                int strike = System.Math.Min(2,t/10);
                int age = t-10*strike;
                Vector2 at = Focus;
                foreach (var v in Bolts[strike]) {
                    var next = Focus+new Vector2(D.X<0 ? -v.X : v.X, v.Y);
                    if (age is >=3 and <=6 && at!=Focus) Thread(at,next,18);
                    at = next;
                }
                if (age is >=3 and <=7) Thread(at-Vector2.UnitX*43,at+Vector2.UnitX*43,40);
                Pin(at, 1.1f, -PI/2);
                break;
            }
            case 49: {
                project = Verse == 0 ? "Sandshot" : "Volley";
                start = Verse * Spec.Repeat;
                if (t>=18) break;
                foreach (var v in ShotStep[Verse]) {
                    Vector2 step = D*v.X+N*v.Y;
                    Vector2 tip = source+step*(1+t%9);
                    Thread(tip-step,tip,13);
                    Pin(tip,.53f,step.ToRotation());
                }
                break;
            }
            case 74: {
                project = Verse == 0 ? "Frostfire" : "EmberLance";
                start = Verse * Spec.Repeat;
                if (t>=24) break;
                int k = t%12;
                var tip = source+D*Spear[k].X;
                Thread(source+D*(k==0?0:Spear[k-1].X),tip,Verse==0?21:32);
                Pin(tip,.88f,angle,Verse==0?3:4);
                break;
            }
            default: {
                project = "Tidewall";
                if (t>=Wave.Length) break;
                var head = source+D*Wave[t].X;
                float height = Wave[t].Y;
                if (t==0) ImpactAudio("JetCast",source,.53f);
                if (t==Spec.Repeat) ImpactAudio("JetBack",head,.36f);
                Thread(head-N*height*.75f,head+N*height*.63f,54);
                if (t>0) Thread(source+D*Wave[t-1].X,head,32);
                Pin(head-N*height*.47f,1,angle);
                break;
            }
        }
        // The previous handle may finish shedding particles in world space.
        // Never move the previous cast to the second muzzle or detonation.
        if (!EffectManager.CanRun) return;
        if (undertow==null || t==start) {
            spent = undertow;
            undertow=EffectManager.Play("Undertow/"+project,pivot,
                EffectRenderLayer.FrontProjectiles,6,FluxSeed(start),t-start);
        }
        undertow.SetPosition(pivot).SetRotation(rotation);
        if (Slot==42 || Slot==78)
            undertow.SetScale(Slot==42 ? new Vector3(D.X<0?-1:1,1,1) : new Vector3(1,D.X<0?-1:1,1));
        float weight = Projectile.owner==Main.myPlayer ? 1 : .74f;
        undertow.SetColor(new Color(255,255,255,(int)(255*weight*Opacity)));
    }

    internal bool PlayContact(Vector2 point,float tilt)
        => IsRush(Slot) ? RushContact(point,tilt) : IsImpact(Slot) ? ImpactContact(point,tilt) : IsJet(Slot) ? JetContact(point,tilt) : IsSurge(Slot) ? SurgeContact(point,tilt) :
            IsOverture(Slot) ? OvertureContact(point,tilt) : UndertowContact(point,tilt);

    bool UndertowContact(Vector2 point,float tilt)
    {
        if (undertow?.IsAlive()!=true) return false;
        if (Frame-lastContact<3) return true;
        lastContact=Frame;
        if (Slot==78) ImpactAudio("HydroBurst",point,.43f);
        string key = Slot switch {
            34 => "Cinders", 42 => "Rain", 49 => "Silica",
            74 => Verse==0 ? "Spindrift" : "Cinders", _ => "SaltSpray"
        };
        return EffectManager.Play("Undertow/"+key,point,EffectRenderLayer.FrontProjectiles,
            9,FluxSeed(Frame)).SetRotation(tilt).IsAlive();
    }
}
