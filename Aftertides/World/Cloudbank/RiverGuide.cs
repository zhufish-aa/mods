using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed class RiverLayer : ModMapLayer
{
    static readonly string[] pins = { "Cloudbank/Pin0", "Cloudbank/Pin1", "Cloudbank/Pin2", "Cloudbank/Pin3", "Cloudbank/Pin4" };
    public override void Draw(ref MapOverlayDrawContext context, ref string text)
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        for (int k = 0; k < 5; k++) {
            var d = Cloudbank.Berth(k);
            if (d == default) continue;
            var hit = context.Draw(Ink.Art(pins[k]), d.ToVector2()+new Vector2(.5f,-6), Alignment.Center);
            if (hit.IsMouseOver) text = Cloudbank.Title(-1) + " · " + Cloudbank.Bearing(k,Main.LocalPlayer)
                + "\n" + Cloudbank.Action(k,d);
        }
    }
}

public sealed partial class Cloudbank
{
    internal static Color Tint(int k) => k switch {
        0 => new Color(255,187,108), 1 => new Color(105,231,192), 2 => new Color(137,226,255),
        3 => new Color(255,221,143), 4 => new Color(250,166,137), _ => new Color(248,227,185)
    };
    internal static string Page(int n) => n switch {
        0 => L("船底刻着个笑话：这一埠的河，得把帆挂在船底才走得动。",
            "Cut into the keel: on this river you have to hang the sails underneath."),
        1 => L("阿砾，把脚挪开。你踩右边，池水就淹到我床上了！左边放水，站中间才刹得住。",
            "Get off the right treadle! My bunk is underwater again. Left drains it, the middle brakes."),
        2 => L("下镜井不是井。别急着往下看，去年我们放的卵，正一粒粒往天上浮。",
            "It isn't a well. Look up. Last year's clutch is swimming into the sky."),
        3 => L("据说天上少的那三颗星，一直缀在母鲤的尾巴上。今天我认出了第四颗。",
            "The three missing stars were on the carp's tail all along. Today I saw a fourth."),
        4 => L("东衡坊最后一笔账：出埠一船幼鲤，回埠一场好雨。两盘恰好一样重。",
            "Last entry: one boat of fry for a good shower of rain. The scales were perfectly level."),
        5 => L("他们撤走的是屋里的人，不是屋檐。飞过这里的小鱼，总得有处避风。",
            "They evacuated the people, not the eaves. Flying fish still need shelter."),
        6 => L("西池水尺：昨天八寸，今天六寸。小船越过屋脊的那一晚，刻度全在水下。",
            "West gauge: eight inches yesterday, six today. The night the boat cleared the roof, every mark was submerged."),
        7 => L("东池空着两只碗。婆婆说，给那些还没回来的人留着，盛雨也好。",
            "Two empty bowls by the east pool. Grandma sets them out for the missing. Meanwhile, they catch rain."),
        8 => L("浑身发青的不是病。雨晶在石缝里长，游过三次，鳞片就跟它一个颜色。",
            "That blue isn't an illness. Swim past the seams of rain spar three times and your scales take its colour."),
        _ => L("小砾，等你长大，记得把西头那条小船的帆翻回来。到时河该往下流了。",
            "When you grow up, turn that sail on the little boat back around. By then the river should flow down again.")
    };
    internal static void Cursor(string label)
    {
        var p = Main.LocalPlayer;
        p.noThrow = 2; p.cursorItemIconEnabled = true;
        p.cursorItemIconID = -1; p.cursorItemIconText = label;
    }
    internal static string Action(int k, Point d)
    {
        if (Berth(k) == default) return L("右键接通", "Right-click to link");
        if (Berth(k) != d) return L("已有主台", "Already linked elsewhere");
        if (!Main.hardMode) return L("困难模式开河", "Opens in Hardmode");
        var h = Main.LocalPlayer.GetModPlayer<RainJourney>();
        if (h.Dock >= 0) {
            if (k == (h.Returning ? 4 : 0)) return L("右键停航", "Right-click to cancel");
            if (h.Dock == k && (k == 0 || k == 4)) return L("右键交付", "Right-click to deliver");
            if (h.Dock != k) return L("先去", "Go to ") + Title(h.Dock);
            return L("右键看操作", "Right-click for a hint");
        }
        return k switch {
            0 => L("右键送鲤", "Right-click to carry fry"),
            4 when Restored => L("右键送雨回西帆渡", "Right-click to carry rain home"),
            4 => L("先从西帆渡送鲤", "Begin at Sail Quay"),
            _ => L("右键读旧账", "Right-click for field notes")
        };
    }
    static string Instruction(RainJourney h)
    {
        int k = h.Dock;
        if (k == 1) {
            string tap = h.Pressure < h.Setpoint - 10 ? L("踩右踏板蓄水","Right pedal: fill")
                : h.Pressure > h.Setpoint + 10 ? L("踩左踏板泄水","Left pedal: drain")
                : L("回中间站稳","Stand on the middle brake");
            string stage=h.Returning?(h.Part==0?L("头闸 · ","First · "):L("二闸 · ","Last · ")):"";
            string range=h.Pressure+" / "+(h.Setpoint-10)+"–"+(h.Setpoint+10);
            if(h.Player?.mount.Active==true)return stage+L("先下坐骑再踩踏板","Dismount before stepping on a pedal");
            return stage+tap+"   "+range;
        }
        if (k == 2) return (h.Returning ? L("接住落下的雨珠", "Catch falling raindrops")
            : L("迎向上浮的鱼卵", "Catch rising eggs")) + "  " + h.Part + "/" + h.Goal;
        if (k == 3) return L("依次碰亮金星", "Touch each gold star in order") + "  " + h.Part + "/" + h.Goal;
        return L("右键交付", "Right-click to deliver");
    }
    static void Show(RainJourney h, int note, int k)
    {
        if (Main.dedServ) return;
        if (note == Contact || note == Continue || note == Dawn || note == Dusk || note == SetSail) {
            Soundboard.Chime(h.Player.Center, note == Contact ? h.Part + 1 : note == SetSail ? 1 : 5);
            if (!Glass.Quiet) Ink.Burst(h.Player.Center, Tint(k), 9, 2.2f);
        }
        string line = note switch {
            SetSail => h.Returning ? L("东衡坊装好了雨。先上问星台，找到第四颗星。", "The east scales hold rain. Find the fourth star on Star Terrace.")
                : L("把幼鲤送往东衡坊。逆瀑中按住上升，按下穿过木台。", "Take the fry east. Hold Up in the currents; Down drops through landings."),
            Continue => Page(k) + "  " + L("下一站：", "Next: ") + Title(h.Dock),
            Depart => L("这一程已停。回任一已开放的渡口可重来。", "Run ended. Start again at an open terminal."),
            Dawn => (Natural == default ? "" : L("井壁西鱼醒了。", "The west mural stirs. ")) +
                L("收下日鳞与八枚雨晶。右键东衡坊送雨。", "Sun scale and 8 rain spar. Right-click the east scales to bring the rain home."),
            Dusk => (Natural == default ? "" : L("再看井壁，鱼成双了。", "There are fry in the murals now. ")) +
                L("收下月鳞与十二枚雨晶。日月双鳞可锻成攀河鲤。", "Moon scale and 12 rain spar. Forge both scales into a climbing koi."),
            Early => L("等世界进入困难模式，再到西帆渡装船。", "Launch at Sail Quay once Hardmode begins."),
            Closed => L("先结束战斗或其他航程。", "Finish the other journey or battle first."),
            Chart => Bearing(k,h.Player),
            Added => L("已接通：", "Linked: ") + Title(k) + L("。五台齐备后，右键西帆渡。", ". Link all five, then right-click Sail Quay."),
            Missing => Title(k) + L("离线。解除制动，或在工作台重建后右键接通。", " is offline. Deactuate it or rebuild at a work bench, then right-click to link."),
            Occupied => L("同名主台仍在：", "Existing link: ") + Bearing(k,h.Player),
            Spacing => L("各台中心须相距 44～350 格。", "Space the centres 44–350 tiles apart."),
            Unready => L("回程还没有雨。先从西帆渡送鲤。", "There is no rain yet. Take fry from Sail Quay first."),
            Tip => Instruction(h),
            Scene => Page(k) + "  " + Bearing(0,h.Player),
            _ => ""
        };
        if (!string.IsNullOrEmpty(line)) Main.NewText(line, Tint(k));
    }

    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || Main.myPlayer >= Main.maxPlayers) return;
        Player p = Main.LocalPlayer;
        var h = p.GetModPlayer<RainJourney>();
        if (!Ready(p) || h.Dock < 0 || Crossing.Running || Busy()) return;
        var b = Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp,
            null, null, null, Main.GameViewMatrix.TransformationMatrix);
        Paint(b, Main.screenPosition, h);
        b.End();
    }
    static void Icon(SpriteBatch b, int id, Vector2 pos, Color color, float spin = 0, float scale = 1)
    {
        b.Draw(Ink.Art("Cloudbank/Marks"), pos, new Rectangle((id%4)*36,(id/4)*36,36,36),
            color, spin, new Vector2(18), scale, SpriteEffects.None, 0);
    }
    // Also callable from the headless FNA harness with a pre-opened batch.
    internal static void Paint(SpriteBatch b, Vector2 screen, RainJourney h)
    {
        int k = h.Dock;
        if ((uint)k >= 5 || Berth(k) == default) return;
        var deck = Pier(Berth(k)) - screen;
        var self = h.Player.Center - screen;
        var dir = deck - new Vector2(0,62) - self;
        Color tint = Tint(k);
        float phase=Glass.Quiet?0:(float)(Main.GameUpdateCount%3600)*.044f;
        if (dir.LengthSquared() > 340*340) {
            Icon(b, 6, self + dir.SafeNormalize(Vector2.UnitX) * (67 + MathF.Cos(phase)*4), Color.White, dir.ToRotation());
            return;
        }
        if (k == 1) {
            Vector2 dial = deck - new Vector2(0,183);
            int target = h.Setpoint;
            // In the gauge each pressure unit occupies exactly two world
            // pixels. The two stops span the complete host tolerance.
            var bed=new Rectangle((int)dial.X-115,(int)dial.Y-16,230,32);
            TideHud.Surface(b,bed,.76f,TideHud.Plate.Locked,Color.White);
            var dialArt=Ink.Art("UI/TideScale");
            void Band(float x,float width,bool on,Color tone)
            {
                if(width<=0)return;
                b.Draw(dialArt,new Rectangle((int)MathF.Round(dial.X+x),(int)dial.Y-6,(int)width,12),
                    new Rectangle(268,on?452:436,78,14),tone);
            }
            Band(-100,200,false,Color.White);
            int low=2*target-120;
            Band(low,40,true,tint);
            for(int stop=0;stop<2;stop++)
            {
                var pos=dial+new Vector2(low+stop*40,0);
                b.Draw(TideHud.Station,pos,new Rectangle(320,260,18,20),Color.White,0,
                    new Vector2(9,10),.81f,SpriteEffects.None,0);
            }
            Icon(b,7,dial+new Vector2(2*h.Pressure-100,0),Color.White);
            int direction=Math.Abs(h.Pressure-target)<=10?0:Math.Sign(target-h.Pressure);
            for(int i=-1;i<=1;i++)
            {
                bool active=i==direction;
                var center=deck+new Vector2(i*104,-3);
                // Lateral pedals cover |x| 48..160. The brake uses |x| <43.
                float width=i==0?84:112;
                TideHud.Plinth(b,center,width,active?Color.White:new Color(106,132,148));
                var icon=center-new Vector2(0,24);
                if(active)TideHud.TargetClasp(b,icon,47,Color.White);
                Icon(b,i+1,icon,Color.White*(active?1f:.65f));
                if(i==0&&h.Hold>0)
                {
                    int n=Math.Clamp(72*h.Hold/28,1,72);
                    b.Draw(dialArt,icon,new Rectangle(n%13*72,n/13*72,72,72),
                        Color.White,0,new Vector2(36),.61f,SpriteEffects.None,0);
                }
            }
        }
        else if (k == 2) {
            Vector2 egg = Mark(k,h.Part,h.Returning,h.Time) - screen;
            int next=Math.Min(Window,h.Time+25);
            var ahead=Mark(k,h.Part,h.Returning,next)-screen;
            TideHud.Filament(b,egg,ahead,tint,8,true);
            if(Vector2.DistanceSquared(ahead,egg)>25*25)
                Icon(b,6,ahead,Color.White*.84f,(ahead-egg).ToRotation(),.68f);
            TideHud.TargetClasp(b,egg,47,Color.White);
            Icon(b,h.Returning ? 4 : 3,egg,Color.White,0,1.18f);
        }
        else if (k == 3) {
            for (int i = 0; i < h.Goal; i++) {
                Vector2 pos = Mark(k,i,h.Returning,0)-screen;
                if(i>0)
                {
                    var prior=Mark(k,i-1,h.Returning,0)-screen;
                    TideHud.Filament(b,prior,pos,i<=h.Part?tint:Color.White*.31f,5);
                }
                bool active = i == h.Part;
                if(active)TideHud.TargetClasp(b,pos,53,Color.White);
                Icon(b,i<h.Part ? 10 : 5,pos,Color.White * (active ? 1f : .5f),
                    active ? .08f*MathF.Sin(phase) : 0, active ? 1.2f : .73f);
            }
        }
        else Icon(b,8,deck-new Vector2(0,163+MathF.Sin(phase)*4),Color.White);
    }
    public override void PostDrawInterface(SpriteBatch b)
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || Main.playerInventory || Main.myPlayer >= Main.maxPlayers) return;
        if(TideHud.ShoreCovered||SkyRelay.LedgerVisible)return;
        var p = Main.LocalPlayer;
        var h = p.GetModPlayer<RainJourney>();
        if (!Ready(p) || h.Dock < 0 || Crossing.Running || Busy()) return;
        int k = h.Dock;
        DrawPassage(b,p,h,k);
    }

    // A compact mate to the book's compass. No world-space art or UI scale
    // changes here: this callback receives the game's active interface batch.
    static void DrawPassage(SpriteBatch b,Player p,RainJourney h,int k)
    {
        if(FontAssets.MouseText?.Value==null)return;
        float ratio=MathF.Max(.1f,Main.UIScale);
        float w=Main.screenWidth/ratio,height=Main.screenHeight/ratio;
        float zoom=Math.Clamp(MathF.Min((w-24f)/518f,height/622f),.56f,1.08f);
        var origin=new Vector2(MathF.Round(w*.5f-259*zoom),MathF.Round(height-127*zoom));
        Vector2 At(float x,float y)=>origin+new Vector2(x,y)*zoom;
        bool near=Vector2.DistanceSquared(Pier(Berth(k)),p.Center)<=338*338;
        string town=(h.Returning?L("送雨","Rain"):L("送鲤","Fry"))+"  ·  "+Bearing(k,p);
        string hint=near?Instruction(h):L("逆瀑中按上攀升，按下穿台","Hold Up in a current; Down to drop through.");
        if(near&&k==1&&!h.Player.mount.Active)
        {
            var pos=p.Center-Pier(Berth(k));
            if(MathF.Abs(pos.X)>160||pos.Y is < -43 or > -8)
                hint=L("落到下方的三块踏板上，再调水压。","Land on the three low pedals to adjust pressure.");
        }
        void Line(string text,float y,float width,float size,Color tone)
        {
            float measured=FontAssets.MouseText.Value.MeasureString(text).X;
            float use=MathF.Min(size,width/MathF.Max(1,measured));
            Utils.DrawBorderString(b,text,At(83,y),tone,use*zoom,0,.5f);
        }
        var slot=new Rectangle((int)origin.X,(int)origin.Y,(int)MathF.Round(518*zoom),(int)MathF.Round(80*zoom));
        TideHud.Surface(b,slot,zoom,TideHud.Plate.Tide,Color.White);
        TideHud.Insignia(b,h.Returning?TideHud.Enamel.Rain:TideHud.Enamel.Fry,At(43,40),57*zoom);
        Line(town,24,343,.92f,Tint(k));
        Line(hint,55,417,.86f,Color.White);
        // Each direction travels exactly four legs. Current pier, prior
        // deliveries and future piers are different physical marks.
        int leg=h.Returning?3-k:k-1;
        for(int j=0;j<4;j++)
        {
            int u=j<leg?342:j==leg?242:358;
            Color shade=j<leg?new Color(255,218,143):j==leg?Color.White:new Color(94,132,152);
            b.Draw(TideHud.Station,At(443+j*17,24),new Rectangle(u,260,10,10),shade,0,
                new Vector2(5),zoom*(j==leg?1.32f:1f),SpriteEffects.None,0);
        }
    }
}
