using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

internal abstract partial class StormFight
{
    // Lunar wings, hover, mounts and short dashes have very different
    // instantaneous velocities. Separate the athlete's course from a
    // fresh juke. The latter should beat an attack that's already committed.
    Vector2 course;
    protected Vector2 Course=>course;
    protected float WakeVelocity=>Smooth(Ratio(6,14,Abs(course.X)));
    protected bool Sailing=>Abs(course.X)>8.1f || Abs(course.Y)>6.3f;
    protected int FarSide=>Abs(course.X)>7.3f ? Math.Sign(course.X):-Hand;
    protected static Vector2 LimitLength(Vector2 v,float maximum)
        =>v.LengthSquared()>maximum*maximum?UnitVector(v)*maximum:v;
    void SamplePlayer()
    {
        var sample=LimitLength(V,23);
        course=Vector2.Lerp(course,sample,Vector2.Dot(course,sample)<0?.21f:.155f);
    }
    protected Vector2 Estimate(float frames,float max=715,float vertical=.79f)
        =>P+LimitLength(X(course.X,course.Y*vertical)*frames,max);

    // Fly to a flank in the moving frame. This is navigation only. No
    // active hitbox uses this to follow a player after the attack releases.
    protected void GlideAt(Vector2 offset,float cap=42,float response=.24f)
    {
        var err=P+offset-C;
        var closing=LimitLength(err*.135f,cap*.82f);
        var velocity=LimitLength(course+closing,cap);
        Speed=Vector2.Lerp(Speed,velocity,response);
    }
    protected void DriftWith(Vector2 basis,float drag=.68f)
        =>Speed=Vector2.Lerp(basis,Speed,drag);

    // A projectile may inherit the velocity of the cast. Both inputs
    // are sampled once, and neither changes after launch.
    protected static Vector2 LaunchVelocity(Vector2 relative,Vector2 basis,float top=29)
        =>LimitLength(relative+basis,top);
    protected virtual int AfterChase()=>Opening();
}
