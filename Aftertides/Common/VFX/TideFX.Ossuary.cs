using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader;

namespace Aftertides;

internal static partial class TideFX
{
    readonly record struct PrismFrame(VertexPositionColorTexture[] AlphaV,short[] AlphaI,VertexPositionColorTexture[] AddV,short[] AddI);

    // CPU-side projection of Effekseer v5 frames (AlphaBlend + Additive dual pass).
    // No GPU resources on the server. The sprite batch stays open until regular TideFX flush.
    static readonly Dictionary<string,PrismFrame[]> glassModels=new();

    static (VertexPositionColorTexture[],short[]) ReadSubMesh(BinaryReader reader,MemoryStream raw)
    {
        var vertices=new VertexPositionColorTexture[reader.ReadInt32()];
        var faces=new short[reader.ReadInt32()];
        for(int j=0;j<vertices.Length;j++){
            var pos=new Vector3(reader.ReadInt16()/8f,reader.ReadInt16()/8f,0);
            var uv=new Vector2(reader.ReadInt16()/4096f,reader.ReadInt16()/4096f);
            vertices[j]=new(pos,new Color{PackedValue=reader.ReadUInt32()},uv);
        }
        if(faces.Length>0)raw.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(faces.AsSpan()));
        return (vertices,faces);
    }

    static void SubmitSubMesh(VertexPositionColorTexture[] mesh,short[] indices,float energy,Vector4 flow,
        Vector2 origin,Vector2 x,Vector2 y,float opacity,ReadOnlySpan<Vector2> offset,float tip)
    {
        if(mesh.Length==0||indices.Length==0||!Ready(mesh.Length,opacity,0,0))return;
        int begin=cursor;
        foreach(ref readonly var v in mesh.AsSpan()){
            var p=origin+x*v.Position.X+y*v.Position.Y;
            if(!offset.IsEmpty&&v.Position.X<tip){
                float u=Math.Min((tip-v.Position.X)/12,offset.Length-1);
                int j=Math.Min((int)u,offset.Length-2);
                p+=Vector2.Lerp(offset[j],offset[j+1],u-j);
            }
            Color color=v.Color;
            color.A=(byte)(color.A*opacity);
            page[cursor++]=new(new Vector3(p,0),color,v.TextureCoordinate);
        }
        entries[top++]=new(default,begin,mesh.Length,default,flow,0,energy,indices);
    }

    internal static void Prism(string name,int frame,Vector2 origin,Vector2 axis,Vector2 scale,float opacity=1,
        ReadOnlySpan<Vector2> offset=default,float tip=0)
    {
        bool shot=name.StartsWith("Shot_",StringComparison.Ordinal);
        if(!glassModels.TryGetValue(name,out var frames)){
            string folder=shot?"Assets/Armory/":"Assets/Ossuary/";
            using var raw=new MemoryStream(ModContent.GetInstance<Aftertides>().GetFileBytes(folder+name+".mesh"));
            using var reader=new BinaryReader(raw);
            int header=reader.ReadInt32();
            bool dual=header==-2;
            int count=dual?reader.ReadInt32():header;
            frames=new PrismFrame[count];
            for(int t=0;t<count;t++){
                var (av,ai)=ReadSubMesh(reader,raw);
                var (bv,bi)=dual?ReadSubMesh(reader,raw):(Array.Empty<VertexPositionColorTexture>(),Array.Empty<short>());
                frames[t]=new(av,ai,bv,bi);
            }
            glassModels.Add(name,frames);
        }
        if((uint)frame>=frames.Length)return;
        ref readonly var f=ref frames[frame];
        var x=axis*scale.X;
        var y=new Vector2(-axis.Y,axis.X)*scale.Y;
        var flow=new Vector4(frame/60f,shot?2:name.StartsWith("SG_",StringComparison.Ordinal)?1:0,0,0);
        SubmitSubMesh(f.AlphaV,f.AlphaI,0,flow,origin,x,y,opacity,offset,tip);
        if(shot){
            if(Glass.Quiet)return;
            opacity*=Glass.Flash;
        }
        SubmitSubMesh(f.AddV,f.AddI,1,flow,origin,x,y,opacity,offset,tip);
    }
}
