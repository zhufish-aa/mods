using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace Aftertides;

public sealed partial class TideHud
{
    static bool habitat,tracking;
    static readonly string[] birds={"Chanter","Kestrel","Censer","Sailmoray"};
    static void DrawReef(bool click)
    {
        var sky=Ink.Art("ReefSky");
        var t=Main.GlobalTimeWrappedHourly;
        var found=ReefWorld.Survey.Count!=0;
        int heard=0;
        for(int i=0;i<4;i++) if((ReefWorld.Voices&(1<<i))!=0)heard++;
        // The same panorama and live creatures used in the biome; the atlas never
        // rolls a species or changes the save while a page is open.
        int h=Math.Min(sky.Height,sky.Width*157/354);
        var crop=new Rectangle(0,(int)((sky.Height-h)*.44f),sky.Width,h);
        Batch.Draw(sky,R(30,105,354,157),crop,Color.White);
        Batch.Draw(Station,R(30,105,354,157),new Rectangle(4,194,120,60),Color.White);
        Mount(Plate.Rim,30,105,354,157);
        Txt(Atlas.L("悬潮礁","DRIFT REEF"),47,209,1.14f,Bone);
        Txt(Atlas.L("生灵","VOICES")+"  "+heard+"  /  4",366,222,.73f,White,1);
        for(int i=0;i<4;i++){
            Stamp(Ink.Art("Gear/Ore"+i),61+i*58,292,36);
        }
        Stamp(Ink.Art("Gear/HarmonicShard"),288,292,35);
        Stamp(Ink.Art("Gear/Cadence"),351,292,36);
        Rule(30,320,354);
        Para(Atlas.L("靠近天空中发亮的礁石。老世界里，也可将至少 62 块本书中的矿石紧凑地放在一起，唤来歌者。",
            "Seek luminous reefs in the sky. On older worlds, gather 62 or more of our ore tiles in one cluster to attract the singers."),32,332,348,.79f,White,22);
        Para(Atlas.L("跟住光环，直到歌声圆满。共鸣片可以做成首饰和记录首领旋律的八音盒。",
            "Stay in the halo to complete a song. Use shards to make a charm or a music box."),32,421,348,.77f,Mist,22);
        bool cursor=found&&Over(30,501,354,45);
        var accent=found?tracking?Bone:Sea:Mist;
        KeyFace(30,501,354,45,accent,found,cursor);
        string action=!found?Atlas.L("本世界没有浮礁坐标","No natural reef charted"):
            tracking?Atlas.L("停止追踪","Stop tracking"):Atlas.L("追踪最近的浮礁","Track nearest reef");
        Txt(action,207,511,.91f,accent,.5f,320);
        if(click&&cursor){
            tracking=!tracking;SoundEngine.PlaySound(SoundID.MenuTick);
            if(tracking){Landfall.Tracked=-1;Close();}
        }
        for(int i=0;i<4;i++){
            bool known=(ReefWorld.Voices&(1<<i))!=0,ready=ReefWorld.Open(i);
            var ink=Atlas.Data[5*i+1].Pearl;
            int y=105+112*i;
            Leaf(404,y,471,105,known?Sea:ready?ink:Mist,false);
            var animal=Ink.Art("Reef/"+birds[i]);
            var source=new Rectangle(0,((int)(t*(i==1?20:11))%12)*animal.Width,animal.Width,animal.Width);
            Batch.Draw(animal,V(458,y+54+3*MathF.Sin(t*2+i)),source,Color.White*(ready?1:.43f),0,
                new Vector2(animal.Width*.5f),z*94/animal.Width,SpriteEffects.None,0);
            Txt(ReefWorld.Title(i),513,y+11,.96f,ready?Bone:Mist,0,196);
            string state=known?Atlas.L("已和鸣","Recorded"):ready?Atlas.L("可邂逅","Awake"):Atlas.L("未苏醒","Asleep");
            Txt(state,855,y+14,.74f,known?Sea:ready?ink:Mist,1,127);
            Para(ready?ReefWorld.Detail(i):ReefWorld.Lock(i),514,y+47,342,.79f,ready?White:Mist,22);
        }
    }
    static void DrawBearing(int w,int h)
    {
        if(ReefWorld.Survey.Count==0||Main.LocalPlayer.dead||Main.playerInventory)return;
        Vector2 feet=Main.LocalPlayer.Center;
        var delta=ReefWorld.Nearest(feet).ToVector2()-feet/16;
        bool at=ReefWorld.Nearby>=62;
        string address=at?S("已抵达悬潮礁","Drift reef reached"):S("前往悬潮礁","Drift reef");
        var point=new Waypoint(feet+delta*16,address,S("靠近歌者，跟住光环","Meet a singer and follow the halo"),0);
        ShowBearing(w,h,delta,at,address,at?point.Action:Travel(Main.LocalPlayer,point),"Gear/HarmonicShard");
        if(at)tracking=false;
    }
}
