using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// These attacks are fixed to the place a blade passed, the ship dropped
// its charge or the bell marked. No tracking during the visible fuse.
internal enum Hazard { Aftercut, Sounder, Powder, Balefire, Crystal, Deck, AirMine }

public sealed class StrikeLane : ModProjectile
{
    public override string Texture => "Aftertides/Assets/FX/Pixel";
    Hazard Kind => (Hazard)(int)Projectile.ai[0];
    bool Mine => Kind is Hazard.Powder or Hazard.AirMine;
    Watch Tide => (Watch)(int)Projectile.ai[1];
    int Age => (int)Projectile.ai[2];
    int Windup => Kind switch {
        Hazard.Aftercut => 34, Hazard.Sounder => 37, Hazard.Balefire => 27,
        Hazard.Crystal => 42, Hazard.Deck => 23, _ => 29
    };
    int Window => Kind switch {
        Hazard.Aftercut => 5, Hazard.Sounder => 7, Hazard.Powder or Hazard.AirMine => 8,
        Hazard.Balefire => 12, Hazard.Crystal => 13, _ => 9
    };
    int Face => Projectile.velocity.X<0 ? -1 : 1;
    Vector2 Origin => Kind==Hazard.Aftercut ?
        Projectile.Center-Vector2.UnitX*(Face*Projectile.width*.5f) : Projectile.Bottom;
    Color Hue => Kind switch {
        Hazard.Aftercut or Hazard.Balefire => new Color(105,255,187),
        Hazard.Sounder => new Color(122,228,255),
        Hazard.Crystal => new Color(166,206,255),
        _ => new Color(255,165,53)
    };
    EffectInstance cue,burst;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=12;
        Projectile.hostile=true;
        Projectile.penetrate=-1;
        Projectile.tileCollide=false;
        Projectile.ignoreWater=true;
        Projectile.aiStyle=-1;
        Projectile.timeLeft=100;
        Projectile.netImportant=true;
    }
    public override bool ShouldUpdatePosition() => false;
    public override bool? CanDamage() => Age<Windup || Age>=Windup+Window ? false : null;
    public override bool? CanHitNPC(NPC n) => false;
    public override bool CanHitPlayer(Player p)
    {
        if (CanDamage()==false || Tide!=Watch.Calm && (!HarbourWorld.OnDeck(p) || HarbourWorld.Paused))
            return false;
        var box=Projectile.Hitbox;
        var point=Vector2.Clamp(p.Center,box.TopLeft(),box.BottomRight()-Vector2.One);
        return Collision.CanHitLine(Projectile.Center,1,1,point,1,1) &&
            Collision.CanHitLine(point,1,1,p.Center,1,1);
    }

    // Send the measured span, not the source NPC slot. The boss can move,
    // change phase or leave the screen between the mark and the release.
    static void Create(Entity source,Hazard hazard,Watch tide,Vector2 centre,int damage,
        float span,int side,int offset)
    {
        if (!HarbourWorld.Authority || span<5 || !WorldGen.InWorld((int)centre.X/16,(int)centre.Y/16,12))return;
        int who=Projectile.NewProjectile(source.GetSource_FromAI(),centre,new Vector2(side*span/64,0),
            ModContent.ProjectileType<StrikeLane>(),damage,2,Main.myPlayer,(int)hazard,(int)tide,-offset);
        if ((uint)who<Main.maxProjectiles && Main.projectile[who].ModProjectile is StrikeLane lane)
            lane.Size();
    }
    static int Power(NPC n) => Math.Max(1,(int)Round(n.damage/(Main.masterMode?6f:Main.expertMode?4f:2f)));
    static Watch Fleet(NPC n) => n.ModNPC is SeaWarden { Finale: true } ? HarbourWorld.Season : Watch.Calm;

    internal static void Sever(NPC n,Vector2 start,Vector2 end)
    {
        int side=Math.Sign(end.X-start.X);
        float length=Abs(end.X-start.X);
        if (length<64 || Abs(end.Y-start.Y)>4 || !HarbourWorld.Authority)return;
        Create(n,Hazard.Aftercut,Fleet(n),(start+end)*.5f,Power(n),length,side,0);
    }
    // An open-air storm needs no solid ground. Trace both directions from
    // the target's altitude. A roof or overhang truncates the actual bolt.
    internal static void Ring(NPC n,Vector2 point,int stagger=0)
    {
        if (!HarbourWorld.Authority)return;
        int Distance(int sign,int limit) {
            int h=0;
            for (;h<limit;h+=4) {
                var pos=point+new Vector2(-10,sign*h-(sign<0?4:0));
                if (Collision.SolidCollision(pos,20,4))break;
            }
            return h;
        }
        int up=Distance(-1,340),down=Distance(1,135);
        if (up+down<80)return;
        Create(n,Hazard.Sounder,Watch.Calm,point+Vector2.UnitY*((down-up)*.5f),Power(n),up+down,1,stagger);
    }
    // A mine stops near the altitude fixed when the ship banked. A
    // wall, a low ceiling or a deck takes priority over the air fuse.
    internal static bool Suspend(Projectile p,int row)
    {
        if(row<=0 || p.Bottom.Y<row*16+22)return false;
        var at=new Vector2(p.Center.X,row*16-10);
        if(!WorldGen.InWorld((int)at.X/16,row,20) ||
            Collision.SolidCollision(at-new Vector2(31,32),62,64))return false;
        Create(p,Hazard.AirMine,(Watch)(int)p.ai[1],at,p.damage,64,p.velocity.X<0?-1:1,0);
        return true;
    }

    // Only spawn deck effects where the ground is intact and there is free
    // space for the player to see the strike. All coordinates are world px.
    internal static void Plant(Entity source,Vector2 at,Hazard hazard,int offset=0,int face=1)
    {
        if (!HarbourWorld.Authority)return;
        int x=(int)at.X/16, y=(int)at.Y/16;
        int width=hazard switch { Hazard.Powder=>62, Hazard.Crystal=>26, Hazard.Deck=>44, _=>34 };
        int max=hazard switch { Hazard.Powder=>64, Hazard.Crystal=>84, Hazard.Deck=>26, _=>123 };
        for(int nudge=0;nudge<=7;nudge++) {
            // Prefer the actual landing row at a closely spaced platform.
            int i=y+(nudge<=2 ? -nudge : nudge-2);
            if (!WorldGen.InWorld(x,i,20) || !HarbourFloor.Support(x,i) || WorldGen.SolidTile(x,i-1))continue;
            int floor=i*16,h=0;
            for(;h<max;h+=2)
                if (Collision.SolidCollision(new Vector2(at.X-width*.5f,floor-h-2),width,2))break;
            if(h<Math.Min(30,max))continue;
            Vector2 centre=new(at.X,floor-h*.5f);
            if(source is NPC n)Create(n,hazard,Fleet(n),centre,Power(n),h,face,offset);
            else if(source is Projectile p)Create(p,hazard,(Watch)(int)p.ai[1],centre,p.damage,h,face,offset);
            return;
        }
    }

    void Size()
    {
        int h=Math.Max(5,(int)Round(Abs(Projectile.velocity.X)*64));
        var (width,height)=Kind switch {
            Hazard.Aftercut => (h,24), Hazard.Sounder => (20,h), Hazard.Powder or Hazard.AirMine => (62,h),
            Hazard.Crystal => (26,h), Hazard.Deck => (44,h), _ => (34,h)
        };
        if(Projectile.width!=width || Projectile.height!=height)Projectile.Resize(width,height);
    }

    public override void AI()
    {
        var p=Projectile;
        if (Othersea.Active || Tide!=Watch.Calm && (HarbourWorld.Season!=Tide || HarbourWorld.Paused) ||
            Tide==Watch.Calm && Atlas.Busy()) {
            cue?.Stop(); burst?.Stop(); p.active=false; return;
        }
        Size();
        p.ai[2]++;
        if (Age>=Windup+Window+17) {p.Kill();return;}
        if (Age<0 || Main.dedServ)return;
        if(Age==1 && EffectManager.CanRun && Kind is Hazard.Aftercut or Hazard.Sounder) {
            cue=Foredeck.Emit(Kind==Hazard.Aftercut?"Incision":"Leader",Origin,
                EffectRenderLayer.FrontProjectiles,9,p.identity).SetScale(Kind==Hazard.Aftercut ?
                    new Vector3(Face*p.width/320f,1,1) : new Vector3(1,p.height/360f,1));
        }
        if (Age==Windup)Release();
        if (Age<=Windup+Window)
            Lighting.AddLight(p.Center,Hue.ToVector3()*((Age<Windup?.15f:.65f)*Glass.Flash));
        if (Age==Windup-17 && (Kind==Hazard.Sounder || Mine))
            DeckSound.Play(Kind==Hazard.Sounder?"Tension":"Latch",Origin,.37f);
        if (Age==Windup-16 && !Glass.Quiet && EffectManager.CanRun &&
            (Mine || Kind is Hazard.Balefire or Hazard.Crystal)) {
            cue=Foredeck.Emit(Kind==Hazard.Crystal?"Nacre":Mine?"Fuse":"Pilot",
                Origin-Vector2.UnitY*4,EffectRenderLayer.FrontProjectiles,7,p.identity)
                .SetRotation(-PI*.5f).SetScale(Mine ? .8f:.68f);
        }
    }
    void Release()
    {
        cue?.Stop();
        var p=Projectile;
        (string fx,string sound,float gain,Vector3 scale)=Kind switch {
            Hazard.Aftercut => ("Sever","Shear",.88f,new Vector3(Face*p.width/320f,1,1)),
            Hazard.Sounder => ("Thunder","Squall",.79f,new Vector3(1,p.height/360f,1)),
            Hazard.Balefire => ("Pyre","Torch",.52f,new Vector3(Face,p.height/122f,1)),
            Hazard.Crystal => ("Prism","Salt",.5f,new Vector3(Face,p.height/84f,1)),
            Hazard.Deck => ("Hew","Rivet",.58f,new Vector3(Face,p.height/26f,1)),
            _ => ("PowderKeg","Depth",.72f,new Vector3(Face,p.height/64f,1))
        };
        if(EffectManager.CanRun)
            burst=Foredeck.Emit(fx,Origin,EffectRenderLayer.FrontProjectiles,9,p.identity).SetScale(scale);
        DeckSound.Play(sound,Origin,gain);
    }

    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        if (target.whoAmI!=Main.myPlayer || info.Damage<=0)return;
        var at=Rectangle.Intersect(Projectile.Hitbox,target.Hitbox).Center.ToVector2();
        string fx=Kind switch {
            Hazard.Aftercut=>"Point", Hazard.Balefire=>"Snuff",
            Hazard.Sounder or Hazard.Crystal=>"Shatter", _=>"Dent"
        };
        Foredeck.Play(fx,at,Kind==Hazard.Aftercut?Face*Vector2.UnitX:-Vector2.UnitY,.92f);
        DeckSound.Play(Kind==Hazard.Aftercut?"Nick":Kind==Hazard.Sounder?"Shiver":"Rivet",at,.46f);
    }

    public override void OnKill(int timeLeft)
    {
        cue?.Stop();
        if (Age<Windup+Window)burst?.Stop();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if(Age<0 || Age>=Windup+Window)return false;
        var b=Main.spriteBatch;
        var p=Projectile;
        var at=Origin-Main.screenPosition;
        float k=Math.Clamp(Age/(float)Windup,0,1);
        bool active=Age>=Windup;
        Color hue=Hue;
        // Guaranteed, material-independent anticipation, also for clients
        // running without a native renderer. Never mark a larger damage lane.
        Vector2 a,axis;
        if(Kind==Hazard.Aftercut){a=at;axis=Vector2.UnitX*(Face*p.width);}
        else if(Kind==Hazard.Sounder || active){a=at;axis=-Vector2.UnitY*p.height;}
        else {a=at-new Vector2(p.width*.5f,2);axis=new Vector2(p.width,0);}
        if (active && burst?.IsAlive()==true || !active && cue?.IsAlive()==true &&
            Kind is Hazard.Sounder or Hazard.Aftercut)return false;
        if (!active && Kind==Hazard.AirMine) {
            var mine=Ink.Art("Harbour/Shell");
            b.Draw(mine,at-Vector2.UnitY*5,null,Color.White,MathHelper.PiOver2,mine.Size()*.5f,1,SpriteEffects.None,0);
        }
        if(active) {
            float w=Kind==Hazard.Aftercut?p.height:p.width;
            Ink.Line(b,a,a+axis,w,new Color(hue.R,hue.G,hue.B)*.68f);
            Ink.Line(b,a,a+axis,w*.48f,Ink.Add(Color.White,.73f*Glass.Flash));
        } else {
            float width=Kind is Hazard.Sounder or Hazard.Aftercut?1.25f:2.5f;
            Ink.Line(b,a,a+axis,width+2,new Color(20,20,32)*(.36f+.36f*k));
            Ink.Line(b,a,a+axis,width,hue*(.48f+.43f*k));
            var mid=a+axis*(Kind==Hazard.Sounder?.12f:.5f);
            Ink.Haze(b,mid,hue,.45f*Glass.Flash,14+13*k);
            float trim=k*k*.47f;
            Ink.Line(b,a+axis*trim,a+axis*(1-trim),1.5f,Ink.Add(Color.White,k*Glass.Flash));
            if(k>.73f)Ink.Cross(b,mid,hue,7+6*k,(k-.73f)*2.85f*Glass.Flash,0);
        }
        return false;
    }
}
