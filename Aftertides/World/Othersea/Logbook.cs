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
            if(Moonfall.Treasure!=default&&context.Draw(Ink.Art("Moonfall/Cache"),Moonfall.Treasure/16,Alignment.Center).IsMouseOver)
                text=L("旧世宝箱","Old World Cache");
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
            if(OtherseaUI.Route==i&&SeekingVault(i)){
                var chest=context.Draw(Ink.Art("Othersea/Cache"),Vault(i)/16,Alignment.Center);
                if(chest.IsMouseOver)text=Ports[i].Name+" · "+L("密库","Vault");
            }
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
        }else if(Route>=0&&IsLit(Route)&&!SeekingVault(Route)){
            var pos=Main.LocalPlayer.Center;
            if(Nearest(pos,175)==Route||Claimed(Route)&&Vector2.DistanceSquared(pos,Vault(Route))<175*175)Route=-1;
        }
    }
    static string Instruction(int i){
        var a=Ports[i];
        if(IsLit(i))return a.Line;
        return a.Kind switch{
            Inquiry.Letter=>L("门廊或信匣","Gate or letter box"),
            Inquiry.Chimes=>L("门廊或任意一口潮钟","Gate or any tide bell"),
            Inquiry.Rescue=>L("门廊或任一故人","Gate or either spirit"),
            Inquiry.Siege=>L("守卫畏光","Guards are vulnerable to light"),
            Inquiry.Dawn=>CanOpen?L("点亮神殿的灯。","Light the sanctuary lantern."):Need,
            _=>L("船票在渡口的门廊。","The ticket is at the ferry gate.")
        };
    }
    static string Need{
        get{
            string progress=Discoveries<SanctuaryGoal
                ?L($"门廊与复苏生境  {Discoveries}/{SanctuaryGoal}",$"Gates and restored habitats  {Discoveries}/{SanctuaryGoal}"):"";
            if(Tier>=3)return progress;
            return (progress.Length>0?progress+"    ":"")+L("击败绯潮女爵","Defeat the Duchess");
        }
    }
    static string Prize(int id)=>id switch {
        0=>L("寻潮仪","Tideglass Sextant"),
        7=>L("无底水桶","Bottomless Water Bucket"),
        12=>L("倒悬风帆","Inverted Pennon"),
        End=>L("混沌传送杖","Rod of Discord"),
        _=>L("密库已开","Vault opened")
    };
    static string Secret(int id)=>VaultState(id) switch {
        Seal.Opened=>L("密库已开","Vault opened"),
        Seal.Gate=>Ports[id].Kind==Inquiry.Siege?L("门廊守卫尚在","Guarded gate"):L("门廊尚未点亮","Gate unlit"),
        Seal.Orchestra=>L("灯柱需击败沉管乐团","Beacons require the Orchestra"),
        Seal.Beacon=>L("金箱旁缺灯柱","Beacon needed by the chest"),
        Seal.Duchess=>L("密库需击败绯潮女爵","Vault requires the Duchess"),
        _=>L("井下密库","Vault below the well")
    };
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
        // Leave the next interaction visible immediately at a vault.
        if((reason is Letter.Beacon or Letter.Mark)&&!Reflection.Here&&NearVault(Main.LocalPlayer.Center,VaultReach)>=0)
            remaining=0;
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
            bool reclaim=Array.Exists(Posts,v=>CanRetrieve(pos,v));
            return Use(reclaim?L("回收灯柱","Retrieve beacon"):L("放置灯柱","Place beacon"));
        }
        if(Reflection.Here){
            if(Moonfall.Near(pos))return Bright(Moonfall.Treasure)?Use(L("打开旧世宝箱","Open cache")):RaiseKey;
            int k=Reflection.Nearest(pos);
            if(k>0&&!Reflection.Lit(k)&&Vector2.DistanceSquared(pos,Reflection.Centre(k))<100*100)
                return Bright(Reflection.Centre(k))?Use(L("唤醒","Restore ")+Reflection.Land(k)):RaiseKey;
            return Route>0?Aim(Route):"";
        }
        int chest=NearVault(pos,VaultReach),bottle=NearBottle(pos,88),door=Nearest(pos,100);
        if(chest>=0){
            if(!Bright(Vault(chest)))return RaiseKey;
            return VaultState(chest) switch {
                Seal.Ready=>Use(L("打开金箱","Open vault")),
                Seal.Beacon=>L($"[下 + {Bind(Touch)}]  放置灯柱",$"[Down + {Bind(Touch)}]  Place beacon"),
                _=>Secret(chest)
            };
        }
        if(bottle>=0)return Bright(Bottle(bottle))?Use(L("拾起漂流瓶","Take bottle")):RaiseKey;
        if(door>=0&&!IsLit(door)){
            if(!Bright(Ports[door].At))return RaiseKey;
            if(door==End&&!CanOpen)return Need;
            return Use(Ports[door].Kind switch {
                Inquiry.Keeper=>L("取票","Take ticket"),Inquiry.Siege=>L("唤醒守卫","Wake guard"),
                _=>L("点灯","Light gate")
            });
        }
        int side=NearLandmark(pos);
        if(side>=0)return Use(Ports[side].Kind switch{
            Inquiry.Chimes=>L("敲钟","Ring bell"),Inquiry.Rescue=>L("引路","Guide spirit"),_=>L("拆信","Read letter")});
        if(Route>=0){
            bool vault=SeekingVault(Route);
            var step=Waypoint(Route,pos);
            string label=vault?(step==Shaft(Route)?L("井口","Shaft"):L("密库","Vault")):Ports[Route].Name;
            return label+"    "+DirectionText(step-pos);
        }
        return door>=0?Use(L("重读回信","Reread")):"";
    }
    static string RaiseKey=>L($"[上 + {Bind(Touch)}] 举灯",$"[Up + {Bind(Touch)}] Raise");
    internal static bool Draw(){
        if(Main.gameMenu||Main.dedServ||Main.mapFullscreen||TideHud.Reading||SkyRelay.LedgerVisible)return true;
        var p=Main.LocalPlayer;
        if(!p.active||p.dead||Main.playerInventory||Main.ingameOptionsWindow||p.talkNPC>=0||Main.drawingPlayerChat)return true;
        float w=Main.screenWidth,h=Main.screenHeight,cx=w*.5f;
        if(Whalesong.Near(p.Center)&&!Open){
            var pen=Main.spriteBatch;
            pen.Draw(Ink.Art("Whalesong/Lantern"),new Rectangle((int)cx-135,60,21,35),Color.White);
            Text(pen,Whalesong.Label,cx+12,79,.9f,Foam,241);
            return true;
        }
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
        if(Moonfall.Running){
            b.Draw(Ink.Art("Moonfall/Moon"),new Rectangle((int)cx-114,65,28,28),Color.White);
            Text(b,Moonfall.Status,cx+9,79,.9f,Foam,176);
        }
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
