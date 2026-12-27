using System;
using System.Reflection;
using System.IO;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace CloudStage;
public class CloudStage:Mod {}
public sealed partial class Studio:ModSystem{
    static string root=Environment.GetEnvironmentVariable("STUDIO_ROOT");
    static string assets=Environment.GetEnvironmentVariable("STUDIO_ASSETS");
    const BindingFlags All=(BindingFlags)60;
    static Type TypeOf(string key)=>typeof(TideLord).Assembly.GetType("Aftertides."+key,true);
    static object Call(string key,string method,params object[] args)=>TypeOf(key).GetMethod(method,All).Invoke(null,args);
    static void Log(string s){ Console.WriteLine("STUDIO "+s);File.AppendAllText(root+"/build/record.log",s+"\n"); }
    GraphicsDevice g; SpriteBatch batch; RenderTarget2D target; Dictionary<string,Texture2D> maps;
    const int W=800,H=450;
    [DllImport("libSDL2-2.0.so.0")] static extern int SDL_Init(uint flags);
    [DllImport("libSDL2-2.0.so.0")] static extern IntPtr SDL_CreateWindow(string title,int x,int y,int w,int h,uint flags);
    [DllImport("libFNA3D.so.0")] static extern uint FNA3D_PrepareWindowAttributes();
    void Init(){
        Environment.SetEnvironmentVariable("FNA_PLATFORM_BACKEND","SDL2");
        if(SDL_Init(32)!=0)throw new Exception("SDL init failed");
        var win=SDL_CreateWindow("Aftertides",0,0,W,H,FNA3D_PrepareWindowAttributes()|8u);
        if(win==IntPtr.Zero)throw new Exception("SDL window failed");
        var backend=typeof(GraphicsDevice).Assembly.GetType("Microsoft.Xna.Framework.SDL2_FNAPlatform");
        var platform=backend.Assembly.GetType("Microsoft.Xna.Framework.FNAPlatform");
        void Bind(string name,MethodInfo method){
            var field=platform.GetField(name,All);if(field.GetValue(null)!=null)return;
            var setter=new System.Reflection.Emit.DynamicMethod("Bind"+name,typeof(void),new[]{field.FieldType},platform,true);
            var il=setter.GetILGenerator();il.Emit(System.Reflection.Emit.OpCodes.Ldarg_0);il.Emit(System.Reflection.Emit.OpCodes.Stsfld,field);il.Emit(System.Reflection.Emit.OpCodes.Ret);
            setter.Invoke(null,new object[]{method.CreateDelegate(field.FieldType)});
        }
        Bind("GetGraphicsAdapters",backend.GetMethod("GetGraphicsAdapters",All));
        Bind("Malloc",backend.GetMethod("Malloc",All));
        Bind("Free",backend.Assembly.GetType("SDL2.SDL").GetMethod("SDL_free",All));
        g=new GraphicsDevice(GraphicsAdapter.DefaultAdapter,GraphicsProfile.HiDef,new PresentationParameters{
            DeviceWindowHandle=win,BackBufferWidth=W,BackBufferHeight=H,IsFullScreen=false,DepthStencilFormat=DepthFormat.None,
            PresentationInterval=PresentInterval.Immediate,RenderTargetUsage=RenderTargetUsage.PreserveContents});
        target=new RenderTarget2D(g,W,H,false,SurfaceFormat.Color,DepthFormat.None,0,RenderTargetUsage.PreserveContents);
        T.spriteBatch=batch=new SpriteBatch(g);
        T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(g);
        T.screenWidth=W;T.screenHeight=H;T.gameMenu=false;
        if(CombatLog)return;
        maps=(Dictionary<string,Texture2D>)TypeOf("Ink").GetField("cache",All).GetValue(null);
        foreach(string path in Directory.EnumerateFiles(assets,"*.png",SearchOption.AllDirectories)){
            string name=Path.GetRelativePath(assets,path)[..^4];
            if(!(name=="ReefSky" && daylight) && !(name=="Islets/Stone1" && wallTest)
                && !new[]{"Boss/","FX/","VFX/","Armory/","Ossuary/","SandGlass/","Spray/","Gear/","Whalebinder/","WhaleRefrain/","Instruments/","Regency/","Weather/","Ravel/","Surge/","Counterpoint/","UI/","Breakwater/","Chart/","Wardrobe/","Cloudbank/"}.Any(name.StartsWith))continue;
            using var stream=File.OpenRead(path);
            var t=Texture2D.FromStream(g,stream);
            var pixels=new Color[t.Width*t.Height];t.GetData(pixels);
            for(int i=0;i<pixels.Length;i++){var c=pixels[i];if(c.A!=255)pixels[i]=Color.FromNonPremultiplied(c.R,c.G,c.B,c.A);}
            t.SetData(pixels);maps[name]=t;
        }
        Log($"Graphics ready {maps.Count} maps");
        g.SetRenderTarget(target);g.Clear(Color.Black);
        Call("VFXShaders","Prepare",g,Matrix.Identity);
        g.SetRenderTarget(null);
        Log("Shaders ready");
    }
    public override void PostWorldLoad(){
        if(!T.dedServ||root==null||Path.GetFullPath(T.SavePath)!=root+"/build/save"||T.worldName!="Driftglass07")return;
        try{Log("Loading preview");Init();Run();Log("Finished");Environment.Exit(0);}
        catch(Exception e){Log(e.ToString());Environment.Exit(1);}
    }
    partial void Run();
}
