using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.BreakwaterDyes;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Observe only a materialised vanilla hazard, after its own draw. Never enumerate
// wiring or pressure plates. A sync-only / unidentified spawn is intentionally
// not inferred from its sprite, owner, position, or a nearby switch.
public sealed class TrapTrace:GlobalProjectile
{
    public override bool InstancePerEntity=>true;
    Vector2[] seen;
    Vector2 origin,impulse;
    uint fired,last;
    int count;
    bool burst,linked,controller;

    public override GlobalProjectile Clone(Projectile from,Projectile to)
    {
        // A duplicate does not inherit the original firing event.
        var copy=(TrapTrace)base.Clone(from,to);
        copy.seen=null;copy.count=0;copy.linked=copy.controller=copy.burst=false;
        return copy;
    }

    static bool TypeOf(int id,out Backwash kind)
    {
        kind=id switch{
            ProjectileID.PoisonDart or ProjectileID.PoisonDartTrap or ProjectileID.VenomDartTrap or
                ProjectileID.SpearTrap=>Backwash.Dart,
            ProjectileID.SpikyBallTrap=>Backwash.Ball,
            ProjectileID.Boulder or ProjectileID.BouncyBoulder or ProjectileID.LifeCrystalBoulder=>Backwash.Boulder,
            ProjectileID.FlamethrowerTrap or ProjectileID.FlamesTrap or ProjectileID.GeyserTrap=>Backwash.Jet,
            _=>default
        };
        return kind!=default;
    }

    public override bool AppliesToEntity(Projectile p,bool lateInstantiation)=>TypeOf(p.type,out _);

    static bool Native(Projectile p)=>p.ModProjectile==null&&p.trap&&p.hostile&&p.damage>0;

    internal static bool Recognize(Projectile p,out Backwash kind)=>
        TypeOf(p.type,out kind)&&Native(p)&&p.TryGetGlobalProjectile<TrapTrace>(out var trace)&&trace.linked;

    // A geyser expands beyond the player's head in the very first Update.
    // Its centre at that instant is NOT the flank the jet entered through.
    internal static Vector2 Incoming(Projectile p)=>
        p.type==ProjectileID.GeyserTrap&&p.TryGetGlobalProjectile<TrapTrace>(out var trace)&&trace.linked?
        trace.origin:p.Center;

    public override void OnSpawn(Projectile p,IEntitySource source)
    {
        seen=null;count=0;linked=controller=burst=false;
        if(!EncounterOptics.On||!TypeOf(p.type,out var kind)||p.ModProjectile!=null||!p.trap||p.damage<=0)return;
        if(source is EntitySource_Wiring wiring){
            var cell=wiring.TileCoords;
            if(!WorldGen.InWorld(cell.X,cell.Y,1))return;
            var tile=Main.tile[cell.X,cell.Y];
            if(!tile.HasTile||p.type==ProjectileID.FlamesTrap)return;
            int expected=p.type switch {ProjectileID.GeyserTrap=>TileID.GeyserTrap,
                ProjectileID.Boulder=>TileID.BoulderStatue,_=>TileID.Traps};
            if(tile.TileType!=expected)return;
            // The vanilla flame mechanism is a non-hostile, invisible emitter
            // (187). Its actual damage comes from native children (188).
            if(p.type==ProjectileID.FlamethrowerTrap){controller=EncounterOptics.ClearWater();return;}
        }else if(p.type==ProjectileID.FlamesTrap){
            if(source is not EntitySource_Parent {Entity: Projectile parent}||!parent.active||
               parent.type!=ProjectileID.FlamethrowerTrap||!parent.TryGetGlobalProjectile<TrapTrace>(out var fire)||
               !fire.controller)return;
        }else if(kind!=Backwash.Boulder||source is not EntitySource_TileBreak broken||
                 !WorldGen.InWorld(broken.TileCoords.X,broken.TileCoords.Y,1))return;
        if(!Native(p)||!EncounterOptics.ClearWater())return;
        linked=true;
        origin=p.Center;
        impulse=p.velocity.SafeNormalize(-Vector2.UnitY);
        fired=last=Main.GameUpdateCount;
    }

    static bool InSight(Vector2 p)=>p.X>=0&&p.X<Main.screenWidth&&p.Y>=0&&p.Y<Main.screenHeight;

    public override void PostDraw(Projectile shot,Color lightColor)
    {
        if(!linked)return;
        if(!EncounterOptics.On||!Native(shot)||!TypeOf(shot.type,out var kind)){linked=false;seen=null;return;}
        var camera=Main.screenPosition;
        Vector2 p=shot.Center-camera;
        if(!InSight(p)||shot.hide||shot.alpha>=240||lightColor.R+lightColor.G+lightColor.B<72||
           Main.LocalPlayer.dead||!Main.LocalPlayer.active||!EncounterOptics.ClearWater()){
            count=0;burst=false;return;
        }
        // No trail cache for opt-out, hidden carriers or invisible flames.
        seen??=new Vector2[9];
        uint now=Main.GameUpdateCount;
        uint age=unchecked(now-fired);
        if(count==0){
            // Entering view half way along the flight is not a new launch.
            burst=age<=1&&InSight(origin-camera)&&Vector2.DistanceSquared(origin,shot.Center)<52*52;
        }else if(unchecked(now-last)>3||Vector2.DistanceSquared(shot.Center,seen[0])>80*80){
            count=0;burst=false;
        }
        if(count==0||now!=last){
            int end=Math.Min(count,seen.Length-1);
            for(int i=end;i>0;i--)seen[i]=seen[i-1];
            count=Math.Min(count+1,seen.Length);
        }
        last=now;seen[0]=shot.Center;
        var shade=ImpactInk.Dye(kind);
        // Different mechanisms store energy differently. The bounce stretches
        // at each turn; crystal shears on facets; hot jets billow at the tip.
        var motion=shot.type switch {
            ProjectileID.BouncyBoulder=>BranchLaw.Bell,
            ProjectileID.LifeCrystalBoulder=>BranchLaw.Ratchet,
            ProjectileID.GeyserTrap=>BranchLaw.Lung,
            ProjectileID.SpearTrap=>BranchLaw.Scythe,
            ProjectileID.SpikyBallTrap=>BranchLaw.Ratchet,
            ProjectileID.FlamesTrap=>BranchLaw.Cinder,
            ProjectileID.Boulder=>BranchLaw.Flint,
            _=>BranchLaw.Spur
        };
        bool hot=kind==Backwash.Jet,rock=kind==Backwash.Boulder;
        float light=Unit((255-shot.alpha)/180f)*Unit((lightColor.R+lightColor.G+lightColor.B)/367f);
        float phase=(now%1200)*.061f;
        float width=kind switch{Backwash.Jet=>17,Backwash.Boulder=>24,Backwash.Ball=>16,_=>14};
        if(burst&&age<12&&InSight(origin-camera))
            Muzzle(origin-camera,impulse,kind,shade,motion,(int)age,0x44af0000+shot.whoAmI*4,light);
        if(count<2)return;
        Span<Vector2> path=stackalloc Vector2[9];
        int n=Math.Min(count,Glass.Quiet?4:9);
        for(int i=0;i<n;i++)path[i]=seen[i]-camera;
        var d=(path[0]-path[1]).SafeNormalize(impulse);
        if((path[0]-path[1]).LengthSquared()<.16f)return;
        float tone=EaseOutExpo((count-1)/6f)*light;
        TideFX.Trail(path[..n],width,shade,(rock?.47f:.68f)*Glass.Flash*tone,phase,.08f);
        if(rock){
            Joint(motion,tone,false,Sigil.SmokePuff,p-d*9+Vector2.UnitY*9,26,18,Angle(d),Stone,.38f*tone,phase);
            Joint(motion,tone,true,Sigil.Fissure,p-d*12+Vector2.UnitY*6,11,22,Angle(d)+.39f,Stone,.51f*tone,phase,.15f);
        }else if(hot){
            Joint(motion,tone,false,Sigil.Foam,p-d*4,13,22,Angle(d)+.68f,Melt,.67f*tone,phase);
            if(!Glass.Quiet){
                for(int i=1;i<n-1;i++){
                    float u=i/(float)(n-1);
                    float curl=motion==BranchLaw.Cinder?Sin(phase*4-8*u):Cos(phase*2-4*u);
                    path[i]+=Normal(d)*(Sin(PI*u)*curl*4.87f);
                }
                TideFX.Trail(path[..n],6,Gilt,.39f*Glass.Flash*tone,-phase*.48f,.18f);
            }
        }else if(kind==Backwash.Ball){
            Joint(BranchLaw.Ratchet,tone,true,Sigil.SlashArc,p-d*2,14,20,Angle(d)+shot.rotation,Iron,.67f*tone,phase,.12f,true);
        }else{
            if(!Glass.Quiet)TideFX.Trail(path[..n],6,Brine,.42f*Glass.Flash*tone,-phase*.64f,.2f);
            Joint(motion,tone,false,Sigil.SharpSpark,p,20,8,Angle(d),Iron,.69f*tone,phase);
        }
    }

    static void Muzzle(Vector2 p,Vector2 d,Backwash kind,Spectrum hue,BranchLaw motion,int age,int key,float light)
    {
        bool heavy=kind==Backwash.Boulder;
        float expansion=EaseOutExpo((age+1)/10f),fade=EaseInOutQuint(age/12f),flow=age*.069f;
        float strength=light*(1-fade);
        float size=heavy?38:27;
        float a=Angle(d);
        Joint(motion,expansion,false,Sigil.SmokePuff,p,size*1.28f*expansion,size*.83f*expansion,a,hue,.5f*strength,flow,fade);
        Sigil mask=kind switch {Backwash.Jet=>Sigil.Crest,Backwash.Boulder=>Sigil.Fissure,_=>Sigil.SlashArc};
        Joint(motion,expansion,true,mask,p-d*3,size*.75f*expansion,size*expansion,a+.33f*expansion,hue,.8f*strength,flow,fade);
        if(age<3){
            TideFX.Flash(p,size*1.1f,hue,age,.75f*light);
            CustomParticleSystem.Ambient(key,p,d*.57f,heavy?Sigil.Shard:Sigil.SharpSpark,hue,5,2.4f,9,5,heavy?.14f:.04f);
        }else{
            float rumble=EaseOutExpo((age-2)/10f);
            Joint(motion,1-rumble,true,Sigil.TornRing,p-d*3,size*.88f*rumble,size*1.35f*rumble,a-.28f*rumble,hue,.69f*strength,-flow,fade,true);
            Joint(motion,rumble,false,Sigil.Crest,p+d*4,size*.65f*rumble,size*rumble,a+2.73f+.38f*rumble,hue,.55f*strength,flow,fade,true);
        }
    }
}
