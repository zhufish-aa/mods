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

public sealed partial class MoonClaw : ModNPC
{
    enum Move { Settle, Draw, Rush, Recover, Raise, Leap, Drop, Impact, Moult, Vault, Cross, Turn, Return, Pursue, Anchor }
    Move Act=>(Move)(int)NPC.ai[0];
    int Age=>(int)NPC.ai[1];
    int Side=>NPC.ai[2]<0?-1:1;
    bool Broken=>NPC.ai[3]!=0;
    bool Authority=>Main.netMode!=NetmodeID.MultiplayerClient;
    Vector2 start,goal;
    int length;
    bool Open=>Act==Move.Recover||Act==Move.Impact&&Age>=12||Act==Move.Anchor&&Age is >=31 and <=99;
    bool Bite=>(Act==Move.Rush||Act==Move.Cross||Act==Move.Return)&&Age>=length-6&&Age<=length+3;
    bool Falling=>Act==Move.Drop&&Age>=length*2/3;
    float Time=>Math.Clamp(Age/(float)Math.Max(1,length),0,1);
    static float Ease(float t)=>MathHelper.SmoothStep(0,1,Math.Clamp(t,0,1));
    public override string Texture=>"Aftertides/Assets/Moonfall/Shell";
    public override void SetDefaults(){
        NPC.width=104;NPC.height=64;NPC.lifeMax=98500;NPC.damage=144;NPC.defense=62;
        NPC.netAlways=true;NPC.npcSlots=4;NPC.knockBackResist=0;
        NPC.noGravity=NPC.noTileCollide=true;NPC.aiStyle=-1;
        NPC.value=Item.buyPrice(gold:4);NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=SoundID.NPCDeath14;
    }
    public override void ApplyDifficultyAndPlayerScaling(int numPlayers,float balance,float bossAdjustment){
        NPC.lifeMax=(int)(NPC.lifeMax*.76f*balance);NPC.damage=(int)(NPC.damage*.72f);
    }
    public override bool CheckActive()=>!Moonfall.Duel;
    public override void SetBestiary(BestiaryDatabase db,BestiaryEntry entry)=>
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.MoonClawLore"));
    public override void ModifyNPCLoot(NPCLoot loot){
        loot.Add(ItemDropRule.Common(ModContent.ItemType<VeinCompass>()));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<MirrorDust>(),1,6,10));
        loot.Add(ItemDropRule.Common(ModContent.ItemType<WindowGlass>(),1,3,6));
    }
    public override void OnKill()=>Moonfall.Victory(NPC);
    public override void HitEffect(NPC.HitInfo hit){
        if(NPC.life<=0)Pulse("Shatter","Break",NPC.Center,-Vector2.UnitY,1.2f);
    }
    public override void ModifyIncomingHit(ref NPC.HitModifiers hit){
        if(!Open||!Othersea.Bright(NPC.Center))return;
        hit.DefenseEffectiveness*=.15f;hit.SetCrit();hit.FinalDamage*=1.26f;
    }
    public override void SendExtraAI(BinaryWriter w){
        w.Write(start.X);w.Write(start.Y);w.Write(goal.X);w.Write(goal.Y);w.Write(length);
    }
    public override void ReceiveExtraAI(BinaryReader r){
        start=new(r.ReadSingle(),r.ReadSingle());goal=new(r.ReadSingle(),r.ReadSingle());length=r.ReadInt32();
    }
    internal static Vector2 Perch(Vector2 p){
        int x=Math.Clamp((int)(p.X/16),30,Main.maxTilesX-31);
        int top=Math.Clamp((int)(p.Y/16)-7,20,Main.maxTilesY-25);
        for(int y=top;y<Math.Min(top+85,Main.maxTilesY-12);y++){
            if(!WorldGen.SolidTile(x,y))continue;
            int floor=y;
            for(int i=x-3;i<=x+3;i++)
                while(floor>top&&WorldGen.SolidTile(i,floor-1))floor--;
            return new Vector2(16*x+8,16*floor-50);
        }
        // A deliberately excavated world must still be playable.
        return new Vector2(x*16+8,p.Y);
    }
    static void Pulse(string fx,string sound,Vector2 at,Vector2 axis,float size){
        Foredeck.Play(fx,at,axis,size);
        DeckSound.Play(sound,at,.75f);
    }
    void Begin(Move action,int duration,Vector2 end,int facing=0){
        if(!Authority)return;
        start=NPC.Center;goal=end;length=duration;
        NPC.ai[0]=(int)action;NPC.ai[1]=0;
        if(facing!=0)NPC.ai[2]=facing;
        NPC.velocity=Vector2.Zero;NPC.netUpdate=true;
    }
    void Hold(Move action,int duration)=>Begin(action,duration,NPC.Center);
    void Fly(float progress,float height=0){
        NPC.velocity=Vector2.Lerp(start,goal,progress)-Vector2.UnitY*(4*height*progress*(1-progress))-NPC.Center;
    }
    // Accelerate over the first fifth and brake over the last fifth. Peak
    // speed is only 1.25 times mean speed even for the longest chase.
    static float Glide(float t)=>t<.2f?3.125f*t*t:t>.8f?1-3.125f*(1-t)*(1-t):1.25f*t-.125f;
    // A runner gets a long non-damaging bound instead of a faster bite.
    // Pick the landing point once. Crossing underneath breaks the pursuit.
    bool Pursue(Player p,int face){
        float gap=Abs(p.Center.X-NPC.Center.X);
        if(gap<490)return false;
        float speed=Math.Clamp(p.velocity.X*face,0,16);
        int duration=Math.Clamp((int)((gap-150)/(22-speed)),28,85);
        var ahead=p.Center+new Vector2((speed*duration-150)*face,-104);
        Begin(Move.Pursue,duration,Limit(ahead,duration*22),face);
        return true;
    }
    void Prepare(Player p,int face){
        if(Pursue(p,face))return;
        if(Broken){Intercept(p,face);return;}
        // Stay planted for a stationary opponent. Sidestep during the
        // wind-up only if the opponent is already moving out of reach.
        float run=Math.Clamp(p.velocity.X*face,0,15);
        float dx=Math.Clamp((p.Center.X-NPC.Center.X)*face+run*34-230,0,440);
        Vector2 at=NPC.Center;
        if(run>3||Act==Move.Pursue)at=Perch(at+new Vector2(face*dx,0));
        Begin(Move.Draw,41,Limit(at,452),face);
    }
    void Volley(int pass){
        if(!Authority)return;
        // Separate lanes radiate from the actual point of impact. The second
        // comb crosses the first one's lanes after the gap has travelled out.
        int count=Broken?8:6;
        var at=NPC.Center+new Vector2(0,32);
        for(int k=-count;k<=count;k++){
            if(Math.Abs(k)==(pass==0?2:4)||k==0&&pass==1)continue;
            float angle=(k+pass*.48f)*1.34f/count;
            float speed=(pass==0?13.6f:10.9f)+(Broken?2:0);
            var v=(-Vector2.UnitY).RotatedBy(angle)*speed;
            Projectile.NewProjectile(NPC.GetSource_FromAI(),at,v,ModContent.ProjectileType<MoonShard>(),
                NPC.defDamage/2,0,Main.myPlayer,pass==0?.19f:.24f);
        }
    }
    static Vector2 Lead(Player p,float ticks)=>p.Center+Vector2.Clamp(p.velocity*ticks,new Vector2(-570,-117),new Vector2(570,117));
    Vector2 Limit(Vector2 v,float reach){
        var d=v-NPC.Center;
        return NPC.Center+d.SafeNormalize(Vector2.UnitX)*Min(reach,d.Length());
    }
    public override void AI(){
        if(!Moonfall.Duel){if(Authority)NPC.active=false;return;}
        NPC.TargetClosest(false);
        var p=Main.player[NPC.target];
        NPC.velocity=Vector2.Zero;
        if(!p.active||p.dead||p.ghost)return;
        NPC.ai[1]++;
        int face=p.Center.X>=NPC.Center.X?1:-1;
        float t=Time;
        // A half-health hit cannot eat a committed swing or cut off the
        // trailing volley. Finish the recoil before shedding the armour.
        bool rested=Act is Move.Settle or Move.Recover||Act==Move.Impact&&Age>=27||
            Act==Move.Pursue&&Age==length+1||Act==Move.Anchor&&Age>=length;
        if(!Broken&&NPC.life<=NPC.lifeMax/2&&rested){
            if(Authority){NPC.ai[3]=1;Hold(Move.Moult,52);}
            return;
        }
        switch(Act){
            case Move.Settle:
                if(Age==1)Pulse("Tiller","Keel",NPC.Center+new Vector2(0,42),-Vector2.UnitY,.63f);
                if(Age>=34)LockDown(p,face);
                break;
            case Move.Anchor:
                Anchor(p,face);
                break;
            case Move.Pursue:
                if(Age==1)Pulse("Breakaway","Scuttle",start,new Vector2(Side,0),.61f);
                Fly(Glide(t),98);
                if(Age>length)Prepare(p,face);
                break;
            case Move.Draw: case Move.Turn:
                bool counter=Act==Move.Turn;
                Fly(Glide(counter?Min(1,t*1.2f):t),counter?21:0);
                if(Age==1)Pulse("Nacre","Tension",Hand(Side).Hinge,new Vector2(Side,0),.52f);
                if(Age>length){
                    var aim=BiteTarget(p,counter?14:19,new Vector2(134*Side,23),counter?392:485);
                    Begin(counter?Move.Return:Move.Rush,counter?17:21,aim);
                }
                break;
            case Move.Rush: case Move.Cross: case Move.Return:
                if(Age==1)Pulse("Breakaway","Rake",start,new Vector2(Side,0),.69f);
                Fly(Glide(t),Act==Move.Rush?17:0);
                if(Age==length)Pulse("Dent","Snapjaw",Hand(Side).Tip,new Vector2(Side,0),.97f);
                if(Age>=length+6){
                    if(Act==Move.Cross){
                        float gap=(p.Center.X-NPC.Center.X)*face;
                        // Leave the target space to cross. Keep moving with a
                        // fleeing target for 25 ticks, then brace for six.
                        float run=Math.Clamp(p.velocity.X*face,0,16);
                        float travel=Math.Clamp(gap+run*31-187,-162,472);
                        Begin(Move.Turn,30,NPC.Center+new Vector2(face*travel,-24),face);
                    }
                    else if(Act==Move.Return)Begin(Move.Raise,26,NPC.Center,face);
                    else Begin(Move.Recover,37,Limit(Perch(NPC.Center),220));
                }
                break;
            case Move.Recover:
                Fly(Ease(t));
                if(Age>length&&!Pursue(p,face))Begin(Move.Raise,32,NPC.Center,face);
                break;
            case Move.Raise:
                if(Age==1)Pulse("Nacre","Draw",NPC.Center,-Vector2.UnitY,.66f);
                if(Age>=length){
                    var floor=Perch(Lead(p,38));
                    var high=new Vector2(floor.X,Min(floor.Y-240,p.Center.Y-125));
                    Begin(Move.Leap,36,Limit(high,785));
                }
                break;
            case Move.Leap:
                Fly(Glide(t),49);
                if(Age==1)Pulse("Breakaway","Scuttle",start,-Vector2.UnitY,.6f);
                if(Age>=length+10){
                    var down=Perch(new Vector2(NPC.Center.X,p.Center.Y-32));
                    down=Limit(down,900);
                    Begin(Move.Drop,Math.Clamp((int)(Vector2.Distance(NPC.Center,down)/16),16,58),down);
                }
                break;
            case Move.Drop:
                Fly(t*t*(1.55f-.55f*t));
                if(Age==1)DeckSound.Play("Fall",NPC.Center,.6f);
                if(Age==length+1){
                    Pulse("Tiller","Hammer",NPC.Center+new Vector2(0,45),-Vector2.UnitY,1.05f);
                    Volley(0);Hold(Move.Impact,Broken?46:56);
                }
                break;
            case Move.Impact:
                if(Age==19){
                    Pulse("Shatter","Salt",NPC.Center+new Vector2(0,32),-Vector2.UnitY,.65f);
                    Volley(1);
                }
                if(Age>=length)LockDown(p,face);
                break;
            case Move.Moult:
                if(Age==20)Pulse("Shatter","Break",NPC.Center,-Vector2.UnitY,1.16f);
                if(Age>=length)Prepare(p,face);
                break;
            case Move.Vault:
                Fly(Glide(t),79);
                if(Age==1)Pulse("Tiller","Keel",start+new Vector2(0,42),-Vector2.UnitY,.73f);
                if(Age==19)Pulse("Nacre","Latch",Hand(Side).Hinge,new Vector2(Side,0),.54f);
                if(Age>=length+11){
                    var aim=BiteTarget(p,17,new Vector2(128*Side,27),437);
                    Begin(Move.Cross,19,aim);
                }
                break;
        }
    }
    Vector2 BiteTarget(Player p,int frames,Vector2 grip,float reach){
        var aim=Lead(p,frames)-grip;
        // Never attack backwards when a player slips under the raised claw.
        if((aim.X-NPC.Center.X)*Side<0)aim.X=NPC.Center.X;
        aim=Limit(aim,reach);
        // A descending player can project below the surface. Sample from
        // the current height to find the actual ledge before the next bite.
        var ground=Perch(new Vector2(aim.X,Min(p.Center.Y,aim.Y)));
        aim.Y=Min(aim.Y,Max(ground.Y,NPC.Center.Y-reach));
        return aim;
    }
    void Intercept(Player p,int face){
        var intercept=Lead(p,40)-new Vector2(255*face,139);
        Begin(Move.Vault,30,Limit(intercept,603),face);
    }
    public override bool CanHitPlayer(Player p,ref int slot)=>(Bite||Falling)&&
        Collision.CanHitLine(NPC.Center,1,1,p.Center,1,1);
    public override bool ModifyCollisionData(Rectangle victim,ref int slot,ref MultipliableFloat damage,ref Rectangle box){
        if(Bite&&Hand(Side).Clips(victim))box=victim;
        return true;
    }
    public override void OnHitPlayer(Player player,Player.HurtInfo hurtInfo){
        if(hurtInfo.Damage>0&&player.whoAmI==Main.myPlayer)
            Pulse("Dent","Rivet",player.Center,(player.Center-NPC.Center).SafeNormalize(Vector2.UnitX),.63f);
    }
}
