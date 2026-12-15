using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

// Capture the actual saved tiles through the public tML loader. PNG colours are
// not a substitute: a vanilla stone, a stone wall and a styled face can coincide.
public sealed partial class Probe {
    // Diagnostic, fixed camera/lighting. A separate reefwalk tests actual traversal.
    void TrenchPortrait(){
        Check(fieldRequested&&ReefFixtureReady()&&DeepReef.Present,"diagnostic camera on isolated basin");
        T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);
        actor=T.player[0]=new Player{whoAmI=0,active=true,statLife=100};
        foreach(var pair in new[]{("whale",DeepReef.Heart),("roots",DeepReef.Mouth),("sea",DeepReef.Source),("middle",DeepReef.Midpoint)}){
            actor.Bottom=DeepMap.Feet(pair.Item2);
            FieldFrame($"Trench-{T.worldName}-{pair.Item1}",-1,-5,actor.Center,actor);
        }
        // Fixed absolute reference for the island to the left of the whale
        // even when a future layout deliberately relocates the amphitheatre.
        if(T.worldName is "Driftglass31" or "Driftglass37" or "Driftglass41"){
            actor.Center=new Vector2(28040+W/2,8643+H/2);
            FieldFrame($"Trench-{T.worldName}-fixed",-1,-5,actor.Center,actor);
        }
    }
    void TrenchAudit(){
        Check(DeepReef.Present,"expected a generated basin");
        Rectangle box=DeepReef.Extent;
        box.Inflate(48,48);
        box=Rectangle.Intersect(box,new Rectangle(18,18,T.maxTilesX-36,T.maxTilesY-36));
        var foreground=new SortedDictionary<int,string>();var back=new SortedDictionary<int,string>();
        int ore=0,stone=0,dirt=0;
        string path=Path.Combine(Log,$"Trim-{T.worldName}-{DateTime.UtcNow:yyyyMMddHHmmss}.bin.gz");
        using(var stream=File.Open(path,FileMode.CreateNew,FileAccess.Write))
        using(var zip=new GZipStream(stream,CompressionLevel.Fastest))
        using(var bin=new BinaryWriter(zip,Encoding.UTF8)){
            foreach(int v in new[]{box.X,box.Y,box.Width,box.Height,DeepReef.Mouth.X,DeepReef.Mouth.Y,
                DeepReef.Midpoint.X,DeepReef.Midpoint.Y,DeepReef.Source.X,DeepReef.Source.Y,DeepReef.Heart.X,DeepReef.Heart.Y})bin.Write(v);
            for(int y=box.Top;y<box.Bottom;y++)
            for(int x=box.Left;x<box.Right;x++){
                var t=T.tile[x,y];
                int id=t.HasTile?t.TileType:-1,w=t.WallType;
                if(id==TileID.Stone)stone++;if(id==TileID.Dirt)dirt++;
                bool vein=id>=0&&TileID.Sets.Ore[id];if(vein)ore++;
                if(id>=0&&!foreground.ContainsKey(id))foreground.Add(id,TileLoader.GetTile(id)?.FullName??TileID.Search.GetName(id)??id.ToString());
                if(w>=0&&!back.ContainsKey(w))back.Add(w,WallLoader.GetWall(w)?.FullName??WallID.Search.GetName(w)??w.ToString());
                bin.Write((short)id);bin.Write((ushort)w);bin.Write(t.TileFrameX);bin.Write(t.TileFrameY);
                bin.Write((byte)t.LiquidAmount);
                byte bits=(byte)((id>=0&&T.tileSolid[id]?1:0)|(vein?2:0)|(id>=0&&T.tileRope[id]?4:0)|(t.IsHalfBlock?8:0)|
                     (int)t.Slope<<4);
                bin.Write(bits);
            }
        }
        var hdr=foreground.Select(k=>$"T\t{k.Key}\t{k.Value}").Concat(back.Select(k=>$"W\t{k.Key}\t{k.Value}"));
        File.WriteAllLines(path+".tsv",hdr,Encoding.UTF8);
        Write($"TRIM {Path.GetFileName(path)} {box} virgin stone={stone} dirt={dirt} ore={ore} heart={DeepReef.Heart}");
    }
}
