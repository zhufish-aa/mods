using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
internal sealed class Host {
    [STAThread] public static int Main(string[] args) {
        if (!string.Equals(Path.GetFullPath("."),@"D:\Aftertides-Passage-040\Engine",StringComparison.OrdinalIgnoreCase)
          ||!Array.Exists(args,a=>a=="-server")||!Array.Exists(args,a=>a=="-nosteam")
          ||!Array.Exists(args,a=>a==@"D:\Aftertides-Passage-040\Lab"))return 2;
        Environment.SetEnvironmentVariable("FNA_PLATFORM_BACKEND","SDL2");
        var nativeDir=Path.GetFullPath("Libraries/Native/Windows");
        foreach(var file in new[]{"SDL2.dll","FNA3D.dll","FAudio.dll"})NativeLibrary.Load(Path.Combine(nativeDir,file));
        Console.WriteLine("SOUNDING FNA graphics adapter "+GraphicsAdapter.DefaultAdapter.Description);
        var loader=Assembly.LoadFrom(Path.GetFullPath("tModLoader.dll"));
        var method=loader.EntryPoint;
        var result=method.Invoke(null,method.GetParameters().Length==0?null:new object[]{args});
        if(result is System.Threading.Tasks.Task t)t.GetAwaiter().GetResult();
        return result is int n?n:0;
    }
}
