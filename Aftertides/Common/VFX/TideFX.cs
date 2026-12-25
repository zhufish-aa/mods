using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

internal readonly record struct Spectrum(Color Edge,Color Body,Color Core);
internal enum Sigil { SoftGlow, SharpSpark, NoiseRibbon, TornRing, SlashArc, ImpactStar, SmokePuff, RuneCircle, Shard, Foam, Petal, Feather, Fissure, Crest, TimeEye, Ghostlight, TideFish, Hoarfrost, Conch, Meridian, Calyx, Oracle, Regalia, Mantle, Gavel, Veil, Belfry, Viaduct, Solfish, Lunafish, Quillon, Fuller, Billow, Aegis, Ruffle, Hibiscus, Tourmaline, Farol, Pommel, Mangrove, Glasswing, Cantor, Rank, Bellmouth, Lattice, Sepal, ChoirBell, ChoirRoof, ChoirHeart, ChoirKeel, Leaper, Spindrift, Pleura, Elver, Wick, Scythe, Crazing, Furnace, ChoirBeacon, ChoirGear, ChoirJack, ChoirKiln, ChoirKite, ChoirLens, ChoirLotus, ChoirMoth, ChoirPipe, ChoirPod, ChoirPrint, ChoirQuill, ChoirReed, ChoirShrine, ChoirSun, ChoirTern, ChoirTwin, Limb, Boreal, Remontoire, Pennon, IrisGate, Thurible, HibiscusTrain, Diorama, TempestMaw, SunTalon, HailJewel, Vanefire, WhaleKnot, WhaleGape, WhaleShed, WhaleFluke, Shuttle, Plume, Lintel, Moire, Chanter, Cresset, Leeward, Kintsugi, WhaleCalf, WhalePaddle, WhaleSleeve, WhaleSpout, Crestveil, Rackstay, Graftseal, Umbrastake, Portico, Tine, Skipper, Plumule, Heirloom, Breakwater, Stamen, MauveIris, VotiveLantern, Clepsydra, Whistle, RuchedTrain, Moonbud, SextantSail, PrismCage, EclipseTails, Firmament, Minute, Swing, Trefoil, Horologium, Hour0, Hour1, Hour2, Hour3, Hour4, Hour5, Hour6, Hour7, Hour8, Hour9, Hour10, Hour11, DoubleReed, CourtClasp, Updrop, DumbKey, LaceCard, Binate, Limbus, Lacuna, Pontil, Silkfin, Panache, Floriated, Clerestory, Trunnion, Watchfire, Voyager, Navette, Oblation, Spindle, Vane, Chronolith, Interval, Noctant, CompassVane, ObeliskRib, Aphelion, BellTide, Effigy, Gyrfalcon, FanShard, CalderaVault, SunDog, FuneralBarge, Horary, CoronaComb, GreatDiapason, WaterOpal, Heliofern, RoseFinial, StarSepal, CausticLotus, LotusTendril, RoseWindowHalo, CoralLaceRibbon, CoralSpire, CourtChandelier, GrandFanArc, VelvetSlashBlade, UE5_FlowNoise, UE5_BeamRibbon, UE5_SlashArc, UE5_AstrolabeCircle, UE5_ShockwaveRing, UE5_VortexSwirl, UE5_AnamorphicFlare, UE5_SpatialRift, UE5_VolumetricSmoke, UE5_TidalSpear }

// Per-layer screen-space queue. No immediate calls made during any NPC/projectile PreDraw.
// The particle queues are in world space and run once, in the front layer.
internal static partial class TideFX
{
    readonly record struct Draw(Sigil shape,int head,int count,Spectrum hue,Vector4 flow,float ink,float energy,short[] faces=null,int indexCount=0);
    const int Capacity=3072;
    static readonly VertexPositionColorTexture[] page=new VertexPositionColorTexture[65536];
    static readonly Draw[] entries=new Draw[Capacity];
    static int top,cursor;
    static uint tick;
    internal static int Count=>top;
    internal static int Overflow{get;private set;}
    internal static bool InRange(Vector2 center,float radius){
        float w=Max(1280,Main.screenWidth),h=Max(720,Main.screenHeight);
        return center.X>=-radius-w*.32f&&center.X<=radius+1.32f*w&&center.Y>=-radius-h*.32f&&center.Y<=radius+1.32f*h;
    }
    static bool Ready(int needed,float alpha,float scroll,float dissolve)
    {
        if(!float.IsFinite(alpha+scroll+dissolve)||dissolve>=1||alpha<.004f)return false;
        if(tick!=Main.GameUpdateCount){top=cursor=0;tick=Main.GameUpdateCount;}
        if(cursor+needed<=page.Length&&top<Capacity)return true;
        Overflow++;return false;
    }
    internal static void Trail(ReadOnlySpan<Vector2> path,float width,Spectrum color,float alpha,float scroll=0,float dissolve=0,bool beam=false,Vector2? refuge=null,float radius=0)
        =>Ribbon(path,width,color,alpha,scroll,dissolve,Sigil.NoiseRibbon,beam,.88f,1.05f,refuge,radius);
    internal static void Ribbon(ReadOnlySpan<Vector2> path,float width,Spectrum color,float alpha,float scroll=0,float dissolve=0,Sigil shape=Sigil.UE5_BeamRibbon,bool beam=true,float ink=.95f,float energy=1.30f,Vector2? refuge=null,float radius=0,bool sharpEnds=false)
    {
        if(path.Length<2||width<.35f||!float.IsFinite(width)||!Ready(PrimitiveTrail.MaxVertices,alpha,scroll,dissolve))return;
        int n=PrimitiveTrail.Write(path,Min(width,1200),color,VFXEasing.Unit(alpha),scroll,beam,page.AsSpan(cursor),refuge,radius,sharpEnds);
        if(n<4)return;
        entries[top++]=new(shape,cursor,n,color,new Vector4(scroll,Max(0,dissolve),0,1),ink,energy);
        cursor+=n;
    }
    internal static void Stamp(Sigil shape,Vector2 center,Vector2 size,float angle,Spectrum color,float alpha,float scroll=0,float dissolve=0,bool polar=false,bool flipX=false)
    {
        float dim=shape switch{Sigil.SoftGlow=>.32f,Sigil.SharpSpark or Sigil.UE5_AnamorphicFlare=>.7f,Sigil.SmokePuff or Sigil.UE5_VolumetricSmoke=>1f,_=>.93f};
        float power=shape switch{Sigil.SoftGlow=>.73f,Sigil.SmokePuff=>0,Sigil.ImpactStar or Sigil.UE5_AnamorphicFlare=>1.32f,_=>1f};
        StampEx(shape,center,size,angle,color,alpha,scroll,dissolve,polar,flipX,dim,power);
    }
    internal static void StampEx(Sigil shape,Vector2 center,Vector2 size,float angle,Spectrum color,float alpha,float scroll,float dissolve,bool polar,bool flipX,float ink,float energy)
    {
        if(!PrimitiveTrail.Finite(center)||!PrimitiveTrail.Finite(size)||!float.IsFinite(angle)||size.X<.16f||size.Y<.16f||
           !InRange(center,Max(size.X,size.Y))||!Ready(4,alpha,scroll,dissolve))return;
        float x=Cos(angle),y=Sin(angle);
        Vector2 r=new Vector2(x,y)*(.763f*size.X),d=new Vector2(-y,x)*(.763f*size.Y);
        Color c=color.Body;c.A=(byte)(255*VFXEasing.Unit(alpha));
        int k=cursor;
        page[k]=new(new Vector3(center-r-d,0),c,flipX?Vector2.UnitX:Vector2.Zero);
        page[k+1]=new(new Vector3(center+r-d,0),c,flipX?Vector2.Zero:Vector2.UnitX);
        page[k+2]=new(new Vector3(center-r+d,0),c,flipX?Vector2.One:Vector2.UnitY);
        page[k+3]=new(new Vector3(center+r+d,0),c,flipX?Vector2.UnitY:Vector2.One);
        entries[top++]=new(shape,cursor,4,color,new Vector4(scroll,Max(0,dissolve),polar?1:0,0),ink,energy);cursor+=4;
    }
    internal static void Flash(Vector2 center,float diameter,Spectrum color,int age,float alpha=1)
    {
        if((uint)age>=4)return;
        float t=age*.25f;
        float bloom=diameter*(.81f+.39f*VFXEasing.EaseOutBack(t));
        float gain=Glass.Flash*alpha*(1-VFXEasing.EaseInCubic(t));
        Stamp(Sigil.ImpactStar,center,new Vector2(bloom,bloom*.71f),-.17f+.12f*t,color,gain,t,t*t*.48f);
        Stamp(Sigil.SharpSpark,center,new Vector2(bloom*1.2f,bloom*.13f),.018f-.20f*t,color,.8f*gain,t,t*.52f);
    }
    internal static void Spray(int key,Vector2 at,Vector2 drift,Sigil shape,Spectrum color,int count,float speed,int life,float size,float gravity=0)
    {
        if(!PrimitiveTrail.Finite(at)||!PrimitiveTrail.Finite(drift)||!float.IsFinite(speed+size+gravity)||!InRange(at,320)||size<=0)return;
        CustomParticleSystem.Emit(key,at,drift,shape,color,count,speed,life,size,gravity);
    }
    internal static void Flush(GraphicsDevice device,Matrix transform){
        GaleSmith.Submit(Main.screenPosition);
        WakeImpacts.Submit(Main.screenPosition);
        SubmitColdVotiveAftermath(Main.screenPosition);
        SubmitVesperLoomAftermath(Main.screenPosition);
        Drain(device,transform,true);
    }
    internal static void Drain(GraphicsDevice g,Matrix transform,bool particles)
    {
        if(tick!=Main.GameUpdateCount){top=cursor=0;}
        if(particles)CustomParticleSystem.Index();
        bool skin=particles&&CueSkin.Pending;
        if(top==0&&(!particles||CustomParticleSystem.Alive==0)&&!skin)return;
        var oldBlend=g.BlendState;var oldDepth=g.DepthStencilState;var oldRaster=g.RasterizerState;
        var a=g.Textures[0];var b=g.Textures[1];var ia=g.SamplerStates[0];var ib=g.SamplerStates[1];
        var bone=g.Textures[2];var ic=g.SamplerStates[2];
        var index=g.Indices;var input=g.GetVertexBuffers();
        try {
            if(skin)CueSkin.Submit(g,transform);
            if(top==0&&(!particles||CustomParticleSystem.Alive==0))return;
            VFXShaders.Prepare(g,transform);
            for(int pass=0;pass<2;pass++){
                g.BlendState=pass==0?BlendState.AlphaBlend:BlendState.Additive;
                if(pass==0&&particles)CustomParticleSystem.Flush(g,pass);
                for(int i=0;i<top;i++){
                    ref readonly var d=ref entries[i];
                    if(pass==1&&d.energy<=0)continue;
                    if(d.faces!=null){
                        if((pass==0&&d.energy>0)||(pass==1&&d.energy<=0))continue;
                        VFXShaders.Prism(g,d.flow);
                        int prims=(d.indexCount>0?d.indexCount:d.faces.Length)/3;
                        if(prims>0)g.DrawUserIndexedPrimitives(PrimitiveType.TriangleList,page,d.head,d.count,d.faces,0,prims);
                        continue;
                    }
                    VFXShaders.Apply(g,pass,d.shape,d.hue,d.flow,d.ink,d.energy);
                    g.DrawUserPrimitives(PrimitiveType.TriangleStrip,page,d.head,d.count-2);
                }
                if(pass==1&&particles)CustomParticleSystem.Flush(g,pass);
            }
        }
        finally{
            if(particles)CueSkin.Discard();
            top=cursor=0;
            g.Textures[2]=bone;g.SamplerStates[2]=ic;
            g.Indices=index;g.SetVertexBuffers(input);
            g.Textures[0]=a;g.Textures[1]=b;g.SamplerStates[0]=ia;g.SamplerStates[1]=ib;
            g.RasterizerState=oldRaster;g.DepthStencilState=oldDepth;g.BlendState=oldBlend;
        }
    }
    internal static void Reset(){CuePocket.Reset();CueSkin.Reset();top=cursor=Overflow=0;CustomParticleSystem.Reset();WakeImpacts.Reset();ResetColdVotiveAftermath();ResetVesperLoomAftermath();}
}

// DrawProjectiles owns its own batch on the supported tML release. Its normal return
// is the empty interval before the player sprites, including players who overlap a burst.
public sealed class TidalRenderer : ModSystem
{
    public override void Load(){if(!Main.dedServ)On_Main.DrawProjectiles+=DrawFront;}
    public override void PostDrawTiles(){
        if(!Main.dedServ)Back(Main.spriteBatch.GraphicsDevice,Main.Transform,Main.screenPosition);
    }
    internal static void Back(GraphicsDevice device,Matrix transform,Vector2 camera){
        CueSkin.Discard();CuePocket.Reset();
        foreach(var npc in Main.ActiveNPCs)if(npc.ModNPC is TideLord lord){lord.SetLights(camera);Surge.Backdrop(lord,camera);}
        AbyssalCinema.SubmitBackdrop(camera);
        foreach(var item in Main.ActiveItems)
            if(item.ModItem is LastTideCache bag&&bag.DawnAge>=0)
                TideLord.DawnBag(item.Center-camera,bag.DawnAge,178840+item.whoAmI*83);
        SurgeFragments.Submit(camera);
        SaltKnots.Submit(camera);
        TideFX.Drain(device,transform,false);
    }
    static void DrawFront(On_Main.orig_DrawProjectiles orig,Main self){
        CueSkin.Discard();CuePocket.Reset();
        try{
            orig(self);
            SurgeFragments.Impacts(Main.screenPosition);
            AbyssalCinema.SubmitFront(Main.screenPosition);
            TideFX.Flush(Main.spriteBatch.GraphicsDevice,Main.Transform);
        }finally{CueSkin.Discard();CuePocket.Reset();}
    }
    public override void OnWorldUnload()=>TideFX.Reset();
    public override void Unload(){
        if(!Main.dedServ)On_Main.DrawProjectiles-=DrawFront;
        TideFX.Reset();VFXShaders.Dispose();
    }
}
