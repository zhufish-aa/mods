using System;
using System.ComponentModel;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.Graphics.Effects;
using static System.MathF;
namespace Aftertides;

public sealed class Display : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;
    [DefaultValue(true)]public bool SeaWindows=true;
    [DefaultValue(true)]public bool TitleCards=true;
    [DefaultValue(true)]public bool Dial=true;
    [DefaultValue(false)]public bool LowFlash;
    [DefaultValue(false)]public bool QuietTrails;
}

public sealed class SoundingAir:ModSystem
{
    public const string Key="Aftertides:TideWindow";
    static TideWindow window;
    public override void Load(){
        if(!Main.dedServ)SkyManager.Instance[Key]=window=new TideWindow();
    }
    public override void Unload(){window?.Reset();window=null;}
    public override void ClearWorld()=>window?.Reset();
    public override void PostUpdateEverything(){
        if(Main.dedServ||Main.gameMenu||window==null)return;
        TideLord source=null;
        bool enabled=ModContent.GetInstance<Display>().SeaWindows;
        if(enabled)
            foreach(var n in Main.ActiveNPCs)
                if(n.ModNPC is TideLord lord&&Vector2.DistanceSquared(n.Center,Main.LocalPlayer.Center)<3500*3500){
                    source=lord;break;
                }
        if(source!=null){
            window.Track(source);
            if(!window.Live)SkyManager.Instance.Activate(Key,source.NPC.Center);
        }else if(enabled&&Crossing.Running&&Crossing.Near(Main.LocalPlayer.Center)&&!Atlas.Busy()){
            window.Embark(Crossing.Route);
            if(!window.Live)SkyManager.Instance.Activate(Key,Crossing.Center);
        }else if(enabled&&Main.LocalPlayer.InModBiome<DriftReef>()&&!Atlas.Busy()){
            window.Visit();
            if(!window.Live)SkyManager.Instance.Activate(Key,Main.LocalPlayer.Center);
        }else if(window.Live)SkyManager.Instance.Deactivate(Key);
    }
}
// Draw only in a background-depth pass. The real ground, projectile silhouettes and lighting remain legible.
public sealed class TideWindow:CustomSky
{
    float opacity,turn,shimmer,penumbra;
    int tide,phase;
    bool reef,passage;
    float crossing;
    internal void Visit(){if(!Live)crossing=1;reef=true;}
    internal void Embark(int route){
        // Keep the route ID locally: Closing a voyage resets Crossing.Route to -1
        // before the last few frames of this background fade out.
        if(!Live)crossing=0;
        reef=false;passage=true;tide=route;phase=0;shimmer=0;
    }
    public bool Live {get;private set;}
    internal void Track(TideLord lord){
        if(!Live)crossing=0;
        reef=passage=false;tide=lord.Index;
        penumbra=lord.LampGain*(Glass.Quiet?.66f:1f);
        if((int)lord.NPC.ai[1]!=phase)shimmer=1f;
        phase=(int)lord.NPC.ai[1];
    }
    public override void Activate(Vector2 pos,params object[] args)=>Live=true;
    public override void Deactivate(params object[] args)=>Live=false;
    public override void Reset(){Live=reef=passage=false;opacity=turn=shimmer=crossing=penumbra=0;phase=0;}
    public override bool IsActive()=>Live||opacity>.001f;
    public override float GetCloudAlpha()=>Math.Max(.08f,1-opacity);
    public override Color OnTileColor(Color original)
    {
        // Match the visual cross-fade at the reef boundary; do not jump the tile tint.
        var c=Color.Lerp(Atlas.Data[tide].Pearl,new Color(182,238,249),crossing);
        float tint=passage ? MathHelper.Lerp(.14f,.31f,crossing) : .31f;
        Color painted=Color.Lerp(original,new Color(original.ToVector3()*Vector3.Lerp(Vector3.One,c.ToVector3(),.42f)),opacity*tint);
        // This runs for every lit tile. The cue was sampled in Track, once for this frame.
        if(!reef&&!passage&&penumbra>.001f)painted=new Color(painted.ToVector3()*(1-.135f*penumbra*opacity));
        return painted;
    }
    public override void Update(GameTime gameTime)
    {
        if(Main.gamePaused)return;
        opacity=Math.Clamp(opacity+(Live?.017f:-.014f),0f,1f);
        crossing=Math.Clamp(crossing+(reef?.025f:-.027f),0,1);
        turn+=1f/60f;shimmer*=.952f;
    }
    public override void Draw(SpriteBatch b,float minDepth,float maxDepth)
    {
        if(minDepth>=7.3f||maxDepth<7.3f||opacity<.001f)return;
        if(crossing<1){
            if(passage)Passage(b,Main.screenWidth,Main.screenHeight,Main.screenPosition,tide,turn,opacity);
            else Paint(b,Main.screenWidth,Main.screenHeight,Main.screenPosition,tide,phase,turn,opacity,shimmer);
        }
        if(crossing>.001f)Clouds(b,Main.screenWidth,Main.screenHeight,Main.screenPosition,turn,opacity*crossing,Main.dayTime);
    }
    public static void Clouds(SpriteBatch b,int w,int h,Vector2 camera,float t,float opacity,bool day)
    {
        var scene=Ink.Art("ReefSky");
        float scale=Math.Max(w/(float)scene.Width,h/(float)scene.Height)*1.08f;
        var p=new Vector2(w*(.5f+.028f*Cos(camera.X*.00046f)),h*(.5f+.026f*Sin(camera.Y*.00072f)+.006f*Cos(t*.34f)));
        var tint=day?Color.White:new Color(99,111,181);
        b.Draw(scene,p,null,tint*opacity,0,scene.Size()*.5f,scale,SpriteEffects.None,0);
        var sea=day?new Color(225,248,255):new Color(144,209,253);
        var c=p+new Vector2(-.36f,.06f)*scene.Size()*scale;
        Ink.Haze(b,c,sea,.21f*opacity,h*.38f);
        for(int i=0;i<40;i++){
            float a=t*.19f+i*.87f;
            float sx=(i*.7771f+.04f+.013f*Cos(a)+.0061f*t)%1;
            float sy=1-(i*.4781f+.08f+.017f*Sin(a)+.021f*t)%1;
            float o=(.45f+.42f*Sin(t*1.47f+i))*opacity;
            var q=new Vector2(w*sx,h*sy);
            Ink.Cross(b,q,sea,5+6*o,o,a*.41f);
            if(i%3==0)Ink.Haze(b,q,sea,.31f*o,21);
        }
    }
    public static void Paint(SpriteBatch b,int w,int h,Vector2 camera,int i,int stage,float t,float opacity,float swell)
    {
        WeatherWindows.Draw(b,w,h,camera,i,stage,t,opacity,swell);
    }
    public static void Passage(SpriteBatch b,int w,int h,Vector2 camera,int route,float t,float opacity)
    {
        WeatherWindows.Draw(b,w,h,camera,route,0,t,opacity,0,calm:true);
    }
}
