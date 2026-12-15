using Microsoft.Xna.Framework;
using Terraria.ModLoader;
namespace Aftertides;

// All three instrumental trios keep the host in ai[0]. Numbering of the
// adventure is untouched; they synchronize at the same phase cancellation.
public abstract class CantataNote:ModProjectile
{
    public virtual string Voice=>Name;
    public virtual bool Live=>CanDamage()!=false;
    public virtual bool Warning=>!Live;
    public virtual bool Clearable=>false;
    internal virtual void Protect(Vector2 camera){
        if(!Live&&!Warning)return;
        var center=Projectile.Center-camera;
        CuePocket.Guard(center-Projectile.velocity*2,center,MathHelper.Clamp(Projectile.width*.65f+12,16,85),Live?.86f:.68f);
    }
}
public abstract partial class TideLord
{
    partial void Canticle();
    partial void CanticleInk(Vector2 camera,bool front);
    partial void Masque();
    partial void MasqueInk(Vector2 camera,bool front);
    partial void Zenith();
    partial void ZenithInk(Vector2 camera,bool front);
    internal bool NewChamber=>Index is >=10 and <=18;
    internal void ChamberDance(){
        if(Index<13)Canticle();
        else if(Index<16)Masque();
        else Zenith();
    }
    internal void ChamberInk(Vector2 camera,bool front){
        if(Index<13)CanticleInk(camera,front);
        else if(Index<16)MasqueInk(camera,front);
        else ZenithInk(camera,front);
    }
}
