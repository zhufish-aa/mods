using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.GameContent;
using Terraria.UI;
using static Aftertides.Atlas;
using static Aftertides.Othersea;

namespace Aftertides;

public sealed class OtherseaMap : ModMapLayer
{
    public override void Draw(ref MapOverlayDrawContext context,ref string text){
        if(!Active||Main.gameMenu)return;
        if(Reflection.Here){
            for(int k=1;k<=Reflection.Bands;k++){
                if(Reflection.Sites[k]==default||!Reflection.Lit(k)&&k!=OtherseaUI.Route)continue;
                var spot=context.Draw(Ink.Art(Reflection.Lit(k)?"Othersea/Lamp":"Othersea/Glass"),Reflection.Centre(k)/16,Alignment.Center);
                if(spot.IsMouseOver)text=Reflection.Land(k);
            }
            return;
        }
        for(int i=0;i<Ports.Length;i++){
            if(!IsLit(i)&&i!=OtherseaUI.Route)continue;
            var icon=context.Draw(Ink.Art(IsLit(i)?"Othersea/Lamp":"Othersea/Letter"),Ports[i].Floor/16,Alignment.Center);
            if(icon.IsMouseOver)text=Ports[i].Name;
        }
    }
}
public sealed partial class Othersea
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        int i=layers.FindIndex(x=>x.Name=="Vanilla: Mouse Text");
        layers.Insert(i<0?layers.Count:i,new LegacyGameInterfaceLayer("Aftertides: Othersea",OtherseaUI.Draw,InterfaceScaleType.UI));
    }
    public override void UpdateUI(GameTime gameTime){
        if(!Main.gameMenu&&Active&&OtherseaUI.Open){
            Main.LocalPlayer.mouseInterface=true;
            if(Main.keyState.IsKeyDown(Keys.Escape)||Main.mouseRight&&Main.mouseRightRelease||
               Main.playerInventory||Main.mapFullscreen||Main.LocalPlayer.dead)OtherseaUI.Toggle();
        }
    }
}

internal static partial class OtherseaUI
{
    internal static int Route=-1;
    static int chosen,remaining,callout;
    static string toast="",heading="";
    internal static bool Open;
    static readonly Color Foam=new(184,236,233),Sea=new(100,164,178),Muted=new(167,193,214);
    internal static void Reset(){
        OtherseaArt.Revelation=0;
        Open=field=false;Route=-1;chosen=remaining=callout=animal=0;toast=heading="";
    }
    internal static void Toggle(){
        Open=!Open;field=false;
        if(Open){
            int n=Nearest(Main.LocalPlayer.Center,1200);
            chosen=Route>=0?Route:n>=0?n:0;
        }
        SoundEngine.PlaySound(Open?SoundID.MenuOpen:SoundID.MenuClose);
    }
    internal static void Tick(){
        if(OtherseaArt.Revelation>0)OtherseaArt.Revelation--;
        if(remaining>0)remaining--;
        if(callout>0)callout--;
        if(Reflection.Here){
            if(Route>0&&Reflection.Lit(Route)&&Vector2.DistanceSquared(Main.LocalPlayer.Center,Reflection.Centre(Route))<175*175)Route=-1;
        }else if(Route>=0&&IsLit(Route)&&Nearest(Main.LocalPlayer.Center,175)==Route)Route=-1;
    }
    static string Instruction(int i){
        var a=Ports[i];
        if(IsLit(i))return a.Line;
        int k=NextPart(i);
        string hint=k switch {
            0=>a.Side>0?L("东侧断桥对岸","East of the broken bridge"):L("西侧断桥对岸","West of the broken bridge"),
            1=>a.Side>0?L("西侧高台","West ledge"):L("东侧高台","East ledge"),
            _=>a.Side>0?L("西侧礁石","West reef"):L("东侧礁石","East reef")};
        return a.Kind switch{
            Inquiry.Letter=>L($"来信在{hint}。",$"Letter    {hint}"),
            Inquiry.Chimes=>L($"潮钟  {Score(i)}/3    {hint}",$"Bells  {Score(i)}/3    {hint}"),
            Inquiry.Rescue when k>=0=>L($"引路  {Score(i)}/2    {hint}",$"Escorted  {Score(i)}/2    {hint}"),
            Inquiry.Rescue=>L("两人已到，回门廊点灯。","Both are safe. Light the lantern at the door."),
            Inquiry.Siege=>L("门前的星章能唤醒守卫。灯光可破甲。","The seal wakes the guard. Light breaks its armour."),
            Inquiry.Dawn=>CanOpen?L("点亮神殿的灯。","Light the sanctuary lantern."):Need,
            _=>L("船票在渡口的门廊。","The ticket is at the ferry gate.")
        };
    }
    static string Need=>L($"港湾 {Math.Min(3,Count(0))}/3    深渊 {Math.Min(2,Count(1))}/2    天海 {Math.Min(2,Count(2))}/2",
        $"Harbour {Math.Min(3,Count(0))}/3   Deep {Math.Min(2,Count(1))}/2   Sky {Math.Min(2,Count(2))}/2")+
        (Tier<3?L("    还需击败绯潮女爵","   Defeat the Duchess"):"");
    static string Prize(int id)=>id switch {
        0=>L("寻潮仪","Tideglass Sextant"),
        7=>L("无底水桶","Bottomless Water Bucket"),
        12=>L("倒悬风帆","Inverted Pennon"),
        End=>L("混沌传送杖","Rod of Discord"),
        _=>L("密库已开","Vault opened")
    };
    static string Secret(int id){
        if(Claimed(id))return L("密库已开","Vault opened");
        if(!IsLit(id))return L("门廊尚未点亮","Gate unlit");
        if(NeedsPost(id)&&!Power(id))return L("井下灯座缺少灯柱","Place a beacon below the well");
        if(Ports[id].Region==2&&Tier<3)return L("密库需击败绯潮女爵","Vault requires the Duchess");
        return L("密库在井下","Vault below the well");
    }
    internal static void Arrival(int id){
        heading=Ports[id].Name;callout=138;
    }
    internal static void Message(Letter reason,int index){
        if(Main.dedServ)return;
        string line=reason switch{
            Letter.Garden=>Reflection.Land(index)+L("已复苏"," restored"),
            Letter.Seek=>Aim(index),
            Letter.Vault=>Prize(index),Letter.Unlit or Letter.Latch or Letter.Moon=>Secret(index),
            Letter.Drift=>L($"瓶中信  {Echoes}/{Islets.Length}",$"Bottles  {Echoes}/{Islets.Length}"),
            Letter.Lit=>Ports[index].Line,
            Letter.Closed=>L("需在点亮的门廊站稳，脱战、收钩并离开坐骑。","Stand still at a lit gate, out of combat, off mounts and hooks."),
            Letter.Beacon=>L("灯柱已放置","Beacon placed"),
            Letter.Mark=>L("灯柱已收回","Beacon retrieved"),
            Letter.Stay=>L("灯柱已达上限  6/6","Beacon limit  6/6"),
            Letter.Hidden=>L("灯光可破甲","Light breaks armour"),
            Letter.Later=>L("击败沉管乐团后解锁灯柱","Beacons require the Sunken Orchestra"),
            Letter.Busy=>L("守卫仍在场","Guard active"),
            Letter.Look=>JournalKey,
            Letter.Need=>Need,_=>Instruction(index)
        };
        remaining=reason==Letter.Lit?360:reason==Letter.Look||line.Length<12?108:210;toast=line;
        SoundEngine.PlaySound(reason==Letter.Lit?SoundID.Item29:reason==Letter.Chime?SoundID.Item4:SoundID.MenuTick);
    }
    static string JournalKey=>$"[{Bind(Journal)}] "+(Reflection.Here?L("地志","Habitats"):L("航海簿","Logbook"));
    static void Text(SpriteBatch b,string s,float x,float y,float size,Color color,float limit,float align=.5f){
        float length=FontAssets.MouseText.Value.MeasureString(s).X;
        if(length*size>limit)size=limit/Math.Max(1,length);
        Utils.DrawBorderString(b,s,new Vector2(x,y),color,size,align,.5f);
    }
    static string Aim(int k){
        if(k<=0)return L("生境已全部复苏","All habitats restored");
        return Reflection.Land(k)+"   "+DirectionText(Reflection.Centre(k)-Main.LocalPlayer.Center);
    }
    // Idle exploration is silent. Only a selected destination, a local action,
    // or a short event may occupy the bottom of the screen.
    static string Context(Player p){
        var pos=p.Center;
        if(!HasLamp(p))return L("提灯遗失    ","Lantern missing    ")+JournalKey;
        string Use(string verb)=>$"[{Bind(Touch)}]  {verb}";
        if(p.controlUp)return L($"[上 + {Bind(Touch)}] ",$"[Up + {Bind(Touch)}] ")+SwitchLabel(p);
        if(p.controlDown&&!p.controlJump&&Tier>=2){
            bool reclaim=Array.Exists(Posts,v=>v!=default&&Vector2.DistanceSquared(pos,v)<86*86);
            return Use(reclaim?L("回收灯柱","Retrieve beacon"):L("放置灯柱","Place beacon"));
        }
        if(Reflection.Here){
            int k=Reflection.Nearest(pos);
            if(k>0&&!Reflection.Lit(k)&&Vector2.DistanceSquared(pos,Reflection.Centre(k))<100*100)
                return Bright(Reflection.Centre(k))?Use(L("唤醒","Restore ")+Reflection.Land(k)):RaiseKey;
            return Route>0?Aim(Route):"";
        }
        int chest=NearVault(pos,92),bottle=NearBottle(pos,88),door=Nearest(pos,100);
        int station=Nearest(pos,1180);
        bool part=station>=0&&NextPart(station)>=0&&Vector2.DistanceSquared(Goal(station),pos)<92*92;
        if(!Shining(p)&&!Bright(pos)&&(chest>=0||bottle>=0||door>=0||part))return RaiseKey;
        if(chest>=0)return Bright(Vault(chest))?Use(L("打开金箱","Open vault")):RaiseKey;
        if(bottle>=0&&Bright(Bottle(bottle)))return Use(L("拾起漂流瓶","Take bottle"));
        if(door>=0&&Route>=0&&Route!=door)return Ports[Route].Name+"    "+DirectionText(Goal(Route)-pos);
        if(door>=0)return Use(IsLit(door)?L("重读回信","Reread"):Ports[door].Kind switch {
            Inquiry.Keeper=>L("取票","Take ticket"),Inquiry.Siege=>L("唤醒守卫","Wake guard"),
            Inquiry.Rescue when Score(door)==2=>L("点灯","Light lantern"),_=>L("调查门廊","Inspect gate")
        });
        if(part)return Bright(Goal(station))?Use(Ports[station].Kind switch{
            Inquiry.Chimes=>L("敲钟","Ring bell"),Inquiry.Rescue=>L("引路","Guide spirit"),_=>L("拆信","Read letter")}):RaiseKey;
        return Route>=0?Ports[Route].Name+"    "+DirectionText(Goal(Route)-pos):"";
    }
    static string RaiseKey=>L($"[上 + {Bind(Touch)}] 举灯",$"[Up + {Bind(Touch)}] Raise");
    internal static bool Draw(){
        if(Main.gameMenu||Main.dedServ||Main.mapFullscreen||TideHud.Reading||SkyRelay.LedgerVisible)return true;
        var p=Main.LocalPlayer;
        if(!p.active||p.dead||Main.playerInventory||Main.ingameOptionsWindow||p.talkNPC>=0||Main.drawingPlayerChat)return true;
        float w=Main.screenWidth,h=Main.screenHeight,cx=w*.5f;
        var b=Main.spriteBatch;
        if(!Active){
            if(OtherseaArt.Revelation>0&&!Busy()){
                float f=Math.Clamp(Math.Min(OtherseaArt.Revelation/50f,(420-OtherseaArt.Revelation)/72f),0,1);
                Text(b,OtherseaArt.Revelation>210?L("月亮碎了。那片你以为的陆地，一直在封印之内。","The moon has broken. The land you knew was inside the seal."):
                    L("海的另一边，才是我们失去的世界。","Across the water lies the world we lost."),cx,h*.72f,1.08f,Gold*f,w-130);
            }
            return true;
        }
        if(Open){
            if(Pressed){
                float scale=TideHud.PageScale(w,h);
                if(Math.Abs(Main.mouseX-cx)>scale*(TideHud.PageWidth/2+8)||
                   Math.Abs(Main.mouseY-h/2)>scale*(TideHud.PageHeight/2+8)){Toggle();return true;}
            }
            if(field)Guide(b,w,h,p);
            else if(Reflection.Here)Journey(b,w,h,p);
            else Chart(b,w,h);
            return true;
        }
        if(Busy()||Crossing.Running||ShoreBook.Current>=0)return true;
        if(callout>0)Text(b,heading,cx,112,1.05f,Foam*Math.Min(1,callout/30f),w-156);
        if(p.GetModPlayer<FieldNotes>().Hint is {Length:>0} hint)Text(b,hint,cx,151,.86f,Gold,w-60);
        bool eventLine=remaining>0;
        string label=eventLine?toast:Context(p);
        if(label.Length==0)return true;
        float alpha=eventLine?Math.Min(1,remaining/16f):1;
        float width=Math.Min(w-36,Math.Max(130,FontAssets.MouseText.Value.MeasureString(label).X*.87f+48));
        TideHud.Surface(b,new Rectangle((int)(cx-width/2),(int)h-66,(int)width,42),1,TideHud.Plate.Sheet,Color.White*(alpha*.91f));
        Text(b,label,cx,h-44,.87f,(eventLine?Color.White:Gold)*alpha,width-30);
        return true;
    }
}
