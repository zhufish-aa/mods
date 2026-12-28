using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Wildlife;
using static Aftertides.Wildlife.Species;
using static System.MathF;

namespace Aftertides;

// Terraria handles movement and tile collision. The four synchronised AI
// fields carry phase, age and the direction/velocity committed at wind-up.
public abstract partial class Forager : ModNPC
{
    internal abstract Species Kind {get;}
    Animal Data=>Book[(int)Kind];
    enum Phase { Stalk, Windup, Strike, Recover, Turn, Return }
    Phase State=>(Phase)(int)NPC.ai[0];
    int Age=>(int)NPC.ai[1];
    Vector2 Lock{
        get=>new(NPC.ai[2],NPC.ai[3]);
        set{NPC.ai[2]=value.X;NPC.ai[3]=value.Y;}
    }
    bool Flying=>Airborne(Kind);
    bool Landed=>NPC.collideY&&NPC.velocity.Y>=0;
    bool Contact=>Kind>Skate?NativeContact:Kind is not (Cap or Warden)&&(State is Phase.Strike or Phase.Return);
    public override string Texture=>"Aftertides/Assets/Othersea/"+Name;
    public override void SetStaticDefaults()=>Main.npcFrameCount[Type]=12;
    public override void SetDefaults(){
        var d=Data;
        NPC.width=d.Width;NPC.height=d.Height;NPC.lifeMax=d.Life;
        NPC.damage=d.Damage;NPC.defense=d.Defense;NPC.value=Item.buyPrice(silver:24);
        NPC.noGravity=true;NPC.noTileCollide=false;NPC.aiStyle=-1;
        NPC.knockBackResist=Kind is Warden or Scorpion?.14f:.38f;
        NPC.HitSound=Kind is Warden or Scorpion?SoundID.NPCHit4:SoundID.NPCHit1;
        NPC.DeathSound=Kind==Warden?SoundID.NPCDeath6:SoundID.NPCDeath1;
        if(Scout(Kind)){
            NPC.chaseable=false;NPC.dontTakeDamage=true;NPC.value=0;
        }
        if(Kind is Boar or Roller or Prowler)NPC.knockBackResist=.08f;
    }
    public override void SetBestiary(BestiaryDatabase db,BestiaryEntry entry)
        =>entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.FieldNotes."+Name));
    public override float SpawnChance(NPCSpawnInfo info)=>0;
    public override void ModifyNPCLoot(NPCLoot loot){
        if(Scout(Kind))return;
        loot.Add(ItemDropRule.Common(ModContent.ItemType<WindowGlass>(),4));
        loot.Add(ItemDropRule.Common(Data.Supply,8));
    }
    public override void ModifyIncomingHit(ref NPC.HitModifiers hit){
        if(!Othersea.Bright(NPC.Center))return;
        hit.FinalDamage*=State==Phase.Recover?1.50f:1.22f;
        if(InSurge){hit.DefenseEffectiveness*=.35f;hit.SetCrit();}
    }
    public override bool CanHitPlayer(Player p,ref int slot)=>Contact&&Othersea.Active&&!Atlas.Busy()&&
        (InSurge||!Refuge(p.Center)&&!Refuge(NPC.Center))&&(Kind!=Moth||!Othersea.Bright(NPC.Center))&&
        Collision.CanHitLine(NPC.Center,1,1,p.Center,1,1);

    void Begin(Phase next){
        NPC.ai[0]=(int)next;NPC.ai[1]=0;
        if(Main.netMode!=NetmodeID.MultiplayerClient)NPC.netUpdate=true;
    }
    void Face(float dx){
        if(Abs(dx)>1)NPC.direction=NPC.spriteDirection=dx>0?1:-1;
    }
    void FloatTo(Vector2 goal,float speed,float ease){
        Vector2 to=goal-NPC.Center;
        Vector2 v=to.SafeNormalize(Vector2.Zero)*Min(speed,to.Length()*.075f);
        if(NPC.collideX)v.Y=-speed;
        if(NPC.collideY)v.X=NPC.direction*speed;
        NPC.velocity=Vector2.Lerp(NPC.velocity,v,ease);
    }
    void Stalk(Player target,Vector2 delta,bool lit){
        var n=NPC;
        Face(delta.X);
        float d=delta.Length(),dx=Abs(delta.X);
        bool ready=Age>=30;
        float wave=Age*.062f+n.whoAmI;
        float side=delta.X>0?-1:1;
        if(Flying){
            switch(Kind){
                case Owl:
                    FloatTo(target.Center+new Vector2(42*Sin(wave),-188),7.8f,.09f);
                    ready&=dx<92&&delta.Y>54&&delta.Y<310;
                    break;
                case Moth:
                    FloatTo(target.Center+new Vector2(side*(lit?87:192),-75+Sin(wave)*37),6,.11f);
                    ready&=d<310&&!lit;
                    break;
                case Warden:
                    FloatTo(target.Center+new Vector2(side*262,-72+Sin(wave)*28),4.6f,.065f);
                    ready&=d<480;
                    break;
                case Eel:
                    FloatTo(target.Center+new Vector2(side*236,-38+18*Sin(wave*1.36f)),8.7f,.1f);
                    ready&=d<332&&Abs(delta.Y)<122;
                    break;
            }
        }else{
            float pace=Kind switch{Hound=>4.4f,Scorpion=>2.9f,_=>2.1f};
            float reach=Kind switch{Hound=>216,Scorpion=>190,Cap=>380,_=>252};
            ready&=Landed&&dx<=reach&&Abs(delta.Y)<(Kind==Scorpion?44:Kind==Cap?162:110);
            bool hop=Kind==Frog;
            if(Landed){
                if(!ready&&(n.collideX||hop&&dx>reach&&Age%23==0||delta.Y< -46&&Age%30==0)){
                    n.velocity.Y=n.collideX?-8.2f:-5.5f;
                    n.velocity.X=n.direction*pace*1.32f;
                }else n.velocity.X=MathHelper.Lerp(n.velocity.X,ready||hop?0:n.direction*pace,.24f);
            }
        }
        if(!ready||!Collision.CanHitLine(n.Center,1,1,target.Center,1,1))return;
        Lock=delta.SafeNormalize(Vector2.UnitX*n.spriteDirection);
        Begin(Phase.Windup);
    }
    void Brace(Player player,Vector2 delta,bool lit){
        bool follow=State==Phase.Turn;
        int duration=follow?18:Data.Charge;
        NPC.velocity.X*=.76f;
        if(Flying)NPC.velocity.Y*=.76f;
        // Stop tracking for the last twelve ticks. The head and muzzle keep
        // the exact direction used by the subsequent lunge or projectile.
        if(Age<=duration-12){
            Face(delta.X);
            var aim=delta-NoseOffset;
            Lock=Kind switch{
                Frog=>new Vector2(Math.Clamp(delta.X/42,-6.9f,6.9f),-8.65f),
                Scorpion=>new Vector2(11*NPC.spriteDirection,0),
                Hound=>new Vector2((follow?Math.Clamp(Abs(delta.X)/15,6.6f,13.8f):10f)*NPC.spriteDirection,follow?-3.1f:-4.4f),
                Owl=>new Vector2(Math.Clamp(delta.X/15,-5,5),13.3f),
                Cap=>aim/38-new Vector2(0,SporePod.Gravity*19.5f),
                Warden=>aim.SafeNormalize(Vector2.UnitY)*8.4f,
                Eel=>(delta-new Vector2(0,18)).SafeNormalize(Vector2.UnitX*NPC.spriteDirection)*10.2f,
                _=>delta.SafeNormalize(Vector2.UnitX*NPC.spriteDirection)*8.1f
            };
        }
        if(lit&&(Kind==Scorpion&&Age>=12||Kind==Moth||follow)){
            NPC.velocity.X=-NPC.spriteDirection*2.6f;Begin(Phase.Recover);return;
        }
        if(Age<duration)return;
        if(!Collision.CanHitLine(NPC.Center,1,1,player.Center,1,1)){
            Begin(Phase.Recover);return;
        }
        if(Kind is Cap or Warden){
            Vector2 start=NPC.Center+NoseOffset;
            if(Main.netMode!=NetmodeID.MultiplayerClient&&!Collision.SolidCollision(start-new Vector2(7),14,14)){
                int type=Kind==Cap?ModContent.ProjectileType<SporePod>():ModContent.ProjectileType<KilnShard>();
                void Shoot(float angle)=>Projectile.NewProjectile(NPC.GetSource_FromAI(),start,
                    Lock.RotatedBy(angle),type,NPC.defDamage/2,0,Main.myPlayer,ai2:InSurge?1:0);
                Shoot(0);
                if(!lit&&Kind==Warden){Shoot(-.26f);Shoot(.26f);}
            }
            if(Flying)NPC.velocity=-Lock*.34f;
        }else{
            NPC.velocity=Lock;
            if(lit&&Kind==Frog)NPC.velocity.X*=.64f;
        }
        Begin(follow?Phase.Return:Phase.Strike);
    }
    // Last anticipation cel: bud above the cap, open furnace below the eye.
    Vector2 NoseOffset=>Kind==Cap?new Vector2(6*NPC.spriteDirection,-21):new Vector2(0,13);
    void Strike(bool lit){
        int limit=State==Phase.Return?18:Data.Strike;
        bool end=Age>=limit||NPC.collideX&&Contact;
        switch(Kind){
            case Owl: end|=NPC.collideY||lit&&Age>=9;break;
            case Frog: case Hound: end|=Age>3&&Landed;break;
            case Moth:
                NPC.velocity=Lock+new Vector2(0,-4*Cos(Age*Tau/limit));
                end|=lit||NPC.collideY;break;
            case Eel:
                // Two shallow beats bring the jaws back through the locked
                // line midway. A single wide beat sails over a standing player.
                NPC.velocity=Lock+new Vector2(-Lock.Y,Lock.X)*(-NPC.spriteDirection*.3f*Sin(2*Age*Tau/limit));
                end|=NPC.collideY||lit&&Age>19;break;
            case Warden: NPC.velocity*=.84f;break;
        }
        if(!end)return;
        if(Kind==Moth)NPC.velocity=new Vector2(NPC.spriteDirection*3,-3.6f);
        else if(Flying)NPC.velocity*=-.14f;
        else NPC.velocity.X*=.22f;
        Begin(Kind==Hound&&State==Phase.Strike&&!lit?Phase.Turn:Phase.Recover);
    }
    public override void AI(){
        if(!Othersea.Active){NPC.active=false;return;}
        NPC.TargetClosest(false);
        var p=Main.player[NPC.target];
        var delta=p.Center-NPC.Center;
        bool lit=Othersea.Bright(NPC.Center);
        if(!Flying)NPC.velocity.Y=Min(11,NPC.velocity.Y+.39f);
        if(!p.active||p.dead||Atlas.Busy()||!InSurge&&(Refuge(p.Center)||Refuge(NPC.Center))){
            if(State!=Phase.Stalk)Begin(Phase.Stalk);
            NPC.EncourageDespawn(30);NPC.velocity.X=delta.X>0?-3:3;
            if(Flying)NPC.velocity.Y=-2;
            Face(NPC.velocity.X);return;
        }
        NPC.ai[1]++;
        if(Kind>Skate){NativeAI(p,delta,lit);return;}
        switch(State){
            case Phase.Stalk: Stalk(p,delta,lit);break;
            case Phase.Windup: case Phase.Turn: Brace(p,delta,lit);break;
            case Phase.Strike: case Phase.Return: Strike(lit);break;
            case Phase.Recover:
                NPC.velocity.X*=.9f;
                if(Flying)NPC.velocity.Y=Kind is Owl or Moth&&Age<21?-2.8f:NPC.velocity.Y*.9f;
                if(Age>=Data.Rest)Begin(Phase.Stalk);
                break;
        }
        NPC.rotation=Flying?Math.Clamp(NPC.velocity.Y*.027f,-.39f,.68f)*NPC.spriteDirection:0;
    }
    public override void FindFrame(int height){
        NPC.frameCounter+=Flying?(Kind==Warden?.054:.15):Math.Clamp(Abs(NPC.velocity.X)*.044,.045,.26);
        int walk=(int)NPC.frameCounter%4;
        // A pounce has one extension and one landing. Repeating a launch
        // during the flight makes the legs pump and the head pop backwards.
        int frame=Kind>Skate?NativeFrame(walk):State switch{
            Phase.Windup=>4+Math.Min(3,Age*4/Data.Charge),
            Phase.Turn=>4+Math.Min(3,Age*4/18),
            Phase.Strike or Phase.Return=>Kind switch{
                Frog=>NPC.velocity.Y< -4?8:NPC.velocity.Y<2?9:10,
                Hound=>Age<4?8:NPC.velocity.Y<1?9:10,
                Owl=>8+Math.Min(2,Age/4),
                Moth=>8+Math.Min(2,Age/7),
                Eel=>Age<4?8:9+Age/6%2,
                Scorpion=>8+Age/4%3,
                _=>8+Math.Min(2,Age*3/Data.Strike)
            },
            Phase.Recover when Age<10||Kind==Hound=>11,
            Phase.Stalk when Kind==Frog&&!Landed=>NPC.velocity.Y<0?8:10,
            Phase.Stalk when Kind==Cap&&Abs(NPC.velocity.X)<.2f=>0,
            _=>walk
        };
        NPC.frame.Y=frame*height;
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color light){
        var art=Ink.Art("Othersea/"+Name);
        int h=art.Height/Main.npcFrameCount[Type];
        bool lit=NPC.IsABestiaryIconDummy||Othersea.Bright(NPC.Center);
        Color tint=Color.Lerp(light,lit?Color.White:new Color(226,224,246),.89f);
        if(!NPC.IsABestiaryIconDummy&&!Scout(Kind)&&State is Phase.Windup or Phase.Turn){
            float f=Age/(State==Phase.Turn?18f:Data.Charge);
            tint=Color.Lerp(tint,new Color(255,202,170),f*f);
        }
        // Ground sprites share a foot line six physical pixels from the base.
        var pivot=new Vector2(art.Width/2,Flying?h/2:h-6);
        var pos=(Flying?NPC.Center:NPC.Bottom)-screen;
        // Center the body, not the trailing fur or long tail, on the hitbox.
        if(Kind is Eel or Hound or Lynx or Prowler or Kite or Lamprey or Drake or Marten)pos.X-=8*NPC.spriteDirection;
        if(Kind==Kite)pos.Y+=(NPC.frame.Y/h) switch{0=>-13,1=>-12,2=>10,3=>8,11=>-13,_=>0};
        b.Draw(art,pos,new Rectangle(0,NPC.frame.Y,art.Width,h),tint*NPC.Opacity,NPC.rotation,pivot,1,
            NPC.spriteDirection<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        return false;
    }
}
public sealed class MossCrown:Forager { internal override Species Kind=>Frog; }
public sealed class AmberSting:Forager { internal override Species Kind=>Scorpion; }
public sealed class HoarfrostOwl:Forager { internal override Species Kind=>Owl; }
public sealed class MirrorMoth:Forager { internal override Species Kind=>Moth; }
public sealed class Bellcap:Forager { internal override Species Kind=>Cap; }
public sealed class BriarHound:Forager { internal override Species Kind=>Hound; }
public sealed class KilnWarden:Forager { internal override Species Kind=>Warden; }
public sealed class TideFang:Forager { internal override Species Kind=>Eel; }
