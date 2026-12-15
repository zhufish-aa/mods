using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;
using static Aftertides.Atlas;
using static System.MathF;
namespace Aftertides;

public sealed partial class ShoreHand
{
    ShoreView sight;
    ulong readAt;
    int lastPage=-1, lastStage=-1;
    internal ShoreView View()
    {
        if(lastPage!=Page || lastStage!=Stage || unchecked(Main.GameUpdateCount-readAt)>=6 ||
           !ShoreWalk.Close(sight.P,Player.Center,28)){
            lastPage=Page;lastStage=Stage;
            readAt=Main.GameUpdateCount;
            sight=ShoreGround.Read(Player,Record,true);
        }else{
            sight.P=Player.Center;sight.V=Player.velocity;sight.Face=Player.direction;sight.Wet=Player.wet;
        }
        return sight;
    }
    internal bool Finished=>Flash>0&&Feedback==ShoreBeat.Win&&EventPage>=0;
    internal bool Undisturbed=>!TideHud.ShoreCovered&&!Main.playerInventory&&!Main.mapFullscreen&&
        !Main.drawingPlayerChat&&!Main.editSign&&!Main.editChest;
    internal bool Free=>Undisturbed&&ShoreBook.Ready(Player);
    internal string Reason()
    {
        if(Flash<=0)return "";
        return Feedback switch{
            ShoreBeat.Wait when Page==15=>L("用身体挡在光路中间，让影子留半秒。","Cast a shadow for half a second."),
            ShoreBeat.Wait=>L("还没到时候，留意节奏。","Watch for the right moment."),
            ShoreBeat.Mist when Page==10=>L("要用连通的水，避开墙角或空气。","Use open water. Avoid rock and air."),
            ShoreBeat.Again when Page==10=>L("这一侧有翼了，去另一侧。","Place the other wing on the far side."),
            ShoreBeat.Mist when Page==15=>L("需要一面能看见的背景墙。","Stand by a visible background wall."),
            ShoreBeat.Narrow when Page==15=>L("光路被实心物块挡住了。","A solid block is cutting the light."),
            ShoreBeat.Here when Page==15=>L("离开光路和叶房，萤火有点怕人。","Step out of the light and away from the nest."),
            ShoreBeat.Need=>L("再靠近一些，金色记号会标出目标。","Move closer. A gold point marks the target."),
            ShoreBeat.Space=>L("高度或间隔不对，换个位置。","Adjust the height or spacing."),
            ShoreBeat.Dry=>L("先在地面站稳。","Find firm footing."),
            ShoreBeat.Face=>L("转过身来。","Turn around."),
            ShoreBeat.Lost=>L("离圆环太久。这一圈重绕。","Thread lost. Start this lap again."),
            ShoreBeat.Early=>L("再等一小会儿。","Not quite yet."),
            ShoreBeat.Late=>L("这次晚了，原定点还在。","Too late. Retry from your mark."),
            ShoreBeat.Hot=>L("太烫，再带它走几步。","Walk a little further to cool it."),
            ShoreBeat.Cold=>L("余温不够，靠近熔炉取火。","Find a furnace to warm it again."),
            ShoreBeat.Brake=>L("速度太快，先刹车。","Brake a little more."),
            ShoreBeat.Pair=>L("这里已经记过了，换一处。","Already marked. Try another."),
            ShoreBeat.Pattern=>L("走音了，听它再唱一次。","A missed note. Listen again."),
            ShoreBeat.Again=>L("这侧有底片了，换另一侧。","Try the other side."),
            ShoreBeat.Center=>L("靠近两棵树正中的叶芽。","Look halfway between the trees."),
            ShoreBeat.Narrow=>L("刚好遮住一束光才能成像。","Only one beam may be blocked."),
            ShoreBeat.Far=>L("离第一站太远，往回走些。","Too far. Return toward the first mark."),
            ShoreBeat.Break when Page==6=>L("下车后需要重新记站。","Dismounted. Mark a new station."),
            ShoreBeat.Break=>L("航迹断开，从第一笔重新开始。","Travel interrupted. Set a new first mark."),
            ShoreBeat.Back=>L("回到亮起的原标记。","Return to the lit mark."),
            ShoreBeat.Widen=>L("距离还不够，继续走。","Keep going a little further."),
            ShoreBeat.Changed=>L("实物已被移动或熄灭，重新定址。","A prop moved or went dark. Start again."),
            _=>""
        };
    }
}

internal sealed partial class ShoreWalk
{
    internal string Detail(in ShoreView v)
    {
        if(Step==0)return Page switch {
            6=>L("不用自备车。在矿车轨道上乘车即可。","A basic minecart on placed track works."),
            8=>L("白天和夜晚都能拍。","Works by day or by night."),
            13=>L("音符会逐个亮起，不开声音也能看谱。","The call is visible even without sound."),
            19=>L($"已收回信 {ShoreBook.Letters}/6。实地码头也算。",$"{ShoreBook.Letters}/6 letters. Ports also count."),
            _=>L("重来：手记中按住 Shift 再选拾遗。","Shift-click the log entry to restart.")
        };
        switch(Page){
            case 0:return L("每次金浪只应一声。","One answer per gold wave.");
            case 1:return Step==1?L("灯之间不必拉线。","No wires needed."):L("三支火把要同时亮着。","All three must stay lit.");
            case 2:return Step==1?L("跑过路标再起跳。","Run past a post before jumping."):L("落地也能再跳。","You can jump again.");
            case 3:return Step<2?L("生坯不用消耗任何材料。","No materials spent."):L("火候错过，会再来一轮。","The kiln cycles. No penalty for waiting.");
            case 4:return L("停步不散热。","Stop moving to keep the heat.");
            case 5:return L("只算地面横移，可以折返。","Roll on foot. Turns count.");
            case 6:return Step<3?L("转向前记得先鸣铃。","Ring before turning back."):L("等表边亮起金星，别跳车。","Brake for a gold star. Stay aboard.");
            case 7:return L("在泥土上自己种树苗也行。","Planted saplings work too.");
            case 8:return L("实心物块能挡光，平台不能。","Use solid blocks, not platforms.");
            case 9:return Step==2?L("错过可再放一次。","Rise and relaunch if you miss."):L("不要偏离起点正上方太远。","Stay above the mark.");
            case 10:
                if(Step==1)return L("头尾横差最多一格半。","At most 1½ tiles sideways.");
                if(Step==4)return L("下次路过，还能看见你画的样子。","Your drawing stays here for your next visit.");
                if(SameBank(v.P))return L("横穿中线，到另一边落笔。","Cross to the opposite side.");
                if(CanWing(v.P))return v.Submerged?
                    L("这一笔会决定它的翼展和姿势。","This stroke sets its wingspan and pose."):
                    L("让翼和头尾都浸在连通的水中。","Keep the wings and tail in open water.");
                return L("深至少一格半，比尾高一格。可换气。","1½ below the head. 1+ above the tail.");
            case 11:return Step<3?L("不必打开对话或交付物品。","No dialogue or items needed."):L("原篝火必须还在燃烧。","The original fire must still burn.");
            case 12:return Step==3?L("金带内到达终点再按键。","Sign at the finish in the gold band."):L("起终点用脚步丈量。","No warping between marks.");
            case 13:return Step==2?L("错一音就能重听。","A miss repeats the call."):L("前五音只用听。","First listen, then answer.");
            case 14:return L("贴着内圈外侧飞行更好掌握。","Stay just outside the inner circle.");
            case 15:
                if(Step==1)return L("可以选家里的灯。无需等萤火。","A torch at home works. No need to wait.");
                if(Step==2)return !v.Backed?L("墙要在你身后。","Stand against a background wall."):
                    !LampSpan(v.Near)?L("高低差不超 5 格。","Up to 5 tiles of height difference."):
                    v.Glare!=0?L("移开障碍或换个落点。","Clear the path or pick another spot."):
                    L("这里合适。","This spot works.");
                if(Step==3)return InShade(v)?L("别动，叶片要展开了。","Hold still. The leaves are unfurling."):
                    L("让光停在你的身上。","Stop the light with your body.");
                return L("留出两格，别碰到那盏小灯。","Stay two tiles clear of the nest.");
            case 16:return Step<2?L("换个方向测距，交角会更明显。","Change direction for a clearer crossing."):
                L("无需挖掘。靠近交点两格内。","No digging. Get within two tiles.");
            case 17:return Step>1?L("人物横移一格，灯束移动两格。","1 tile moved turns the beam by 2."):L("灯要架在火把正上方。","Set the lamp above the torch.");
            case 18:
                if(Bits<4){
                    int lever=Lever(v.P);
                    if(lever==0)return L("近档 2 至 5 格，远档 6 至 12 格。","Near 2–5 tiles. Far 6–12.");
                    return (lever<0?L("日盘","Sun"):L("月盘","Moon")) + (Abs(lever)==1?L("  +2，另一盘 +1","  +2, other +1"):L("  -2，另一盘 -1","  -2, other -1"));
                }
                var (left,right)=Solution;
                int moves=left!=0?left:right;
                return L("试试","Try ")+(left!=0?L("左","left "):L("右","right "))+(moves>0?L("近档","near"):L("远档","far"))+" ×"+Abs(moves);
            case 19:
                if(Step==3)return ShoreBook.Signed(Ending(Bits))?
                    L($"「{Pair(Bits)}」这封曾经读过。",$"{Pair(Bits)}: already read."):
                    L($"「{Pair(Bits)}」是一封新回信。",$"{Pair(Bits)}: a new letter.");
                int free=v.Marks&15&~Bits;
                if(Close(v.P,A,158)||Step==2&&Close(v.P,B,158))free=0;
                string stamp=Landscape(free&-free);
                if(Step==2&&free!=0)return ShoreBook.Signed(Ending(Bits|(free&-free)))?
                    L($"再盖「{stamp}」：已读过。",$"Add {stamp}: already read."):
                    L($"再盖「{stamp}」：新回信。",$"Add {stamp}: a new reply.");
                if(free!=0)return L($"此处能盖下「{stamp}」印。",$"Here: {stamp}.");
                string pair=ShoreBook.MissingPair(Bits);
                if(pair!=""&&ShoreBook.Letters!=0)return L($"未读：{pair}。",$"Unread: {pair}.");
                if(Step==2&&pair=="")return L("与这枚印相配的三封都已收到。","All three replies with this mark are in.");
                return L("也可到任一实地码头取景。","Any real port also counts.");
            default:return "";
        }
    }
    // All meters are driven by the same rules as the authority. No synthetic
    // timers and no test-only progress bars.
    internal (float value,float begin,float end) Bar(in ShoreView v)
    {
        if(Step==0)return (0,0,0);
        return Page switch{
            0=>(Age%132/132f,56/132f,117/132f),
            2 when Step==1=>(Min(Amount/96,Abs(v.P.X-A.X)/112),0,0),
            2 when Step==2=>((B.Y-v.P.Y)/40,0,0),
            3 when Step==2=>(Age%300/300f,79/300f,137/300f),
            3 when Step==3=>(Age%300/300f,193/300f,252/300f),
            4=>(Amount/100,.35f,.65f),
            5=>(Amount/SnowSpan,0,0),
            6 when Step==1=>(Abs(v.P.X-A.X)/448,0,0),
            6 when Step==3=>(Abs(v.V.X)/12,0,2.6f/12),
            9 when Step==1=>((A.Y-v.P.Y)/320,0,0),
            9 when Step==2=>(Age/420f,120/420f,396/420f),
            10 when Step==1=>((v.P.Y-A.Y)/416f,80/416f,1),
            10 when Step==2||Step==3=>(Abs(v.P.X-A.X)/192f,48/192f,160/192f),
            12 when Step==3=>(Age/(Count+60f),(Count-60)/(Count+60f),1),
            14 when Step<3=>(Amount/6.045f,0,0),
            15 when Step==2=>(Abs(v.Near.X-C.X)/256f,80/256f,224/256f),
            15 when Step>=3=>(Count/(float)ShadeTime,0,0),
            17 when Step>1=>((LensX(v.P)+240)/480,(ShipX+202)/480,(ShipX+278)/480),
            18=>(1-(Abs(Solution.Left)+Abs(Solution.Right))/6f,0,0),
            _=>(Math.Min(Step,Stations-1)/(float)Stations,0,0)
        };
    }
}

public sealed partial class ShoreBook
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers){
        int n=layers.FindIndex(layer=>layer.Name=="Vanilla: Mouse Text");
        if(n<0)n=layers.Count;
        layers.Insert(n,new LegacyGameInterfaceLayer("Aftertides: Shore note",()=>{
            var h=Local;
            if(h!=null&&(h.Page>=0||h.Finished||h.EchoTime>0)&&h.Free)
                TideHud.ShoreStrip(h,Main.screenWidth,Main.screenHeight);
            return true;
        },InterfaceScaleType.UI));
    }
}

public sealed partial class TideHud
{
    static void ShoreMark(ShorePrint name,int x,int y,int size,Color color){
        int n=(int)name;
        Batch.Draw(Ink.Art("Aftermath/Wharf"),R(x-size/2,y-size/2,size,size),
            new Rectangle(n%8*32,n/8*32,32,32),color);
    }
    static void ShoreMeter(float value,float from,float to,int steps,Color color)
    {
        var ruler=Ink.Art("Aftermath/Ruler");
        Batch.Draw(ruler,R(-238,69,142,14),new Rectangle(0,0,256,16),Color.White);
        int cursor=(int)Round(Math.Clamp(value,0,1)*130);
        if(to>from){
            int start=(int)Round(from*130),end=(int)Round(to*130);
            Batch.Draw(ruler,R(-232+start,69,Math.Max(2,end-start),14),
                new Rectangle(0,32,Math.Max(2,end-start),16),Color.White);
            ShoreMark(ShorePrint.Clip,-232+cursor,76,48,Color.White);
        }else{
            if(cursor>0)Batch.Draw(ruler,R(-232,69,cursor,14),new Rectangle(0,16,cursor,16),Color.Lerp(color,Color.White,.46f));
            for(int n=1;n<steps;n++){
                int x=130*n/steps;
                ShoreMark(ShorePrint.Pip,-232+x,76,26,x<=cursor?Bone:Mist*.65f);
            }
        }
    }
    internal static void ShoreStrip(ShoreHand h,int width,int height)
    {
        if(h.Page<0&&!h.Finished&&(h.EchoTime<=0||!ShoreBook.Done(h.Worn)))return;
        int px=ox,py=oy;float zoom=z;
        try{
            z=Math.Clamp(Math.Min(width/1090f,height/710f),.66f,1.05f);
            ox=width/2;oy=height-(int)(116*z);
            var w=h.Record;
            bool last=h.Page<0&&h.Finished;
            int i=h.Page>=0?h.Page:last?h.EventPage:h.Worn;
            if((uint)i>=20)return;
            var c=Atlas.Data[i].Pearl;
            float alpha=h.Page>=0?1:VFXEasing.EaseInOutQuint((last?h.Flash:h.EchoTime)/35f);
            if(h.Page<0&&!last){
                int total=h.EchoCount;
                bool dual=i==19&&h.SelectedLetter>=0;
                Batch.Draw(Ink.Art("UI/ShoreEcho"),R(-161,dual?9:28,322,dual?72:48),Color.White*alpha);
                string text=total==0?S("没有回声","No echo"):h.Reading(0).What+
                    "  "+ShoreWalk.Tiles(Vector2.Distance(h.Reading(0).At,h.Player.Center))+S(" 格"," tiles");
                Txt(ShoreBook.Favour(h.EchoSource)+"    /    "+text,0,dual?20:41,.82f,White*alpha,.5f,300);
                if(dual){
                    string echoKey=Aftertides.Bound;
                    string pair=ShoreWalk.Pair(ShoreWalk.LetterCode(h.SelectedLetter));
                    string next=ShoreBook.Favour(h.NextSource);
                    Txt(pair+S($"  ·  [{echoKey}] {next}  ·  Shift + [{echoKey}] 换信",$"  ·  [{echoKey}] {next}  ·  Shift + [{echoKey}] switch"),0,48,.68f,Bone*alpha,.5f,302);
                }
                return;
            }
            Batch.Draw(Ink.Art("UI/ShoreLetter"),R(-259,0,518,94),Color.White*alpha);
            var tex=Ink.Art("Heritage/"+Atlas.Data[i].Key);
            Stamp(tex,-233,25,33,alpha);
            Txt(ShoreBook.Title(i),-209,12,.87f,c*alpha,0,210);
            if(last){
                int complete=ShoreBook.Complete;
                string mark=i==19?S("回信","LETTERS")+" "+ShoreBook.Letters+"/6":S("拾遗","NOTES")+$"  {complete}/20";
                Txt(mark,238,11,.73f,Bone*alpha,1,161);
                var story=ShoreBook.Coda(i,w.Bits);
                if(i==12)story+=S($"  误差 {w.Other/60f:0.00} 秒",$"   ±{w.Other/60f:0.00} s");
                Txt(story,-239,39,.81f,White*alpha,0,477);
                Txt(ShoreBook.Reward(i),-239,66,.69f,Mist*alpha,0,478);
                return;
            }
            var view=h.View();
            int stage=Math.Min(w.Step+1,w.Stations);
            Txt(S($"第 {stage} / {w.Stations} 步",$"STEP {stage}/{w.Stations}"),21,12,.68f,Mist,0,96);
            Txt(w.Measure(view),237,12,.82f,Bone,1,127);
            bool action=!(w.Page is 2 or 6 or 14 && w.Step==1 || w.Page==14&&w.Step==2 ||
                          w.Page==15&&w.Step==3 || w.Page==13&&w.Step==1);
            string key=action?"["+Aftertides.Bound+"]  ":"";
            Txt(key+w.Cue(view),-238,39,.79f,White,0,476);
            if(i==13 && w.Step>0){
                for(int j=0;j<5;j++){
                    int x=-238+j*29;
                    bool lit=w.Step==1&&w.CallIndex==j;
                    bool hit=w.Step==2&&j<w.Count;
                    if(lit||hit){
                        ShoreMark((ShorePrint)((int)ShorePrint.BassNote+w.Key(j)),x+6,76,32,hit?Sea:Bone);
                        Txt(w.Voice(w.Key(j)),x+20,67,.65f,lit?Bone:Sea,.5f,18);
                    }else ShoreMark(ShorePrint.Rest,x+12,76,31,Mist);
                }
            }else{
                var (value,begin,end)=w.Bar(view);
                ShoreMeter(value,begin,end,w.Stations,c);
            }
            string error=h.Reason();
            Txt(error==""?w.Detail(view):error,-78,66,.69f,error==""?Mist:Bone,0,318);
        }finally{ox=px;oy=py;z=zoom;}
    }
}
