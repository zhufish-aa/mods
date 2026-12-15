using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace Aftertides;

// Preserve the artist's full-resolution, premultiplied enamel. Only the opacity
// field changes. No perspective, no procedural fan, no replacement silhouette.
// The scope wraps one named fan and the four panels of the Vesper cloth; never convert NPC/body/ordinary game sprites.
internal static class CueSkin
{
    const int W=26,H=22,ClothRows=4;
    static readonly int[] heights=new int[Cap];
    const int V=(W+1)*(H+1),Faces=2*W*H,Cap=24;
    static readonly VertexPositionColorTexture[] vertices=new VertexPositionColorTexture[V*Cap];
    static readonly short[] sequence=Indices();
    static readonly Texture2D[] materials=new Texture2D[Cap];
    static readonly Projectile[] projectiles=new Projectile[Cap];
    static readonly int[] labels=new int[Cap];
    static BasicEffect surface;
    static int used;
    static uint tick;
    internal static int Submitted{get;private set;}
    internal static int Stale{get;private set;}
    internal static int Full{get;private set;}
    internal static int Buffered=>used;
    static short[] Indices(){
        var data=new short[Faces*3];int k=0;
        for(int y=0;y<H;y++)for(int x=0;x<W;x++){
            int a=y*(W+1)+x,b=a+1,c=a+W+1,d=c+1;
            data[k++]=(short)a;data[k++]=(short)b;data[k++]=(short)c;
            data[k++]=(short)c;data[k++]=(short)b;data[k++]=(short)d;
        }
        return data;
    }
    internal static void Discard(){
        if(used==0)return;
        Stale+=used;
        Clear();
    }
    static void Clear(){
        Array.Clear(materials,0,used);Array.Clear(projectiles,0,used);used=0;
    }
    internal static void Reset(){
        Clear();Submitted=Stale=Full=0;
        surface?.Dispose();surface=null;
    }
    static bool SameFrame=>tick==Main.GameUpdateCount&&CuePocket.Current;
    internal static bool Pending{
        get{
            if(used>0&&(!SameFrame||!CuePocket.HasWitness))Discard();
            return used>0;
        }
    }
    internal static bool Fan(Projectile owner,Texture2D atlas,Vector2 center,Rectangle source,float alpha,
        float angle,Vector2 origin,Vector2 scale)
        =>Enamel(owner,atlas,center,source,alpha,angle,origin,scale,H);
    internal static bool Braid(Projectile owner,Texture2D atlas,Vector2 center,Rectangle source,float alpha,
        float angle,Vector2 origin,Vector2 scale)
        =>Enamel(owner,atlas,center,source,alpha,angle,origin,scale,ClothRows);
    static bool Enamel(Projectile owner,Texture2D atlas,Vector2 center,Rectangle source,float alpha,
        float angle,Vector2 origin,Vector2 scale,int rows)
    {
        if(used>0&&!SameFrame)Discard();
        if(owner==null||!owner.active||!CuePocket.Current||atlas==null||atlas.IsDisposed||!(alpha>0))return false;
        if(used>=Cap){Full++;return false;}
        var dx=new Vector2(Cos(angle),Sin(angle));
        var dy=new Vector2(-dx.Y,dx.X);
        dx*=scale.X;dy*=scale.Y;
        var originScreen=center-origin.X*dx-origin.Y*dy;
        var across=dx*(source.Width/(float)W);
        var down=dy*(source.Height/(float)rows);
        int n=used*V;
        float iw=1f/atlas.Width,ih=1f/atlas.Height;
        bool over=false;
        for(int y=0;y<=rows;y++){
            float v=(source.Y+source.Height*(y/(float)rows))*ih;
            var a=originScreen+y*down;
            for(int x=0;x<=W;x++){
                var p=a+x*across;
                float k=CuePocket.Amount(p);
                over|=k>.015f;
                float u=(source.X+source.Width*(x/(float)W))*iw;
                // Preserve just enough of the crossing gold rim to continue reading
                // swing direction. Weak, distant marks do not flatten the texture.
                var gain=alpha*(1-(rows==ClothRows?.84f:.965f)*k);
                vertices[n++]=new(new Vector3(p,0),Color.White*gain,new Vector2(u,v));
            }
        }
        if(!over)return false;
        tick=Main.GameUpdateCount;
        heights[used]=rows;
        materials[used]=atlas;projectiles[used]=owner;labels[used]=owner.identity;used++;
        return true;
    }
    // Called within TideFX.Drain's save/restore region after the game's batch ends.
    internal static void Submit(GraphicsDevice g,Matrix transform){
        if(!Pending)return;
        try{
            if(surface==null||surface.IsDisposed||surface.GraphicsDevice!=g){
                surface?.Dispose();
                surface=new BasicEffect(g){TextureEnabled=true,VertexColorEnabled=true,LightingEnabled=false,
                    FogEnabled=false,View=Matrix.Identity};
            }
            var v=g.Viewport;
            surface.World=transform;surface.Projection=Matrix.CreateOrthographicOffCenter(0,v.Width,v.Height,0,0,1);
            g.BlendState=BlendState.AlphaBlend;g.DepthStencilState=DepthStencilState.None;
            g.RasterizerState=RasterizerState.CullNone;g.SamplerStates[0]=SamplerState.PointClamp;
            for(int i=0;i<used;i++){
                if(!projectiles[i].active||projectiles[i].identity!=labels[i]||materials[i].IsDisposed||
                    materials[i].GraphicsDevice!=g){Stale++;continue;}
                surface.Texture=materials[i];
                surface.CurrentTechnique.Passes[0].Apply();
                int rows=heights[i];
                g.DrawUserIndexedPrimitives(PrimitiveType.TriangleList,vertices,i*V,(rows+1)*(W+1),
                    sequence,0,rows*W*2);
                Submitted++;
            }
        }finally{
            if(surface!=null&&!surface.IsDisposed)surface.Texture=null;
            Clear();
        }
    }
}
