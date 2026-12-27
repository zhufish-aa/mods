// tML's projectile and player draw hooks bracket two effect layers. Keep the
// lossless camera plate directly playable, plus just the affected FNA texels
// and the original colours under them. This also preserves additive pixels
// (alpha zero, nonzero RGB), which an alpha-only mask would lose.
using System;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    BinaryWriter planes;
    readonly byte[] colour=new byte[W*H*4];

    void Projectiles()
    {
        foreach(var q in T.ActiveProjectiles) {
            if(q.ModProjectile is not (HarbourShot or StrikeLane or DeckRound))continue;
            Color tint=Color.White;
            q.ModProjectile.PreDraw(ref tint);
        }
    }

    void Stack(bool weather)
    {
        bool any=false;
        foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is HarbourShot or StrikeLane or DeckRound) {any=true;break;}
        if(any)Layer(Projectiles); else planes.Write(0);
        Layer(()=>{
            Avatar(true);
            if(weather) Invoke("Weather",batch,sailor);
        });
    }

    void Layer(Action draw)
    {
        g.SetRenderTarget(target);
        g.Clear(Color.Transparent);
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
        draw();
        batch.End();
        g.SetRenderTarget(null);
        target.GetData(colour);
        var solid=MemoryMarshal.Cast<byte,int>(colour.AsSpan());
        using var data=new MemoryStream(32768);
        using var buffer=new BinaryWriter(data);
        for(int i=0;i<solid.Length;){
            if(solid[i]==0){i++;continue;}
            int start=i;
            do { i++; }while(i<solid.Length && solid[i]!=0);
            int from=start*4,stop=i*4;
            buffer.Write(from);
            buffer.Write(stop-from);
            buffer.Write(colour,from,stop-from);
            buffer.Write(pixels,from,stop-from);
            for(int p=from;p<stop;p+=4){
                int remainder=255-colour[p+3];
                for(int c=0;c<3;c++)pixels[p+c]=(byte)Math.Min(255,colour[p+c]+(pixels[p+c]*remainder+127)/255);
            }
        }
        planes.Write(checked((int)data.Length));
        planes.Write(data.GetBuffer(),0,(int)data.Length);
    }
}
