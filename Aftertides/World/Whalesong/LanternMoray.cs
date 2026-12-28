using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class LanternMoray : ModNPC
{
    enum Act { Arrive, Hunt, Lunge, Brood, Broadside, Roar, Fork, Feast, Stun, Cascade, Dive, Storm, Guillotine, Salvo }
    Act Move=>(Act)(int)NPC.ai[0];
    int Age=>(int)NPC.ai[1];
    int Face=>NPC.ai[2]>0?1:-1;
    int Stage=>(int)NPC.ai[3];
    Vector2 origin,anchor,end;
    int duration,round,last=-1;
    bool upper;
    const int Length=420;
    internal const int Joints=8;
    internal Vector2 Spine(int i)=>Point(i*Length/10f);
    static float Smooth(float t)=>MathHelper.SmoothStep(0,1,Math.Clamp(t,0,1));
    static float Glide(float t)=>t<.18f?t*t/.2952f:t>.82f?1-(1-t)*(1-t)/.2952f:(t-.09f)/.82f;
    float Progress=>Math.Clamp(Age/(float)Math.Max(1,duration),0,1);
    bool Attack=>Move==Act.Lunge&&Progress is >.1f and <.9f||Move==Act.Dive&&Age is >=39 and <72;
    bool Stunned=>Move==Act.Stun;
    bool Luring=>Move==Act.Feast&&Age is >=44 and <115;
    public override string Texture=>"Aftertides/Assets/Whalesong/Moray";
    public override void SetStaticDefaults(){
        NPCID.Sets.NoMultiplayerSmoothingByType[Type]=true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Scale=.55f,PortraitScale=.65f});
    }
    public override void SetDefaults(){
        NPC.width=102;NPC.height=60;NPC.lifeMax=186000;NPC.damage=186;NPC.defense=70;
        NPC.npcSlots=6;NPC.knockBackResist=0;NPC.aiStyle=-1;
        NPC.noGravity=NPC.noTileCollide=NPC.netAlways=NPC.lavaImmune=true;
        NPC.HitSound=SoundID.NPCHit1;NPC.DeathSound=SoundID.NPCDeath13;
        NPC.value=Item.buyPrice(gold:9);
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers,float balance,float bossAdjustment){
        NPC.lifeMax=(int)(NPC.lifeMax*.76f*balance);NPC.damage=(int)(NPC.damage*.72f);
    }
    public override bool CheckActive()=>!Whalesong.Finale;
    public override void SetBestiary(BestiaryDatabase db,BestiaryEntry e)=>
        e.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.MorayLore"));
    public override void ModifyNPCLoot(NPCLoot loot){
        loot.Add(ItemDropRule.Common(ModContent.ItemType<LanternRoe>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<RibHeart>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<AbyssalMarrow>(),1,30,39));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<PhosphorSac>(),1,12,17));
    }
    public override void OnKill()=>Whalesong.End();
    public override void SendExtraAI(BinaryWriter w){
        foreach(var p in new[]{origin,anchor,end}){w.Write(p.X);w.Write(p.Y);}
        w.Write(duration);w.Write(upper);w.Write(clock);w.Write(fromAngle);w.Write(reversing);
    }
    public override void ReceiveExtraAI(BinaryReader r){
        Vector2 Read()=>new(r.ReadSingle(),r.ReadSingle());
        origin=Read();anchor=Read();end=Read();duration=r.ReadInt32();upper=r.ReadBoolean();clock=r.ReadSingle();fromAngle=r.ReadSingle();reversing=r.ReadBoolean();
    }
    internal void Rig(){
        var prey=Whalesong.Prey(NPC.Center);
        if(prey==null){Whalesong.End();return;}
        Begin(Act.Arrive,58,prey.Center,prey.Center+new Vector2(174,-67),-1);
        for(int i=1;i<=Joints;i++){
            var pos=Spine(i);
            int slot=NPC.NewNPC(NPC.GetSource_FromAI(),(int)pos.X,(int)pos.Y,
                ModContent.NPCType<MorayScale>(),1,NPC.whoAmI,i);
            if(slot>=Main.maxNPCs||Main.npc[slot].ModNPC is not MorayScale link){
                Whalesong.End();return;
            }
            link.Place(this);Main.npc[slot].netUpdate=true;
        }
    }
    void Begin(Act move,int frames,Vector2 focus,Vector2 goal,int sign){
        if(!Whalesong.Host)return;
        fromAngle=duration==0?PI:Angle(0);reversing=duration>0&&sign!=Face;
        duration=frames;origin=NPC.Center;anchor=focus;end=goal;
        NPC.ai[0]=(int)move;NPC.ai[1]=0;NPC.ai[2]=sign;
        NPC.velocity=Vector2.Zero;NPC.netUpdate=true;
    }
    // Each phase introduces all its openers, then reshuffles without replacement
    // across the last move. A volley already in progress always gets its recoil.
    void Next(Player p){
        if(!Whalesong.Host)return;
        int side=NPC.Center.X>p.Center.X?-1:1;
        Vector2 mark=p.Center;
        if(Stage<2 && NPC.life<=NPC.lifeMax*(Stage==0?.68f:.32f)){
            NPC.ai[3]++;round=0;last=-1;Whalesong.Purge();
            Begin(Act.Roar,68,mark,mark+new Vector2(-side*156,-76),side);
            return;
        }
        int count=Stage==0?3:4;
        int pick=round<count?round:(last+Main.rand.Next(1,count))%count;
        round++;last=pick;upper=!upper;
        Act act=Stage switch{
            0=>pick switch{0=>Act.Hunt,1=>Act.Broadside,_=>Act.Brood},
            1=>pick switch{0=>Act.Fork,1=>Act.Cascade,2=>Act.Feast,_=>Act.Dive},
            _=>pick switch{0=>Act.Storm,1=>Act.Guillotine,2=>Act.Salvo,_=>Act.Feast}
        };
        (int span,int x,int y)=act switch{
            Act.Hunt=>(102,-267,upper?-73:69),
            Act.Broadside=>(151,196,upper?-138:138),
            Act.Brood=>(146,-255,-120),
            Act.Fork=>(175,-250,upper?-86:84),
            Act.Cascade=>(141,192,-131),
            Act.Feast=>(174,-162,55),
            Act.Dive=>(98,-136,183),
            Act.Storm=>(169,198,upper?-137:136),
            Act.Guillotine=>(153,-242,-86),
            _=>(125,-252,116)
        };
        Begin(act,span,mark,mark+new Vector2(x*side,y),side);
    }
    public override void AI(){
        NPC.velocity=Vector2.Zero;
        if(!Whalesong.Finale){if(Whalesong.Host)NPC.active=false;return;}
        var p=Whalesong.Prey(NPC.Center);
        if(p==null||duration==0)return;
        NPC.timeLeft=600;NPC.target=p.whoAmI;NPC.ai[1]++;clock++;
        float u=Progress;
        float approach=Smooth(Age/Math.Clamp(28+Vector2.Distance(origin,end)*.022f,30,62));
        Vector2 dest=Vector2.Lerp(origin,end,approach);
        dest.Y+=Sin(u*Tau)*(Move==Act.Stun?5:18);
        if(Move is Act.Hunt or Act.Roar or Act.Arrive)
            dest+=new Vector2(-Face*40*Smooth((Age-duration+22)/20f),-65*Sin(u*PI));
        if(Move is Act.Broadside or Act.Storm or Act.Cascade)
            dest.X+=Face*100*(u-.5f);
        if(Move==Act.Lunge){
            dest=Vector2.Lerp(origin,end,Glide(u));
            dest.Y-=38*Sin(u*PI);
        }
        if(Move==Act.Dive){
            float dive=Smooth((Age-36)/38f);
            dest=Vector2.Lerp(Vector2.Lerp(origin,end,Smooth(Age/35f)),anchor+new Vector2(Face*181,-214),dive);
        }
        if(Move==Act.Feast)dest.X+=Face*73*Sin(Smooth((Age-67)/68f)*PI);
        if(Move==Act.Fork){
            // Let the jaw settle before the telegraph, kick on discharge
            // and re-seat it before the next bolt. No live retargeting.
            dest=Vector2.Lerp(origin,end,Smooth(Age/37f));
            dest.X-=Face*Recoil*10;
        }
        if(Move==Act.Guillotine)dest.X-=Face*Recoil*32;
        // Teleports cannot drag the eel across the whole arena in one tick.
        var delta=dest-NPC.Center;
        NPC.velocity=delta.LengthSquared()>30*30?delta.SafeNormalize(Vector2.UnitX)*30:delta;
        Cast();
        if(Age<=duration)return;
        if(Move==Act.Hunt||Move==Act.Salvo){
            var v=(p.Center-NPC.Center).SafeNormalize(new Vector2(Face,0));
            float reach=Math.Clamp(Vector2.Distance(p.Center,NPC.Center)+300,530,1070);
            Begin(Act.Lunge,(int)(reach/(Stage==2?22:18))+7,p.Center,NPC.Center+v*reach,v.X>0?1:-1);
        }else Next(p);
    }
    public override bool CanHitPlayer(Player p,ref int slot)=>Attack;
    public override void ModifyIncomingHit(ref NPC.HitModifiers hit){
        if(Stunned){hit.SetCrit();hit.FinalDamage*=1.5f;}
        else if(Whalesong.Lit(NPC.Center)){hit.DefenseEffectiveness*=.23f;hit.FinalDamage*=1.15f;}
    }
    public override void HitEffect(NPC.HitInfo hit){
        if(NPC.life<=0){
            for(int i=0;i<=Joints;i+=2)Foredeck.Play("Shatter",Spine(i),-Vector2.UnitY,1);
            DeckSound.Play("Sounder",NPC.Center,.95f);
            return;
        }
        if(!Whalesong.Host||!Luring||hit.Damage<=0||!Whalesong.Lit(Lure))return;
        Whalesong.Purge();
        Begin(Act.Stun,88,anchor,NPC.Center+new Vector2(-Face*34,70),Face);
    }
}
public sealed class MorayScale : ModNPC
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Spark";
    int Index=>(int)NPC.ai[1];
    LanternMoray Parent=>(uint)NPC.ai[0]<Main.maxNPCs&&Main.npc[(int)NPC.ai[0]].active?
        Main.npc[(int)NPC.ai[0]].ModNPC as LanternMoray:null;
    public override void SetStaticDefaults(){
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Hide=true});
        NPCID.Sets.NoMultiplayerSmoothingByType[Type]=true;
        NPCID.Sets.ImmuneToRegularBuffs[Type]=true;
    }
    public override void SetDefaults(){
        NPC.width=42;NPC.height=38;NPC.lifeMax=186000;NPC.defense=68;NPC.aiStyle=-1;NPC.npcSlots=0;
        NPC.knockBackResist=0;NPC.netAlways=NPC.noGravity=NPC.noTileCollide=NPC.dontCountMe=true;
        NPC.chaseable=false;NPC.dontTakeDamage=true;
    }
    public override bool CheckActive()=>false;
    public override bool PreKill()=>false;
    public override bool? DrawHealthBar(byte position,ref float scale,ref Vector2 at)=>false;
    public override void ModifyIncomingHit(ref NPC.HitModifiers hit)=>hit.FinalDamage*=Whalesong.Lit(NPC.Center)?.69f:.44f;
    public override void ModifyHitByProjectile(Projectile q,ref NPC.HitModifiers hit){
        if(q.penetrate!=1)hit.FinalDamage*=.42f;
    }
    internal void Place(LanternMoray boss){
        NPC.Center=boss.Spine(Index);NPC.velocity=Vector2.Zero;
        NPC.life=boss.NPC.life;NPC.lifeMax=boss.NPC.lifeMax;
        NPC.realLife=boss.NPC.whoAmI;NPC.timeLeft=600;NPC.dontTakeDamage=false;
    }
    public override void AI(){
        if(Parent is { } boss&&Index is >=1 and <=LanternMoray.Joints)Place(boss);
        else if(Whalesong.Host)NPC.active=false;
    }
    public override bool PreDraw(Microsoft.Xna.Framework.Graphics.SpriteBatch b,Vector2 screen,Color c)=>false;
}
