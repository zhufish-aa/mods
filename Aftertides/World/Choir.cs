using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.ModLoader.IO;
using Terraria.GameContent.Bestiary;
using static System.MathF;
namespace Aftertides;

// A non-combat interlude. A visitor sings only if someone keeps pace with its halo.
// Colonies can be rebuilt in an older world from blocks that the bosses drop.
public sealed partial class ReefWorld : ModSystem
{
    internal static readonly List<Point> Survey=new();
    internal static int Voices {get;private set;}
    int duration;
    static int Species(int i)=>i switch {0=>ModContent.NPCType<Chanter>(),1=>ModContent.NPCType<Kestrel>(),2=>ModContent.NPCType<Censer>(),_=>ModContent.NPCType<Sailmoray>()};
    internal static bool Open(int i)=>i switch {0=>true,1=>Main.hardMode,2=>NPC.downedMoonlord,3=>Voyage.Cleared(14),_=>false};
    internal static string Title(int i)=>i switch {
        0=>Atlas.L("潮谣螺","Chanting shell"),1=>Atlas.L("击弦翠鸟","Dulcimer fisher"),
        2=>Atlas.L("烛纱乌贼","Censer squid"),_=>Atlas.L("云带海鳗","Cloud moray")
    };
    internal static string Detail(int i)=>i switch{
        0=>Atlas.L("缓缓漂游，站在螺壳旁边。","Drifts slowly. Stay beside the shell."),
        1=>Atlas.L("会在栖点间俯冲，跟住它的落脚处。","Follows two perches. Meet it at the next one."),
        2=>Atlas.L("上下起伏，随它一起浮沉。","Rise and fall with its lantern."),
        _=>Atlas.L("沿双环游动，在交会处等。","Swims a figure eight. Wait at the crossing.")
    };
    internal static string Lock(int i)=>i switch {
        1=>Atlas.L("进入困难模式","Enter Hardmode"),
        2=>Atlas.L("击败月亮领主","Defeat the Moon Lord"),
        3=>Atlas.L("通关第三卷","Complete volume III"),_=>""
    };
    internal static void Inscribe(int v){
        if(Main.netMode==NetmodeID.MultiplayerClient)return;
        int bit=1<<v;
        if((Voices&bit)!=0)return;
        Voices|=bit;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.WorldData);
    }
    internal static Point Nearest(Vector2 p)
    {
        Point target=default;
        float best=float.MaxValue;
        foreach(var point in Survey){
            float d=Vector2.DistanceSquared(point.ToVector2()*16,p);
            if(d<best){best=d;target=point;}
        }
        return target;
    }
    public override void SaveWorldData(TagCompound tag)
    {
        tag["voices"]=Voices;
        var xy=new List<int>();
        foreach(var pt in Survey){xy.Add(pt.X);xy.Add(pt.Y);}
        tag["parks"]=xy;
    }
    public override void LoadWorldData(TagCompound tag){
        Voices=tag.GetInt("voices")&15;Survey.Clear();
        var xy=tag.GetList<int>("parks");
        for(int k=0;k+1<xy.Count&&Survey.Count<6;k+=2)
            if(WorldGen.InWorld(xy[k],xy[k+1],12))Survey.Add(new Point(xy[k],xy[k+1]));
    }
    public override void NetSend(BinaryWriter w){
        w.Write((byte)Voices);w.Write((byte)Survey.Count);
        foreach(var pt in Survey){w.Write((ushort)pt.X);w.Write((ushort)pt.Y);}
    }
    public override void NetReceive(BinaryReader r){
        Voices=r.ReadByte()&15;Survey.Clear();
        int count=r.ReadByte();
        for(int i=0;i<count;i++){
            int x=r.ReadUInt16(),y=r.ReadUInt16();
            if(i<6&&WorldGen.InWorld(x,y,12))Survey.Add(new Point(x,y));
        }
    }
    internal static bool InRange(Vector2 pt)
    {
        int x=(int)(pt.X/16),y=(int)(pt.Y/16),total=0;
        int a=Atlas.Seam(0),b=Atlas.Seam(1),c=Atlas.Seam(2),d=Atlas.Seam(3);
        // A server cannot infer a remote player's tile counts from another client's biome.
        for(int k=Math.Max(5,x-57);k<=Math.Min(Main.maxTilesX-6,x+57);k++)
            for(int z=Math.Max(5,y-35);z<=Math.Min(Main.maxTilesY-6,y+35);z++){
                Tile t=Main.tile[k,z];
                if(!t.HasTile||t.IsActuated)continue;
                int type=t.TileType;
                if((type==a||type==b||type==c||type==d)&&++total>=62)return true;
            }
        return false;
    }
    public override void PostUpdateNPCs()
    {
        if(Main.netMode==NetmodeID.MultiplayerClient||++duration<222)return;
        duration=0;
        if(Atlas.Busy()||Main.invasionType>0)return;
        foreach(var player in Main.ActivePlayers){
            if(player.dead||player.ghost||!InRange(player.Center))continue;
            bool occupied=false;
            foreach(var n in Main.ActiveNPCs)if(n.ModNPC is Chorister&&Vector2.DistanceSquared(player.Center,n.Center)<1500*1500){
                occupied=true;break;
            }
            if(occupied)continue;
            int choose=Main.rand.Next(4);
            // An unrecorded species takes precedence over one that has already been heard.
            for(int pass=0;pass<8;pass++){
                int i=(choose+pass)%4;
                if(!Open(i)||pass<4&&(Voices&(1<<i))!=0)continue;
                int x=(int)MathHelper.Clamp(player.Center.X,240,(Main.maxTilesX-15)*16);
                int y=(int)MathHelper.Clamp(player.Center.Y-57,220,(Main.maxTilesY-15)*16);
                int c=NPC.NewNPC(new EntitySource_WorldEvent(),x,y-101,Species(i),1,0,0,x,y,player.whoAmI);
                if(c>=0&&c<Main.maxNPCs&&Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,c);
                break;
            }
        }
    }
}
public abstract class Chorister:ModNPC
{
    public abstract int Voice{get;}
    public override string Texture=>"Aftertides/Assets/Reef/"+Name;
    Vector2 Anchor=>new(NPC.ai[2],NPC.ai[3]);
    int Age=>(int)NPC.ai[0];
    int Points=>(int)NPC.ai[1];
    int Score=>Voice switch{0=>66,1=>39,2=>56,_=>40};
    int Ring=>Voice switch{0=>83,1=>84,2=>96,_=>109};
    bool Heard=>Points>=Score;
    bool authority=>Main.netMode!=NetmodeID.MultiplayerClient;
    Color Light=>Atlas.Data[Voice*5+1].Pearl;
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type]=12;
        NPCID.Sets.CantTakeLunchMoney[Type]=true;
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type,new NPCID.Sets.NPCBestiaryDrawModifiers{Scale=.91f,PortraitScale=.86f});
    }
    public override void SetDefaults(){
        int size=Voice switch{0=>32,1=>43,2=>39,_=>54};
        NPC.width=size;NPC.height=size-4;NPC.damage=0;NPC.lifeMax=55;NPC.friendly=true;
        NPC.noGravity=true;NPC.noTileCollide=true;NPC.lavaImmune=true;NPC.dontTakeDamage=true;
        NPC.knockBackResist=0;NPC.aiStyle=-1;NPC.npcSlots=.1f;
        SpawnModBiomes=new[]{ModContent.GetInstance<DriftReef>().Type};
    }
    public override void SetBestiary(BestiaryDatabase db,BestiaryEntry e)=>e.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary."+Name));
    public override void FindFrame(int h){
        NPC.frameCounter=(NPC.frameCounter+(Voice==1?.34:.18))%12;
        NPC.frame.Y=(int)NPC.frameCounter*h;
    }
    public override bool CheckActive()=>false;
    public override bool CanHitPlayer(Player p,ref int s)=>false;
    public override void AI()
    {
        NPC.ai[0]++;
        if(NPC.ai[2]==0&&authority){NPC.ai[2]=NPC.Center.X;NPC.ai[3]=NPC.Center.Y;NPC.netUpdate=true;}
        float t=Age;
        if(Heard||t>1670||Age%45==0&&Atlas.Busy()){
            if(t<1671){NPC.ai[0]=1671;NPC.netUpdate=true;}
            NPC.velocity=Vector2.Lerp(NPC.velocity,new Vector2(Voice%2==0?3:-3,-7),.068f);
            NPC.Opacity=MathHelper.Clamp((1750-Age)/79f,0,1);
            if(Age>=1750&&authority){NPC.active=false;NPC.netUpdate=true;
                if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,NPC.whoAmI);}
            return;
        }
        float ramp=MathHelper.SmoothStep(0,1,MathHelper.Clamp(t/52,0,1));
        var offset=Voice switch {
            0=>new Vector2(130*Cos(t*.013f),32*Sin(t*.034f)),
            1=>new Vector2(213*Math.Clamp(Cos(t*.024f)*2,-1,1),52*Cos(t*.048f)-36),
            2=>new Vector2(86*Sin(t*.033f),111*Cos(t*.024f)-45),
            _=>new Vector2(222*Sin(t*.025f),96*Sin(t*.05f))
        };
        Vector2 delta=Anchor+offset-NPC.Center;
        NPC.velocity=Vector2.Lerp(NPC.velocity,delta.SafeNormalize(Vector2.Zero)*Min(Voice==1?14:9,delta.Length()*.13f),.20f);
        if(Abs(NPC.velocity.X)>.24f)NPC.spriteDirection=NPC.velocity.X>0?1:-1;
        NPC.rotation=NPC.velocity.X*.019f;
        NPC.Opacity=ramp;
        if(authority&&t>45){
            int near=-1;float best=Ring*Ring;
            foreach(var p in Main.ActivePlayers){
                float d=Vector2.DistanceSquared(p.Center,NPC.Center);
                if(!p.dead&&!p.ghost&&d<best){near=p.whoAmI;best=d;}
            }
            if(near>=0){
                NPC.ai[1]++;
                if(Heard){
                    var who=Main.player[near];
                    ReefWorld.Inscribe(Voice);
                    Item.NewItem(NPC.GetSource_Loot(),who.Hitbox,ModContent.ItemType<HarmonicShard>(),Main.rand.Next(1,3));
                    Item.NewItem(NPC.GetSource_Loot(),who.Hitbox,ModContent.ItemType<CloudDown>(),Main.rand.Next(2,5));
                    Item.NewItem(NPC.GetSource_Loot(),who.Hitbox,Atlas.Material(Voice),Main.rand.Next(2,5));
                    NPC.netUpdate=true;
                }
            }else if(Points>0&&Age%4==0)NPC.ai[1]--;
            if(Age%9==0)NPC.netUpdate=true;
        }
        if(!Main.dedServ)Lighting.AddLight(NPC.Center,Light.ToVector3()*.38f);
    }
    bool chimed;
    public override bool PreDraw(SpriteBatch b,Vector2 screen,Color c)
    {
        var pos=NPC.Center-screen;var tex=Ink.Art("Reef/"+Name);
        float opacity=NPC.IsABestiaryIconDummy?1:NPC.Opacity;
        if(!NPC.IsABestiaryIconDummy){
            Ink.Haze(b,pos,Light,.33f*opacity,Ring*1.14f);
            if(!Heard){
                Glass.Wave(b,pos,Light,.74f*opacity,Ring);
                for(int j=0;j<24;j++){
                    float a=-PI/2+Tau*j/24;
                    var u=a.ToRotationVector2();
                    bool filled=j*Score<24*Points;
                    Ink.Line(b,pos+u*(Ring-4),pos+u*(Ring+(filled?4:0)),filled?3:1.7f,(filled?Color.White:Light)*opacity);
                }
            } else if(!chimed){
                chimed=true;Flourish.Curtain(NPC.Center,Light,.72f);
            }
        }
        b.Draw(tex,pos,new Rectangle(0,NPC.frame.Y,tex.Width,tex.Width),Color.White*opacity,NPC.rotation,new Vector2(tex.Width)*.5f,1f,NPC.spriteDirection==1?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        return false;
    }
}
public sealed class Chanter:Chorister{public override int Voice=>0;}
public sealed class Kestrel:Chorister{public override int Voice=>1;}
public sealed class Censer:Chorister{public override int Voice=>2;}
public sealed class Sailmoray:Chorister{public override int Voice=>3;}
