using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Aftertides;
namespace SoundingLab;

internal sealed partial class Repertoire
{
    bool Locked=>actor.HasMinionAttackTargetNPC&&actor.MinionAttackTargetNPC==target.whoAmI;
    bool SameSlot(Projectile p)=>item.ModItem is WakeArt
        ? p.ModProjectile is WakeTrace or WakeFriend && (int)p.ai[0]==slot
        : p.ModProjectile is Spark or Chorus && (int)p.ai[0]==Node;
    bool Know(Projectile p,out Birth birth)
    {
        birth=default;
        if(!origin.TryGetValue(p.whoAmI,out var found)||p.identity!=found.identity||!ReferenceEquals(p.ModProjectile,found.instance))
            return false;
        birth=found.birth;return true;
    }
    internal void Spawn(Projectile p,IEntitySource source)
    {
        if(frame<0)return;
        // Item-use and child-of-selected-projectile are the only accepted roots.
        // Newly added projectile types are flagged as unknown, not silently credited.
        bool direct=source is EntitySource_ItemUse s&&s.Player==actor&&s.Item.type==item.type;
        Birth parent=default;
        bool child=source is EntitySource_Parent {Entity:Projectile q}&&Know(q,out parent);
        if(!SameSlot(p)){
            if(direct||child)unattributed++;
            return;
        }
        if(p.owner!=actor.whoAmI){wrongOwner++;return;}
        if(!direct&&!child){unattributed++;return;}
        int kind,beat,root,cast;
        if(direct){
            // The controller's request is deliberately not used to label an attack.
            // WakeTrace carries its actual action in ai[1]. Children inherit their parent's action.
            kind=summon?2:p.ModProjectile is WakeTrace&&(((int)p.ai[1]&4096)!=0)?1:0;
            beat=p.ModProjectile is WakeTrace ? (((int)p.ai[1]>>10)&3) : -1;
            if(lastCast!=frame){
                allCasts++;lastCast=frame;
                if(kind==1)altCount++;
                else {lastPrimary=frame;primaryCount++;}
            }
            root=frame;cast=allCasts;
        }else{kind=parent.Kind;beat=parent.Beat;root=parent.Root;cast=parent.CastID;}
        var b=new Birth(frame,root,++births,cast,kind,beat);
        origin[p.whoAmI]=(p.identity,p.ModProjectile,b);
        text.AppendLine($"P\t{frame}\t{b.BirthID}\t{(child?parent.BirthID:0)}\t{cast}\t{kind}\t{beat}\t{p.owner}\t{p.ModProjectile.Name}\t{(int)p.ai[0]}\t{(int)p.ai[1]}\t{D(p.Center.X-start.X)}\t{D(p.Center.Y-start.Y)}\t{D(p.velocity.X)}\t{D(p.velocity.Y)}\t{actor.altFunctionUse}");
    }
    internal void Contact(NPC n,Projectile p,int amount,bool crit)
    {
        ConductHit(p,n,amount);
        if(frame<0||!ReferenceEquals(n,target)||amount<=0)return;
        if(!SameSlot(p)){otherHits++;return;}
        if(p.owner!=actor.whoAmI){wrongOwner++;return;}
        if(!Know(p,out var b)){unattributed++;return;}
        Hit(b,p.ModProjectile.Name,(int)p.ai[2],amount,crit);
    }
    internal void Melee(NPC n,Player a,Item i,int amount,bool crit)
    {
        if(frame<0||!ReferenceEquals(n,target)||a!=actor||amount<=0)return;
        if(i.type!=item.type){otherHits++;return;}
        // A true item-contact callback; don't assign it to a projectile or assume a cast delay.
        Hit(new Birth(-1,-1,0,0,3,-1),"Item",-1,amount,crit);
    }
    void Hit(Birth b,string name,int aiFrame,int damage,bool crit)
    {
        contacts++;if(b.Kind==1)altContacts++;
        var r=target.Center-actor.Center;
        text.AppendLine($"H\t{frame}\t{b.BirthID}\t{b.CastID}\t{b.Kind}\t{b.Beat}\t{name}\t{aiFrame}\t{damage}\t{Bit(crit)}\t{D(r.X)}\t{D(r.Y)}\t{(int)target.ai[1]}\t{Bit(Locked)}\t{D(actor.MountedCenter.X-start.X)}\t{D(actor.MountedCenter.Y-start.Y)}");
    }
    internal void Hurt(Player who,int amount)
    {
        if(frame>=0&&who==actor&&amount>0)text.AppendLine($"D\t{frame}\t{amount}\t{(int)target.ai[1]}");
    }
    internal bool Observe()
    {
        ConductFrame();
        if(!markBefore&&Locked)confirmedLocks++;
        text.AppendLine($"O\t{frame}\t{(int)target.ai[1]}\t{Bit(Locked)}\t{actor.itemAnimation}\t{actor.itemTime}\t{actor.altFunctionUse}\t{D(actor.MountedCenter.X-start.X)}\t{D(actor.MountedCenter.Y-start.Y)}\t{D(actor.slotsMinions)}\t{actor.statLife}\t{actor.statMana}\t{target.life}\t{Bit(target.active)}");
        return frame+1>=limit;
    }
}
