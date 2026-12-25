using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using static Aftertides.Effects.Native;

namespace Aftertides.Effects;

public enum EffectRenderLayer
{
    BehindNPCs, WorldEffects, BehindProjectiles, FrontProjectiles, BehindPlayers, FrontPlayers, ForegroundEffects
}

// Distinguish respawns even if the same slot and NPC type are reused within a tick.
public sealed class EffectNpcGeneration : GlobalNPC
{
    internal static readonly uint[] Generation=new uint[Main.maxNPCs];
    public override void OnSpawn(NPC npc,IEntitySource source)
    {
        if(!Main.dedServ&&(uint)npc.whoAmI<Generation.Length)Generation[npc.whoAmI]++;
    }
}

public sealed class EffectInstance
{
    internal readonly int Handle,Priority;
    internal readonly EffectResources.Definition Definition;
    internal bool Active;
    internal Vector2 Position;
    internal float Extent=1;
    internal bool Moving;
    Entity parent;
    Vector2 offset;
    bool mirror,face;
    int owner,identity;
    uint generation;

    internal EffectInstance(int handle,EffectResources.Definition definition,int priority)
    {
        Handle=handle;Definition=definition;Priority=priority;Active=handle>=0;
    }
    public bool IsAlive()=>Active&&Runtime!=IntPtr.Zero&&fxAlive(Runtime,Handle)!=0;
    public void Stop()
    {
        if(Active)fxStop(Runtime,Handle,0);
        Active=false;parent=null;
    }
    public void StopRoot()
    {
        if(Active)fxStop(Runtime,Handle,1);
        parent=null;
    }
    public EffectInstance SetPosition(Vector2 value)
    {
        if(Active){
            Position=value;
            value-=EffectManager.SimulationOrigin;
            fxMove(Runtime,Handle,value.X/Definition.Units,value.Y/Definition.Units);
        }
        return this;
    }
    public EffectInstance SetRotation(float radians)
    {
        if(Active)fxRotate(Runtime,Handle,radians);
        return this;
    }
    public EffectInstance SetScale(float scale)=>SetScale(new Vector3(scale));
    public EffectInstance SetScale(Vector3 scale)
    {
        if(Active){
            Extent=Math.Max(Math.Abs(scale.X),Math.Abs(scale.Y));
            fxScale(Runtime,Handle,scale.X,scale.Y,scale.Z);
        }
        return this;
    }
    public EffectInstance SetColor(Color color)
    {
        if(Active)fxColor(Runtime,Handle,color.PackedValue);
        return this;
    }
    public EffectInstance SetSpeed(float multiplier)
    {
        if(!float.IsFinite(multiplier)||multiplier<0)throw new ArgumentOutOfRangeException(nameof(multiplier));
        if(Active)fxSpeed(Runtime,Handle,multiplier);
        return this;
    }
    public EffectInstance SetRandomSeed(int seed)
    {
        if(Active)fxSeed(Runtime,Handle,seed);
        return this;
    }
    public EffectInstance AttachToProjectile(Projectile projectile,Vector2 offset=default,bool followRotation=false)
    {
        if(!Active)return this;
        owner=projectile.owner;identity=projectile.identity;
        return Attach(projectile,offset,false,followRotation);
    }
    public EffectInstance AttachToNPC(NPC npc,Vector2 offset=default,bool mirrorOffset=false)
    {
        if(!Active)return this;
        generation=EffectNpcGeneration.Generation[npc.whoAmI];
        return Attach(npc,offset,mirrorOffset,false);
    }
    public EffectInstance AttachToPlayer(Player player,Vector2 offset=default,bool mirrorOffset=true)
        =>Attach(player,offset,mirrorOffset,false);
    EffectInstance Attach(Entity entity,Vector2 delta,bool mirrorOffset,bool followRotation)
    {
        if(Active){
            parent=entity;offset=delta;mirror=mirrorOffset;face=followRotation;
            Moving=true;
            Follow();
        }
        return this;
    }
    internal void Follow()
    {
        if(!Active||parent==null)return;
        bool valid=parent.active && (parent switch {
            Projectile p=>Main.projectile[p.whoAmI]==p&&p.identity==identity&&p.owner==owner,
            NPC n=>Main.npc[n.whoAmI]==n&&EffectNpcGeneration.Generation[n.whoAmI]==generation,
            Player a=>Main.player[a.whoAmI]==a&&!a.dead,
            _=>false
        });
        if(!valid){StopRoot();return;}
        Vector2 delta=offset;
        if(mirror)delta.X*=parent.direction;
        if(parent is Player player&&mirror)delta.Y*=player.gravDir;
        if(parent is Projectile shot&&face){
            SetRotation(shot.rotation);
            delta=delta.RotatedBy(shot.rotation);
        }
        SetPosition(parent.Center+delta);
    }
}
