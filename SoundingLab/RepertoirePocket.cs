// Private SoundingLab only. Hook AFTER Frame(), not inside a SpriteBatch or recording.
// This is a renderer state probe, not footage, gameplay evidence or a new encounter.
using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;
public sealed partial class Probe
{
    static readonly bool trainAperture=Environment.GetEnvironmentVariable("AFTERTIDES_CUE_TRAIN")=="1";
    bool sampledAperture;
    void CheckAperture(){
        if(!trainAperture||sampledAperture||!T.dedServ||T.worldName!="DriftglassPace")return;
        NPC owner=null;
        foreach(var n in T.ActiveNPCs)if(n.ModNPC is TideLord tide&&tide.Index==4&&n.life>0){owner=n;break;}
        if(owner==null)return;
        Projectile plate=null;
        foreach(var p in T.ActiveProjectiles)if(p.ModProjectile is WakeTrace&&(int)p.ai[0]==12){plate=p;break;}
        if(plate==null)return;
        var skin=ProgramType("CueSkin");var effect=ProgramType("TideFX");var pocket=ProgramType("CuePocket");
        var particles=ProgramType("CustomParticleSystem");
        int Number(Type t,string key)=>(int)t.GetProperty(key,LocalStatic).GetValue(null);
        int Used()=>Number(skin,"Buffered");
        int Submit()=>Number(skin,"Submitted");
        int Stale()=>Number(skin,"Stale");
        if(Submit()==0)return;
        // A watched frame must have gone through the live weapon path first.
        Check(Used()==0&&Number(effect,"Count")==0,"aperture: native queue was not drained");
        Check(device.GetRenderTargets().Length==0,"aperture: unexpected retained target");
        var viewport=device.Viewport;var scissor=device.ScissorRectangle;
        var blend=device.BlendState;var raster=device.RasterizerState;var depth=device.DepthStencilState;
        var textures=(device.Textures[0],device.Textures[1]);
        var samplers=(device.SamplerStates[0],device.SamplerStates[1]);
        var indices=device.Indices;var input=device.GetVertexBuffers();
        var texture=maps["Armory/Chased"];
        var center=owner.Center-T.screenPosition;
        var total=particles.GetField("top",LocalStatic);
        int alive=Number(particles,"Alive");
        // A captured frame was already drained. Do not advance the world or step a
        // particle; hide just this draw list during the "skin only" branch.
        var heads=(int[])particles.GetField("first",LocalStatic).GetValue(null);
        var prior=(int[])heads.Clone();
        var oldVisual=T.timeForVisualEffects;
        int old=Submit(),rejected=Stale();
        bool Queue()=> (bool)Call(skin,"Fan",plate,texture,center,new Rectangle(1,1,254,254),
            .81f,.10f,new Vector2(127),new Vector2(1.15f));
        using var testTarget=new RenderTarget2D(device,400,400,false,SurfaceFormat.Color,DepthFormat.None);
        var matrix=Matrix.CreateTranslation(200-center.X,200-center.Y,0);
        void Drain(bool front)=>Call(effect,"Drain",device,matrix,front);
        try{
            total.SetValue(null,0);
            Check(Number(particles,"Alive")==0,"aperture: not solo");
            device.SetRenderTarget(testTarget);
            device.Clear(Color.Transparent);
            Check(Queue()&&Used()==1,"aperture: isolated queue");
            Drain(false);Check(Used()==1&&Submit()==old,"aperture: premature back pass");
            Drain(true);Check(Used()==0&&Submit()==old+1,"aperture: solo lost");
            Drain(true);Check(Used()==0&&Submit()==old+1,"aperture: repeated");
            Check(blend==device.BlendState&&depth==device.DepthStencilState&&raster==device.RasterizerState&&
                  textures==(device.Textures[0],device.Textures[1])&&samplers==(device.SamplerStates[0],device.SamplerStates[1])&&
                  indices==device.Indices&&input.SequenceEqual(device.GetVertexBuffers()),"aperture: GPU state leak");
            device.SetRenderTarget(null);
            var pixels=new Color[400*400];testTarget.GetData(pixels);
            int visible=pixels.Count(c=>c.A>4);
            Check(visible>250&&visible<400*400/2,"aperture: missing or unbounded alpha");
            Check(Queue()&&Used()==1,"aperture: second queue");
            T.timeForVisualEffects=oldVisual+1;
            Drain(true);T.timeForVisualEffects=oldVisual;
            Check(Used()==0&&Submit()==old+1&&Stale()==rejected+1,"aperture: missed submission replayed");
            Check(Queue()&&Used()==1,"aperture: cleanup setup");
            Call(pocket,"Reset");
            Check(!(bool)skin.GetProperty("Pending",LocalStatic).GetValue(null)&&Used()==0&&
                  Stale()==rejected+2,"aperture: scene retired late");
            Call(pocket,"Collect");
            Check(Queue()&&Used()==1,"aperture: reset setup");
            Call(skin,"Reset");
            Check(Used()==0&&Submit()==0&&!((bool)skin.GetProperty("Pending",LocalStatic).GetValue(null)),
                "aperture: residual world queue");
            sampledAperture=true;
            Write($"CUE-SKIN CHECK native={old} solo=1 visible={visible} state=restored repeat=0 missed=discard scene=discard reset=clean at={T.GameUpdateCount} song={T.worldName} assembly={typeof(TideLord).Assembly.ManifestModule.ModuleVersionId}");
        }
        finally{
            total.SetValue(null,alive);prior.CopyTo(heads,0);T.timeForVisualEffects=oldVisual;
            Call(skin,"Discard");Call(pocket,"Reset");
            device.SetRenderTarget(null);device.Viewport=viewport;device.ScissorRectangle=scissor;
            device.Indices=indices;device.SetVertexBuffers(input);
            device.Textures[0]=textures.Item1;device.Textures[1]=textures.Item2;
            device.SamplerStates[0]=samplers.Item1;device.SamplerStates[1]=samplers.Item2;
            device.BlendState=blend;device.RasterizerState=raster;device.DepthStencilState=depth;
        }
    }
}
