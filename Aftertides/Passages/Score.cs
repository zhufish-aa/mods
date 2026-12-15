using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.DataStructures;
using static System.MathF;
namespace Aftertides;

internal enum TaskKind:byte
{
    Crab, Dock, Lantern, Ring, Seam, Guard, Bellows, Ice, Gear, Seed, Plant,
    Shadow, Vane, Reflection, Wick, Post, Echo, Key, Step, Petals, Heart, Compass, Light, Scale, Letter, Seal, Register
}
internal readonly record struct Wake(TaskKind Kind,Vector2 Spot,Vector2 Guide,float Radius,int Ticks,float Fraction,
    bool Danger,string Cue)
{
    public bool Combat=>Kind==TaskKind.Guard;
    public bool Timed=>Kind is TaskKind.Shadow or TaskKind.Step or TaskKind.Key or TaskKind.Echo;
}
public sealed partial class Crossing
{
    static readonly int[] Rain={-1,2,1,-2,0,2,-1,1,0};
    static readonly int[] Wind={-1,1,2,0,-2,0,2};
    static readonly int[] Fissures={-1,-2,0,2,1,-1,0,2};
    static readonly int[] Lenses={-2,1,2,-1,-2,2};
    static readonly int[] Ballet={1,-1,-2,0,2,-1};
    static readonly int[] Dusk={1,-1,2,0,-2};
    static readonly int[] Seeds={-2,2,-1,1};
    static readonly int[] Pilgrim={1,-2,2};
    static readonly int[] Hour={0,1,-2,-1,2,-2,1};
    static readonly int[] Knife={-2,0,2,-1,1};
    static int landmarkSlot=0;
    internal static float Sway=>Age*.037f;
    internal static int AgeBeat=>Math.Max(0,Elapsed);
    internal static int Group=>Route==19?Step switch {<3=>0,3=>1,4 or 5=>2,6=>3,_=>4}:0;
    static int Limit(int normal)=>(int)(normal*(Storm?.79f:1f));
    internal static Vector2 SaltWash=>At(((Age+(Route*17))%Limit(168))/(float)Limit(168)*4-2,2);
    internal static Vector2 Petal(int j)=>At((j-1)*(Step<4?1.57f:-1.57f),j==1?124:21);
    internal static Vector2 ScalePan(int j)=>At((j==0?-1:1)*(Step==1?1.36f:1.8f),41+(j==Step%2?36:0));
    internal static Vector2 Floor(int j)=>At((j-1)*1.67f);
    internal static int Grit=>Storm?1:0;
    static string L(string cn,string en)=>Atlas.L(cn,en);
    static float Mix01(int t,int life)=>Math.Clamp(t/(float)Math.Max(1,life),0f,1f);
    internal static Wake Sample()
    {
        var origin=Center;
        int t=AgeBeat,s=Step;
        var air=At(0,120);
        Wake W(TaskKind kind,Vector2 q,string cue,float radius=45,int frames=0,float u=0,bool danger=false,Vector2? guide=null)
         =>new(kind,q,guide??origin,radius-(Storm?3:0),frames,u,danger,cue);
        Wake Guard(int n)=>W(TaskKind.Guard,At(0,67),L("击退潮灵","Clear the shades")+"  "+Stock+" / "+n,0,n,Math.Clamp(Stock/(float)n,0,1));
        Wake Moon(int n){
            int duration=Limit(162);
            float u=Mix01(t,duration),a=Ease(u);
            float x=MathHelper.Lerp(-Dusk[n],Dusk[n],.22f+.78f*a);
            var p=At(x,22+29*Sin(PI*u));
            return W(TaskKind.Shadow,p,L("躲进月影","Cover in the shadow"),71,duration,u,u>.8f,p-new Vector2(0,147));
        }
        float f;int span;
        switch(Route){
            case 0:
                {
                    int shell=Math.Min(s/2,2);
                    var rim=At(Shoals[shell]);
                    if(s%2==0)return W(TaskKind.Crab,rim,L("踩下贝壳，唤醒幼蟹","Stand on the shell"),33,18,Value/18f,false,At(Shoals[(shell+1)%3]));
                    int length=BreakSpan;
                    float swell=Mix01(t,length);
                    return W(TaskKind.Dock,rim,swell<.68f?
                        (Marker==1?L("收脚，等下一浪","Land before the next wave"):L("等浪尖卷起","Wait for the curl")):
                        L("原地跳，带幼蟹越浪","Jump the foam!"),
                        51,length,swell,swell>.675f,BreakCenter(rim,swell));
                }
            case 1:
                span=Limit(154);f=(Age%span)/(float)span;
                bool dark=f>.62f;
                return W(TaskKind.Lantern,At(Hour[s],4),dark?L("雾来，停步护灯","Fog · hold still"):L("灯亮，向前引路","Lead while the flame is bright"),40,19,f,dark,At(s==0?0:Hour[s-1],2));
            case 2:
                float wind=Age*.040f+1.68f*s;
                return W(TaskKind.Ring,At(Wind[s]+.16f*Sin(wind),46+46*Cos(wind)),
                    L("穿过风眼","Thread the wind"),40,guide:s<6?At(Wind[s+1],46):Center);
            case 3:
                span=Limit(146); f=(Age%span)/(float)span;
                return W(TaskKind.Seam,At(Knife[s],8),L("守住瓷片，红线亮起时离开","Mend the seam · step away from red"),
                    46,52,f,f>.7f,At(0,123));
            case 4:
                if(s%2==0)return Guard(2+s/2+Grit);
                return W(TaskKind.Bellows,At(Pilgrim[s/2],4),L("踩住风箱，跳过热浪","Work the bellows · jump the heat"),51,76,0,false,SaltWash);
            case 5:
                span=Limit(133);
                return W(TaskKind.Ice,At(Fissures[s],8+30*(s%2)),L("踩中下一枚霜印","Find the next print"),44,span,Mix01(t,span),
                    t>span*.75f,At(s==0?0:Fissures[s-1],8));
            case 6:
                span=Limit(141);f=Mix01(t,span);
                return W(TaskKind.Gear,At(Dusk[s],s==3?143:12),L("指针经过金色刻度时踩中齿轮","Stand on the cog at the gold notch"),53,span,f,f<.7f,At(0,201));
            case 7:
                return s%2==0?W(TaskKind.Seed,At(Seeds[s/2],89),L("跳起摘一枚种荚","Leap to pluck the pod"),37):
                    W(TaskKind.Plant,At(-1.5f*Direction,4),Offshore?L("站定栽种 · 左暖泉回血，右清泉扩潮","Plant · left heals, right widens the tide"):L("试栽 · 左暖右清，不改实地果林","Rehearse · warm left / clear right. Grove unchanged."),43,24,Mix01(Value,24),false,At(1.5f*Direction,4));
            case 8:return Moon(s);
            case 9:
                if((s&1)!=0)return Guard(2+Grit+s/2);
                int vane=SuggestedVane();
                return W(TaskKind.Vane,VaneAt(vane),s==4?L("跃拨风舵 · 外舵会带动中央","Strike from below · wings also turn the centre"):
                    L("从下往上跃拨风舵","Turn each sail by jumping from below"),42,0,VaneFill, false,VaneAt(s/4));
            case 10:
                float py=62+38*Sin(Sway+s*1.61f);
                return W(TaskKind.Reflection,At(-Lenses[s],py),L("接住另一端的倒影","Reach the reflection"),51,23,0,false,At(Lenses[s],py));
            case 11:
                if(s%2==0)return Guard(2+Grit+s/2);
                return W(TaskKind.Wick,At(Pilgrim[s/2],41+52*(s/3)),L("停留，让蜡烛重新点亮","Stay to rekindle the candle"),54,86);
            case 12:
                if(s<3)return W(TaskKind.Post,At(Pilgrim[s],s==1?114:16),L("穿过时间印，记住航迹","Pass the time seals"),45,guide:s==0?Center:At(Pilgrim[s-1],s==2?114:16));
                span=Limit(116);f=Mix01(t,span);
                var to=s==5?Center:At(Pilgrim[4-s],s==3?114:16);
                var from=At(Pilgrim[5-s],s==4?114:16);
                return W(TaskKind.Echo,to,L("回到上一处，等倒影追上你","Retrace one step · meet your echo"),68,span,f,false,
                    Vector2.Lerp(from,to,Ease(f))-new Vector2(0,34*Sin(PI*f)));
            case 13:
                span=Limit(88);f=Mix01(t,span);
                return W(TaskKind.Key,At(Rain[s],8),L("音珠落下时站上琴键","Take the key on the beat"),62,span,f,f>.83f,
                    At(Rain[s],8+225*(1-f*f)));
            case 14:
                span=Limit(141);f=Mix01(t,span);
                return W(TaskKind.Step,At(Ballet[s],31+(s%2)*49),L("第三拍，靠近舞伴","Meet on the third beat"),64,span,f,f>2f/3,At((s%2==0?-2:2)*Cos(PI*f),62+37*Sin(Tau*f)));
            case 15:
                if(s%4==3)return W(TaskKind.Heart,At(0,57),L("摘下花心的种子","Gather the heart seed"),53,25);
                int first=0;while(first<2&&(Stock&(1<<first))!=0)first++;
                return W(TaskKind.Petals,Petal(first),L("连亮三朵花","Light all three flowers"),52,Limit(280),Mix01(Value,Limit(280)),Value>0&&Value<62,At(0,57));
            case 16:
                span=Limit(189);f=(Age%span)/(float)span;
                return W(TaskKind.Compass,At(Lenses[s]*.81f+.29f*Sin(Age*.026f),102+76*Cos(Age*.030f+.65f*s)),
                    L("守住双针交点，红色时让开","Survey the crossing · leave on red"),53,76,f,f>.75f,air);
            case 17:
                if(s%2==0)return Guard(2+Grit+s/2);
                span=Limit(174);f=(Age%span)/(float)span;
                return W(TaskKind.Light,At(Pilgrim[s/2],18),L("守住浮标，避开灯塔照射","Kindle the buoy · evade the light"),50,81,f,f>.75f,At(0,226));
            case 18:
                return W(TaskKind.Scale,ScalePan(Value<Other?0:1),L("交替蓄满日月两端","Raise both tides together"),55,100,Math.Min(Value,Other)/100f,false,ScalePan(Value<Other?1:0));
            default:
                return s switch{
                    <3=>W(TaskKind.Post,At(Pilgrim[s],22+s*43),L("拾起三封航信","Collect all three letters"),51),
                    3=>W(TaskKind.Seal,At(-1.1f*Direction,1),L("选一枚印：左寄自己，右寄后来人","Choose a seal: left for you, right for a stranger"),41,24,Mix01(Value,24),false,At(1.1f*Direction,1)),
                    4 or 5=>Moon(s-4),
                    6=>Guard(6+Grit),
                    7=>W(TaskKind.Register,At((Recipient==0?-.76f:.76f)*Direction),L("左右移动，让两半海岸合拢","Move to line up the two halves of the coast"),29,24,Mix01(Value,24),false,At(0,110)),
                    _=>W(TaskKind.Letter,Center,ReadLetter(Recipient),55,112)
                };
        }
    }
    internal static float Ease(float a)=>a*a*(3-2*a);
    static Player AtPoint(Vector2 q,float r)
    {
        foreach(var p in Main.ActivePlayers)
            if(AtSea(p)&&Vector2.DistanceSquared(p.Center,q)<=r*r)return p;
        return null;
    }
    static void CheckIn(Player p){if(p!=null)crew[p.whoAmI]=true;}
    static void Next(Player p=null,int wait=19,bool keep=false)
    {
        CheckIn(p);Step++;Elapsed=-wait;
        Carrier=p!=null&&Step%2==1&&Route==0?p.whoAmI:255;
        if(!keep){Value=Other=Stock=0;Marker=-1;}
        if(Route==9&&Step<6&&(Step&1)==0)SetSails();
    }
    static void Fumble(int wait=30,bool retry=false){
        if(ownerDelay>0)return;
        Errors++;ownerDelay=wait;
        if(retry)Elapsed=-12;
    }
    internal static bool InMotion(Player p)=>Math.Abs(p.velocity.X)>.4f||Math.Abs(p.velocity.Y)>.6f;
    static void Conduct()
    {
        Wake shot=Sample();
        Player here=AtPoint(shot.Spot,shot.Radius);
        bool inZone=here!=null;
        switch(shot.Kind){
            case TaskKind.Crab:
                if(inZone && here.Center.Y>=shot.Spot.Y-15){
                    CheckIn(here);if(++Value>=shot.Ticks)Next(here,8);
                }else Value=Math.Max(0,Value-2);
                return;
            case TaskKind.Dock:
                FreePool(shot);return;
            case TaskKind.Ring:case TaskKind.Post:
                if(inZone)Next(here);return;
            case TaskKind.Plant:
                PlantRoot(shot);return;
            case TaskKind.Bellows:
                if(Elapsed>18&&ownerDelay==0&&AtPoint(shot.Guide,27) is Player soaked&&crew[soaked.whoAmI]){
                    Fumble(42);Value=Math.Max(0,Value-15);
                }
                if(inZone&&++Value>=Math.Max(1,shot.Ticks))Next(here);
                return;
            case TaskKind.Lantern:
                if(shot.Danger){
                    if(InMotion(Main.player[Captain])&&ownerDelay==0) {Fumble(88);Value=0;}
                }else if(inZone&&++Value>=shot.Ticks)Next(here);
                return;
            case TaskKind.Seam:case TaskKind.Light:case TaskKind.Compass:
                if(shot.Danger){
                    if(inZone&&ownerDelay==0){Fumble(54);Value=Math.Max(0,Value-27);}
                }else if(inZone&&++Value>=shot.Ticks)Next(here);
                return;
            case TaskKind.Guard:
                Defend(shot.Ticks);return;
            case TaskKind.Ice:
                if(Elapsed>=shot.Ticks)Fumble(55,true);
                else if(inZone){Next(here);Marker=1;}
                else if(AtPoint(shot.Guide,42)!=null&&Elapsed>39&&Marker==1){Fumble(66);Marker=0;}
                return;
            case TaskKind.Gear:
                if(shot.Fraction>=.70f&&shot.Fraction<=.86f&&inZone)Next(here);
                else if(Elapsed>=shot.Ticks)Fumble(53,true);
                return;
            case TaskKind.Seed:
                if(inZone){Next(here,20,true);Value=0;Marker=-1;}
                return;
            case TaskKind.Vane:
                TurnVane(shot);return;
            case TaskKind.Seal:
                WaxChoice(shot);return;
            case TaskKind.Register:
                PrintCoast(shot);return;
            case TaskKind.Shadow:case TaskKind.Echo:case TaskKind.Key:case TaskKind.Step:
                if(shot.Kind==TaskKind.Step&&Elapsed>20&&AtPoint(shot.Guide,23)!=null&&shot.Fraction<.74f&&!inZone)Fumble(40);
                if(Elapsed>=shot.Ticks){
                    if(inZone)Next(here,shot.Kind==TaskKind.Key?0:12);
                    else if(Elapsed>=shot.Ticks+(Storm?4:7)){Errors++;Elapsed=-15;}
                }
                return;
            case TaskKind.Petals:
                if(Stock!=0&&--Value<=0){Errors++;Stock=0;Step-=Step%4;Elapsed=-26;return;}
                for(int j=0;j<3;j++){
                    if((Stock&(1<<j))!=0||AtPoint(Petal(j),shot.Radius) is not Player gardener)continue;
                    if(Stock==0)Value=shot.Ticks;
                    Stock|=1<<j;
                    Next(gardener,6,true);if(Step%4==3)Value=0;break;
                }
                return;
            case TaskKind.Scale:
                bool sun=AtPoint(ScalePan(0),shot.Radius) is Player;
                bool moon=AtPoint(ScalePan(1),shot.Radius) is Player;
                if(sun)CheckIn(AtPoint(ScalePan(0),shot.Radius));
                if(moon)CheckIn(AtPoint(ScalePan(1),shot.Radius));
                int decay=Elapsed%(Storm?3:5)==0?1:0;
                Value=Math.Clamp(Value+(sun?2:-decay),0,148);
                Other=Math.Clamp(Other+(moon?2:-decay),0,148);
                if(Value>=100&&Other>=100)Next(null,32);
                return;
            case TaskKind.Reflection:case TaskKind.Wick:case TaskKind.Heart:case TaskKind.Letter:
                if(shot.Kind==TaskKind.Reflection&&AtPoint(shot.Guide,37)!=null&&ownerDelay==0)Fumble(55);
                if(inZone){if(++Value>=shot.Ticks)Next(here);}
                else if(Value>0)Value--;
                return;
        }
    }
    static void Defend(int n)
    {
        if(Stock>=n){Next(null,38);return;}
        int living=0;
        foreach(var a in Main.ActiveNPCs)if(a.ModNPC is UndertowShade&&a.ai[0]==stamp)living++;
        if(living+Stock>=n||Elapsed%41!=0)return;
        float side=((living+Stock+Seed)%2*2-1);
        Vector2 p=At(side*1.84f,118+49*((living+Stock)%3));
        int npc=NPC.NewNPC(new EntitySource_WorldEvent(),(int)p.X,(int)p.Y,ModContent.NPCType<UndertowShade>(),1,
            stamp,0,Route==19?(living+Stock)%4:Chapter,Route,Captain);
        if(npc>=0&&npc<Main.maxNPCs){
            Main.npc[npc].netUpdate=true;Main.npc[npc].target=Captain;
            if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,npc);
        }
    }
    internal static void CountShade(NPC n)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient||!Running||(int)n.ai[0]!=stamp||Sample().Kind!=TaskKind.Guard)return;
        for(int j=0;j<Main.maxPlayers;j++)if(n.playerInteraction[j]&&AtSea(Main.player[j]))crew[j]=true;
        Stock++;Broadcast();
    }
    static int shoreMusic=-1;
    internal static int Song=>shoreMusic;
    static void Rehearse()
    {
        if(Main.dedServ||!Near(Main.LocalPlayer.Center))return;
        if(shoreMusic<0||landmarkSlot!=Chapter){
            landmarkSlot=Chapter;
            shoreMusic=MusicLoader.GetMusicSlot(ModContent.GetInstance<Aftertides>(),"Music/Expedition"+(Chapter+1));
        }
        var q=Sample();
        if(q.Timed&&Elapsed==q.Ticks-33)Soundboard.Chime(q.Spot,2);
        if(q.Kind==TaskKind.Step&&(Elapsed==q.Ticks/3||Elapsed==q.Ticks*2/3))Soundboard.Chime(q.Spot,3);
        if(q.Kind==TaskKind.Gear&&Elapsed==q.Ticks*2/3)Soundboard.Chime(q.Spot,4);
        if(q.Kind==TaskKind.Ring&&Elapsed==1&&Step>0){
            var p=Main.LocalPlayer;if(Vector2.DistanceSquared(p.Center,At(Wind[Step-1],32))<208*208){
                p.wingTime=p.wingTimeMax;p.rocketTime=p.rocketTimeMax;
            }
        }
        Lighting.AddLight(q.Spot,Atlas.Data[Route].Pearl.ToVector3()*.38f);
    }
}
public sealed class ShoreMusic:ModSceneEffect
{
    public override SceneEffectPriority Priority=>SceneEffectPriority.Event;
    public override int Music=>Crossing.Song;
    public override float GetWeight(Player p)=>.84f;
    public override bool IsSceneEffectActive(Player p)=>!Main.dedServ&&!Main.gameMenu&&Crossing.Song>0&&Crossing.Near(p.Center)&&!Atlas.Busy();
}
