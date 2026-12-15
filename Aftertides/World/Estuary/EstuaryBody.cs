using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.EstuaryMap;

namespace Aftertides;

public abstract class EstuaryBody : ModNPC
{
    internal abstract int Band { get; }
    internal abstract Fauna Kind { get; }
    public sealed override string Texture => "Aftertides/Assets/Estuary/"+Name;
    internal int State => (int)NPC.ai[0];
    internal int Age => (int)NPC.ai[1];
    internal bool Host => EstuaryLife.Host;
    internal virtual int Frames => 16;
    internal virtual int Phase => 0;
    internal virtual float Opacity => VFXEasing.EaseOutExpo(Math.Min(1,(float)NPC.localAI[2]/17f));
    internal int Slice => Math.Clamp(Phase*4+((int)NPC.frameCounter&3),0,Frames-1);
    internal int Face => NPC.spriteDirection==1?1:-1;
    public sealed override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type]=Frames;
        NPCID.Sets.CantTakeLunchMoney[Type]=true;
        NPCID.Sets.TrailCacheLength[Type]=10;
        NPCID.Sets.TrailingMode[Type]=1;
    }
    public sealed override void SetBestiary(BestiaryDatabase db,BestiaryEntry entry) =>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary."+Name));
    internal void Body(int width,int height)
    {
        SpawnModBiomes = new[]{ ModContent.GetInstance<DeepReefBiome>().Type };
        NPC.width=width;NPC.height=height;
        NPC.aiStyle=-1; NPC.noGravity=true;
        // All displacement goes through Pass() / Safe() before velocity
        // reaches UpdateNPC_Inner (including swimming through wet tiles).
        NPC.noTileCollide=true;
        NPC.buffImmune[BuffID.Confused]=true;
        NPC.knockBackResist=0;
        NPC.spriteDirection=NPC.direction=-1;
    }
    internal void Turn(float x)
    {
        if(Math.Abs(x)>.12f)NPC.spriteDirection=NPC.direction=x>0?1:-1;
    }
    internal void Change(int phase)
    {
        if(!Host)return;
        NPC.ai[0]=phase;NPC.ai[1]=0;
        NPC.netUpdate=true;
    }
    internal void Withdraw()
    {
        if(!Host)return;
        NPC.active=false;NPC.netUpdate=true;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);
    }
    internal void Tick()
    {
        NPC.ai[1]++;NPC.localAI[2]=Math.Min(NPC.localAI[2]+1,50);
        if(Host && Age%41==40)NPC.netUpdate=true;
    }
    public sealed override void FindFrame(int frameHeight)
    {
        NPC.frameCounter=(NPC.frameCounter+(NPC.velocity.LengthSquared()>10f?.23:.138))%4;
        NPC.frame.Y=Slice*frameHeight;
    }
    internal static void DrawCel(SpriteBatch b,string name,int frames,int slice,Vector2 at,
        Color tint,int side,float roll,float size=1)
    {
        var sheet=Ink.Art("Estuary/"+name);
        int h=sheet.Height/frames;
        var rect=new Rectangle(0,h*slice,sheet.Width,h);
        b.Draw(sheet,new Vector2(MathF.Round(at.X),MathF.Round(at.Y)),
            rect,tint,roll,new Vector2(rect.Width*.5f,h*.5f),size,
            side>0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0f);
    }
    internal virtual void DrawBody(SpriteBatch b,Vector2 camera,Color light)
    {
        DrawCel(b,Name,Frames,Slice,NPC.Center-camera,light*Opacity,Face,NPC.rotation);
    }
    public sealed override bool PreDraw(SpriteBatch batch,Vector2 screenPos,Color drawColor)
    {
        if(NPC.IsABestiaryIconDummy)
        {
            DrawCel(batch,Name,Frames,(int)NPC.frameCounter&3,NPC.Center-screenPos,Color.White,Face,0,NPC.scale);
            return false;
        }
        if(Atlas.Busy())return false;
        var light=Color.Lerp(drawColor,Color.White,this is EstuaryGuest?.49f:.32f);
        DrawBody(batch,screenPos,light);
        if(!Main.gameMenu)EstuaryLight.Body(this,screenPos);
        return false;
    }
}

public abstract class EstuaryHunter : EstuaryBody
{
    int strayed;
    internal bool Unwinding {get;private set;}
    internal Vector2 Origin,Axis;
    internal int Span;
    internal bool Dangerous=>State==2 && Age>0 && Age<=Span && Band!=2;
    internal Vector2 Focus => new(NPC.ai[2],NPC.ai[3]);
    internal void Point(Vector2 v){NPC.ai[2]=v.X;NPC.ai[3]=v.Y;}
    internal Player Guest => NPC.HasValidTarget && NPC.target<Main.maxPlayers?Main.player[NPC.target]:null;
    internal void Hunt(int w,int h,int life,int hardLife,int damage,int hardDamage,int armour,int hardArmour)
    {
        Body(w,h);
        NPC.lifeMax=Main.hardMode?hardLife:life;
        NPC.damage=Main.hardMode?hardDamage:damage;
        NPC.defense=Main.hardMode?hardArmour:armour;
        NPC.value=Band switch {0=>125f,1=>190f,_=>290f};
        NPC.npcSlots=Band==2?1.3f:.85f;
        NPC.HitSound=Band==0?SoundID.NPCHit4:Band==1?SoundID.NPCHit1:SoundID.NPCHit2;
        NPC.DeathSound=Band==0?SoundID.NPCDeath6:Band==1?SoundID.NPCDeath1:SoundID.NPCDeath2;
        NPC.rarity=Band==2?1:0;
    }
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        int item=Material(Band);
        loot.Add(ItemDropRule.ByCondition(new Conditions.NotFromStatue(),item,1,1,1));
        loot.Add(ItemDropRule.ByCondition(new Conditions.NotFromStatue(),item,4,1,1));
    }
    public override float SpawnChance(NPCSpawnInfo info)
    {
        if(info.PlayerSafe||info.Invasion||info.PlayerInTown||!EstuaryLife.SafeTime||
            !AliveHere(info.Player,Band)||EstuaryLife.JourneyQuiet(info.Player))return 0;
        int x=info.SpawnTileX,y=info.SpawnTileY-1;
        if(DeepReef.AtTile(x,y)!=Band)return 0;
        Vector2 spawn=new(x*16+8,(y+1)*16-15);
        if(!Clear(spawn,38,28,Band==1) || Band==0&&!HookMantis.Ceiling(spawn,out _) ||
            EstuaryLife.Nearby(Type,spawn,290))return 0;
        return Band switch {0=>.63f,1=>1.1f,_=>.41f};
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(Origin.X);w.Write(Origin.Y);w.Write(Axis.X);w.Write(Axis.Y);w.Write((byte)Span);
        w.Write((sbyte)Face);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Origin=new(r.ReadSingle(),r.ReadSingle());Axis=new(r.ReadSingle(),r.ReadSingle());
        Span=r.ReadByte();Turn(r.ReadSByte());
    }
    public sealed override bool CanHitPlayer(Player p,ref int slot) =>
        Dangerous && AliveHere(p,Band) && See(NPC.Center,p.Center) && (Band!=1||Wet(p.Center)) && EstuaryLife.SafeTime;
    public sealed override bool CanHitNPC(NPC target) => false;
    public sealed override void HitEffect(NPC.HitInfo hit)
    {
        Vector2 away=new(-Math.Sign(hit.HitDirection),-.25f);bool fatal=NPC.life<=0;
        EstuaryLight.Hit(NPC.Center+(fatal?0:9)*away,away,Kind,NPC.whoAmI,fatal?1.13f:.63f);
    }
    public sealed override void OnHitPlayer(Player p,Player.HurtInfo hurt) =>
        EstuaryLight.Wound(p,NPC.Center,-NPC.velocity,Kind,2048+p.whoAmI);

    internal void Move(Vector2 step,bool water=false)
    {
        Vector2 c=NPC.Center;
        NPC.velocity=Pass(c,c+step,NPC.width,NPC.height,water)?step:Vector2.Zero;
        Turn(NPC.velocity.X);
    }
    internal void Settle(int span)
    {
        Span=span;
        Change(3);
    }
    internal virtual void Seek()
    {
        int target=Main.maxPlayers;float nearest=float.MaxValue;
        foreach(var p in Main.ActivePlayers)
        {
            if(!AliveHere(p,Band))continue;
            float rank=Vector2.DistanceSquared(p.Center,NPC.Center);
            if(Band==1 && !HushDart.Hears(p))rank+=280*280;
            if(rank<nearest){target=p.whoAmI;nearest=rank;}
        }
        if(NPC.target!=target){NPC.target=target;NPC.netUpdate=true;}
    }
    internal abstract void HuntStep(Player p);
    public sealed override void AI()
    {
        Tick();
        if(!EstuaryLife.SafeTime)
        {NPC.velocity=Vector2.Zero;Withdraw();return;}
        if (Host && (!NPC.HasValidTarget || State==0 && (Age%20==1||!AliveHere(Guest,Band)))) Seek();
        var p=Guest;
        bool far=!AliveHere(p,Band) || Vector2.DistanceSquared(p.Center,NPC.Center)>1340*1340 ||
            DeepReef.ZoneAt(NPC.Center)!=Band;
        if(far)
        {
            NPC.velocity=Vector2.Zero;
            if(State!=0){Change(0);Point(default);}
            if(++strayed>120)Withdraw();
            return;
        }
        strayed=0;
        bool moving=State==2&&Age>0&&Band<2;
        HuntStep(p);
        // This flag is visual-only and inferred from the last *displayed*
        // attack. A cancelled warning has no physical wake to continue.
        if(State!=3||Age>=9)Unwinding=false;
        else if(Age<=1&&(moving||NPC.localAI[0]==2))Unwinding=true;
        if(!Main.dedServ)
        {
            Lighting.AddLight(NPC.Center,Band==0?.23f:.12f,Band==1?.14f:.06f,Band==2?.22f:.10f);
            if(State==2 && NPC.localAI[0]!=2 && Age>=(Band==2?0:1) && Age<=8)
                SoundEngine.PlaySound(Soundboard.Touch(Band),NPC.Center);
        }
        NPC.localAI[0]=State==2 && Band<2 && Age==0?1:State;
    }
}
