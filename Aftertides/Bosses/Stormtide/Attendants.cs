using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// Damageable parts are NPCs. A melee sweep, minion or ordinary projectile
// can break one through the same Terraria health path. They never drop the
// parent's loot, count towards a banner or live beyond their summoner.
public abstract class StormEscort : ModNPC
{
    int stamp, phase, pending;
    protected Vector2 Origin;
    protected int Port;
    protected int Owner => (int)NPC.ai[0];
    protected int Frame => (int)NPC.ai[1];
    protected Vector2 Point => new(NPC.ai[2],NPC.ai[3]);
    protected Vector2 Here => NPC.Center;
    protected bool Host => Main.netMode!=NetmodeID.MultiplayerClient;
    protected TideLord Parent => (uint)Owner < Main.maxNPCs && Main.npc[Owner].active ?
        Main.npc[Owner].ModNPC as TideLord : null;
    internal bool Follows(TideLord lord) => lord!=null && Owner==lord.NPC.whoAmI && stamp>0 &&
        lord.StormStamp==stamp && (int)lord.NPC.ai[1]==phase;
    internal int Place => Port;
    protected abstract void Setup();
    protected abstract void Act(TideLord lord);
    private protected abstract void Paint(StormPen pen,TideLord lord);
    protected virtual void Torn(TideLord lord) { }
    protected virtual bool Deflect(TideLord lord) => false;
    protected virtual void Pack(BinaryWriter w) { }
    protected virtual void Read(BinaryReader r) { }

    internal static T Issue<T>(TideLord host,Vector2 at,Vector2 end,int port,int start=0) where T:StormEscort
    {
        if (Main.netMode==NetmodeID.MultiplayerClient || !host.StormLive ||
            !WorldGen.InWorld((int)(at.X/16),(int)(at.Y/16),3)) return null;
        var n=host.NPC;
        int index=NPC.NewNPC(n.GetSource_FromAI(),(int)at.X,(int)at.Y,ModContent.NPCType<T>(),
            1,n.whoAmI,-start,end.X,end.Y,n.target);
        if ((uint)index>=Main.maxNPCs || Main.npc[index].ModNPC is not T child) return null;
        child.NPC.Center=at;
        child.stamp=host.StormStamp;
        child.phase=(int)n.ai[1];
        child.Origin=at;
        child.Port=port;
        child.NPC.netUpdate=true;
        return child;
    }
    public sealed override void SetStaticDefaults()
    {
        NPCID.Sets.NoMultiplayerSmoothingByType[Type]=true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Hide=true});
    }
    public sealed override void SetDefaults()
    {
        NPC.aiStyle=-1; NPC.npcSlots=0;
        NPC.netAlways=true; NPC.dontCountMe=true;
        NPC.noGravity=true; NPC.noTileCollide=true; NPC.lavaImmune=true;
        NPC.knockBackResist=0; NPC.value=0; NPC.damage=0;
        NPC.dontTakeDamage=true; NPC.chaseable=false; NPC.buffImmune[BuffID.Confused]=true;
        Setup();
    }
    public override bool CheckActive()=>false;
    public override bool CanHitPlayer(Player player,ref int slot)=>false;
    public override bool PreKill()=>false;
    public sealed override bool CheckDead()
    {
        var lord=Parent;
        if (Follows(lord) && lord.StormLive && !NPC.dontTakeDamage) {
            if (Deflect(lord)) return false;
            Torn(lord);
        }
        return true;
    }
    internal void Dismiss()
    {
        NPC.dontTakeDamage=true;
        NPC.chaseable=false;
        NPC.active=false;
        if (Main.netMode==NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
    }
    protected void Expose(bool yes)
    {
        NPC.dontTakeDamage=!yes;
        NPC.chaseable=yes;
    }
    public sealed override void AI()
    {
        var lord=Parent;
        if (!Follows(lord) || !lord.StormLive) {
            NPC.velocity=Vector2.Zero;
            Expose(false);
            if (Host || ++pending>=20) Dismiss();
            return;
        }
        pending=0;
        NPC.timeLeft=540;
        NPC.ai[1]++;
        NPC.target=lord.NPC.target;
        Act(lord);
    }
    public sealed override void SendExtraAI(BinaryWriter w)
    {
        w.Write(stamp); w.Write((byte)phase); w.Write((short)Port);
        w.Write(Origin.X); w.Write(Origin.Y);
        Pack(w);
    }
    public sealed override void ReceiveExtraAI(BinaryReader r)
    {
        stamp=r.ReadInt32(); phase=r.ReadByte(); Port=r.ReadInt16();
        Origin=new(r.ReadSingle(),r.ReadSingle());
        Read(r);
    }
    public sealed override bool PreDraw(SpriteBatch spriteBatch,Vector2 camera,Color drawColor)
    {
        var lord=Parent;
        if (Frame>0 && Follows(lord) && lord.StormLive)
            Paint(new StormPen(spriteBatch,camera,lord.Index,Port<0?-1:1,NPC.Opacity,Color.Lerp(drawColor,Color.White,.8f)),lord);
        return false;
    }
}
