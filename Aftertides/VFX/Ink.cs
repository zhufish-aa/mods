using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameContent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using static System.MathF;
namespace Aftertides;

// Premultiplied zero-alpha colours give additive fringes without breaking tML's SpriteBatch.
internal static class Ink
{
    public static Color Add(Color c,float opacity) => new Color(c.R,c.G,c.B,(byte)0)*Math.Clamp(opacity,0f,1f);
    static readonly Dictionary<string,Texture2D> cache=new(StringComparer.Ordinal);
    public static Texture2D Art(string name)
    {
        if(cache.TryGetValue(name,out Texture2D map)&&!map.IsDisposed)return map;
        map=ModContent.Request<Texture2D>("Aftertides/Assets/"+name,AssetRequestMode.ImmediateLoad).Value;
        return cache[name]=map;
    }
    public static void Clear()=>cache.Clear();
    public static void Haze(SpriteBatch b,Vector2 p,Color c,float amount,float radius)
    {
        if(amount<.003f||radius<.01f)return;
        var map=Art("FX/Halo");
        b.Draw(map,p,null,Add(c,amount),0,map.Size()*.5f,radius*2f/map.Width,SpriteEffects.None,0);
    }
    public static void Line(SpriteBatch b,Vector2 p,Vector2 q,float width,Color c)
    {
        var d=q-p;if(d.LengthSquared()<.001f||width<=0)return;
        b.Draw(Art("FX/Pixel"),p,new Rectangle(0,0,1,1),c,d.ToRotation(),new Vector2(0,.5f),new Vector2(d.Length(),width),SpriteEffects.None,0);
    }
    public static void Cross(SpriteBatch b,Vector2 p,Color c,float r,float a,float t)
    {
        var map=Art("FX/Glint");
        b.Draw(map,p,null,Add(c,a),t,map.Size()*.5f,r*2/map.Width,SpriteEffects.None,0);
    }
    public static void Seal(SpriteBatch b,Vector2 p,float r,Color c,float a,float spin,int n)
    {
        if(a<=.005f)return;
        var seal=Art("FX/Compas");
        b.Draw(seal,p,null,Add(c,a),spin,seal.Size()*.5f,r*2f/seal.Width,SpriteEffects.None,0);
        for(int j=0;j<n;j++){
            var angle=spin+j*MathHelper.TwoPi/n;
            var dir=angle.ToRotationVector2();
            Line(b,p+dir*r*.86f,p+dir*r*1.04f,1.6f,Add(c,a));
            if(j%3==0)Cross(b,p+dir*r*.955f,c,Math.Clamp(.11f*r,5,25),a*1.14f,spin);
        }
    }
    public static void Burst(Vector2 pos,Color c,int n,float speed)
    {
        if(Main.dedServ)return;
        for(int i=0;i<n;i++) {
            Vector2 v=(i*MathHelper.TwoPi/n+Main.rand.NextFloat(-.12f,.12f)).ToRotationVector2()*(speed*Main.rand.NextFloat(.4f,1.18f));
            Dust d=Dust.NewDustPerfect(pos,DustID.RainbowMk2,v,20,c,Main.rand.NextFloat(.85f,1.55f));
            d.noGravity=true;d.fadeIn=Main.rand.NextFloat(.5f,1.2f);
        }
    }
    public static void Tail(SpriteBatch b,Projectile proj,Color c,float width,float opacity)
    {
        var prev=proj.Center-Main.screenPosition;
        int length=Glass.Quiet?Math.Min(4,proj.oldPos.Length):proj.oldPos.Length;
        for(int i=0;i<length;i++){
            if(proj.oldPos[i]==Vector2.Zero)break;
            var pt=proj.oldPos[i]+proj.Size*.5f-Main.screenPosition;
            float k=1f-i/(float)length;
            if((prev-pt).LengthSquared()>(54*54))break;
            if(proj.hostile&&k>.35f)Line(b,prev,pt,width*k+2.4f,new Color(7,16,36)*(.41f*k*opacity));
            Line(b,prev,pt,width*k,Add(c,k*.58f*opacity));
            if(k>.5f)Line(b,prev,pt,2*k,Add(Color.White,k*.45f*opacity));
            prev=pt;
        }
    }
    public static void Missile(SpriteBatch batch,Vector2 p,int index,float angle,float scale,Color c,float alpha=1)
    {
        Texture2D tex=Art("FX/Runes");
        var src=new Rectangle(index%5*40,index/5*40,40,40);
        Haze(batch,p,c,.44f*alpha,24*scale);
        batch.Draw(tex,p,src,Color.White*alpha,angle,new Vector2(20),scale,SpriteEffects.None,0);
    }
}
