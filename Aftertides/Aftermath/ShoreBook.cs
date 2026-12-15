using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.IO;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// World progression belongs to the host. The equipped illustrated leaf and
// the sounder are a local viewing preference, never stat or travel privileges.
public sealed partial class ShoreBook : ModSystem
{
    const byte Order=111,Report=112;
    const int Start=0,Answer=1,Stop=2;
    static uint leaves;
    static byte endings;
    static ushort issue;
    public static bool Done(int i)=>(uint)i<20 && Voyage.Cleared(i) && (leaves&(1u<<i))!=0;
    public static int Complete=>System.Numerics.BitOperations.PopCount(leaves&Voyage.Completed);
    public static int Letters=>System.Numerics.BitOperations.PopCount((uint)endings);
    public static bool Signed(int pair) => (uint)pair<6 && (endings&(1<<pair))!=0;
    // Stable order in both languages. "with" can constrain a missing
    // reply to the first stamp the player has already chosen.
    internal static int NextLetter(int after=-1,bool read=false,int stamp=0){
        for(int j=1;j<=6;j++){
            int n=(after+j)%6;
            if(Signed(n)==read&&(ShoreWalk.LetterCode(n)&stamp)==stamp)return n;
        }
        return -1;
    }
    internal static ShoreHand Local=>Main.dedServ || (uint)Main.myPlayer>=Main.maxPlayers ||
        Main.gameMenu ? null:Main.LocalPlayer?.GetModPlayer<ShoreHand>();
    public static int Current=>Local?.Page??-1;
    public static bool Active(int i)=>(uint)i<20 && Current==i;
    public static bool Pinned(int i)=>Done(i)&&Local?.Worn==i;
    internal static bool Shift=>!Main.dedServ && (Main.keyState.IsKeyDown(Keys.LeftShift)||Main.keyState.IsKeyDown(Keys.RightShift));
    public override void ClearWorld(){leaves=0;endings=0;issue=0;Array.Clear(sites);}
    public override void SaveWorldData(TagCompound tag)
    {
        var list=new List<string>();
        for(int i=0;i<20;i++)if(Done(i))list.Add(Atlas.Data[i].Key);
        if(list.Count>0)tag["read.1"]=list;
        if(Done(19))tag["letters.1"]=(int)endings;
        SaveSites(tag);
    }
    public override void LoadWorldData(TagCompound tag)
    {
        // Load order is arbitrary. Do not remove pages before Voyage loads;
        // Done() always rechecks the live boss flag before granting anything.
        ClearWorld();
        var list=tag.GetList<string>("read.1");
        for(int i=0;i<20;i++)if(list.Contains(Atlas.Data[i].Key))leaves|=1u<<i;
        if((leaves&(1u<<19))!=0)endings=(byte)(tag.GetInt("letters.1")&63);
        LoadSites(tag);
    }
    public override void AddRecipes()
    {
        // A seal is one garment or jewel. This is a forward-only alternative,
        // not conversion of an existing outfit into free ore or another class.
        for(int k=0;k<20;k++){
            int i=k;
            Recipe.Create(Heritage.Seal(i)).AddIngredient(Soundings.Spool(i/5),2).AddTile(TileID.WorkBenches)
                .AddCondition(Language.GetText("Mods.Aftertides.WakeConditions."+Atlas.Data[i].Key),()=>Voyage.Cleared(i))
                .AddCondition(Language.GetText("Mods.Aftertides.Shore."+Atlas.Data[i].Key),()=>Done(i))
                .DisableDecraft().Register();
        }
    }
    static void Earn(ShoreWalk w,Vector2 player)
    {
        int i=w.Page;
        uint before=leaves;int letters=endings;
        leaves|=1u<<i;
        if(i==19 && ShoreWalk.Ending(w.Bits) is int k && (uint)k<6)endings|=(byte)(1<<k);
        bool moved=Remember(w,player);
        if(Main.netMode==NetmodeID.Server && (before!=leaves||letters!=endings||moved))
            NetMessage.SendData(MessageID.WorldData);
    }

    internal static bool Alive(Player p)=>p!=null && p.active && !p.dead && !p.ghost &&
        (uint)p.whoAmI<Main.maxPlayers && ShoreGround.InRange(p.Center) && float.IsFinite(p.velocity.X+p.velocity.Y);
    internal static bool Busy(Player p)=>p.hostile||p.gravDir<0||p.stoned||p.frozen||p.webbed||
        Crossing.Running||Landfall.OnAnotherTrip(p)||Atlas.Busy();
    internal static bool Ready(Player p)=>Alive(p)&&p.HasItem(ModContent.ItemType<TideAtlas>())&&!Busy(p);

    // One button in the log. Shift restarts a walk even after the world has
    // signed the page; players are free to finish a walk started by a friend.
    public static void Toggle(int i)
    {
        var h=Local;
        if(h==null || (uint)i>=20 || !Voyage.Cleared(i))return;
        if(Active(i)&&!Shift){Send(h,i,Stop);return;}
        if(Done(i)&&!Shift){
            h.Wear(Pinned(i)?-1:i);
            if(!Atlas.Busy())Soundboard.Chime(h.Player.Center,h.Worn<0?1:4);
            Main.NewText(h.Worn<0?Atlas.L("拾遗已收进书中。","The leaf is back in the book."):Equipped(i), Atlas.Data[i].Pearl);
            return;
        }
        if(!Ready(h.Player)){
            Main.NewText(PauseText,Color.SandyBrown);
            return;
        }
        Send(h,i,Start);
    }
    internal static void Press(ShoreHand h)
    {
        if(h.Page>=0)Send(h,h.Page,Answer);
        else if(h.Worn>=0 && Done(h.Worn))h.Sound();
    }
    static void Send(ShoreHand h,int i,int action)
    {
        if(Main.netMode==NetmodeID.SinglePlayer)Request(h.Player,i,action);
        else if(Main.netMode==NetmodeID.MultiplayerClient) {
            var m=ModContent.GetInstance<Aftertides>().GetPacket();
            m.Write(Order);m.Write((byte)i);m.Write((byte)action);m.Write(h.Issue);m.Send();
        }
    }

    // These are the only three player actions: open a page, ring, put away.
    // All progress is derived from host state. The command contains no NPC,
    // shrine, position, inventory, elapsed time, target or completion field.
    public static bool Request(Player p,int i,int action)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient || !Alive(p) || (uint)i>=20 || (uint)action>Stop)return false;
        var h=p.GetModPlayer<ShoreHand>();
        var w=h.Record;
        if(action==Stop){
            if(w.Page!=i)return false;
            h.End(ShoreBeat.Fold);return true;
        }
        if(h.Cool>0)return false;
        h.Cool=7;
        if(!Voyage.Cleared(i) || !p.HasItem(ModContent.ItemType<TideAtlas>()) || Busy(p)){
            h.Report(ShoreBeat.Refused,i);return false;
        }
        if(action==Start){
            h.Issue=NewIssue();
            w.Set(i,(int)((Main.GameUpdateCount+(uint)(h.Issue*61+p.whoAmI*29+i*13))&255u),p.Center);
            h.Report(ShoreBeat.Open,i);return true;
        }
        if(w.Page!=i || w.Paused)return false;
        var result=w.Tap(ShoreGround.Read(p,w));
        if(result==ShoreBeat.Win) {
            Earn(w,p.Center);
            h.End(result);
        }else h.Report(result,i);
        return result is ShoreBeat.Win or ShoreBeat.Step or ShoreBeat.Note or ShoreBeat.Recall or ShoreBeat.Mark or ShoreBeat.Turn;
    }
    internal static ushort NewIssue()=>issue=(ushort)(issue%65534+1);
    internal static void SendState(ShoreHand h,ShoreBeat beat,int index)
    {
        if(Netplay.Clients?[h.Player.whoAmI]?.Socket?.IsConnected()!=true)return;
        var m=ModContent.GetInstance<Aftertides>().GetPacket();
        m.Write(Report);h.Write(m,beat,index);m.Send(h.Player.whoAmI);
    }
    internal static bool Receive(BinaryReader r,int opcode,int who)
    {
        if(opcode!=Order && opcode!=Report)return false;
        long n=r.BaseStream.Length-r.BaseStream.Position;
        if(opcode==Report){
            if(n>=ShoreHand.Size && Main.netMode==NetmodeID.MultiplayerClient)Local?.Read(r);
            return true;
        }
        if(n<4 || Main.netMode!=NetmodeID.Server || (uint)who>=Main.maxPlayers)return true;
        int i=r.ReadByte(), action=r.ReadByte();ushort token=r.ReadUInt16();
        if(i>=20 || action>Stop)return true;
        Player p=Main.player[who];
        if(!Alive(p))return true;
        var h=p.GetModPlayer<ShoreHand>();
        if(action==Start || token==h.Issue)Request(p,i,action);
        return true;
    }
}

public sealed partial class ShoreHand : ModPlayer
{
    internal ShoreWalk Record;
    internal ushort Issue;
    internal int Cool,Bookmark=-1,Worn=-1;
    bool unpinned;
    internal int Flash,EventPage=-1,Pitch=-1;
    internal ShoreBeat Feedback;
    public int Page=>Record?.Page??-1;
    public int Stage=>Page<0?0:Record.Step;
    public override void Initialize()=>Record=new ShoreWalk();
    public override void SaveData(TagCompound tag)
    {
        if((uint)Bookmark<20)tag["leaf"]=Atlas.Data[Bookmark].Key;
        else if(unpinned)tag["folded"]=true;
        if((uint)LastLetter<6)tag["letter"]=LastLetter+1;
    }
    public override void LoadData(TagCompound tag){
        Bookmark=Array.FindIndex(Atlas.Data,d=>d.Key==tag.GetString("leaf"));
        unpinned=Bookmark<0&&tag.GetBool("folded");
        int read=tag.GetInt("letter");
        LastLetter=read is >=1 and <=6?read-1:-1;
    }
    public override void OnEnterWorld(){
        Reset();
        Worn=Bookmark;
    }
    public override void PlayerDisconnect()=>Reset();
    void Reset(){
        Yard=default;Lower();WakeCount=0;Record.Set(-1,0,default);Issue=0;Cool=Flash=EchoTime=SplashTime=0;Worn=EventPage=Pitch=-1;
        Feedback=ShoreBeat.None;Half=false;EchoSource=-1;
    }
    internal void Wear(int i){
        Worn=Bookmark=i;EchoTime=0;Half=false;unpinned=i<0;
    }
    public override void UpdateDead(){
        Yard=default;Lower();WakeCount=Cool=Flash=EchoTime=SplashTime=0;
        if(Page<0)return;
        if(Main.netMode!=NetmodeID.MultiplayerClient)End(ShoreBeat.Fold);
        else Record.Set(-1,0,default);
    }
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if(Main.dedServ || Main.gameMenu || Player.whoAmI!=Main.myPlayer || Aftertides.Resonance?.JustPressed!=true ||
           Main.playerInventory || Main.mapFullscreen || Main.drawingPlayerChat || Main.editSign || Main.editChest ||
           TideHud.ShoreCovered || !ShoreBook.Ready(Player))return;
        ShoreBook.Press(this);
    }
    public override void PostUpdate()
    {
        bool client=Main.netMode==NetmodeID.MultiplayerClient;
        if(client && Player.whoAmI!=Main.myPlayer)return;
        if(Cool>0)Cool--;
        if(Flash>0)Flash--;
        if(WakeCount>0)UpdateWake();
        if(SplashTime>0)SplashTime--;
        if(EchoTime>0)EchoTime--;
        if(Page<0){Shoulder(client);ReadFootsteps();return;}
        Yard=default;
        var w=Record;
        if(client){
            // Do not run a call or a seal one packet ahead of the
            // server when an entrance is already visible locally.
            if(!w.Paused&&ShoreBook.Busy(Player))return;
            if(!w.Paused)w.Age++;
        }else{
            if(!ShoreBook.Alive(Player)||!Voyage.Cleared(Page)||!Player.HasItem(ModContent.ItemType<TideAtlas>())){
                End(ShoreBeat.Discarded);return;
            }
            bool busy=ShoreBook.Busy(Player);
            if(w.Paused!=busy){
                w.Paused=busy;
                Report(busy?ShoreBeat.Away:ShoreBeat.Back,Page);
            }
            if(busy)return;
            var beat=w.Advance(ShoreGround.Motion(Player,w));
            if(beat!=ShoreBeat.None||Main.netMode==NetmodeID.Server&&w.Age%12==0)Report(beat,Page);
        }
        Shoulder(client);
        if(Main.dedServ||Player.whoAmI!=Main.myPlayer||w.Paused)return;
        if(Page==13&&Pitch!=w.CallIndex){
            Pitch=w.CallIndex;
            if(Pitch>=0)Soundboard.Chime(Player.Center,1+w.Key(Pitch)*2);
        }
        if(Page==0&&Stage>0&&w.Age%132==56)Soundboard.Chime(Player.Center,Stage+1);
        if(Page==3&&(Stage==2&&w.Age%300==79||Stage==3&&w.Age%300==193))Soundboard.Chime(Player.Center,Stage+1);
    }
    internal void End(ShoreBeat response){
        int i=Page;
        Record.Page=-1;Record.Paused=false;Issue=ShoreBook.NewIssue();
        Report(response,i);
    }
    internal void Report(ShoreBeat result,int i)
    {
        if(Main.netMode==NetmodeID.Server)ShoreBook.SendState(this,result,i);
        else if(!Main.dedServ && Player.whoAmI==Main.myPlayer)Notice(result,i);
    }
    void Notice(ShoreBeat result,int i)
    {
        if(result==ShoreBeat.None || (uint)i>=20 || Main.dedServ || Player.whoAmI!=Main.myPlayer)return;
        // A late acknowledgement still commits the bookmark and letter.
        // The one-shot sound and ink belong to the previous scene only.
        EventPage=i;Feedback=result;
        if(result==ShoreBeat.Open){EchoTime=0;Pitch=-1;}
        if(result==ShoreBeat.Win){
            if(i==19){LastLetter=ShoreWalk.Ending(Record.Bits);Half=false;}
            if(!unpinned&&!ShoreBook.Done(Worn))Wear(i);
        }
        if(Atlas.Busy()){Flash=SplashTime=WakeCount=0;return;}
        MarkMoment(result,i);
        Flash=result==ShoreBeat.Win?326:72;
        if(result==ShoreBeat.Open)Soundboard.Chime(Player.Center,2);
        else if(result==ShoreBeat.Win)Soundboard.Chime(Player.Center,5);
        else if(result==ShoreBeat.Refused)Main.NewText(ShoreBook.PauseText,Color.SandyBrown);
        else if(result==ShoreBeat.Discarded)Main.NewText(Atlas.L("图志已收起，拾遗可重新出发。","Atlas put away. Start the walk again any time."),Color.SandyBrown);
        else if(result==ShoreBeat.Note)Soundboard.Chime(Player.Center,1+Record.Key(Record.Count-1)*2);
        else if(result is ShoreBeat.Step or ShoreBeat.Mark or ShoreBeat.Turn or ShoreBeat.Recall)
            Soundboard.Chime(Player.Center,1+Math.Clamp(Stage,0,4));
        else if(result is not (ShoreBeat.Fold or ShoreBeat.Back or ShoreBeat.Away))
            SoundEngine.PlaySound(Soundboard.Touch(2) with{Pitch=-.38f,Volume=.26f},Player.Center);
    }

    // Fixed-width snapshot to the owner only. The secret star is deliberately
    // absent: the client receives ranges, not the solution to triangulation.
    internal const int Size=2+6+4*4+2*4+3*8;
    internal void Write(BinaryWriter b,ShoreBeat beat,int index)
    {
        var w=Record;
        b.Write(Issue);b.Write((byte)(index+1));b.Write((byte)beat);b.Write((byte)(w.Page+1));
        // The host's direction index for Three Bearings is itself a
        // solution. A fixed-size zero keeps that answer off the wire.
        b.Write((byte)w.Step);b.Write(index==16?(byte)0:(byte)w.Seed);b.Write(w.Paused);
        b.Write(w.Age);b.Write(w.Count);b.Write(w.Other);b.Write(w.Bits);
        b.Write(w.Amount);b.Write(w.Extra);
        b.Write(w.A.X);b.Write(w.A.Y);b.Write(w.B.X);b.Write(w.B.Y);b.Write(w.C.X);b.Write(w.C.Y);
    }
    internal void Read(BinaryReader r)
    {
        ushort mark=r.ReadUInt16();
        int index=r.ReadByte()-1;var beat=(ShoreBeat)r.ReadByte();
        int page=r.ReadByte()-1,step=r.ReadByte(),seed=r.ReadByte();bool pause=r.ReadBoolean();
        int ticks=r.ReadInt32(),n=r.ReadInt32(),extra=r.ReadInt32(),bits=r.ReadInt32();
        float a=r.ReadSingle(),b=r.ReadSingle();
        Vector2 A=new(r.ReadSingle(),r.ReadSingle()),B=new(r.ReadSingle(),r.ReadSingle()),C=new(r.ReadSingle(),r.ReadSingle());
        static bool Safe(Vector2 p)=>p==Vector2.Zero||ShoreGround.InRange(p);
        if((uint)index>=20 || page>=20 || (byte)beat>(byte)ShoreBeat.Changed || step>4 ||
           (uint)ticks>3600000 || (uint)n>3600 || (uint)extra>3600 || (uint)bits>255 ||
           !float.IsFinite(a+b)||a is <0 or >1024||b is <0 or >1024||!Safe(A)||!Safe(B)||!Safe(C))return;
        var w=Record;
        Issue=mark; w.Set(page,seed,Player.Center);
        w.Step=step;w.Age=ticks;w.Paused=pause;w.Count=n;w.Other=extra;w.Bits=bits;
        w.Amount=a;w.Extra=b;w.A=A;w.B=B;w.C=C;
        Notice(beat,index);
    }
}

public sealed partial class TideHud
{
    internal static bool ShoreCovered=>open;
}
