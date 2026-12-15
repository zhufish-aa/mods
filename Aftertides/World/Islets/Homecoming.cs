using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.UI;
using static Aftertides.Atlas;
using static System.MathF;

namespace Aftertides;

public sealed partial class Homeflight
{
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int i = layers.FindIndex(x => x.Name == "Vanilla: Mouse Text");
        if (i < 0) i = layers.Count;
        layers.Insert(i, new LegacyGameInterfaceLayer("Aftertides: Red Thread", SkyRelay.Ribbon, InterfaceScaleType.UI));
    }
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || Main.myPlayer >= Main.maxPlayers) return;
        var g = Main.LocalPlayer.GetModPlayer<HomeGuide>();
        if (g.Leg < 0 || g.Branch < 0) return;
        var b = Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, Main.GameViewMatrix.TransformationMatrix);
        SkyRelay.DrawWalk(b, g, Main.screenPosition);
        b.End();
    }
}

public sealed partial class SkyRelay
{
    static string ReturnHint()
    {
        if (Next() != 4) return "";
        return Homeflight.Knotted ? L("双旗可用", "Paired flags") : L("可亲自引燕归航", "Walk the red thread");
    }

    static void DrawReturnFooter(SkyCrew h, bool click)
    {
        var g = h.Player.GetModPlayer<HomeGuide>();
        bool tied = g.Paired && MayPair(h.Player);
        bool ready = MayPair(h.Player);
        string flag = h.Style < 0 ? L("先选一种引航", "Choose a guide first") : Aftertides.Bound + " · " + Pennant(h.Style);
        if (tied) flag += L("    上升时", "    Rising: ") + Aftertides.Bound + " · " + Pennant(h.Style ^ 1);
        string help = !Homeflight.Knotted ?
            L("四户都安顿好了。到柜台前跑跳接燕，系好双旗。", "Walk and jump on this deck to unlock the double pennant.") :
            !ready ? L("同卷两路都走过，方可把两种引航系在一起。", "Learn both routes in a chapter to tie their guides together.") :
            tied ? L("已系双旗。只有上升途中施放回潮才换用另一招。", "Only rising changes your answer. The usual guide works otherwise.") :
            L("系上双旗，起跳上升时回潮可用本卷另一招。", "Tie both flags to switch guides when answering on the rise.");
        if (noteTime > 0 && message == SkyMove.Denied) help = Feedback(message, 0);
        Label(flag, 22, 376, 388, .91f, Wake);
        Label(help, 22, 403, 388, .82f, Fog);
        if (Button(Homeflight.Knotted ? L("重走归航", "Walk again") : L("引燕归航", "Walk home"),
            421, 380, 121, 39, click, Parchment, true, !Homeflight.Knotted))
        {
            AskThread(0, deskAt, deskShore);
            return;
        }
        if (Button(g.Paired ? L("解开双旗", "Untie flags") : L("系上双旗", "Tie flags"),
            549, 380, 126, 39, click, Wake, ready || g.Paired, tied))
            AskThread(g.Paired ? 3 : 2, deskAt, deskShore);
    }

    static string WalkText(HomeGuide g) => g.Branch switch
    {
        0 => g.Part == 0 ? L("先到左旗握住红绳。", "Take the thread at the left flag.") :
            L("沿柜台向右走，把松绳拉直。", "Walk right along the deck and draw the thread taut."),
        1 => L("在右侧巢下站稳，等雏鸟落上肩头。", "Stand still at the right nest. Let the chicks approach."),
        2 => g.Part == 0 ? L("跟着灯影，先照亮右岸。", "Follow the lamp to the right bank.") :
            g.Part == 1 ? L("灯影回摆时，跟着它去左岸。", "Follow the light back to the left bank.") :
            L("再跟灯影走几步，接满这盏光。", "Stay in the light to fill the lamp."),
        3 => g.Part == 0 ? L("先点亮左右两灯中的任一盏。", "Step under either lantern.") :
            g.Part == 1 ? L("走过柜台中央，把两盏灯接上线。", "Cross the middle plank to string the lights.") :
            L("走到另一盏灯下，接住摆渡人的火。", "Reach the other lamp and receive the ferryman's flame."),
        4 => g.Part == 0 ? L("走到左侧鲸背下，接稳这只碗。", "Take the bowl on the left.") :
            L("就在左侧起跳，把这口气托上去。", "Jump on the left. Lift the breath on your way up."),
        5 => g.Part == 0 ? L("先往上跳，听见鲸群在你脚下换气。", "Jump above the pod to hear it breathe.") :
            L("从上方落回右侧，接住鲸息。", "Land on the right to catch the falling bubble."),
        6 => g.Part == 0 ? L("踩亮左星，替她找回第一段航线。", "Light the star on the left.") :
            g.Part == 1 ? L("到柜台中间跳起，碰到高星。", "Jump at the middle plank to touch the high star.") :
            L("落到右侧的星下，接父亲靠岸。", "Come down on the right to guide her father ashore."),
        7 => g.Part == 0 ? L("走向任一边，老燕会替你去另一边。", "Take either end. The old swallow will take the other.") :
            g.Part == 1 ? L("从正中起跳，让两段红绳交会。", "Jump in the middle to bring both threads together.") :
            L("在正中站稳，让两只燕子同时落下。", "Stand still in the middle and wait for both swallows."),
        _ => ""
    };

    internal static bool Ribbon()
    {
        if (desk || TideHud.ShoreCovered || Main.gameMenu || Main.mapFullscreen || Main.myPlayer >= Main.maxPlayers) return true;
        var g = Main.LocalPlayer.GetModPlayer<HomeGuide>();
        if (g.Leg < 0 && g.Applause <= 0) return true;
        DrawCaption(g, true);
        return true;
    }

    static void DrawCaption(HomeGuide g, bool live)
    {
        Place(546,79,true);
        var tint=g.Leg<0?Parchment:IsletPost.Tint(g.Leg);
        Sheet(546,79,tint);
        if(g.Leg<0)
        {
            string home=Choice(3)==6?L("爹把帽子递给她。“船长，明天往哪儿开？”","He hands her his cap. “Where to tomorrow, Captain?”"):
                L("船都拴好了，父女俩还一人攥着半截红绳。","The boat is moored. Neither has let go of the red thread.");
            Impression(TideHud.Enamel.Letter,41,39,52);
            Label(home,78,14,449,.96f,Parchment);
            Label(L("在驿站系上双旗，上升时的回潮将改用同卷另一招。","Tie both flags. Answer on the rise to change guides."),
                78,43,449,.86f,Wake);
            return;
        }
        if(g.Branch<0)return;
        // The leading mark follows the host's actual measure. Some chapters
        // count crossings, not seconds. A stopped wing must not drift forward.
        int goal=g.Branch switch { 0=>85,1=>30,2=>42,7 when g.Part==2=>24,_=>0 };
        Impression(TideHud.Enamel.Swallow,43,39,46);
        if(goal>0)
        {
            var dial=Ink.Art("UI/TideScale");
            int n=Math.Clamp((int)Round(72f*g.Score/goal),0,72);
            void Sweep(int index,Color ink)=>Batch.Draw(dial,U(43,39),
                new Rectangle(index%13*72,index/13*72,72,72),ink,0,new Vector2(36),
                scale*.84f,SpriteEffects.None,0);
            Sweep(0,Color.White);
            if(n>0)Sweep(n,tint);
        }
        else Bezel(12,8,62,62,Color.White*.82f);
        Label(L("引燕归航","Walking home")+"    "+Dwelling(g.Branch),83,13,308,.93f,tint);
        for(int k=0;k<4;k++)
        {
            int x=403+k*23;
            if(k<g.Leg)Stamp(17,x,24,.68f);
            else if(k==g.Leg)Stamp(0,x,24,.8f);
            else Inlay(x,24,358,WireEdge,1.2f);
        }
        Label(WalkText(g),83,42,404,.90f,Newsprint);
        if (live && Over(497, 12, 39, 47)) Main.LocalPlayer.mouseInterface = true;
        bool end = Button("X", 500, 17, 32, 37, live && Main.mouseLeft && Main.mouseLeftRelease, Rust);
        if (live && (end || Main.keyState.IsKeyDown(Keys.Escape)) && g.Cooldown == 0)
        {
            g.Cooldown = 15;
            AskThread(1, g.At, g.Shore);
        }
    }

    internal static void DrawWalk(SpriteBatch b, HomeGuide g, Vector2 view)
    {
        int r = g.Branch;
        var basePoint = Apron(g.At) - view;
        var tint = IsletPost.Tint(g.Leg);
        Vector2 P(int x, int y) => basePoint + new Vector2(x, y);
        float pulse = Glass.Quiet ? 0 : Sin(Clock * 4);
        void Peg(int x, int y, int n, bool lit = false)
        {
            var v = P(x, y);
            Glyph(b, n, v, .95f + .045f * pulse);
            if (y > -35)
            {
                var spot = P(x, 18);
                TideHud.Plinth(b,spot,35,lit?Wake:Color.Lerp(Color.White,tint,.5f));
            }
        }
        void Rope(Vector2 a, Vector2 z, int sag = 9)
        {
            Vector2 last = a;
            // Lay one continuous braid along the sag, rather than repeating
            // its two brass endcaps on every turn.
            const int count=10;
            for(int k=1;k<=count;k++)
            {
                float t=k/(float)count;
                var q=Vector2.Lerp(a,z,t)+new Vector2(0,sag*Sin(t*MathHelper.Pi));
                var tail=q+(q-last).SafeNormalize(Vector2.UnitX)*.8f;
                TideHud.Filament(b,last,tail,new Color(255,100,72),4.8f+1.5f*Sin(t*PI),false,k-1,count);
                last=q;
            }
        }
        var bird = g.Player.Center - view - new Vector2(g.Player.direction * 24, 27 - pulse * 2);
        if (r == 0)
        {
            Rope(P(-46, -24), P(46, -24), g.Part == 0 ? 21 : Math.Max(1, 21 - g.Score / 4));
            Peg(g.Part == 0 ? -46 : 46, -24, 0);
        }
        else if (r == 1)
        {
            int down = g.Score * 2;
            Rope(P(4, -89), P(46, -86 + down), 4);
            Glyph(b, 3, P(46, -86 + down), 1.12f);
            Peg(46, -16, 23);
        }
        else if (r == 2)
        {
            int x = g.Flame;
            Glyph(b, g.Part > 0 ? 17 : 20, P(39, -42), .74f);
            Glyph(b, g.Part > 1 ? 17 : 20, P(-39, -42), .74f);
            var start=P(0,-86);var bottom=P(x,10);
            float clarity=Math.Clamp(g.Score/42f,0,1);
            TideHud.Filament(b,start,bottom,Parchment*.34f,15+10*clarity,true);
            TideHud.Filament(b,start,bottom,Parchment,6+4*clarity,true);
            Peg(x, -17, 21);
        }
        else if (r == 3)
        {
            Rope(P(-46, -34), P(46, -34));
            Peg(-46, -28, g.Part > 0 && g.Side == -1 ? 17 : 21);
            Peg(46, -28, g.Part > 0 && g.Side == 1 ? 17 : 21);
            if (g.Part == 1) Peg(0, -10, 0);
        }
        else if (r is 4 or 5)
        {
            int side = r == 4 ? -1 : 1;
            int y = r == 4 ? g.Part == 0 ? -23 : -60 : g.Part == 0 ? -60 : -23;
            Glyph(b, 12, P(side * 42, -89), 1.11f);
            Peg(side * 42, y, 6);
        }
        else
        {
            Rope(P(-46, -21), P(0, -61), 4); Rope(P(0, -61), P(46, -21), 4);
            Peg(-46, -21, g.Part > 0 ? 17 : 10);
            Peg(0, -60, g.Part == 2 ? 17 : 11);
            if (r == 6) Peg(46, -21, 10);
            else
            {
                Peg(46, -21, g.Part > 0 ? 17 : 10);
                if (g.Part == 2) Peg(0, -12, 18, true);
                var twin = new Vector2(2 * basePoint.X - bird.X, bird.Y);
                Glyph(b, 19, twin, .84f, 1, g.Player.direction > 0);
            }
        }
        Glyph(b, 19, bird, .84f, 1, g.Player.direction < 0);
    }

    // The recovered cap appears in the sky only if the pocket is clear.
    // A low roof never blocks the finale: on the desk it still plays out.
    static void HomeBoat(SpriteBatch b, Vector2 pos, float size, float clock)
    {
        int f = (int)(clock * 4f) & 15;
        b.Draw(Ink.Art("Islets/Relay/Reunion"), pos, new Rectangle((f & 7) * 116, f / 8 * 84, 116, 84),
            Color.White, 0f, new Vector2(58, 42), size, SpriteEffects.None, 0);
    }
    static void ReturnVisit(SpriteBatch b, Point origin, int shore, Vector2 roof, Vector2 view, Player p)
    {
        var guide = p.GetModPlayer<HomeGuide>();
        if (guide.Leg >= 0 && guide.At == origin)
        {
            int r = guide.Branch;
            if (r >= 0)
            {
                var at = roof - new Vector2(0, 78);
                if (FreeSky(at, .83f)) Resident(b, r, at - view, Frame(), .83f);
            }
            return;
        }
        if (!Homeflight.Knotted) return;
        bool here = guide.Applause > 0 && guide.At == origin;
        if (!here && (IsletPost.Origin(shore) != origin || Next() != 4)) return;
        float t = here ? (330 - guide.Applause) / 60f : Clock;
        float drift = Glass.Quiet || here ? 0 : 23 * Sin(t * .56f + shore);
        var boat = roof + new Vector2(drift, -75 + (Glass.Quiet ? 0 : 4 * Sin(t * 1.7f)));
        if (FreeSky(boat, 1.3f)) HomeBoat(b, boat - view, here ? 1f : .82f, t);
    }
}
