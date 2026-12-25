using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides.Effects;

// Pack-relative virtual paths. Nothing apart from the versioned native DLL is extracted.
internal static class EffectResources
{
    internal sealed record Definition(int Key,string Path,float Units,float Radius,bool Secondary);
    internal static readonly Dictionary<string,Definition> Catalog=new(StringComparer.OrdinalIgnoreCase);
    static readonly Dictionary<string,ZipArchive> packs=new(StringComparer.Ordinal);
    static readonly HashSet<int> loaded=new();
    static readonly HashSet<int> failed=new();
    static Exception readError;

    internal static void Mount(Mod owner,string asset,string name,float units,float radius)
    {
        if(!EffectManager.CanRun)return;
        if(!float.IsFinite(units)||units<=0||name.Contains('/')||name.Contains('\\')||name.Length==0)
            throw new ArgumentException("Invalid pack name or pixels per unit");
        var pack=new ZipArchive(new MemoryStream(owner.GetFileBytes(asset),false),ZipArchiveMode.Read);
        packs.Add(name,pack);
        foreach(var entry in pack.Entries){
            if(!entry.FullName.EndsWith(".efkefc",StringComparison.OrdinalIgnoreCase))continue;
            string path=name+"/"+entry.FullName;
            Catalog.Add(path[..^7],new(Catalog.Count,path,units,radius,false));
        }
    }
    internal static void Configure(string name,float radius,bool secondary)
    {
        if(EffectManager.CanRun)Catalog[name]=Catalog[name] with {Radius=radius,Secondary=secondary};
    }
    internal static bool Load(Definition d)
    {
        if(loaded.Contains(d.Key))return true;
        if(failed.Contains(d.Key))return false;
        readError=null;
        if(Native.fxLoad(Native.Runtime,d.Key,d.Path)==0){
            failed.Add(d.Key);
            throw new InvalidDataException(d.Path,readError??Native.Error());
        }
        loaded.Add(d.Key);
        return true;
    }
    // Synchronous SDK file callback. C++ FileReader owns and frees the returned block.
    internal static IntPtr Read(string path,out int length)
    {
        length=0;
        IntPtr ptr=IntPtr.Zero;
        try{
            var parts=new List<string>();
            foreach(string part in path.Replace('\\','/').Split('/')){
                if(part==""||part==".")continue;
                if(part==".."){
                    if(parts.Count<=1)throw new InvalidDataException(path);
                    parts.RemoveAt(parts.Count-1);
                }else parts.Add(part);
            }
            var entry=packs[parts[0]].GetEntry(string.Join("/",parts.GetRange(1,parts.Count-1)));
            if(entry==null)return IntPtr.Zero; // Optional .efkmatd is tried before .efkmat.
            length=checked((int)entry.Length);
            using var input=entry.Open();
            ptr=Marshal.AllocCoTaskMem(length);
            var buffer=new byte[Math.Min(65536,length)];
            for(int i=0;i<length;){
                int count=Math.Min(buffer.Length,length-i);
                input.ReadExactly(buffer,0,count);
                Marshal.Copy(buffer,0,ptr+i,count);
                i+=count;
            }
            return ptr;
        }catch(Exception e){
            readError=e;
            Marshal.FreeCoTaskMem(ptr);
            length=0;
            return IntPtr.Zero;
        }
    }
    internal static void Reset(bool unload)
    {
        loaded.Clear();failed.Clear();readError=null;
        if(!unload)return;
        foreach(var pack in packs.Values)pack.Dispose();
        packs.Clear();Catalog.Clear();
    }
}
