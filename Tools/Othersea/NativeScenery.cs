// Test-only: ask FNA for the surface scenery from the installed game.
// No texture dumps or Terraria content in the mod or the test assembly.
using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using T=Terraria.Main;

namespace OtherseaCheck;
public sealed partial class Studio
{
    sealed class LocalContent : ContentManager
    {
        readonly string[] directories;
        public LocalContent(GraphicsDevice gpu, string[] sources) : base(new Device(gpu)) => directories=sources;
        sealed class Device : IServiceProvider, IGraphicsDeviceService
        {
            public Device(GraphicsDevice gpu) => GraphicsDevice=gpu;
            public GraphicsDevice GraphicsDevice {get;}
            public object GetService(Type type) => type==typeof(IGraphicsDeviceService)?this:null;
            public event EventHandler<EventArgs> DeviceCreated {add{} remove{}}
            public event EventHandler<EventArgs> DeviceDisposing {add{} remove{}}
            public event EventHandler<EventArgs> DeviceReset {add{} remove{}}
            public event EventHandler<EventArgs> DeviceResetting {add{} remove{}}
        }
        string Locate(string name)=>directories.Select(d=>Path.Combine(d,name+".xnb")).FirstOrDefault(File.Exists);
        public bool Has(int id)=>id>0&&Locate("Images/Background_"+id)!=null;
        protected override Stream OpenStream(string name)=>File.OpenRead(Locate(name));
    }
    LocalContent native;
    void NativeSky(int region,int tick){
        native??=new LocalContent(g,new[]{Environment.GetEnvironmentVariable("TERRARIA_CONTENT"),Path.GetFullPath("Content")}.Where(Directory.Exists).ToArray());
        int[] mapped=region==2?T.jungleBG:region==3?T.desertBG:T.snowMntBG.Concat(T.snowBG).ToArray();
        int[] ids=mapped.Where(native.Has).ToArray();
        if(ids.Length==0)ids=region switch{2=>new[]{284},3=>new[]{248},4=>new[]{98,100},_=>throw new InvalidOperationException()};
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
        // The lab has no day/night loop. Use one clear afternoon for both shots.
        var pixel=maps["FX/Pixel"];
        for(int h=0;h<H;h+=2)
            batch.Draw(pixel,new Rectangle(0,h,W,2),Color.Lerp(new Color(71,143,224),new Color(198,237,252),Math.Min(1f,h/340f)));
        foreach(int id in ids){
            if(!native.Has(id))throw new FileNotFoundException($"Missing Background_{id}. Set TERRARIA_CONTENT to the installed game's Content directory.");
            var layer=native.Load<Texture2D>("Images/Background_"+id);
            if(tick==0)Log($"Vanilla surface {region}, world layers {string.Join(',',mapped)}, installed layer {id}, {layer.Width}x{layer.Height}");
            float zoom=id switch {248=>1.30f,98=>1f,99 or 100 or 101=>1.15f,_=>1.25f};
            float pan=id switch {248=>.37f,98=>.15f,99 or 100 or 101=>.2f,_=>.4f};
            int width=(int)(layer.Width*zoom);
            int top=id switch{98=>45,99 or 100 or 101=>58,248=>-150,59 or 284=>-155,_=>0};
            int start=-(int)(T.screenPosition.X*pan+width*.5f)%width;
            for(int x=start;x<W;x+=width)
                batch.Draw(layer,new Rectangle(x,top,width,(int)(layer.Height*zoom)),Color.White);
        }
        batch.End();
    }
}
