using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace Aftertides;

public sealed class FleetOverture : ModSceneEffect
{
    public override SceneEffectPriority Priority => SceneEffectPriority.Event;
    public override bool IsSceneEffectActive(Player player) =>
        !Main.dedServ && !Main.gameMenu && HarbourWorld.DrawLocalWeather(player) && !Atlas.Busy() &&
        !ModContent.GetInstance<Songbook>().IsSceneEffectActive(player);
    public override int Music => Main.dedServ ? -1 : MusicLoader.GetMusicSlot(Mod, HarbourWorld.Season switch {
        Watch.Fog => "Music/Expedition1", Watch.Rain => "Music/Expedition2", _ => "Music/Expedition3"
    });
}

public sealed partial class HarbourWorld
{
    public override void Load()
    {
        if (!Main.dedServ) On_Main.DrawRain += DrawRain;
    }
    public override void Unload()
    {
        if (!Main.dedServ) On_Main.DrawRain -= DrawRain;
    }

    // Main.DrawRain advances as well as draws each vanilla drop. Retire those
    // particles locally while the current is reversed. World rain, fishing,
    // wind and other players' weather never change.
    static void DrawRain(On_Main.orig_DrawRain orig, Main game)
    {
        if (!Main.gameMenu && Main.myPlayer < Main.maxPlayers && Season == Watch.Rain && DrawLocalWeather(Main.LocalPlayer))
            Rain.ClearRain();
        else orig(game);
    }

    internal static bool DrawLocalWeather(Player p) =>
        Season != Watch.Calm && !Paused && !Othersea.Active && OnDeck(p);

    static float Wrap(float x, float size) => x - MathF.Floor(x / size) * size;
    static readonly string[] vessels = { "FarBoat0", "FarBoat1", "FarBoat2", "FarBoat3", "FarBoat4", "Flagship", "Dhow", "Junk" };

    // Called before vanilla walls and terrain with the background batch open.
    // Everything uses camera parallax and game time, never the gameplay RNG.
    internal static void Backdrop(SpriteBatch b, Player p)
    {
        if (!DrawLocalWeather(p)) return;
        // Vanilla ground generally starts just under the player's feet.
        // Keep the masts visible above it also at native 1080p and 1440p.
        float horizon = Main.screenHeight * .49f +
            Math.Clamp(((float)Main.worldSurface * 16 - p.Center.Y) * .029f,-14,Main.screenHeight * .064f);
        PaintHorizon(b,Main.screenWidth,horizon,p.Center.X < Main.maxTilesX * 8 ? -1 : 1,
            Main.screenPosition.X,Main.GlobalTimeWrappedHourly);
    }

    internal static void PaintHorizon(SpriteBatch b, int w, float horizon, int heading, float camera, float t)
    {
        void Mist(int level, float opacity, float stretch, float lift = 0)
        {
            var mist = Ink.Art("Harbour/Mist");
            float width = mist.Width * stretch;
            float left = Wrap(t * (3 + 4*level) - camera*(.09f+.065f*level),width) - width;
            for (float x = left; x <= w; x += width)
                b.Draw(mist,new Vector2(x,horizon-54+level*43-lift+5*MathF.Sin(t*.4f+level)),null,
                    Color.White*opacity,0,Vector2.Zero,new Vector2(stretch,stretch*.84f),
                    level == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally,0);
        }

        if (Season == Watch.Fog) {
            Mist(0,.35f,1.56f);
            float drift = -camera*.18f+t*3;
            int first = (int)MathF.Floor(drift/675);
            for (int i=0; i <= (w+740)/675; i++) {
                var wreck = Ink.Art("Harbour/"+((i-first)%2 == 0 ? "Derelict" : "HalfMast"));
                float x = i*675 + Wrap(drift,675)-370;
                b.Draw(wreck,new Vector2(x,horizon-41+4*MathF.Sin(1.3f*t+i-first)),null,Color.White*.74f,
                    .03f*MathF.Sin(t+i-first),wreck.Size()*.5f,.92f,SpriteEffects.None,0);
            }
            Mist(1,.48f,1.17f,51);
            Mist(1,.54f,1.67f);
            Mist(2,.4f,1.96f);
            return;
        }
        if (Season == Watch.Rain) {
            for (int i = 0; i < 3; ++i) {
                var island = Ink.Art("Harbour/"+(i == 1 ? "HighPool" : i == 2 ? "SkyBank" : "HangingReef"));
                float x = Wrap((i+.1f)*(w+500)/3 - camera*.079f - t*6,w+500)-250;
                float y = horizon-(i == 1 ? 220 : 148) + 6*MathF.Sin(.52f*t+i*3);
                b.Draw(island,new Vector2(x,y),null,Color.White*(i == 1 ? .5f : .68f),0,
                    island.Size()*.5f,i == 1 ? .72f : 1f,SpriteEffects.None,0);
            }
            Mist(0,.32f,1.37f);
            return;
        }

        float waveProgress = Points/(float)Goal;
        float progress = (Wave-1+waveProgress)/3f;
        float leadX=w*.5f + heading*(waveProgress-.5f)*w*.18f + 9*MathF.Sin(.28f*t);
        float nearScale=Math.Clamp(w/1150f,.57f,1f)*(.88f+progress*.26f);
        float beam=Wave==3 ? Ink.Art("Harbour/Flagship").Width*.55f*nearScale : 0;
        // Five small distant hulls, then two escorts, finally the flagship.
        // Each light is fixed on a deck and sways with that ship.
        for (int order=0; order<8; order++) {
            // Far hulls first, then both escorts, then the flagship.
            int i = order < 5 ? order : order == 7 ? 5 : order+1;
            bool flagship = i == 5;
            if (flagship && Wave < 3 || i > 5 && Wave < 2) continue;
            int row = i < 5 ? 0 : flagship ? 2 : 1;
            var hull = Ink.Art("Harbour/"+vessels[i]);
            float scale = row==0 ? .73f*(.88f+progress*.26f) : (row==1 ? .93f : 1.1f)*nearScale;
            float depth = .065f + row*.081f;
            float pad = row == 2 ? 200 : 85;
            float x = Wrap((i < 5 ? i*.2f : flagship ? .58f : i == 6 ? .17f : .84f) * (w+pad*2) -
                depth*camera + heading*t*(7+row*8),w+pad*2)-pad;
            if (flagship) x = leadX;
            if (row==1) {
                x = w*(i==6 ? .11f : .89f) + heading*(progress-.65f)*w*.15f+18*MathF.Sin(t*.17f+i);
                if (Wave==3) {
                    float margin=beam+scale*hull.Width*.49f+16;
                    x=i==6 ? Math.Min(x,leadX-margin) : Math.Max(x,leadX+margin);
                }
            }
            float y = horizon - 21 + row*23 + 6*MathF.Sin(t*.83f+i*2);
            float roll = .021f*MathF.Sin(.76f*t+i*3);
            float alpha = row == 0 ? .39f : row == 1 ? .53f : .69f;
            if (Final) alpha *= .86f;
            var centre = new Vector2(x,y);
            var pivot = hull.Size()*new Vector2(.5f,1f);
            b.Draw(hull,centre,null,Color.White*alpha,roll,pivot,scale,
                heading < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None,0);
            int count = row == 0 ? 11 : row == 1 ? 15 : 19;
            for (int j=0; j<count; ++j) {
                float u = (j+.5f)/count;
                Vector2 at = centre+new Vector2((u-.5f)*hull.Width*.73f*scale,
                    -hull.Height*(.092f+.035f*MathF.Abs(1-2*u))*scale).RotatedBy(roll);
                float glow = .65f+.29f*MathF.Sin(3.7f*t+j*1.1f+i*8);
                Ink.Haze(b,at,new Color(255,172,66),glow*alpha,3.5f+row*1.5f);
            }
        }
        Mist(1,.21f,1.5f,90);
        Mist(1,.34f,1.56f);
    }

    static void Weather(SpriteBatch b, Player p)
    {
        if (Season != Watch.Rain) return;
        // Only columns open to the sky. A rising bead leaves the water or
        // ground, never emerges under a roof, nor leaves a tail below its root.
        int y0 = Math.Max(2,(int)Main.screenPosition.Y/16 - 10);
        int y1 = Math.Min(Main.maxTilesY-4,y0+(Main.screenHeight+210)/16);
        int step = Glass.Quiet ? 4 : 2;
        int left = Math.Max(3,(int)Main.screenPosition.X/16);
        int right = Math.Min(Main.maxTilesX-3,left+Main.screenWidth/16+3);
        float t = Main.GlobalTimeWrappedHourly;
        for (int i=left-left%step; i<right; i+=step) {
            int x = i + ((i/step)%2);
            int floor = y1;
            for (int y=y0; y<=y1; y++) {
                var tile = Main.tile[x,y];
                if (tile.LiquidAmount > 50 || tile.WallType != 0 || WorldGen.SolidTile(x,y)) {
                    floor = y;
                    break;
                }
            }
            if (floor <= y0) continue;
            int salt = (i*37813+1933)%10007;
            float speed = 268 + salt%329;
            float start = floor*16-Main.screenPosition.Y-3;
            float travel = Wrap(speed*t + salt,137);
            float x0 = 16*x-Main.screenPosition.X+4+salt%8;
            for (float dy = travel; dy < start+24; dy+=137) {
                var at = new Vector2(x0 + 2*MathF.Sin(t*1.5f+salt+dy*.01f),start-dy);
                float opacity = MathF.Min(.62f,.17f+(speed-250)*.0011f);
                float length = MathF.Min(dy,5+(speed-268)*.05f);
                Ink.Line(b,at,at+new Vector2(0,length),1,Ink.Add(new Color(103,183,255),.63f*opacity));
                Ink.Line(b,at,at+new Vector2(0,Math.Min(length,3)),2,Ink.Add(new Color(184,246,255),opacity));
            }
        }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int at = layers.FindIndex(x=>x.Name == "Vanilla: Mouse Text");
        layers.Insert(at < 0 ? layers.Count : at,new LegacyGameInterfaceLayer("Aftertides: Harbour watch",Status,InterfaceScaleType.UI));
    }
    static bool Status()
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || Main.hideUI || Main.myPlayer >= Main.maxPlayers ||
            !Live(Main.LocalPlayer) || Main.playerInventory || Main.LocalPlayer.talkNPC != -1 ||
            !DrawLocalWeather(Main.LocalPlayer) || TideHud.Reading || OtherseaUI.Open || SkyRelay.LedgerVisible) return true;
        float fraction = Points/(float)Goal;
        string title = Title(Season);
        if (Season == Watch.Lights) title += Wave switch { 1 => "  I", 2 => "  II", _ => "  III" };
        if (Final) {
            foreach (var n in Main.ActiveNPCs) if (n.ModNPC is SeaWarden guardian && guardian.Kind == Commander) {
                title = n.TypeName;
                fraction = n.life/(float)n.lifeMax;
                break;
            }
        }
        int ticks = Remaining;
        if (Season==Watch.Lights && Main.dayRate>0)
            ticks=(int)Math.Clamp((Main.nightLength-Main.time)/Main.dayRate,0,ticks);
        int seconds = (ticks+59)/60;
        string timer = $"{seconds/60}:{seconds%60:00}";
        int x = Main.screenWidth-236, y = Main.screenHeight-86;
        var b = Main.spriteBatch;
        TideHud.Surface(b,new Rectangle(x,y,216,54),1,TideHud.Plate.Sheet,Color.White*.92f);
        var icon = Ink.Art(Season switch { Watch.Fog => "Harbour/FogHorn", Watch.Rain => "Harbour/RainChime", _ => "Harbour/GhostStandard" });
        b.Draw(icon,new Vector2(x+24,y+26),null,Color.White,0,icon.Size()*.5f,30f/Math.Max(icon.Width,icon.Height),SpriteEffects.None,0);
        float scale = Math.Min(.87f,110f/Math.Max(1,FontAssets.MouseText.Value.MeasureString(title).X));
        Utils.DrawBorderString(b,title,new Vector2(x+45,y+20),Colour,scale,0,.5f);
        Utils.DrawBorderString(b,timer,new Vector2(x+201,y+20),seconds<45 ? Color.Salmon : Color.White,.74f,1,.5f);
        b.Draw(TextureAssets.MagicPixel.Value,new Rectangle(x+46,y+35,154,4),new Color(8,20,32));
        int filled = (int)MathF.Round(154*Math.Clamp(fraction,0,1));
        if (filled > 0) b.Draw(TextureAssets.MagicPixel.Value,new Rectangle(x+46,y+35,filled,4),Colour);
        return true;
    }
}

