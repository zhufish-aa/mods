using System;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides.Effects;

[Autoload(Side=ModSide.Client)]
public sealed class EffectDebug : ModCommand
{
    public override CommandType Type=>CommandType.Chat;
    public override string Command=>"efx";
    public override string Description=>"Effekseer 实时预览和诊断";
    public override string Usage=>"/efx list | play <包/名称> [种子] [层级] | stop | loop | pause | step | speed 0..4 | scale 0.01..20 | ratio 0.75/1/1.5/2 | quality Low/Medium/High/Ultra | bg world/black/gray/white/transparent | blend original/opaque/alpha/add/sub/mul | hud | reset";
    internal static int Background,Blend=-1;
    internal static float? Ratio;
    internal static EffectQuality? Quality;
    static EffectInstance preview;
    static bool loop,paused,step,hud;
    static float speed=1,scale=1;
    static string name;
    static int seed;
    static Vector2 position;
    static EffectRenderLayer layer=EffectRenderLayer.ForegroundEffects;
    internal static int BackgroundFor(EffectRenderLayer target)=>layer==target?Background:0;
    internal static float Delta()
    {
        if(step){step=false;return 1;}
        return paused?0:speed;
    }
    internal static void Reset()
    {
        preview?.Stop();preview=null;
        loop=paused=step=hud=false;speed=scale=1;
        layer=EffectRenderLayer.ForegroundEffects;Background=0;Blend=-1;Ratio=null;Quality=null;name=null;
    }
    static void Start()
    {
        preview?.Stop();
        preview=EffectManager.Play(name,position,layer,0,seed).SetScale(scale);
        if(!preview.IsAlive())loop=false;
        else if(paused)step=true;
    }
    internal static void LoopIfDone()
    {
        if(loop&&name!=null&&!paused&&preview?.IsAlive()!=true)Start();
    }
    internal static void Hud(SpriteBatch sb)
    {
        if(!hud)return;
        var size=EffectManager.Target;
        string gpu=EffectManager.GpuMs<0?"--":EffectManager.GpuMs.ToString("F2");
        string backend=Native.Runtime==IntPtr.Zero?"Idle":"D3D11";
        string text=$"Effekseer 1.80.8   {backend}   {size.X} x {size.Y}   {EffectManager.Ratio}x   {(paused?0:speed)}x time\n"+
            $"{EffectManager.Instances} effects   {EffectManager.Particles} particles   {EffectManager.DrawCalls} draws\n"+
            $"CPU update {EffectManager.UpdateMs:F2} / draw {EffectManager.DrawMs:F2} ms   GPU ~{gpu} ms";
        Utils.DrawBorderString(sb,text,new Vector2(20,150),Color.White);
    }
    public override void Action(CommandCaller caller,string input,string[] args)
    {
        string Arg(int n)=>args.Length>n?args[n]:throw new UsageException(Usage);
        int Index(params string[] choices){
            int i=Array.IndexOf(choices,Arg(1).ToLowerInvariant());
            return i>=0?i:throw new UsageException(Usage);
        }
        T Value<T>(int i) where T:struct,Enum=>Enum.TryParse<T>(Arg(i),true,out var v)&&Enum.IsDefined(v)?v:throw new UsageException(Usage);
        float Number(float min,float max)=>float.TryParse(Arg(1),NumberStyles.Float,CultureInfo.InvariantCulture,out var v)&&v>=min&&v<=max?v:throw new UsageException(Usage);
        switch(Arg(0).ToLowerInvariant()){
            case "list":caller.Reply(string.Join(", ",EffectManager.Registered));return;
            case "play":
                if(!EffectResources.Catalog.ContainsKey(Arg(1)))throw new UsageException("请用 /efx list 查看已注册工程");
                if(!int.TryParse(args.Length>2?args[2]:"13217",out seed))throw new UsageException(Usage);
                layer=args.Length>3?Value<EffectRenderLayer>(3):EffectRenderLayer.ForegroundEffects;
                name=args[1];position=Main.MouseWorld;hud=true;Start();
                if(!preview.IsAlive())caller.Reply("无法播放，请查看客户端日志。",Color.OrangeRed);
                break;
            case "stop":loop=false;preview?.Stop();name=null;Background=0;break;
            case "loop":loop=!loop;caller.Reply($"loop = {loop}");break;
            case "pause":paused=!paused;if(!paused&&speed==0)speed=1;break;
            case "step":paused=step=true;break;
            case "speed":speed=Number(0,4);paused=speed==0;step=false;break;
            case "scale":scale=Number(.01f,20);preview?.SetScale(scale);break;
            case "ratio":Ratio=new[]{.75f,1f,1.5f,2f}[Index("0.75","1","1.5","2")];break;
            case "quality":Quality=Value<EffectQuality>(1);Ratio=null;break;
            case "bg":Background=Index("world","black","gray","white","transparent");break;
            case "blend":Blend=Index("original","opaque","alpha","add","sub","mul")-1;break;
            case "hud":hud=!hud;break;
            case "reset":Reset();break;
            default:throw new UsageException(Usage);
        }
    }
}
