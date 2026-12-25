using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides.Effects;

internal static class Native
{
    const string Library="AftertidesFX";
    internal static IntPtr Runtime {get; private set;}
    static IntPtr library;
    static readonly ReadFile read=EffectResources.Read;
    static readonly FieldInfo deviceField=typeof(GraphicsDevice).GetField("GLDevice",
        BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl,CharSet=CharSet.Unicode)]
    delegate IntPtr ReadFile([MarshalAs(UnmanagedType.LPWStr)]string path,out int length);
    [StructLayout(LayoutKind.Sequential)]
    internal struct Frame
    {
        internal float X,Y,XX,XY,YX,YY,TX,TY,Ratio;
        internal int Background,Blend,Antialias,ProtectHighlights;
    }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Item { internal int Handle; internal float Units; }
    [StructLayout(LayoutKind.Sequential)]
    internal struct Stats { internal int Width,Height,Calls; internal float Gpu; }

    internal static void Open(Mod mod,bool linear,bool editor,GraphicsDevice overrideDevice=null)
    {
        if(!OperatingSystem.IsWindows()||RuntimeInformation.ProcessArchitecture!=Architecture.X64)
            throw new PlatformNotSupportedException("Effekseer requires Windows x64 with FNA3D D3D11.");
        if(library==IntPtr.Zero){
            byte[] data=mod.GetFileBytes("Assets/Effekseer/AftertidesFX.win64");
            string dir=Path.Combine(Main.SavePath,"Mods","Cache","AftertidesFX");
            Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,Convert.ToHexString(SHA256.HashData(data))+".dll");
            if(!File.Exists(path)){
                string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
                File.WriteAllBytes(temp,data);
                File.Move(temp,path,true);
            }
            using var file=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);
            if(!SHA256.HashData(file).AsSpan().SequenceEqual(SHA256.HashData(data)))
                throw new InvalidDataException("Native bridge checksum mismatch.");
            library=NativeLibrary.Load(path);
            NativeLibrary.SetDllImportResolver(typeof(Native).Assembly,
                (name,_,_)=>name==Library?library:IntPtr.Zero);
        }
        var device=overrideDevice??Main.instance.GraphicsDevice;
        if(deviceField?.GetValue(device) is not IntPtr ptr||ptr==IntPtr.Zero)
            throw new NotSupportedException("Unsupported FNA GraphicsDevice layout");
        Runtime=fxCreate(ptr,read,linear?1:0,editor?1:0);
        if(Runtime==IntPtr.Zero)throw Error();
        mod.Logger.Info($"Effekseer 1.80.8 / FNA {typeof(GraphicsDevice).Assembly.GetName().Version} / live D3D11 / {device.Adapter.Description}, linear={linear}, editor={editor}");
    }
    internal static void Close(bool unload)
    {
        if(Runtime!=IntPtr.Zero){fxDestroy(Runtime);Runtime=IntPtr.Zero;}
        if(unload&&library!=IntPtr.Zero){NativeLibrary.Free(library);library=IntPtr.Zero;}
    }
    internal static Exception Error()=>new InvalidOperationException(Marshal.PtrToStringUTF8(fxError()));
    [DllImport(Library)] static extern IntPtr fxError();
    [DllImport(Library)] static extern IntPtr fxCreate(IntPtr device,ReadFile read,int linear,int editor);
    [DllImport(Library)] static extern void fxDestroy(IntPtr runtime);
    [DllImport(Library,CharSet=CharSet.Unicode,ExactSpelling=true)] internal static extern int fxLoad(IntPtr r,int key,string path);
    [DllImport(Library)] internal static extern int fxPlay(IntPtr r,int key,int seed,int start);
    [DllImport(Library)] internal static extern int fxTick(IntPtr r,float frames);
    [DllImport(Library)] internal static extern int fxDraw(IntPtr r,in Frame frame,[In] Item[] items,int count,out Stats stats);
    [DllImport(Library)] internal static extern int fxAlive(IntPtr r,int h);
    [DllImport(Library)] internal static extern void fxStop(IntPtr r,int h,int root);
    [DllImport(Library)] internal static extern void fxSeed(IntPtr r,int h,int seed);
    [DllImport(Library)] internal static extern void fxSpeed(IntPtr r,int h,float speed);
    [DllImport(Library)] internal static extern void fxColor(IntPtr r,int h,uint rgba);
    [DllImport(Library)] internal static extern void fxMove(IntPtr r,int h,float x,float y);
    [DllImport(Library)] internal static extern void fxRotate(IntPtr r,int h,float angle);
    [DllImport(Library)] internal static extern void fxScale(IntPtr r,int h,float x,float y,float z);
}
