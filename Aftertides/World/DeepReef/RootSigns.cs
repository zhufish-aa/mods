using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed partial class TideHud
{
    internal static bool QuietSurvey => !open && !closing && !tracking && !habitat && !SkyRelay.LedgerVisible;
}

public sealed class RootSigns : ModMapLayer
{
    public override void Draw(ref MapOverlayDrawContext context, ref string text)
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer>=Main.maxPlayers || !DeepReef.HostChart || !DeepReef.Present ||
            Crossing.Running || ShoreBook.Current>=0 || Landfall.Tracked>=0) return;
        var p=Main.LocalPlayer;
        if (!p.HasItem(ModContent.ItemType<TideAtlas>()) || !DeepReef.TryGuide(p,out var target)) return;
        if (!Main.mapFullscreen && Vector2.DistanceSquared(p.Center,target)>1152*1152) return;
        var mouth=target.ToTileCoordinates()==DeepReef.Mouth;
        var key=target.ToTileCoordinates()==DeepReef.Cap ? 0 : mouth ? 1 :
            target.ToTileCoordinates()==DeepReef.Midpoint ? 2 :
            target.ToTileCoordinates()==DeepReef.Source ? 3 : 4;
        var tex=Ink.Art("DeepReef/"+(key<=1 ? "WindMark" : key==2 ? "BellMark" : key==3 ? "BreathMark" : "SongMark"));
        var result=context.Draw(tex,target/16,Alignment.Center);
        if (!result.IsMouseOver) return;
        text=key switch {
            0 when DeepReef.Cap!=DeepReef.Mouth => L("风根井口\n从琥珀根下分段凿开。先备几捆绳，留好回路。",
                "Windroot crown\nDig through the amber in stages. Bring rope for the way back."),
            <=1 => L("风根林\n跳起碰风种。下落时再按跳跃，就能兜住一阵风。",
                "Windroots\nJump into an amber seed. Tap jump again as you fall."),
            2 => L("倒悬海 · 干岸\n留意藤梯旁的岔口。蓝色垂花下就是气腔。",
                "The Inverted Sea · Dry crossing\nLook for forked vines. Blue bells hang above air."),
            3 => L("涌泉岸\n先跳离岸藤。潜到珍珠旁，松开方向与跳跃，等它托你上浮。",
                "Mother-of-pearl spring\nJump off the vine. Dive to the pearl. Release movement and jump."),
            _ when !NPC.downedMoonlord => L("鲸落谷\n认清鲸首和鲸尾。唤醒涌泉、击败月亮领主后，再来听鲸歌。",
                "Whalefall\nFind the skull and tail. Wake the spring and defeat the Moon Lord to hear their song."),
            _ => L("鲸落谷\n从鲸首向尾，在三丛珊瑚旁分别站稳，听每一声回音。",
                "Whalefall\nFrom skull to tail, pause at three coral shelves to hear their notes.")
        };
    }
}

public sealed partial class DeepReef
{
    internal readonly record struct Cue(string Icon,string Text,Color Ink,int Code)
    {
        internal Point MendAt { get; init; }
    }
    static readonly Color Reed = new(255,214,153), Mint = new(167,245,223), Pearl = new(212,218,255);
    static bool Close(Player p,Point mark,float dx,float dy)
    {
        var d=World(mark)-p.Center;
        return Math.Abs(d.X)<dx*16 && Math.Abs(d.Y)<dy*16;
    }
    static partial void NearbyAnimal(Player p,ref Cue cue);
    // Already swimming, free of ropes, near the spring. Missing a few
    // pixels sideways matters: never ask the player to release in a dead zone.
    static Cue PearlAim(Vector2 gap)
    {
        if(gap.X < -WhaleRider.PearlHalfWidth)
            return new("BreathMark",L("往右游，对准珍珠","Swim right to line up with the pearl"),Mint,24);
        if(gap.X > WhaleRider.PearlHalfWidth)
            return new("BreathMark",L("往左游，对准珍珠","Swim left to line up with the pearl"),Mint,25);
        if(gap.Y < WhaleRider.PearlStart)
            return new("BreathMark",L("再潜深一点，游到珍珠旁","Dive a little deeper, beside the pearl"),Mint,26);
        if(gap.Y > WhaleRider.PearlFloor)
            return new("BreathMark",L("太深了 · 游回珍珠旁","Rise a little, back to the pearl"),Mint,27);
        return new("BreathMark",L("松开方向键和跳跃，让水流托起你","Release movement and jump. Let the current lift you"),Mint,7);
    }

    internal static Cue Prompt(Player p)
    {
        if (p==null || p.dead || !p.active || p.ghost) return default;
        var hand=p.GetModPlayer<WhaleRider>();
        // The next animal verb replaces the passive field hint, including
        // on player-built beds. A real in-progress ritual keeps its timing.
        if(hand.Held==0 && !hand.Rising && hand.Attending==0 && hand.Transit==0 && hand.Drift==0 && !hand.Driven &&
            !(hand.Wind && p.velocity.Y>WhaleRider.WindFallSpeed))
        {
            Cue encounter=default;
            NearbyAnimal(p,ref encounter);
            if(encounter.Code>=100)return encounter;
        }
        if (!Present)return default;
        if (Cap!=Mouth && Close(p,Cap,12,5))
        {
            bool open=Open(Cap.X,Cap.Y+1);
            return open ?
                new("WindMark",L("封层间有落脚处，沿井壁铺回程绳","Rest on the ledges. Leave rope for the climb"),Reed,2) :
                new("WindMark",L("风根井 · 从琥珀下方敲开井盖","Windwell · Mine just below the amber"),Reed,1);
        }
        if (!Extent.Contains(p.Center.ToTileCoordinates())) return default;
        var damage=Scar(p);
        if(damage.Need!=Defect.Intact)return Mend(damage);
        if (Chorus && (Close(p,Mouth,5,4) || Close(p,Rib(2),5,4)))
        {
            bool fromRoof=Close(p,Mouth,5,4);
            if(fromRoof && !Survives(Rib(2),2))return new("MendMark",
                L("鲸尾落点受损 · 沿藤下到蓝钟旁修补","Descend by vine to mend the last chime"),Reed,22);
            if(!fromRoof && !Survives(Mouth,0))return new("MendMark",
                L("风根林落点受损 · 沿藤上行修补","Ride the vine to mend the Windroot landing"),Reed,23);
            return new("SongMark",fromRoof ? L("站稳按住下键，随鲸歌回到骨谷","Stand still and hold down for Whalefall") :
                L("站稳按住下键，随鲸歌升回风根林","Stand still and hold down for the Windroots"),Pearl,3);
        }
        if (Close(p,Vent,17,13) && !hand.Driven && !Current((int)p.Center.X/16,(int)p.Center.Y/16))
        {
            if (!LiveSpring()) return default;
            if (Upwelling) return new("BreathMark",L("泉眼已开 · 在发亮的长藤旁按住跳跃","Spring awake · Hold jump by a lit vine"),Mint,4);
            if (!Main.hardMode) return new("BellMark",L("大蚌还在闭息 · 进入困难模式后再来","The shell is quiet. Return in Hardmode"),Mint,5);
            if (hand.Rising || hand.Held>0) return new("BreathMark",L("保持松手，随水流上浮","Stay still and rise with the current"),Mint,6);
            if (p.pulley || !p.wet)
                return new("BreathMark",L("先离开岸藤，再潜到大蚌的珍珠旁","Leave the vine, then dive to the pearl"),Mint,8);
            if (p.mount.Active || p.grapCount>0 || p.controlHook || p.controlMount)
                return new("BreathMark",L("收起坐骑和抓钩，再靠近珍珠","Dismount and release hooks by the pearl"),Mint,28);
            if (!WhaleRider.Quiet(p) || p.honeyWet || p.lavaWet) return default;
            Vector2 gap=p.Center-World(Vent);
            return PearlAim(gap);
        }
        var room=Whale;room.Inflate(4,5);
        if (room.Contains(p.Center.ToTileCoordinates()))
        {
            if (Chorus) return default;
            if (!NPC.downedMoonlord)
            {
                if (!Main.hardMode) return new("SongMark",L("记住鲸首 · 困难模式先去涌泉岸","Remember the skull. Visit the spring in Hardmode"),Pearl,9);
                if (!Upwelling) return new("BreathMark",L("鲸骨还在沉睡 · 先去涌泉岸唤醒逆流","While the whale sleeps, wake the rising spring"),Mint,9);
                return new("SongMark",L("鲸骨沉睡 · 击败月亮领主后再来","The bones sleep until the Moon Lord falls"),Pearl,9);
            }
            if (!Upwelling) return new("BreathMark",L("先去倒悬海的泉岸，唤醒逆流","Wake the rising spring in the Inverted Sea first"),Mint,10);
            if (hand.Notes>=3) return default;
            return hand.Notes switch {
                0 => new("SongMark",L("从鲸首开始，在红珊瑚旁站稳片刻","Start at the skull. Pause by the red coral"),Pearl,11),
                1 => new("SongMark",L("走到肋骨下，等蓝钟接住第二个音","Pause by the blue bells under the ribs"),Pearl,12),
                _ => new("SongMark",L("最后一声在鲸尾垂下的三朵蓝钟里","Listen to three blue chimes by the tail"),Pearl,13)
            };
        }
        if (hand.Driven)
            return new("BreathMark",L("松开跳跃，再抓住藤绳","Release jump to catch the vine again"),Mint,18);
        if (Upwelling && Current((int)p.Center.X/16,(int)p.Center.Y/16))
            return p.pulley ?
                new("BreathMark",L("松开藤绳，按住跳跃借流上行","Let go of the vine. Hold jump to rise"),Mint,14) :
                p.wings>0 && p.wingTime>0 ? default :
                new("BreathMark",L("沿发亮的长藤按住跳跃，就能乘流上行","Hold jump beside a lit vine to rise"),Mint,19);
        if (hand.Wind && p.velocity.Y>WhaleRider.WindFallSpeed)
            return new("WindMark",L("再按一次跳跃，展开风种","Tap jump again to unfold the seed"),Reed,15);
        if (hand.CanPick && !p.wet)
            foreach(var pod in Tracks[0])
                if (Close(p,pod,6,6) && HasPod(pod))
                    return new("WindMark",L("跳起碰琥珀风种，落下时能再借一次风","Leap into the amber seed to soften your next fall"),Reed,16);
        if (p.wet && !p.lavaWet && !p.honeyWet && ZoneAt(p.Center)==1)
            return new("BellMark",L("蓝花下有空气 · 向上换气","Surface beneath the blue flowers for air"),Mint,17);
        return default;
    }

    // Show a new action immediately once it becomes possible. Swimming into
    // the pearl diagonally can cross the X and Y limits one tick apart. Let
    // a still-correct heading carry through that tiny diagonal, but never
    // keep "release" or "hold" visible once the physical window has closed.
    // This small, per-display clock advances on game ticks, not draw calls.
    sealed class CaptionBeat
    {
        Cue previous;
        bool priorTool;
        ulong began, last, turning;
        float opening;
        internal float Alpha { get; private set; }
        static int Family(int code) => code switch {
            1 or 2 => 1,
            4 or 5 or 6 or 7 or 8 or >=24 and <=28 => 2,
            >=11 and <=13 => 3,
            14 or 18 or 19 => 4,
            15 or 16 => 5,
            _ => 0
        };
        internal void Clear()
        {
            previous=default; priorTool=false;
            began=last=turning=0;
            Alpha=opening=0;
        }
        internal Cue Step(Cue cue,float dx,bool tool,ulong now)
        {
            if(cue.Code==0 || now<last || now-last>60) Clear();
            if(cue.Code==0)return default;
            last=now;
            bool stillToward=previous.Code==24 && dx < -4 || previous.Code==25 && dx > 4;
            if(stillToward && cue.Code is 26 or 27)
            {
                if(turning==0)turning=now;
                if(now-turning<5)cue=previous;
            }
            else turning=0;
            if(previous.Code!=cue.Code || previous.MendAt!=cue.MendAt || tool && !priorTool)
            {
                int family=Family(cue.Code);
                opening=family!=0 && family==Family(previous.Code) ? Alpha : 0;
                began=now;
            }
            previous=cue; priorTool=tool;
            int age=(int)Math.Min(299UL,now-began)+1;
            Alpha=MathHelper.Lerp(opening,1,VFXEasing.EaseOutExpo(age/18f)) *
                (1-VFXEasing.EaseInCubic((age-250)/50f));
            return cue;
        }
    }
    readonly CaptionBeat signs = new();
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int i=layers.FindIndex(l=>l.Name=="Vanilla: Mouse Text");
        if (i<0) return;
        layers.Insert(i,new LegacyGameInterfaceLayer("Aftertides: The Inverted Sea",ShowDiscovery,InterfaceScaleType.UI));
    }

    bool ShowDiscovery()
    {
        if (Main.gameMenu || Main.dedServ || Main.myPlayer>=Main.maxPlayers ||
            Main.playerInventory || Main.mapFullscreen || Main.ingameOptionsWindow || Main.InGameUI?.IsVisible==true ||
            !TideHud.QuietSurvey || Main.LocalPlayer.talkNPC>=0 ||
            ShoreBook.Current>=0 || Crossing.Running || Landfall.Tracked>=0 || Busy())
        {
            signs.Clear();
            return true;
        }
        Player p=Main.LocalPlayer;
        Cue cue=Prompt(p);
        bool tool=RepairReady(cue,p.HeldItem);
        cue=signs.Step(cue,p.Center.X-World(Vent).X,tool,Main.GameUpdateCount);
        if(cue.Code==0 || signs.Alpha<.01f && !tool)return true;
        var camera=Main.GameViewMatrix.TransformationMatrix;
        var at=Vector2.Transform(Main.LocalPlayer.Bottom-Main.screenPosition,camera) / Math.Max(.1f,Main.UIScale);
        float opacity=signs.Alpha;
        DrawDiscovery(Main.spriteBatch,at,cue,opacity,tool ? Math.Max(.68f,opacity) : opacity);
        return true;
    }

    internal static void PaintDiscovery(SpriteBatch batch,Vector2 feet,Cue cue,float alpha) =>
        DrawDiscovery(batch,feet,cue,alpha,alpha);

    static void DrawDiscovery(SpriteBatch batch,Vector2 feet,Cue cue,float alpha,float mark)
    {
        if (cue.Code==0 || mark<.01f) return;
        // Camera coordinates are converted to logical UI pixels at the call site.
        // The usable window (including margins) must use the same units.
        float ui=Math.Max(.1f,Main.UIScale);
        int viewW=(int)(Main.screenWidth/ui),viewH=(int)(Main.screenHeight/ui);
        float size=FontAssets.MouseText.Value.MeasureString(cue.Text).X;
        float scale=Math.Min(.91f,Math.Max(1,viewW-94)/Math.Max(size,1));
        int width=(int)MathF.Ceiling(size*scale)+58;
        int left=Math.Clamp((int)feet.X-width/2,12,Math.Max(12,viewW-width-12));
        int AbovePlayer()
        {
            int upper=(int)feet.Y-139;
            if(Main.myPlayer<Main.maxPlayers && Main.LocalPlayer is { } reader)
            {
                // The vanilla breath row moves with world zoom, but its 100px
                // offset is in screen pixels and its extra 32 in UI pixels.
                // Reserve the lane on dry banks too, so the badge doesn't
                // jump when a first bubble appears or the last one refills.
                Vector2 crown=Vector2.Transform(reader.Top+new Vector2(0,reader.gfxOffY)-Main.screenPosition,
                    Main.GameViewMatrix.ZoomMatrix);
                int breath=(int)MathF.Floor((crown.Y-100)/ui)+32;
                upper=Math.Min(upper,breath-38-12);
            }
            return Math.Clamp(upper,28,Math.Max(28,viewH-101));
        }
        int top=cue.Code is 4 or 5 or 6 or 7 or 8 or >=24 and <=28 ? AbovePlayer() :
            Math.Clamp((int)feet.Y+42,28,Math.Max(28,viewH-101));
        // Reuse the original etched echo ticket. Keep its two endpieces at
        // native pitch instead of stretching the rim over longer translations.
        var paper=Ink.Art("UI/ShoreEcho");
        var badge=Ink.Art("DeepReef/"+cue.Icon);
        if(cue.MendAt!=default)
        {
            // The head taps the missing cell. Rotate about the actual handle,
            // not a fixed head with an orbiting grip. At the two landings the
            // cell is *behind the player*, so touch its outer lip from the side.
            Matrix view=Main.GameViewMatrix.TransformationMatrix;
            var target=Vector2.Transform(World(cue.MendAt)-Main.screenPosition,view)/ui;
            float px=Vector2.TransformNormal(Vector2.UnitX,view).Length()/ui;
            var offset=target-feet;
            bool near=Math.Abs(offset.X)<13*px+8 && offset.Y>-49*px && offset.Y<=14*px;
            int side=near && offset.X<-px ? -1 : 1;
            var hit=near ? new Vector2(feet.X+side*Math.Max(8.5f*px,Math.Abs(offset.X)),target.Y+4*px)
                         : target-new Vector2(0,4);
            if(hit.X>left-32 && hit.X<left+width+32 && hit.Y>top-23 && hit.Y<top+68)
                top=AbovePlayer();
            const float iconScale=.91f;
            float rest=near?-1.74f:2.56f;
            var grip=new Vector2(7,25);
            var strike=near?new Vector2(10,4):new Vector2(18,6);
            var hand=(grip-strike).RotatedBy(rest)*iconScale;
            var at=hit+new Vector2(hand.X*side,hand.Y);
            var flip=side<0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            if(side<0)grip.X=badge.Width-grip.X;
            float u=(Main.GameUpdateCount%96u)/96f;
            float wind=VFXEasing.EaseInOutQuint(u/.23f),tap=VFXEasing.EaseOutExpo((u-.23f)/.085f);
            float rebound=u<.27f ? 0 : .13f*MathF.Sin(38*(u-.27f))*(1-VFXEasing.EaseOutExpo((u-.27f)/.29f));
            float swing=Glass.Quiet ? 0 : (near?.71f:-.98f)*(wind-tap+rebound);
            float angle=(rest+swing)*side;
            batch.Draw(badge,at+new Vector2(1,2),null,new Color(19,15,32)*mark,angle,grip,iconScale,flip,0);
            batch.Draw(badge,at,null,Color.White*mark,angle,grip,iconScale,flip,0);
        }
        if(alpha<.01f)return;
        var tint=Color.White*(alpha*.88f);
        batch.Draw(paper,new Rectangle(left,top,19,38),new Rectangle(0,0,22,46),tint);
        batch.Draw(paper,new Rectangle(left+19,top,width-38,38),new Rectangle(22,0,paper.Width-44,46),tint);
        batch.Draw(paper,new Rectangle(left+width-19,top,19,38),new Rectangle(paper.Width-22,0,22,46),tint);
        batch.Draw(badge,new Vector2(left+22,top+19),null,Color.White*alpha,0,badge.Size()*.5f,.74f,SpriteEffects.None,0);
        Utils.DrawBorderString(batch,cue.Text,new Vector2(left+40,top+9),cue.Ink*alpha,scale);
    }

}
