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
    static readonly Color InkBlue=new(10,20,37,245),Foam=new(184,236,233),Sea=new(86,173,182);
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
        string hint=k switch {0=>a.Side>0?L("东边断桥的彼岸","across the broken bridge east"):L("西边断桥的彼岸","across the broken bridge west"),
            1=>a.Side>0?L("西侧高台","on the upper ledge west"):L("东侧高台","on the upper ledge east"),
            _=>a.Side>0?L("西侧低处的礁石","on the lower reef west"):L("东侧低处的礁石","on the lower reef east")};
        return a.Kind switch{
            Inquiry.Letter=>L($"灯下有一封信，去{hint}找找。",$"A letter waits in lamplight {hint}."),
            Inquiry.Chimes=>L($"听钟 {Score(i)}/3　下一声来自{hint}。",$"Bells {Score(i)}/3   The next voice is {hint}."),
            Inquiry.Rescue when k>=0=>L($"引路 {Score(i)}/2　{hint}有人在等灯。",$"Escort {Score(i)}/2   A lost soul waits {hint}."),
            Inquiry.Rescue=>L("两位故人都已找到。回到中央的门廊。","Both spirits are safe. Return to the central doorway."),
            Inquiry.Siege=>L("触碰门前的星章。让幽影穿过灯光，再反击。","Touch the seal. Lure the shades through light to break their armour."),
            Inquiry.Dawn=>CanOpen?L("走进归海神殿，留下最后一盏灯。","Light the final lamp in the sanctuary."):Need,
            _=>L($"持镐或提灯站定，照出花阶与旧桥。按上 + {Bind(Touch)} 收灯。","Stand still with a pick or lantern to reveal stairs and bridges. Up + interact lowers it.")
        };
    }
    static string Need=>L($"港湾 {Math.Min(3,Count(0))}/3 · 深渊 {Math.Min(2,Count(1))}/2 · 天海 {Math.Min(2,Count(2))}/2",
        $"Harbour {Math.Min(3,Count(0))}/3   Deep {Math.Min(2,Count(1))}/2   Sky {Math.Min(2,Count(2))}/2")+
        (Tier<3?L("　还需击败绯潮女爵","   Defeat the Duchess"):"");
    static string Prize(int id)=>id switch {
        0=>L("寻潮仪已落在脚边。放入背包，金针指向密库，青针寻找漂流瓶。","Pack the sextant. Gold points to a vault, teal to a bottle."),
        7=>L("一只舀不干的水桶。把故乡的海也带回家。","A bottomless bucket. Take the sea home with you."),
        12=>L("捡起风帆，装备后可按下加跳跃平飞。","Equip the pennon, then hold down and jump to glide."),
        End=>L("神殿的赠礼，混沌传送杖。","The sanctuary left a Rod of Discord for you."),
        _=>L("旧世密库开启。收好琉璃、矿石与金币。","Vault opened. Gather the glass, ore and gold.")
    };
    static string Secret(int id){
        if(Claimed(id))return L("密库已开","Vault claimed");
        if(!IsLit(id))return L("先点亮这里","Light this station first");
        if(NeedsPost(id))return L("从下方岩岛的井口进入，在空灯影旁放下灯柱。","Drop through the lower island. Plant a beacon at the empty lamp.");
        if(Ports[id].Region==2&&Tier<3)return L("下方金箱等待绯潮女爵的明灯。","Defeat the Duchess to unseal the vault below.");
        return L("下方岩岛藏着一座密库。从井口下去。","Find a well on the island below. Take the shaft into the vault.");
    }
    internal static void Arrival(int id){
        heading=RegionName(Ports[id].Region)+"    /    "+Ports[id].Name;callout=155;
        if(!IsLit(id)&&remaining<1){toast=Instruction(id);remaining=218;}
    }
    internal static void Message(Letter reason,int index){
        if(Main.dedServ)return;
        string line=reason switch{
            Letter.Garden=>Reflection.Land(index)+L("重新醒来了。这里的光会留下。"," has awakened. This light will endure."),
            Letter.Seek=>Aim(index),
            Letter.Vault=>Prize(index),Letter.Unlit=>Secret(index),Letter.Latch=>Secret(index),Letter.Moon=>Secret(index),
            Letter.Drift=>L("拾到漂流瓶　·　旧窗琉璃与旅行药水","Bottle recovered   ·   Sea glass and travel potions"),
            Letter.Lit=>Ports[index].Name+"   /   "+Ports[index].Line,
            Letter.Closed=>L("从已点亮的门廊出发。先站稳、收钩、离开坐骑并脱离战斗。","Stand still at a lit door, dismount, release hooks and finish combat."),
            Letter.Beacon=>L("定光灯柱已落下。靠近后用相同操作回收。","Beacon placed. Repeat nearby to retrieve it."),
            Letter.Mark=>L("收回定光灯柱。","Beacon reclaimed."),
            Letter.Stay=>L("六盏灯柱都在使用。先收回一盏。","All six posts are in use. Collect one first."),
            Letter.Hidden=>L("幽影靠近了。避开红色俯冲线，趁它在光里时攻击。","Sidestep the red dive path. Strike while the ray is lit."),
            Letter.Later=>L("击败沉管乐团后可使用定光灯柱。","Defeat the Sunken Orchestra to unlock beacons."),
            Letter.Busy=>L("先解决眼前的守卫。","Finish the current encounter first."),
            Letter.Look=>L($"追逐海雾中的星点，或按 {Bind(Journal)} 选一条航线。",$"Follow glints in the mist or plot a course with {Bind(Journal)}."),
            Letter.Need=>Need,_=>Instruction(index)
        };
        remaining=reason==Letter.Lit?380:235;toast=line;
        SoundEngine.PlaySound(reason==Letter.Lit?SoundID.Item29:reason==Letter.Chime?SoundID.Item4:SoundID.MenuTick);
    }
    static void Text(SpriteBatch b,string s,float x,float y,float size,Color color,float limit,float align=.5f){
        float length=FontAssets.MouseText.Value.MeasureString(s).X;
        if(length*size>limit)size=limit/Math.Max(1,length);
        Utils.DrawBorderString(b,s,new Vector2(x,y),color,size,align,.5f);
    }
    static void Panel(SpriteBatch b,Rectangle r,Color fill){
        b.Draw(Ink.Art("FX/Pixel"),r,fill);
        b.Draw(Ink.Art("FX/Pixel"),new Rectangle(r.Left,r.Top,r.Width,1),Sea*.8f);
    }
    internal static bool Draw(){
        if(Main.gameMenu||Main.dedServ||Main.mapFullscreen)return true;
        var p=Main.LocalPlayer;
        if(!p.active||p.dead||Main.playerInventory)return true;
        float w=Main.screenWidth/Main.UIScale,h=Main.screenHeight/Main.UIScale;
        var b=Main.spriteBatch;
        if(!Active){
            if(OtherseaArt.Revelation>0&&!Busy()){
                float f=Math.Clamp(Math.Min(OtherseaArt.Revelation/50f,(420-OtherseaArt.Revelation)/72f),0,1);
                Text(b,OtherseaArt.Revelation>210?L("月亮碎了。那片你以为的陆地，一直在封印之内。","The moon has broken. The land you knew was inside the seal."):
                    L("海的另一边，才是我们失去的世界。","Across the water lies the world we lost."),w*.5f,h*.72f,1.08f,Gold*f,w-130);
            }
            if(p.HeldItem.ModItem is InnerLantern && NPC.downedMoonlord&&!Busy())
                Text(b,!Available?L("需启用 Subworld Library","Enable Subworld Library"):AtSea(p)?
                    L("左键前往现实　·　右键远航群岛","Use to cross   ·   Right-click to sail"):
                    L("左键前往现实　·　在海岸右键远航","Use to cross   ·   Right-click at the coast to sail"),w*.5f,h-70,.95f,Gold,w-100);
            return true;
        }
        if(Open&&field){Guide(b,w,h,p);return true;}
        if(!Open&&!Busy()&&p.GetModPlayer<FieldNotes>().Hint is {Length:>0} hint)
            Text(b,hint,w*.5f,151,.86f,Gold,w-60);
        if(Reflection.Here){Journey(b,w,h,p);return true;}
        if(Open){Chart(b,w,h);return true;}
        if(Busy())return true;
        var pos=p.Center;
        int i=Nearest(pos,104);
        int station=Nearest(pos,1140);
        int j=NearBottle(pos,95);
        string verb="";
        if(!HasLamp(p))verb=L("提灯遗失，打开航海簿返航","Lamp lost. Return via logbook.");
        else if(NearVault(pos,92)>=0)verb=L("打开旧世金箱","Open the vault");
        else if(j>=0)verb=L("拾起漂流瓶","Take bottle");
        else if(i>=0)verb=IsLit(i)?L("重读回信","Read again"):Ports[i].Kind switch {
            Inquiry.Keeper=>L("接过船票","Take the ticket"),Inquiry.Siege=>L("唤醒守卫","Call the watch"),
            Inquiry.Rescue when Score(i)==2=>L("点灯","Light this station"),_=>L("调查门廊","Inspect door")
        };
        else if(station>=0&&!IsLit(station)&&NextPart(station)>=0&&Vector2.DistanceSquared(Goal(station),pos)<92*92)
            verb=Ports[station].Kind switch{Inquiry.Chimes=>L("敲响潮钟","Ring bell"),Inquiry.Rescue=>L("引路","Guide spirit"),_=>L("拆开来信","Read letter")};
        string context=verb!=""?$"[{Bind(Touch)}]  {verb}":L("按住跳跃乘风　·　松开落下","Hold jump to ride the wind");
        int near=Route>=0?Route:station>=0?station:Nearest(pos,float.MaxValue,true);
        if(verb==""&&near>=0&&!IsLit(near)){
            var dir=Goal(near)-pos;
            context=Ports[near].Name+"   "+DirectionText(dir)+"  "+(int)(dir.Length()/16)+L(" 格"," tiles");
        }
        if(verb==""&&Route<0&&station>=0&&IsLit(station)&&!Claimed(station))context=Secret(station);
        if(verb==""&&near>=0&&Route>=0&&IsLit(near)){
            var delta=Ports[near].At-pos;
            context=Ports[near].Name+"   "+DirectionText(delta)+"  "+(int)(delta.Length()/16)+L(" 格"," tiles");
        }
        if(Tier>=2&&p.controlDown&&!p.controlJump)context=L($"[{Bind(Touch)}]  放置或收回灯柱",$"[{Bind(Touch)}]  Set or take beacon");
        if(HasLamp(p)&&(p.controlUp||!Shining(p)))context=Shining(p)?
            L($"[上 + {Bind(Touch)}] 收灯 · 回到废墟",$"[Up + {Bind(Touch)}] Lower light"):
            L($"[上 + {Bind(Touch)}] 举灯 · 唤醒旧世",$"[Up + {Bind(Touch)}] Restore light");
        float cx=w*.5f,extent=Math.Min(540,w-44);
        Panel(b,new Rectangle((int)(cx-extent/2),(int)h-52,(int)extent,37),InkBlue*.91f);
        Text(b,context,cx-extent*.15f,h-32,.87f,Gold,extent*.65f);
        Text(b,$"[{Bind(Journal)}]  "+L("航海簿","Logbook"),cx+extent*.335f,h-32,.8f,Foam,extent*.27f);
        if(callout>0)Text(b,heading,cx,112,1.05f,Foam*Math.Min(1,callout/30f),w-156);
        if(HasLamp(p)&&p.HeldItem.ModItem is InnerLantern&&!p.controlUp&&Shining(p)&&remaining==0&&verb=="")
            Text(b,L($"原地举灯，照出旧世   ·   上 + {Bind(Touch)} 收灯",$"Stand still to widen the light   ·   Up + {Bind(Touch)} to lower"),cx,h-78,.78f,Foam,w-50);
        if(remaining>0){
            float length=Math.Min(890,w-44);
            Panel(b,new Rectangle((int)(cx-length/2),(int)h-99,(int)length,39),InkBlue*.93f);
            Text(b,toast,cx,h-78,.88f,Color.White,length-20);
        }
        return true;
    }
    static string Aim(int k){
        if(k<=0)return L("所有找到的生境都已复苏。","All discovered habitats have awakened.");
        var v=Reflection.Centre(k)-Main.LocalPlayer.Center;
        return Reflection.Land(k)+"   "+DirectionText(v)+"   "+(int)(v.Length()/16)+L(" 格"," tiles");
    }
    static void Journey(SpriteBatch b,float w,float h,Player player){
        int k=Reflection.Nearest(player.Center);
        int next=Route>0?Route:Reflection.Nearest(player.Center,true);
        string label=Aim(next);
        if(k>0&&Vector2.DistanceSquared(player.Center,Reflection.Centre(k))<100*100)
            label=Reflection.Lit(k)?L("这里的灯不会再熄灭","This light will endure"):L($"[{Bind(Touch)}] 唤醒{Reflection.Land(k)}",$"[{Bind(Touch)}] Restore "+Reflection.Land(k));
        string switcher=Shining(player)?L("收灯","Lower"):L("举灯","Raise");
        if(!Open){
            float width=Math.Min(w-32,746);
            Panel(b,new Rectangle((int)((w-width)/2),(int)h-56,(int)width,40),InkBlue);
            string info=HasLamp(player)?label:L("提灯遗失，打开航海簿返航","Return via the journal");
            Text(b,info,w/2-width*.214f,h-35,.89f,Gold,width*.53f);
            Text(b,$"[↑ + {Bind(Touch)}] {switcher}    [{Bind(Journal)}] "+L("地志","Atlas"),w/2+width*.27f,h-35,.83f,Foam,width*.42f);
            if(remaining>0)Text(b,toast,w*.5f,h-82,.9f,Gold,w-60);
            return;
        }
        player.mouseInterface=true;
        float s=Math.Min(1.17f,Math.Min((w-28)/776,(h-28)/480));
        Vector2 o=new((w-776*s)*.5f,(h-480*s)*.5f);
        Rectangle Box(int x,int y,int a,int d)=>new((int)(o.X+x*s),(int)(o.Y+y*s),(int)(s*a),(int)(s*d));
        void Say(string t,int x,int y,float size,Color col,int width)=>Text(b,t,o.X+x*s,o.Y+y*s,size*s,col,s*width);
        bool Button(int x,int y,int width,string text,Color c){
            Rectangle r=Box(x,y,width,38);
            bool over=r.Contains(Main.mouseX,Main.mouseY);
            Panel(b,r,over?new Color(53,92,105):new Color(19,45,63));
            Say(text,x+width/2,y+19,.86f,c,width-12);
            return over&&Main.mouseLeft&&Main.mouseLeftRelease;
        }
        Panel(b,Box(0,0,776,480),InkBlue);
        Say(L("现实世界　/　生境地志","Real World   /   Habitats"),240,33,1.12f,Gold,449);
        if(Button(476,14,162,GuideTitle,Gold)){field=true;return;}
        if(Button(653,14,96,L("合上","Close"),Foam)){Toggle();return;}
        string hint=(Reflection.Recovered&Reflection.Rebuilt)!=0?
            L("里世界已几近空无。现实仍有山川，选一处光种前往。","Your refuge was hollowed out. The mainland endures. Track a seed."):
            Reflection.Recovered!=0?L("◇ 标出里世界已缺失的生境。选择目的地，在灯光下唤醒光种。","◇ marks a habitat missing at home. Track it and awaken its seed."):
            L("选择地点追踪。靠近光种并交互，让这片土地长久复苏。","Choose a site to track. Interact with a seed in lamplight to restore the land.");
        Say(hint,388,80,.86f,Foam,719);
        for(int i=1;i<=Reflection.Bands;i++){
            int x=22+(i-1)%3*247,y=112+(i-1)/3*48;
            if(Reflection.Sites[i]==default){Say("—",x+115,y+19,.84f,Sea,200);continue;}
            string state=i==Route?"◆ ":Reflection.Lit(i)?"✦ ":Reflection.WasMissing(i)?"◇ ":"";
            if(Button(x,y,235,state+Aim(i),Reflection.Lit(i)?Gold:Foam)){
                Route=Route==i?-1:i;Toggle();return;
            }
        }
        Say(L("背包带灯就能持镐。采下眼前的材料，两侧同一格一起挖空，返航后保留。",
            "Keep the lamp in your pack. Mine the visible ore once. Both sides stay dug out."),388,374,.82f,Foam,718);
        if(Button(22,416,208,switcher,Gold)){Request(ReachOrder.Shade);Toggle();return;}
        Say(L("手持灯或镐站定，展开光域","Stand still with lamp or pick"),388,435,.84f,Sea,276);
        if(Button(554,416,195,L("回到避风港","Return home"),Gold)){Toggle();Cross(player);}
    }
    static void Chart(SpriteBatch b,float w,float h){
        var player=Main.LocalPlayer;player.mouseInterface=true;
        float s=Math.Min(1.13f,Math.Min((w-24)/880f,(h-28)/540f));
        Vector2 origin=new((w-880*s)/2,(h-540*s)/2);
        Vector2 V(float x,float y)=>origin+new Vector2(x,y)*s;
        Rectangle R(int x,int y,int a,int d)=>new((int)V(x,y).X,(int)V(x,y).Y,(int)(a*s),(int)(d*s));
        void Say(string t,float x,float y,Color c,float size,float span,float align=0){
            var v=V(x,y);Text(b,t,v.X,v.Y,size*s,c,span*s,align);
        }
        var mouse=new Point(Main.mouseX,Main.mouseY);
        bool press=Main.mouseLeft&&Main.mouseLeftRelease;
        bool Button(int x,int y,int width,string label,bool hot=false){
            var rect=R(x,y,width,36);
            bool over=rect.Contains(mouse);
            Panel(b,rect,over?new Color(54,94,105):hot?new Color(49,68,71):new Color(21,42,58));
            Say(label,x+width/2,y+19,hot?Gold:Foam,.85f,width-10,.5f);
            return over&&press;
        }
        Panel(b,R(0,0,880,540),InkBlue);
        Say(L("彼岸航海簿","Othersea Logbook"),24,29,Gold,1.14f,248);
        Say(L($"灯火  {Count()} / {Ports.Length}       瓶中信  {Echoes} / {Islets.Length}    密库  {Caches}/18",
            $"Lights  {Count()} / {Ports.Length}     Bottles  {Echoes} / {Islets.Length}    Vaults  {Caches}/18"),235,30,Foam,.9f,333);
        if(Button(582,12,160,GuideTitle,true)){field=true;return;}
        if(Button(756,12,98,L("合上","Close"))){Toggle();return;}
        Vector2 Map(Vector2 v)=>V(26+828*v.X/(Width*16),65+254*v.Y/(Height*16));
        int hovered=-1;
        for(int r=0;r<3;r++){
            var rect=R(23,64+89*r,834,84);
            Panel(b,rect,new Color(18,32,56));
            int biome=r==0?2:r==1?0:1;
            var panorama=Ink.Art(biome==0?"Othersea/Harbour":"Othersea/Tides");
            var sample=biome==0?new Rectangle(4,248,1246,302):new Rectangle(2,biome==1?95:600,829,248);
            b.Draw(panorama,rect,sample,new Color(113,144,167)*.58f);
            Say(RegionName(biome),32,78+89*r,Hue(biome),.68f,110);
        }
        for(int i=0;i<Ports.Length;i++){
            var a=Ports[i];var v=Map(a.At);
            if(Vector2.DistanceSquared(v,mouse.ToVector2())<17*17*s*s)hovered=i;
            if(i==chosen)Ink.Haze(b,v,Gold,.86f,32*s);
            var tex=Ink.Art(IsLit(i)?"Othersea/Lamp":i==End?"Othersea/Medal":"Othersea/Glass");
            b.Draw(tex,v,null,IsLit(i)||i==chosen||hovered==i?Color.White:Hue(a.Region),0,tex.Size()*.5f,s*(IsLit(i)?.66f:.49f),SpriteEffects.None,0);
            if(Route==i)Ink.Cross(b,v,Gold,20*s,.78f,.22f);
        }
        var marker=Map(player.Center);
        Ink.Cross(b,marker,Color.White,13*s,1,Main.GameUpdateCount*.016f);
        if(press&&hovered>=0){chosen=hovered;SoundEngine.PlaySound(SoundID.MenuTick);}
        int index=hovered>=0?hovered:chosen;
        var port=Ports[index];var d=port.At-player.Center;
        Say(port.Name,24,357,Gold,1.13f,296);
        Say($"{DirectionText(d)}  {(int)(d.Length()/16)}"+L(" 格"," tiles")+"   /   "+(IsLit(index)?L("已点亮","Lit"):L("未点亮","Unlit")),348,357,Foam,.89f,486);
        Say(Instruction(index),24,397,Color.White,.94f,831);
        Say(IsLit(index)&&!Claimed(index)?Secret(index):L("按住跳跃乘风　·　点灯解锁　港湾三处加速　深渊两处升力　天海两处向下＋跳跃平飞",
              "Hold jump to sail. Light 3 harbours for speed, 2 depths for lift, 2 skies for down + jump to glide."),24,438,Sea,.83f,832);
        if(Button(23,479,213,Route==chosen?L("撤销航向","Clear course"):L("标记航向","Plot course"),true)){
            Route=Route==chosen?-1:chosen;Toggle();return;
        }
        if(Button(248,479,196,L("灯火间传送","Travel to light"))){Request(ReachOrder.Travel,chosen);Toggle();return;}
        if(Button(457,479,208,Shining(player)?L("收灯看废墟","Lower light"):L("举灯看旧世","Raise light"))){
            if(HasLamp(player))Request(ReachOrder.Shade);Toggle();return;
        }
        if(Button(679,479,175,L("回到避风港","Return home"))){Toggle();Cross(player);return;}
    }
}
