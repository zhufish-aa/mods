using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Runtime.InteropServices;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using Aftertides.Effects;
using T=Terraria.Main;
namespace SoundingLab;
// Private hidden FNA game-render test. Base pass: no XNB textures. Additional private actor pass in NativePace.cs; no Steam, real saves or desktop capture.
public sealed partial class Probe {
    GraphicsDevice device;
    RenderTarget2D target;
    SpriteBatch batch;
    IntPtr window;
    Dictionary<string,Texture2D> maps;
    readonly string assets=@"D:\Aftertides-Passage-040\Aftertides\Assets";
    const int W=1280,H=720;
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int StartSDL(uint flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate uint FNAFlags();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr MakeWindow(string title,int x,int y,int width,int height,uint flags);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate void DestroyWindow(IntPtr window);
    IntPtr sdl;
    static TFn Function<TFn>(IntPtr lib,string entry)where TFn:Delegate => Marshal.GetDelegateForFunctionPointer<TFn>(NativeLibrary.GetExport(lib,entry));
    void Prepare(){
        if(!File.Exists(Lab+@"\qa-image.flag"))return;
        Directory.CreateDirectory(Log+"FNA");
        film=File.Exists(Lab+@"\qa-film.flag");
        sweep=File.Exists(Lab+@"\qa-sweep.flag");
        Environment.SetEnvironmentVariable("FNA_PLATFORM_BACKEND","SDL2");
        var native=Path.Combine(Directory.GetCurrentDirectory(),"Libraries","Native","Windows");
        sdl=NativeLibrary.Load(Path.Combine(native,"SDL2.dll"));
        var lib=NativeLibrary.Load(Path.Combine(native,"FNA3D.dll"));
        if(Function<StartSDL>(sdl,"SDL_Init")(32)!=0)throw new Exception("SDL video not available");
        var flags=Function<FNAFlags>(lib,"FNA3D_PrepareWindowAttributes")();
        window=Function<MakeWindow>(sdl,"SDL_CreateWindow")("Aftertides FNA Offscreen",0,0,64,64,flags|8u);
        if(window==IntPtr.Zero)throw new Exception("FNA SDL hidden device surface failed");
        Write("Hidden FNA target created.");
        var adapter=GraphicsAdapter.DefaultAdapter;
        device=new GraphicsDevice(adapter,GraphicsProfile.HiDef,new PresentationParameters{
           DeviceWindowHandle=window,BackBufferWidth=W,BackBufferHeight=H,IsFullScreen=false,DepthStencilFormat=DepthFormat.None,
           PresentationInterval=PresentInterval.Immediate,RenderTargetUsage=RenderTargetUsage.PreserveContents
        });
        target=new RenderTarget2D(device,W,H,false,SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
        T.spriteBatch=batch=new SpriteBatch(device);
        var ink=typeof(TideLord).Assembly.GetType("Aftertides.Ink");
        maps=(Dictionary<string,Texture2D>)ink.GetField("cache",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        foreach(string path in Directory.GetFiles(assets,"*.png",SearchOption.AllDirectories)){
            string name=Path.GetRelativePath(assets,path).Replace('\\','/')[..^4];
            // Include all tower and reef orientation sheets.
            using var stream=File.OpenRead(path);
            Texture2D map=Texture2D.FromStream(device,stream);
            // FNA Texture2D.FromStream returns straight alpha; tML loads premultiplied assets.
            Color[] rgb=new Color[map.Width*map.Height];map.GetData(rgb);
            for(int i=0;i<rgb.Length;i++){var c=rgb[i];if(c.A!=255)rgb[i]=Color.FromNonPremultiplied(c.R,c.G,c.B,c.A);}
            map.SetData(rgb);maps[name]=map;
        }
        Write("Loaded "+maps.Count+" originals for FNA PreDraw, "+device.Adapter.Description);
    }
    int FrameHeight(string name)=>device==null?168:maps["Boss/"+name].Width;
    void Teardown(){
        if(device==null)return;
        FinishMovie();
        EffectManager.BindOffscreen(null,null);
        if(batch==null)return;batch?.Dispose();target?.Dispose();if(maps!=null){foreach(var map in maps.Values)map?.Dispose();maps.Clear();}device.Dispose();
        if(window!=IntPtr.Zero)Function<DestroyWindow>(sdl,"SDL_DestroyWindow")(window);
    }
    void Save(string key){
        batch.End();Call(ProgramType("TideFX"),"Flush",device,Matrix.Identity);device.SetRenderTarget(null);
        using var stream=File.Create(Log+"FNA\\"+key+".png");
        target.SaveAsPng(stream,W,H);
    }
    void Sample(int i,int phase,int frame,NPC n,Player p){
        Plate(i,phase,frame,n,p);
        if(frame!=658||phase!=1)return;
        Color white=Color.White;
        device.SetRenderTarget(target);
        device.Clear(new Color(18,34,57));
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        T.screenPosition=p.Center-new Vector2(W,H)*.5f;
        T.screenPosition=Vector2.Lerp(T.screenPosition,n.Center-new Vector2(W,H)*.5f,.25f);
        TideWindow.Paint(batch,W,H,T.screenPosition,i,phase,frame/60f,1,0);
        Call(ProgramType("CounterpointInk"),"Paint",batch,T.screenPosition,W,H);
        batch.End();Call(ProgramType("TidalRenderer"),"Back",device,Matrix.Identity,T.screenPosition);
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        n.ModNPC.PreDraw(batch,T.screenPosition,white);
        foreach(var h in T.ActiveProjectiles)if(h.ModProjectile is Echo or CantataNote)h.ModProjectile.PreDraw(ref white);
        if(font!=null)ShowDial(n);
        Save($"{i+1:00}_{n.ModNPC.Name}_{phase}_{frame:0000}");
    }
    void ShowDial(NPC n){
        var bar=n.BossBar as Astrolabe;
        Check(bar!=null,"bar assignment");
        var info=new Terraria.GameContent.UI.BigProgressBar.BigProgressBarInfo{npcIndexToAimAt=n.whoAmI};
        Check(bar.ValidateAndCollectNecessaryInfo(ref info)&&bar.Life==n.life&&bar.LifeMax==n.lifeMax,"bar health");
        var d=new Terraria.DataStructures.BossBarDrawParams{BarCenter=new Vector2(W/2,H-62),BarColor=Color.White,Life=n.life,LifeMax=n.lifeMax,ShowText=true};
        Check(!bar.PreDraw(batch,n,ref d),"native bar PreDraw");
    }
}
