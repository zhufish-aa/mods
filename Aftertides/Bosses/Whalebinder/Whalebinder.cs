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
using static System.MathF;
using Beat=Aftertides.WhaleCable.Beat;

namespace Aftertides;

[AutoloadBossHead]
public sealed partial class Whalebinder : ModNPC
{
    public override string Texture=>"Aftertides/Assets/Whalebinder/Head";
    internal readonly WhaleCable Rope=new();
    readonly int[] slaves=new int[WhaleCable.Links+1];
    static bool Host=>Main.netMode!=NetmodeID.MultiplayerClient;
    int Salt=>(int)NPC.ai[2];
    internal int BreakAt=>Math.Max(1,(int)(NPC.lifeMax*.013f));
    public string ActionName=>Rope.Move.ToString();
    public int ActionTick=>Rope.Age;
    public int Movement=>Rope.Phase;
    public int WeakLink=>Rope.Tie;
    public int BrokenLink=>Rope.Gap;
    public int CutCount=>Rope.Cuts;
    public int EscapeCount=>Rope.Escapes;
    public int SegmentCount=>WhaleCable.Links;
    public int KnotHealth=>Rope.Tie>0?BreakAt-Rope.Tension:0;
    public bool IsHarmful(int link)=>Rope.Ready && (uint)link<=WhaleCable.Links && Rope.Dangerous(link);

    public override void SetStaticDefaults()
    {
        // Do not opt into SpawnBossUseLicenseStartEvent. The whistle has its
        // own server-authoritative progression, inventory and capacity checks.
        NPCID.Sets.BossBestiaryPriority.Add(Type);
        NPCID.Sets.NoMultiplayerSmoothingByType[Type]=true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{
            Scale=.47f,PortraitScale=.62f
        });
    }
    public override void SetDefaults()
    {
        NPC.width=72;NPC.height=68;NPC.damage=114;NPC.defense=61;
        NPC.lifeMax=245000;NPC.boss=true;NPC.npcSlots=12;NPC.aiStyle=-1;
        NPC.knockBackResist=0;NPC.noGravity=NPC.noTileCollide=NPC.lavaImmune=true;
        NPC.netAlways=true;NPC.dontTakeDamage=true;NPC.chaseable=false;
        NPC.buffImmune[BuffID.Confused]=true;
        NPC.value=Item.buyPrice(gold:32);
        NPC.HitSound=SoundID.NPCHit4 with {Volume=.29f,Pitch=-.21f};
        NPC.DeathSound=WhaleVoices.Loose;
        if(!Main.dedServ)Music=MusicLoader.GetMusicSlot(Mod,"Music/Whalebinder");
        Array.Fill(slaves,-1);
    }
    public override void SetBestiary(BestiaryDatabase database,BestiaryEntry entry)
    {
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary.Whalebinder"));
    }
    public override void ApplyDifficultyAndPlayerScaling(int n,float balance,float adjustment)
    {
        NPC.lifeMax=(int)(NPC.lifeMax*(Main.masterMode?.56f:.65f)*balance*adjustment);
        NPC.damage=(int)(NPC.damage*(Main.masterMode?.56f:.65f));
    }
    public override void BossLoot(ref int potionType)=>potionType=ItemID.SuperHealingPotion;
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        loot.Add(ItemDropRule.Common(ModContent.ItemType<WhalebinderScale>(),1,16,20));
    }
    public override void OnKill()
    {
        if(!Host)return;
        Unrig(false);
        WhalebinderWorld.Record();
    }
    public override bool CheckActive()=>false;
    public override void BossHeadSpriteEffects(ref SpriteEffects effects)=>
        effects=Rope.Ready && Rope.Turn.X<0?SpriteEffects.FlipHorizontally:SpriteEffects.None;
    public override void SendExtraAI(BinaryWriter writer)=>Rope.Send(writer);
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        if(Host)return;
        Rope.Read(reader);
        if(Rope.Ready)MoveHead();
    }
    internal static Whalebinder Owner(int id,int serial)
    {
        if((uint)id>=Main.maxNPCs || serial<=0)return null;
        NPC n=Main.npc[id];
        return n.active && n.ModNPC is Whalebinder boss && boss.Salt==serial?boss:null;
    }
    internal static void Sync(int id)
    {
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,id);
    }
    internal bool Rig(Vector2 at,int side)
    {
        if(!Host || Salt<=0 || Rope.Ready)return false;
        Rope.Start(at,side,Main.expertMode);
        MoveHead();
        for(int i=1;i<=WhaleCable.Links;i++)
        {
            var p=Rope.Pin[i];
            int id=NPC.NewNPC(NPC.GetSource_FromAI(),(int)p.X,(int)p.Y,ModContent.NPCType<WhalebinderSpine>(),
                1,NPC.whoAmI,i,Salt,0,NPC.target);
            if((uint)id>=Main.maxNPCs || !Main.npc[id].active ||
                Main.npc[id].ModNPC is not WhalebinderSpine link)return false;
            slaves[i]=id;
            link.Set(this);
        }
        // Publish only after the entire animal fits. No transient naked head,
        // dangling realLife pointer or hostile segment on an aborted summon.
        Sync(NPC.whoAmI);
        for(int i=1;i<=WhaleCable.Links;i++)Sync(slaves[i]);
        return true;
    }

    internal void Unrig(bool takeHead=true)
    {
        if(!Host)return;
        CancelScutes();
        foreach(NPC n in Main.ActiveNPCs)
        {
            if(n.ModNPC is not WhalebinderSpine || (int)n.ai[0]!=NPC.whoAmI || (int)n.ai[2]!=Salt)continue;
            n.realLife=-1;n.dontTakeDamage=true;n.damage=0;n.life=0;n.active=false;Sync(n.whoAmI);
        }
        if(!takeHead)return;
        NPC.dontTakeDamage=true;NPC.damage=0;NPC.life=0;NPC.active=false;Sync(NPC.whoAmI);
    }
    void CancelScutes()
    {
        foreach(var p in Main.ActiveProjectiles)
            if(p.ModProjectile is WhalebinderQuill or WhalebinderNote &&
                (int)p.ai[0]==NPC.whoAmI && (int)p.ai[1]==Salt)p.Kill();
    }
    void MoveHead()
    {
        NPC.Center=Rope.Head;NPC.velocity=Vector2.Zero;
        NPC.rotation=Rope.Turn.ToRotation();NPC.timeLeft=720;
        NPC.ai[0]=Rope.Age;NPC.ai[1]=Rope.Phase;NPC.ai[3]=(int)Rope.Move;
        NPC.dontTakeDamage=Rope.Move==Beat.Leave || Rope.Move==Beat.Breach && Rope.Age<57;
        NPC.chaseable=!NPC.dontTakeDamage;
    }
    bool SetBody()
    {
        if(!Host)return true;
        for(int i=1;i<=WhaleCable.Links;i++)
        {
            int id=slaves[i];
            if((uint)id>=Main.maxNPCs)return false;
            NPC n=Main.npc[id];
            if(!n.active || n.ModNPC is not WhalebinderSpine link || (int)n.ai[1]!=i ||
                (int)n.ai[0]!=NPC.whoAmI || (int)n.ai[2]!=Salt)return false;
            link.Set(this);
        }
        return true;
    }
    internal static bool Touch(Rectangle box,Vector2 at,float radius)
    {
        float dx=at.X-Math.Clamp(at.X,box.Left,box.Right),dy=at.Y-Math.Clamp(at.Y,box.Top,box.Bottom);
        return dx*dx+dy*dy<=radius*radius;
    }
    public override bool CanHitPlayer(Player p,ref int cooldownSlot)=>
        IsHarmful(0)&&Touch(p.Hitbox,NPC.Center,31);
    public override void ModifyIncomingHit(ref NPC.HitModifiers m)
    {
        if(Rope.Exposed)m.FinalDamage*=1.42f;
    }
    public override void OnHitPlayer(Player p,Player.HurtInfo hit)=>
        WhaleMarks.Add(p.Center,Rope.Turn,WhaleMarks.Cause.Strike,NPC.whoAmI);
    public override void HitEffect(NPC.HitInfo hit)
    {
        if(!SurgeFragments.Observe || !Rope.Ready)return;
        if(NPC.life<=0)Sink();
        else WhaleMarks.Add(NPC.Center+Rope.Turn*19,-Rope.Turn,WhaleMarks.Cause.Chip,NPC.whoAmI);
    }
    bool sank;
    internal void Sink()
    {
        if(!SurgeFragments.Observe || sank)return;
        sank=true;
        for(int i=0;i<=WhaleCable.Links;i+=2)
            if(!Rope.Severed(i))WhaleMarks.Add(Rope.Pin[i],Rope.Tangent(i),WhaleMarks.Cause.Sink,NPC.whoAmI*(WhaleCable.Links+1)+i,i%8);
    }

    internal void StrikeKnot(int link,int damage)
    {
        if(!Host || !Rope.Ready || !NPC.active || NPC.life<=0 || !Rope.Lit(link))return;
        if(Rope.Hurt(link,damage,BreakAt))
        {
            CancelScutes();
            MoveHead();
            SetBody();
            Cue();
            NPC.netUpdate=true;
        }
        else if(Rope.Frame%6==0)NPC.netUpdate=true;
    }
    void ThrowPair(int band)
    {
        if(!Host || !HaveSpace(6))return;
        for(int branch=0;branch<3;branch++)
        for(int left=0;left<=1;left++)
        {
            int j=5+band*4;
            int link=left==0?j:WhaleCable.Links-j;
            int d=Math.Max(12,(int)(114*.44f*(Main.masterMode?.56f:Main.expertMode?.68f:1)));
            int id=Projectile.NewProjectile(NPC.GetSource_FromAI(),Rope.Pin[link],Vector2.Zero,
                ModContent.ProjectileType<WhalebinderQuill>(),d,0,Main.myPlayer,NPC.whoAmI,Salt,link+branch*(WhaleCable.Links+1));
            if((uint)id>=Main.maxProjectiles)continue;
            if(Main.projectile[id].ModProjectile is WhalebinderQuill q)q.Carve(Rope,link,band,branch);
        }
    }

    public override void AI()
    {
        if(!Rope.Ready)
        {
            // Reject unowned copies. Clients can receive the base NPC before
            // the first extra-AI snapshot and remain harmless while waiting.
            NPC.dontTakeDamage=true;NPC.velocity=Vector2.Zero;
            if(Host)Unrig();
            return;
        }
        if(Host && Rope.Move!=Beat.Leave)
        {
            if(!NPC.HasValidTarget || Rope.Frame%45==0)NPC.TargetClosest(false);
            if(!NPC.HasValidTarget || Vector2.DistanceSquared(Main.player[NPC.target].Center,NPC.Center)>3700*3700)
            {
                Rope.Withdraw();CancelScutes();NPC.netUpdate=true;
            }
        }
        if(!NPC.HasValidTarget && !Host && Rope.Move!=Beat.Leave)
        {
            NPC.dontTakeDamage=true;NPC.velocity=Vector2.Zero;return;
        }
        Player p=NPC.HasValidTarget?Main.player[NPC.target]:null;
        Rope.Tick(p?.Center??NPC.Center,p?.velocity??Vector2.Zero,NPC.life/(float)Math.Max(1,NPC.lifeMax));
        if(Host)ListenForPassage();
        MoveHead();
        if(!SetBody() || Rope.Move==Beat.Leave && Rope.ToGo<=0)
        {
            if(Host)Unrig();
            return;
        }
        if(Host)
        {
            if(Rope.Age==0 || Rope.Frame%60==0)NPC.netUpdate=true;
            if(Rope.Blank && Rope.Age==0)CancelScutes();
            Sing();
            int band=Rope.FeatherBand;
            if(band>=0)ThrowPair(band);
            DescribeBeat();
        }
        if(SurgeFragments.Observe)Cue();
        if(!Main.dedServ)
        {
            Lighting.AddLight(NPC.Center,new Vector3(.16f,.43f,.44f));
            if(Rope.Tie!=0)Lighting.AddLight(Rope.Pin[Rope.Tie],new Vector3(.8f,.48f,.08f));
        }
    }
}

public sealed class WhalebinderSpine : ModNPC
{
    public override string Texture=>"Aftertides/Assets/Whalebinder/Scale";
    public int Link=>(int)NPC.ai[1];
    internal Whalebinder Parent=>Whalebinder.Owner((int)NPC.ai[0],(int)NPC.ai[2]);
    public override void SetStaticDefaults()
    {
        NPCID.Sets.NoMultiplayerSmoothingByType[Type]=true;
        NPCID.Sets.ImmuneToRegularBuffs[Type]=true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Hide=true});
    }
    public override void SetDefaults()
    {
        NPC.width=48;NPC.height=46;NPC.damage=85;NPC.defense=62;
        NPC.lifeMax=245000;NPC.npcSlots=0;NPC.aiStyle=-1;
        NPC.knockBackResist=0;NPC.noGravity=NPC.noTileCollide=NPC.lavaImmune=true;
        NPC.netAlways=true;NPC.dontTakeDamage=true;NPC.dontCountMe=true;
        NPC.chaseable=false;NPC.value=0;
    }
    public override bool CheckActive()=>false;
    public override bool PreKill()=>false;
    public override bool? DrawHealthBar(byte position,ref float scale,ref Vector2 at)=>false;

    internal void Set(Whalebinder boss)
    {
        NPC.realLife=boss.NPC.whoAmI;NPC.target=boss.NPC.target;
        NPC.lifeMax=boss.NPC.lifeMax;NPC.life=boss.NPC.life;
        NPC.Center=boss.Rope.Pin[Link];NPC.velocity=Vector2.Zero;
        NPC.rotation=boss.Rope.Tangent(Link).ToRotation();
        NPC.damage=(int)(boss.NPC.damage*.77f);
        NPC.dontTakeDamage=boss.NPC.dontTakeDamage || boss.Rope.Severed(Link) || !boss.Rope.Revealed(Link);
        NPC.chaseable=!NPC.dontTakeDamage && (boss.Rope.Lit(Link) || Link%5==0);
        NPC.timeLeft=720;
    }

    int waiting;
    public override void AI()
    {
        var boss=Parent;
        if(boss!=null && boss.Rope.Ready && Link>=1 && Link<=WhaleCable.Links)
        {
            Set(boss);waiting=0;return;
        }
        NPC.velocity=Vector2.Zero;NPC.damage=0;NPC.realLife=-1;NPC.dontTakeDamage=true;NPC.chaseable=false;
        if(Main.netMode!=NetmodeID.MultiplayerClient || ++waiting>120)
        {
            NPC.active=false;
            if(Main.netMode==NetmodeID.Server)Whalebinder.Sync(NPC.whoAmI);
        }
    }
    public override bool CanHitPlayer(Player p,ref int cooldownSlot)=>
        Parent is Whalebinder boss && boss.IsHarmful(Link) &&
        Whalebinder.Touch(p.Hitbox,NPC.Center,Link>=WhaleCable.Links-3?17:21);
    public override void OnHitPlayer(Player p,Player.HurtInfo hit)=>
        WhaleMarks.Add(p.Center,Parent?.Rope.Tangent(Link)??Vector2.UnitY,WhaleMarks.Cause.Strike,NPC.whoAmI);
    public override void ModifyIncomingHit(ref NPC.HitModifiers m)
    {
        m.FinalDamage*=Parent?.Rope.Lit(Link)==true?1.22f:.60f;
    }
    public override void ModifyHitByProjectile(Projectile p,ref NPC.HitModifiers m)
    {
        // Don't dilute a deliberate strike on the one knot, even when a
        // broad sweep has already brushed the coils around it.
        if(Parent?.Rope.Lit(Link)==true)return;
        if(p.maxPenetrate<0)
        {
            if(!p.minion && p.usesLocalNPCImmunity && p.localNPCHitCooldown==-1 &&
                p.CountsAsClass(DamageClass.Melee) && NPC.realLife>=0)
            {
                // One contiguous blade sweep can touch over 20 colliders in
                // a tight turn. Use the swing's existing *local* immunity,
                // not projectile.numHits or a cross-player cooldown. A fresh
                // counterstroke can therefore bite again. Prior hits on other
                // enemies and the jaw cost nothing here.
                int same=0;
                foreach(var link in Main.ActiveNPCs)
                    if(link.whoAmI!=NPC.whoAmI && link.type==Type && link.realLife==NPC.realLife &&
                        p.localNPCImmunity[link.whoAmI]!=0 && ++same>=5)break;
                m.FinalDamage*=same switch{0 or 1=>.31f,2=>.23f,3=>.15f,4=>.09f,_=>.06f};
            }
            else m.FinalDamage*=.25f;
        }
        else if(p.maxPenetrate>1)m.FinalDamage*=.5f;
    }
    public override void HitEffect(NPC.HitInfo hit)
    {
        var boss=Parent;
        if(boss==null || !boss.Rope.Ready || Link<1 || Link>WhaleCable.Links)return;
        if(boss.NPC.life<=0){boss.Sink();return;}
        if(SurgeFragments.Observe)
            WhaleMarks.Add(NPC.Center,boss.Rope.Tangent(Link),
                boss.Rope.Lit(Link)?WhaleMarks.Cause.Fiber:WhaleMarks.Cause.Chip,NPC.whoAmI);
        boss.StrikeKnot(Link,hit.Damage);
    }
    public override bool PreDraw(SpriteBatch batch,Vector2 camera,Color color)
    {
        if(!NPC.IsABestiaryIconDummy)Parent?.PaintOnce(batch,camera);
        return false;
    }
}
