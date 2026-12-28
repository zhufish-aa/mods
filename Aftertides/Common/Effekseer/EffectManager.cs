using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using static Aftertides.Effects.Native;

namespace Aftertides.Effects;

public enum EffectQuality { Low, Medium, High, Ultra }
public sealed class EffectSettings : ModConfig
{
    public override ConfigScope Mode=>ConfigScope.ClientSide;
    [System.ComponentModel.DefaultValue(EffectQuality.High)]
    public EffectQuality Quality=EffectQuality.High;
    [System.ComponentModel.DefaultValue(true)]
    public bool ProtectHighlights=true;
    [ReloadRequired,System.ComponentModel.DefaultValue(true)]
    public bool EditorMatch=true;
    [ReloadRequired] public bool LinearColor;
}

public static class EffectManager
{
    static readonly EffectInstance dead=new(-1,null,0);
    static readonly List<EffectInstance>[] layers=Array.ConvertAll(Enum.GetValues<EffectRenderLayer>(),_=>new List<EffectInstance>());
    static Native.Item[] visible=new Native.Item[64];
    static bool disabled;
    static int drain;
    static readonly Dictionary<int,long> optionalTicks=new();
    static GraphicsDevice device,externalDevice;
    internal static Vector2 SimulationOrigin {get;private set;}
    static bool editor;
    internal static Mod Owner;
    internal static Stats Last;
    public static bool CanRun=>!Main.dedServ||externalDevice!=null;
    public static int Particles {get;private set;}
    public static int Instances {get;private set;}
    public static int DrawCalls {get;private set;}
    public static double DrawMs {get;private set;}
    public static double UpdateMs {get;private set;}
    public static float GpuMs {get;private set;}
    public static Point Target=>new(Last.Width,Last.Height);
    public static IEnumerable<string> Registered=>EffectResources.Catalog.Keys;
    static EffectQuality Quality=>EffectDebug.Quality??(externalDevice!=null?EffectQuality.High:ModContent.GetInstance<EffectSettings>().Quality);
    static int Budget=>Quality switch {EffectQuality.Low=>2048,EffectQuality.Medium=>6144,EffectQuality.High=>16384,_=>32768};
    internal static float Ratio=>EffectDebug.Ratio??(Quality switch {EffectQuality.Low=>.75f,EffectQuality.Ultra=>2,_=>1});

    public static void RegisterPack(Mod owner,string asset,string name,float pixelsPerUnit=100,float radius=0)
        =>EffectResources.Mount(owner,asset,name,pixelsPerUnit,radius);
    public static void Configure(string name,float radius,bool secondary=false)
        =>EffectResources.Configure(name,radius,secondary);

    // Explicit opt-in for private offscreen FNA D3D11 test harness (never called on normal dedicated servers).
    public static void BindOffscreen(Mod owner,GraphicsDevice gpu)
    {
        if(gpu==null){
            Reset(true);
            externalDevice=null;Owner=null;
            return;
        }
        externalDevice=gpu;Owner=owner;disabled=false;
        if(!EffectResources.Catalog.ContainsKey("Flux/Pearl")){
            RegisterPack(owner,"Assets/Effekseer/Flux.efkpack","Flux",100,1600);
            RegisterPack(owner,"Assets/Effekseer/LavaFang.efkpack","Fang",100,480);
            RegisterPack(owner,"Assets/Effekseer/Overture.efkpack","Overture",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Undertow.efkpack","Undertow",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Surge.efkpack","Surge",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Jet.efkpack","Jet",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Impact.efkpack","Impact",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Rush.efkpack","Rush",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Breakers.efkpack","Breakers",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Tempest.efkpack","Tempest",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Flare.efkpack","Flare",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Breakwater.efkpack","Breakwater",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Swell.efkpack","Swell",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Shoal.efkpack","Shoal",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Crest.efkpack","Crest",100,1350);
            RegisterPack(owner,"Assets/Effekseer/Harbour.efkpack","Harbour",100,950);
            RegisterPack(owner,"Assets/Effekseer/Moonfall.efkpack","Moonfall",100,400);
            RegisterPack(owner,"Assets/Effekseer/Whalesong.efkpack","Whalesong",100,400);
            Configure("Moonfall/Riptide",1100);
            Configure("Whalesong/Voltaic",1480);
            Configure("Moonfall/Skylight",910);
            RegisterPack(owner,"Assets/Effekseer/Stormtide.efkpack","Stormtide",100,1100);
            foreach(string optional in new[]{"Flurry","Stardust","SilkWake","Wake"})
                Configure("Flux/"+optional,1200,true);
        }
        Ready();
    }
    public static void ClearOffscreen()=>Reset(false);
    public static void TickOffscreen()=>Tick();
    public static void BeginOffscreenFrame()=>BeginFrame();
    public static void RenderOffscreen(EffectRenderLayer layer,Matrix transform)=>Render(layer,transform);

    static bool Ready()
    {
        if(!CanRun||disabled||Owner==null)return false;
        if(Runtime!=IntPtr.Zero)return true;
        try{
            var settings=ModContent.GetInstance<EffectSettings>();
            bool linear=externalDevice==null&&settings.LinearColor;
            editor=settings?.EditorMatch??true;
            Native.Open(Owner,linear,editor,externalDevice);
            device=externalDevice??Main.instance.GraphicsDevice;
            device.Disposing+=DeviceDisposed;
            return true;
        }catch(Exception e){Fail(e);return false;}
    }
    static void DeviceDisposed(object sender,EventArgs args)=>Reset(false);
    static void Fail(Exception e)
    {
        Owner.Logger.Error("Effekseer disabled for this world",e);
        Reset(false);disabled=true;
    }
    public static bool Preload(string name)
    {
        if(!Ready())return false;
        try{return EffectResources.Load(EffectResources.Catalog[name]);}
        catch(Exception e){Owner.Logger.Error($"Effekseer resource {name}",e);return false;}
    }
    public static EffectInstance Play(string name,Vector2 position,EffectRenderLayer layer=EffectRenderLayer.WorldEffects,
        int priority=0,int? seed=null,int startFrame=0)
    {
        if(!CanRun||disabled||Owner==null)return dead;
        if(!EffectResources.Catalog.TryGetValue(name,out var d))throw new ArgumentException($"Unregistered effect: {name}");
        if((uint)layer>=layers.Length)throw new ArgumentOutOfRangeException(nameof(layer));
        // Low: emit intermittent details at most every other tick. Keep the authored nodes intact.
        if(d.Secondary){
            if(Particles>=Budget*3/4||Instances>=Budget/64)return dead;
            if(Quality==EffectQuality.Low){
                long now=(long)Main.GameUpdateCount;
                if(optionalTicks.TryGetValue(d.Key,out long last)&&now-last<2)return dead;
                optionalTicks[d.Key]=now;
            }
        }
        if(!Preload(name))return dead;
        if(startFrame<0)throw new ArgumentOutOfRangeException(nameof(startFrame));
        int h=fxPlay(Runtime,d.Key,seed??Random.Shared.Next(),startFrame);
        if(h<0){Owner.Logger.Warn(Native.Error().Message);return dead;}
        // A fixed local origin avoids losing small displacements in large worlds.
        // Never move it while an emitted particle can still be alive.
        if(Instances==0)SimulationOrigin=editor
            ?Main.screenPosition+new Vector2(Main.screenWidth,Main.screenHeight)*.5f:Vector2.Zero;
        var instance=new EffectInstance(h,d,priority).SetPosition(position);
        var list=layers[(int)layer];
        int at=list.Count;
        while(at>0&&list[at-1].Priority>priority)at--;
        list.Insert(at,instance);
        Instances++;
        return instance;
    }
    internal static void Tick()
    {
        if(disabled||(externalDevice==null&&(Main.dedServ||Main.gamePaused||Main.gameMenu)))return;
        EffectDebug.LoopIfDone();
        if(Runtime==IntPtr.Zero||Instances==0&&drain==0){UpdateMs=0;return;}
        float dt=EffectDebug.Delta();
        if(dt==0){UpdateMs=0;return;}
        long start=Stopwatch.GetTimestamp();
        foreach(var list in layers)foreach(var instance in list)instance.Follow();
        int count=fxTick(Runtime,dt);
        if(count<0){Fail(Native.Error());return;}
        Particles=count;
        foreach(var list in layers){
            for(int i=list.Count-1;i>=0;i--){
                if(list[i].IsAlive())continue;
                list[i].Active=false;list.RemoveAt(i);Instances--;drain=4;
            }
        }
        if(Instances==0&&drain>0)drain--;
        UpdateMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    internal static void BeginFrame()
    {
        DrawCalls=0; DrawMs=0; GpuMs=-1;
    }
    internal static void Render(EffectRenderLayer layer,Matrix? overrideTransform=null)
    {
        if(Runtime==IntPtr.Zero||(externalDevice==null&&(Main.gameMenu||Main.dedServ)))return;
        var list=layers[(int)layer];
        int background=EffectDebug.BackgroundFor(layer);
        if(list.Count==0&&background==0)return;
        long start=Stopwatch.GetTimestamp();
        var matrix=overrideTransform??Main.GameViewMatrix.TransformationMatrix;
        var camera=Main.screenPosition;
        var viewport=device.Viewport;
        int count=0;
        foreach(var instance in list){
            if(!instance.Active)continue;
            var d=instance.Definition;
            if(d.Radius>0&&!instance.Moving){
                var p=Vector2.Transform(instance.Position-camera,matrix);
                float r=d.Radius*instance.Extent*Math.Max(Math.Abs(matrix.M11)+Math.Abs(matrix.M21),Math.Abs(matrix.M12)+Math.Abs(matrix.M22));
                if(p.X < -r||p.X>viewport.Width+r||p.Y < -r||p.Y>viewport.Height+r)continue;
            }
            if(count==visible.Length)Array.Resize(ref visible,2*count);
            visible[count++]=new(){Handle=instance.Handle,Units=d.Units};
        }
        if(count==0&&background==0)return;
        camera-=SimulationOrigin;
        var frame=new Frame{X=camera.X,Y=camera.Y,XX=matrix.M11,XY=matrix.M12,YX=matrix.M21,YY=matrix.M22,
            TX=matrix.M41,TY=matrix.M42,Ratio=Ratio,Background=background,Blend=EffectDebug.Blend,
            Antialias=Ratio==1&&Quality>=EffectQuality.High?1:0,
            ProtectHighlights=externalDevice!=null||ModContent.GetInstance<EffectSettings>().ProtectHighlights?1:0};
        if(fxDraw(Runtime,in frame,visible,count,out Last)==0){Fail(Native.Error());return;}
        DrawCalls+=Last.Calls+2;
        if(Last.Gpu>=0)GpuMs=Math.Max(GpuMs,0)+Last.Gpu;
        DrawMs+=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    internal static void Reset(bool unload)
    {
        if(device!=null){device.Disposing-=DeviceDisposed;device=null;}
        foreach(var list in layers){
            foreach(var i in list)i.Active=false;
            list.Clear();
        }
        Native.Close(unload);
        EffectResources.Reset(unload);
        EffectDebug.Reset();
        optionalTicks.Clear();disabled=false;Instances=Particles=drain=0;Last=default;BeginFrame();
    }
}
