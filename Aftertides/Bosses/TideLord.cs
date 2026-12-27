using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.GameContent.Bestiary;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;

namespace Aftertides;

public abstract partial class TideLord: ModNPC
{
    public abstract int Index {get;}
    bool[] drankFromOrchard;
    internal bool Sip(int player){
        if(Index!=8 || Crossing.Grove<0 || (uint)player>=Main.maxPlayers)return false;
        drankFromOrchard??=new bool[Main.maxPlayers];
        if(drankFromOrchard[player])return false;
        return drankFromOrchard[player]=true;
    }
    private Tide D=> Atlas.Data[Index];
    public override string Texture=>"Aftertides/Assets/Boss/"+D.Key;
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type]=Index==18 ? 20:16;
        NPCID.Sets.MPAllowedEnemies[Type]=true;
        if (HasStorm) NPCID.Sets.NoMultiplayerSmoothingByType[Type]=true;
        NPCID.Sets.BossBestiaryPriority.Add(Type);
        NPCID.Sets.TrailCacheLength[Type]=9;
        NPCID.Sets.TrailingMode[Type]=0;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers {
            Scale=Index>=15?.58f:.71f, PortraitScale=Index>=15?.69f:.82f
        });
    }
    public override void SetDefaults()
    {
        NPC.width=D.Width; NPC.height=D.Height;NPC.damage=D.Contact;NPC.defense=D.Armor;
        NPC.lifeMax=D.Health;NPC.boss=true;NPC.npcSlots=8f;NPC.aiStyle=-1;
        NPC.HitSound=Index switch{ 0 or 3 or 6 or 8 or 16 or 17=>SoundID.NPCHit4, 1 or 10 or 15=>SoundID.NPCHit25,_=>SoundID.NPCHit1};
        NPC.DeathSound=Index switch{0 or 6 or 8 or 16 or 17=>SoundID.NPCDeath14,4 or 9 or 19=>SoundID.NPCDeath10,_=>SoundID.NPCDeath6};
        NPC.knockBackResist=0;NPC.noGravity=true;NPC.noTileCollide=true;NPC.netAlways=true;
        NPC.lavaImmune=true;NPC.buffImmune[BuffID.Confused]=true;
        NPC.value=Item.buyPrice(gold:2+Index*2);
        NPC.BossBar=ModContent.GetInstance<Astrolabe>();

        if(!Main.dedServ)Music=MusicLoader.GetMusicSlot(Mod,Index==19?"Music/ZeroHush":"Music/"+D.Key);
        if(Index==19)lastMusicStage=-1;
    }
    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry e)
    {
        e.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary."+D.Key));
    }
    public override void ApplyDifficultyAndPlayerScaling(int n,float balance,float bossAdjustment)
    {
        NPC.lifeMax=(int)(NPC.lifeMax*(Main.masterMode?.57f:.64f)*balance*bossAdjustment);
        NPC.damage=(int)(NPC.damage*(Main.masterMode?.54f:.65f));
    }
    public override void ModifyNPCLoot(NPCLoot loot)
    {
        loot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(),Atlas.Tool(Index)));
        loot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(),Atlas.Trinket(Index)));
        loot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(),Atlas.Material(Index/5),1,9+Index%5,12+Index%5));
        loot.Add(ItemDropRule.ByCondition(new Conditions.NotExpert(),Heritage.Seal(Index),1,4,4));
        loot.Add(ItemDropRule.BossBag(Atlas.Cache(Index)));
        loot.Add(ItemDropRule.Common(Atlas.Box(Index),5));
    }
    public override void BossLoot(ref int potionType)
       =>potionType= Index switch { <3=>ItemID.LesserHealingPotion,<6=>ItemID.HealingPotion,<10=>ItemID.GreaterHealingPotion,_=>ItemID.SuperHealingPotion};
    // The victory and the performance are recorded together in World/Resounding.cs.
    public override bool CheckActive()=>false;
    public override void FindFrame(int frameHeight)
    {
        int frames=Main.npcFrameCount[Type];
        double speed=Index==18?.14:.19;
        if(!NPC.IsABestiaryIconDummy)speed+=Math.Min(.16,NPC.velocity.Length()*.006)+(Awake?.04:0);
        if(!NPC.IsABestiaryIconDummy){
            if(Index==19&&MiraneDeathFreeze) speed=0;
            else if(Index==18&&SyzygyDeathFreeze) speed=0;
            else if(Index==17&&OssuaryDeathFreeze) speed=0;
            else if(Index==16&&MeridianDeathFreeze) speed=0;
            else if(Index==15&&NoctilucaDeathFreeze) speed=0;
            else if(Index==14&&RubyCourtDeathFreeze) speed=0;
            else if(Bill.Arrest) speed*=.32+.68*Bill.ToBeat/(double)Bill.Hold;
            else if(Tick is >=-42 and <=-22&&Phase>0)speed*=.32;
        }
        NPC.frameCounter=(NPC.frameCounter+speed)%frames;
        NPC.frame.Y=(int)NPC.frameCounter*frameHeight;
    }
    public override void HitEffect(NPC.HitInfo hit)
    {
        if (HasStorm) { Storm.Wound(hit); return; }
        if(!SurgeFragments.Observe)return;
        if(NPC.life<=0)
        {
            SurgeFragments.Spawn(C,NPC.velocity,Index,SurgeFragments.Drop,NPC.whoAmI);
            if(!Main.dedServ)SoundEngine.PlaySound(Soundboard.SeaGlass,C);
        }
        else
        {
            // HitInfo contains direction, but no world-space contact point.
            // Keep the reaction on the struck flank; never invent a projectile hit.
            float side=Math.Clamp(hit.HitDirection,-1,1);
            var at=C-new Vector2(side*NPC.width*.37f,0);
            SurgeFragments.Spawn(at,new Vector2(side,-.16f),Index,SurgeFragments.Wound,NPC.whoAmI);
        }
    }

    // Only the server creates hazards. Timers, anchor and phase live in synced ai[].
    protected int Tick => (int)NPC.ai[0];
    int lastMusicStage;
    protected int Phase => (int)NPC.ai[1];
    internal static float Threshold(int index,int movement)=>(index,movement) switch {
        (19,0)=>.60f, (19,1)=>.20f, (19,_)=>-1f, (18,0)=>.65f, (18,1)=>.25f, (18,_)=>-1f, (16,0)=>.66f, (16,1)=>.33f, (16,_)=>-1f, (15,0)=>.65f, (15,1)=>.30f, (15,_)=>-1f, (14,0)=>.65f, (14,1)=>.30f, (14,_)=>-1f, (>=10,0)=>.62f, (>=10,1)=>.27f,
        (_,0)=>.5f, _=>-1f
    };
    protected bool Awake=>Phase>0;
    protected bool Expert=>Main.expertMode;
    protected bool Authority=>Main.netMode!=NetmodeID.MultiplayerClient;
    protected Vector2 C=>NPC.Center;
    protected Player Target=>Main.player[NPC.target];
    protected Vector2 P=>Target.Center;
    protected Vector2 V=>Target.velocity;
    protected Vector2 Delta=>P-C;
    protected float Direction=>C.X<P.X?1f:-1f;
    protected Vector2 Mark{get=>new(NPC.ai[2],NPC.ai[3]);set{NPC.ai[2]=value.X;NPC.ai[3]=value.Y;}}
    private bool contact, dash;
    private int escaping;
    private float halo;
    private float note;
    protected static Vector2 U(float a)=>new(Cos(a),Sin(a));
    protected static Vector2 X(float x,float y)=>new(x,y);
    protected static Vector2 To(Vector2 v,float magnitude=1f)=>v.SafeNormalize(Vector2.UnitY)*magnitude;
    protected float Speed(float speed)=>speed*(Awake?1.105f:1f)*(Expert?1.07f:1f);
    protected void Trace(Vector2 pos)
    {
        if(!Authority)return;
        Mark=pos;
        NPC.netUpdate=true;
    }
    protected void Coast(float n=.93f)=>NPC.velocity*=n;
    protected void Move(Vector2 aim,float max=11f,float weight=.092f)
    {
        var diff=aim-C;float len=diff.Length();
        Vector2 desired=len>.1f?diff*(Math.Min(len*.107f,Speed(max))/len):Vector2.Zero;
        NPC.velocity=Vector2.Lerp(NPC.velocity,desired,weight);
    }
    protected void Weave(float width,float height,float rise,float rate,float speed=12,float offset=0f)
    {
        float a=Tick*rate+offset;
        Move(P+X(Cos(a)*width,Sin(a*1.73f)*height-rise),speed);
    }
    protected void Rush(Vector2 pos,float speed)
    {
        NPC.velocity=To(pos-C,Speed(speed));contact=dash=true;
        NPC.netUpdate=true;
        if(SurgeFragments.Observe)
        {
            SurgeFragments.Spawn(C,NPC.velocity,Index,SurgeFragments.Fire,NPC.whoAmI);
        }
    }
    protected void Run()=>contact=dash=true;
    protected void H(in Vector2 at,in Vector2 velocity,EchoMode mode=EchoMode.Bolt,float trait=0,float multiplier=1f)
    {
        if(!Authority)return;
        bool youngShell=Index==0&&mode==EchoMode.Lance;
        if(youngShell)multiplier*=.72f;
        int floor=youngShell?(Expert?5:6):8;
        int d=Math.Max(floor,(int)(D.Contact*.46f*multiplier*(Main.masterMode?.57f:Expert?.69f:1f)));
        Projectile.NewProjectile(NPC.GetSource_FromAI(),at,velocity,ModContent.ProjectileType<Echo>(),d,
            1f,Main.myPlayer,NPC.whoAmI,(int)mode,trait);
    }
    protected void Ring(Vector2 at,int n,float speed,float angle=0,EchoMode mode=EchoMode.Bolt,float trait=0,int skip=0)
    {
        if(!Authority)return;
        for(int j=skip;j<n;j++)H(at,U(angle+j*MathHelper.TwoPi/n)*speed,mode,trait);
    }
    protected void Fan(Vector2 at,Vector2 destination,int count,float spread,float speed,EchoMode mode=EchoMode.Bolt,float trait=0)
    {
        if(!Authority)return;
        float d=(destination-at).ToRotation();
        for (int j=0;j<count;j++) H(at,U(d+spread*(j-(count-1)*.5f))*speed,mode,trait);
    }
    protected void Beam(Vector2 origin,float angle,float swing=0)
    {
        H(origin,U(angle),EchoMode.Beam,swing,1.03f);
    }
    protected void Lance(Vector2 point, Vector2 velocity,int delay=38)
    {
        H(point,velocity,EchoMode.Lance,delay);
    }
    internal Vector2 CastLine => To(Mark-C);
    // Same speed and active frames as the coming dash; phase changes cancel the forecast.
    internal float ForecastLength => Speed(Index switch {
        0=>10.9f*41, 2=>16.3f*33, 4=>17.7f*40, 5=>19.5f*45, 8=>22f*38,
        9=>20.2f*58, 12=>23.5f*44, 14=>23.9f*42, 17=>24.2f*37, 18=>26.5f*41, 19=>23.1f*28,
        _=>900f
    });
    protected void LineUp(float lead=12f,int warn=32)
    {
        Trace(P+V*lead);
        H(C,To(Mark-C),EchoMode.Tell,warn);
    }
    protected void Pulse(int style=0)
    {
        note=1;
        if(Main.dedServ)return;
        SoundEngine.PlaySound(style==2?Soundboard.Reprise:Soundboard.Call(Index) with {Pitch= -.21f+.067f*style,Volume=.48f},C);
    }
    protected abstract void Dance();
    // Silhouette, not the transparent corners of a wing or the tip of a wake.
    // The same keelline radius draws the forecast and checks the hurt area.
    internal float Keel => Min(NPC.width,NPC.height)*(Index switch{
        0=>.43f, 2=>.37f, 4 or 9=>.35f, 12=>.33f, 14=>.32f,
        17=>.35f, 18=>.31f, 19=>.29f, _=>.38f
    });
    public override bool CanHitPlayer(Player p,ref int cooldownSlot)
    {
        if(!contact||Tick<=0||escaping!=0)return false;
        if (HasStorm) return Storm.Collides(p.Center,p.Size*.5f);
        if((Index is 16 or 18 or 19)&&dash){
            float at=0;
            if(Collision.CheckAABBvLineCollision(p.position,p.Size,C-NPC.velocity,C,Keel*2,ref at))return true;
        }
        Vector2 delta=Vector2.Max(Vector2.Zero,X(Abs(p.Center.X-C.X)-p.width*.5f,Abs(p.Center.Y-C.Y)-p.height*.5f));
        return delta.LengthSquared()<=Keel*Keel;
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo hurtInfo)
    {
        if (HasStorm) { Storm.Contact(target,hurtInfo); return; }
        if(SurgeFragments.Watches(target.whoAmI))
            SurgeFragments.Spawn(target.Center,NPC.velocity,Index,SurgeFragments.Hit,NPC.whoAmI);
    }
    public override void AI()
    {
        if(Index==17&&ossuaryDeath>=0){OssuaryDeathTick();return;}
        if(Index==16&&meridianDeath>=0){MeridianDeathTick();return;}
        if(Index==15&&noctilucaDeath>=0){NoctilucaDeathTick();return;}
        if(Index==14&&rubyDeath>=0){RubyCourtDeathTick();return;}
        if(Index==19&&miraneDeath>=0){MiraneDeathTick();return;}
        if(Index==18&&syzygyDeath>=0){SyzygyDeathTick();return;}
        if (!NPC.HasValidTarget || (!HasStorm && Tick%60==0) || (HasStorm && Authority && (Tick <= 0 || Delta.LengthSquared()>2450f*2450f))) NPC.TargetClosest(false);
        if(!NPC.HasValidTarget || Delta.LengthSquared()>3800f*3800f)
        {
            if (HasStorm && escaping == 0) { Storm.Cancel(); NPC.ai[0] = 0; if (Authority) NPC.netUpdate=true; }
            ChoirReset();
            if(Index==17&&escaping==0)ClearOssuaryProjectiles();
            if(Index==16&&escaping==0)ClearMeridianProjectiles();
            if(Index==15&&escaping==0)ClearNoctilucaProjectiles();
            if(Index==14&&escaping==0)ClearRubyCourtProjectiles();
            escaping++; NPC.velocity=Vector2.Lerp(NPC.velocity,new Vector2(0,-12),.08f);
            NPC.Opacity=Math.Max(.025f,1f-escaping/105f); contact=false;
            if(escaping>108 && Authority){NPC.active=false;NPC.netUpdate=true;}
            return;
        }
        escaping=0;
        NPC.timeLeft=750;
        if(Authority&&elapsed<int.MaxValue)elapsed++;
        contact=dash=false;
        Bill=default;
        note*=.926f;
        halo*=.954f;
        if (HasStorm) { ConductStorm(); return; }
        if(Index==19){MiraneAI();return;}
        if(Index==18){SyzygyAI();return;}
        if(Index==17){OssuaryAI();return;}
        if(Index==16){MeridianAI();return;}
        if(Index==15){NoctilucaAI();return;}
        if(Index==14){RubyCourtAI();return;}
        if(Tick==0&&Phase==0) {
            NPC.ai[0]=-79f; Mark=P; NPC.Opacity=.03f;
            if(!Main.dedServ){TideHud.Announce(Index);SoundEngine.PlaySound(Soundboard.Overture,C);}
        }
        if(Authority && Tick>0) {
            float hp=NPC.life/(float)NPC.lifeMax;
            if(hp<=Threshold(Index,Phase)) {
                EnterScene();NPC.ai[1]+=1f; NPC.ai[0]=-60f;Mark=P;
                foreach(var h in Main.ActiveProjectiles)if((h.ModProjectile is Echo or CantataNote)&&(int)h.ai[0]==NPC.whoAmI)h.Kill();
                NPC.netUpdate=true;
            }
        }
        if(!Main.dedServ&&lastMusicStage!=Phase){
            int next=MusicLoader.GetMusicSlot(Mod,Songbook.Key(Index,Phase));
            if(next>0)Music=next;
            lastMusicStage=Phase;
        }
        bool onStage=Tick<0&&Phase>0;
        if(Tick<0) {
            ChoirReset();
            NPC.dontTakeDamage=Tick< -24;
            NPC.Opacity=Phase==0?MathHelper.Clamp(1f+Tick/80f,.03f,1f):1f;
            if(Phase==0){if(FootTravel)GroundWalk(P.X+Direction*-227,4.1f);else Coast(.92f);}
            else {
                var heel=NPC.velocity;
                TakeStage();
                if(FootTravel){NPC.velocity=heel;GroundWalk(P.X+curtainSide*215,8,.71f);}
                if(Tick==-59){Pulse(2);if(!Main.dedServ)TideHud.Shift(Index,Phase);}
            }
            halo=MathF.Abs(Tick)/80f;
            if(Tick==-1)NPC.ai[0]=0f;
        } else {
            NPC.dontTakeDamage=false;NPC.Opacity=1;
            if(NewChamber)ChamberDance();else Dance();
            if(Index!=17)ChoirStep();
            if(Delta.LengthSquared()>1850*1850&&!FootTravel)Move(P+X(0,-270),30,.16f);
        }
        FollowScore();
        NPC.ai[0]++;
        if(!onStage&&Index!=17){
        if(Index is 0 or 2 or 4 or 5 or 6 or 9 or 14) {
            if(Index==0&&BellFacing is int claw)NPC.spriteDirection=claw;
            else if(Index==5&&!dash&&Abs(NPC.velocity.X)>1.4f)NPC.spriteDirection=Math.Sign(NPC.velocity.X);
            else if(Math.Abs(Delta.X)>45f&&!dash)NPC.spriteDirection=Direction>0?1:-1;
        } else NPC.spriteDirection=-1;
        NPC.rotation=MathHelper.Lerp(NPC.rotation,MathHelper.Clamp(NPC.velocity.X*.009f,-.23f,.23f),.12f);
        }
        if(Authority && Tick%90==0) NPC.netUpdate=true;
        if(!Main.dedServ)Lighting.AddLight(C,D.Pearl.ToVector3()*((.21f+halo*.40f+.08f*Phase)*(.65f+.35f*Glass.Flash)));
    }

    public override bool PreDraw(SpriteBatch batch, Vector2 screenPos, Color drawColor)
    {
        if (HasStorm && !NPC.IsABestiaryIconDummy) { Storm.Draw(batch,screenPos,drawColor); return false; }
        if(Index==17&&!NPC.IsABestiaryIconDummy){DrawOssuary(batch,screenPos);return false;}
        var tex=Ink.Art("Boss/"+D.Key);
        int count=Main.npcFrameCount[Type];
        // Reconstruct the same atlas frame used by FindFrame. On a headless
        // renderer frameHeight may be zero even while frameCounter advances.
        int height=tex.Height/count;
        int y=NPC.IsABestiaryIconDummy?NPC.frame.Y:((int)NPC.frameCounter%count)*height;
        var src=new Rectangle(0,y,tex.Width,height);
        var center=src.Size()*.5f;
        var pos=C-screenPos;
        var fx=NPC.spriteDirection==1?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        if(NPC.IsABestiaryIconDummy){
            batch.Draw(tex,pos,src,Color.White,NPC.rotation,center,NPC.scale,fx,0);
            return false;
        }
        Surge.Perform(this,batch,tex,src,fx,screenPos,drawColor);

        return false;
    }
}

