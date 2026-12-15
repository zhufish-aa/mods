using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using static System.MathF;
namespace Aftertides;

// A sentry only exists during its crossing. No item drops, statue farming or ghost
// damage after leaving. The attack clock also drives pose, heading and sockets.
public sealed class UndertowShade:ModNPC
{
    public override string Texture=>"Aftertides/Assets/Breakwater/Briner";
    internal string Sheet=>Kind switch {
        0=>"Breakwater/Briner",1=>"Breakwater/WingLamp",2=>"Breakwater/GlassBell",_=>"Breakwater/BlackAngler"
    };
    int Kind=>Math.Clamp((int)NPC.ai[2],0,3);
    int Route=>Math.Clamp((int)NPC.ai[3],0,19);
    int Time=>(int)NPC.ai[1];
    int Span=>Kind switch{0=>138,1=>158,2=>184,_=>209};
    bool Biting;
    KeeperMotion stroke;
    Vector2 departure,launch;
    int launchTime=-100;
    Color Tone=>Atlas.Data[Route].Pearl;
    public override void SetStaticDefaults(){
        Main.npcFrameCount[Type]=16;
        NPCID.Sets.CantTakeLunchMoney[Type]=true;
        // Mode 1 stores a sample every simulation tick. Mode 0 skips every
        // other tick and would cut across the angler's tight return arc.
        NPCID.Sets.TrailCacheLength[Type]=8;
        NPCID.Sets.TrailingMode[Type]=1;
    }
    public override void SetBestiary(BestiaryDatabase database,BestiaryEntry entry){
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary.UndertowShade"));
    }
    public override void SetDefaults(){
        NPC.width=37;NPC.height=38;NPC.lifeMax=19000;NPC.damage=15;
        NPC.defense=1;NPC.knockBackResist=.38f;NPC.value=0;NPC.aiStyle=-1;
        NPC.noTileCollide=true;NPC.noGravity=true;NPC.lavaImmune=true;NPC.npcSlots=.54f;
        NPC.HitSound=SoundID.NPCHit4;NPC.DeathSound=SoundID.NPCDeath19;
        NPC.buffImmune[BuffID.Confused]=true;NPC.netAlways=true;
    }
    public override void OnSpawn(IEntitySource source){
        if(Main.netMode==NetmodeID.MultiplayerClient)return;
        int count=0;
        foreach(var p in Main.ActivePlayers)if(!p.dead&&Crossing.Near(p.Center))count++;
        int health=Route switch{4=>127,9=>488,11=>1230,17=>3260,_=>4360};
        float growth=Main.masterMode?1.49f:Main.expertMode?1.28f:1f;
        NPC.lifeMax=(int)(health*growth*(Crossing.Storm?1.26f:1f)*(1+Math.Clamp(count-1,0,5)*.22f));
        NPC.life=NPC.lifeMax;NPC.defense=Route switch{4=>3,9=>10,11=>18,_=>32};
        NPC.defDamage=NPC.damage=(int)((Route switch{4=>20,9=>41,11=>53,17=>77,_=>87})*growth);
        NPC.netUpdate=true;
    }
    // Life maxima can differ by party count; sync the dynamic stats as well as ordinary NPC state.
    public override void SendExtraAI(System.IO.BinaryWriter w){
        w.Write(NPC.lifeMax);w.Write(NPC.life);w.Write((short)NPC.damage);w.Write((short)NPC.defense);
    }
    public override void ReceiveExtraAI(System.IO.BinaryReader r){
        NPC.lifeMax=Math.Clamp(r.ReadInt32(),1,100000);NPC.life=Math.Clamp(r.ReadInt32(),0,NPC.lifeMax);NPC.defDamage=NPC.damage=r.ReadInt16();NPC.defense=r.ReadInt16();
    }
    public override bool CheckActive()=>false;
    internal int Cell
    {
        get {
            if(NPC.IsABestiaryIconDummy||Time<=0)return (int)NPC.frameCounter&3;
            int t=(Time-1)%Span;
            if(stroke.Active){
                if(Biting)return 8+((t-stroke.Start)/(Kind==1?2:3)&3);
                if(t<stroke.Start)return 4+((t-stroke.Start+stroke.Charge)/4&3);
                // The medusa's first recoil is interrupted by its approach to
                // the second dash. Its second recoil runs across the loop.
                if(t-stroke.End<12)return 12+((t-stroke.End)/3&3);
            }
            int recover=Time-1-launchTime-(Kind==2?18:0);
            if(Kind==2&&launchTime>=0&&launchTime%Span==163&&recover is >=0 and <12)
                return 12+(recover/3&3);
            return ((Time+NPC.whoAmI*2)/(Kind==1?4:6))&3;
        }
    }
    public override void FindFrame(int h){
        NPC.frameCounter=(NPC.frameCounter+.18)%4;
        NPC.frame.Y=h*Cell;
    }
    public override bool CanHitPlayer(Player p,ref int cooldownSlot)=>Biting&&Crossing.Near(p.Center)&&OnWatch;
    public override void AI(){
        stroke=default;
        if(!OnWatch){
            Biting=false;NPC.velocity=Vector2.Zero;
            if(Main.netMode!=NetmodeID.MultiplayerClient){NPC.active=false;NPC.netUpdate=true;}
            return;
        }
        NPC.timeLeft=560;
        if(!NPC.HasValidTarget||Time%56==0)NPC.TargetClosest(false);
        if(!NPC.HasValidTarget){NPC.velocity*=.84f;Biting=false;return;}
        Vector2 c=NPC.Center;var player=Main.player[NPC.target];
        var p=player.Center;
        int tick=Time%Span;float side=(NPC.whoAmI%2==0?1:-1);
        float baseSpeed=Crossing.Storm?1.18f:1;
        Biting=false;
        void Follow(Vector2 to,float max,float accel=.1f){
            NPC.velocity=KeeperMotion.Chase(c,NPC.velocity,to,max*baseSpeed,accel);
        }
        void Dash(int start,int end,float speed,int lead=0){
            stroke=new(start,end,speed*baseSpeed,lead);
            if(tick<start){
                NPC.velocity*=.83f;
            }else if(tick<end){
                Biting=true;
                if(tick==start){
                    NPC.velocity=stroke.Aim(c,p,player.velocity);
                    NPC.netUpdate=true;
                    if(!Main.dedServ)SoundEngine.PlaySound(Soundboard.Touch(Kind),c);
                }
            }else NPC.velocity*=.945f;
        }
        switch(Kind){
            case 0:
                if(tick<48)Follow(p+new Vector2(side*171,-103+Sin(tick*.087f)*42),7);
                else Dash(78,106,9);
                break;
            case 1:
                if(tick<77)Follow(p+new Vector2(Cos(Time*.043f)*227,Sin(Time*.043f)*112-72),10);
                else Dash(107,132,14,8);
                break;
            case 2:
                if(tick<55)Follow(p+new Vector2(0,-193),13,.152f);
                else if(tick<117)Dash(85,111,15,3);
                else if(tick<133)Follow(p+new Vector2(143*side,-14),14,.19f);
                else Dash(163,181,15);
                break;
            default:
                if(tick<68)Follow(p+new Vector2(side*266,-53),12);
                else if(tick<135)Dash(98,125,18,6);
                else{
                    stroke=new(152,196,17*baseSpeed,0,true);
                    NPC.velocity=stroke.Turn(c,NPC.velocity,p,side,tick);
                    Biting=tick>=stroke.Start&&tick<stroke.End;
                }
                break;
        }
        if(Biting&&tick==stroke.Start){departure=c;launch=NPC.velocity;launchTime=Time;}
        // Never turn the open jaws backward when passing through the target.
        // This changes the sprite only: contact and physics use their old clock.
        NPC.spriteDirection=Biting&&Abs(NPC.velocity.X)>.08f ? Sign(NPC.velocity.X) : p.X<c.X?-1:1;
        NPC.rotation=Kind==3&&Biting
            ?MathHelper.Clamp(Atan2(NPC.velocity.Y*NPC.spriteDirection,Abs(NPC.velocity.X)),-1.23f,1.23f)
            :MathHelper.Clamp(NPC.velocity.X*.026f,-.46f,.46f);
        NPC.ai[1]++;
        if(Time%90==0&&Main.netMode==NetmodeID.Server)NPC.netUpdate=true;
        if(!Main.dedServ)Lighting.AddLight(c,Tone.ToVector3()*.28f);
    }
    public override bool PreDraw(SpriteBatch b,Vector2 screenPos,Color color){
        if(!NPC.IsABestiaryIconDummy&&!Main.gameMenu&&!OnWatch)return false;
        var a=Ink.Art(Sheet);
        int cell=Cell;
        var row=new Rectangle(0,cell*64,64,64);
        var p=NPC.Center-screenPos;
        var fx=NPC.spriteDirection<0?SpriteEffects.None:SpriteEffects.FlipHorizontally;
        if(!NPC.IsABestiaryIconDummy&&!Main.gameMenu&&NPC.HasValidTarget&&Time>0){
            int tick=(Time-1)%Span;
            KeeperWake.Paint(NPC,screenPos,Kind,stroke,tick,Biting,departure,launch,Time-1-launchTime,KeeperPins.At(Kind,cell));
        }
        b.Draw(a,p,row,Color.Lerp(color,Color.White,.82f),NPC.rotation,new Vector2(32),1f,fx,0);
        return false;
    }
    internal bool OnWatch=>Crossing.Running&&Crossing.Session==(int)NPC.ai[0]&&!Atlas.Busy();
    internal int Coat=>Kind==2&&stroke.Start==163?4:Kind;
    public override void HitEffect(NPC.HitInfo hit){
        // The client gets this hook for a fatal strike too; OnKill is not sent
        // to multiplayer clients. Reserve the latter for authoritative progress.
        if(!Main.dedServ&&OnWatch&&hit.Damage>0)
            Breakwater.Chip(NPC,Coat,hit);
    }
    public override void OnKill(){
        Crossing.CountShade(NPC);
    }
}
