// The studio reads source art. Verify the corresponding production files
// from the actual .tmod as well, without initializing a client renderer.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Terraria.ModLoader;
using Aftertides;

namespace HarbourCheck;
public sealed partial class Studio
{
    static void DeliveryContent()
    {
        string assets=Environment.GetEnvironmentVariable("HARBOUR_ART");
        var game=ModLoader.GetMod("Aftertides");
        Check(game.Code.GetType("Aftertides.ParticleTrace")==null,"trace-only mod in production check");
        var manifest=game.GetFileNames().ToHashSet(StringComparer.Ordinal);
        int count=0;
        foreach(string file in Directory.EnumerateFiles(Path.Combine(assets,"Harbour"),"*.png")) {
            string key="Assets/Harbour/"+Path.GetFileNameWithoutExtension(file);
            Check(manifest.Contains(key+".rawimg") || manifest.Contains(key+".png"),"missing packaged art "+key);
            count++;
        }
        int sounds=0;
        foreach(string file in Directory.EnumerateFiles(Path.Combine(assets,"../Sounds/Harbour"),"*.wav")) {
            string key="Sounds/Harbour/"+Path.GetFileName(file);
            Check(manifest.Contains(key),"missing sound "+key);
            ++sounds;
        }
        byte[] data=game.GetFileBytes("Assets/Effekseer/Harbour.efkpack");
        Check(File.ReadAllBytes(Path.Combine(assets,"Effekseer/Harbour.efkpack")).SequenceEqual(data),"mismatched Effekseer pack");
        using var pack=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read);
        var projects=pack.Entries.Where(e=>e.Name.EndsWith(".efkefc",StringComparison.Ordinal)).ToArray();
        foreach(var entry in projects) {
            using var input=entry.Open();
            var header=new byte[4];
            input.ReadExactly(header);
            Check(System.Text.Encoding.ASCII.GetString(header)=="EFKE","unreadable project "+entry.FullName);
        }
        Check(count>=112 && sounds>=40 && projects.Length>=53,"truncated asset manifest");
        Log($"Shipped assets: {count} textures, {sounds} sounds, {projects.Length} editable projects. Pack byte-identical.");
    }
}
