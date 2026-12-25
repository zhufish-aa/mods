using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.ModLoader;
namespace Aftertides;

// No spritebatch state belongs to this module. Input streams are flushed only in
// the two rendering gaps that tML gives back to us; no foreign Begin/End pairing.
internal static class VFXShaders
{
    static Effect sheen;
    static EffectParameter clip,water,pigment,nacre;
    static readonly string[] names=Array.ConvertAll(Enum.GetNames<Sigil>(),n=>"VFX/"+n);
    static readonly Texture2D[] textures=new Texture2D[names.Length];
    static Texture2D weave;
    static int previous;
    internal static Texture2D Mask(Sigil kind){
        int i=(int)kind;
        if(textures[i]==null||textures[i].IsDisposed)textures[i]=Ink.Art(names[i]);
        return textures[i];
    }
    internal static void Prepare(GraphicsDevice g,Matrix transform){
        if(sheen==null||sheen.IsDisposed||sheen.GraphicsDevice!=g){
            Dispose();
            byte[] bytes=ModContent.GetInstance<Aftertides>().GetFileBytes("Common/VFX/VFXShaders.fxb");
            sheen=new Effect(g,bytes);
            clip=sheen.Parameters["ToClip"];water=sheen.Parameters["Waterline"];
            pigment=sheen.Parameters["Pigment"];nacre=sheen.Parameters["Nacre"];
            weave=Ink.Art("VFX/SeamlessNoise");
        }
        var v=g.Viewport;
        clip.SetValue(transform*Matrix.CreateOrthographicOffCenter(0,v.Width,v.Height,0,0,1));
        g.DepthStencilState=DepthStencilState.None;g.RasterizerState=RasterizerState.CullNone;
        g.SamplerStates[0]=SamplerState.LinearWrap;g.SamplerStates[1]=SamplerState.LinearWrap;
        g.Textures[1]=weave;previous=-1;
    }
    internal static void Prism(GraphicsDevice g,Vector4 time){
        g.Textures[0]=Ink.Art("Ossuary/Glaze");
        g.Textures[1]=Ink.Art("Ossuary/Bias");
        g.Textures[2]=Ink.Art(time.Y switch {4=>"Armory/VesperLoomAtlas",3=>"Armory/ColdVotiveAtlas",2=>"Armory/ShotBrush",1=>"SandGlass/SecondLight",_=>"Ossuary/Carving"});
        g.SamplerStates[2]=SamplerState.LinearClamp;
        previous=-1;
        water.SetValue(time);
        sheen.CurrentTechnique.Passes[4].Apply();
    }
    internal static void Apply(GraphicsDevice g,int layer,Sigil sigil,Spectrum s,Vector4 scroll,float ink,float light)
    {
        int index=(int)sigil;
        if(previous<0)g.Textures[1]=weave;
        if(previous!=index)g.Textures[0]=Mask(sigil);
        previous=index;
        water.SetValue(scroll);
        pigment.SetValue(new Vector4(s.Edge.ToVector3(),ink));
        nacre.SetValue(new Vector4(s.Core.ToVector3(),light));
        sheen.CurrentTechnique.Passes[layer+(scroll.W<0?2:0)].Apply();
    }
    internal static void Dispose(){
        sheen?.Dispose();sheen=null;clip=water=pigment=nacre=null;
        Array.Clear(textures);weave=null;previous=-1;
    }
}
