using Terraria;
using Terraria.GameContent;
using ReLogic.Content;
using ReLogic.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Content;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using T=Terraria.Main;

namespace SoundingLab;
public sealed partial class Probe {
    class Canvas:IGraphicsDeviceService,IServiceProvider{
        public GraphicsDevice GraphicsDevice{get;}
        public Canvas(GraphicsDevice device){GraphicsDevice=device;}
        public event EventHandler<EventArgs> DeviceCreated{add{}remove{}}
        public event EventHandler<EventArgs> DeviceDisposing{add{}remove{}}
        public event EventHandler<EventArgs> DeviceReset{add{}remove{}}
        public event EventHandler<EventArgs> DeviceResetting{add{}remove{}}
        public object GetService(Type t)=>t==typeof(IGraphicsDeviceService)?this:null;
    }
    DynamicSpriteFont font;
    static Asset<V> Supply<V>(V value) where V:class{
        var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        var asset=(Asset<V>)Activator.CreateInstance(typeof(Asset<V>),flags,null,new object[]{"private-ui"},null);
        typeof(Asset<V>).GetMethod("SubmitLoadedContent",flags).Invoke(asset,new object[]{value,null});
        return asset;
    }
    ContentManager content;
    void ReadFont(){
        if(device==null||!File.Exists(Lab+@"\qa-font.flag"))return;
        try{
            var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly;
            var types=new[]{typeof(DynamicSpriteFont),typeof(Asset<Texture2D>),typeof(Terraria.GameContent.FontAssets),typeof(Terraria.DataStructures.BossBarDrawParams)};
            File.WriteAllLines(Log+"font-api.txt",types.SelectMany(t=>t.GetMembers(flags).Select(f=>t.Name+":"+f.ToString())));
            content=new ContentManager(new Canvas(device),@"D:\steam\steamapps\common\Terraria\Content");
            font=content.Load<DynamicSpriteFont>(@"Fonts\Mouse_Text");
            FontAssets.MouseText=Supply(font);
            TextureAssets.MagicPixel=Supply(maps["FX/Pixel"]);
            Write("Private FNA text renderer ready. Chinese="+font.IsCharacterSupported('潮')+" width "+font.MeasureString("潮汐图志").X+" at "+T.screenWidth+"x"+T.screenHeight);
        }catch(Exception e){Write("Font check: "+e.Message);File.WriteAllText(Log+"font-errors.txt",e.ToString());font=null;}
    }
    void InspectChart(){
        if(font==null)return;
        int prev=T.myPlayer, w=T.screenWidth,h=T.screenHeight;
        var ui=typeof(Aftertides.TideHud);
        var flags=BindingFlags.Static|BindingFlags.NonPublic;
        void Set(string k,object v)=>ui.GetField(k,flags).SetValue(null,v);
        try{
            T.myPlayer=0;
            T.screenWidth=W;T.screenHeight=H;T.mouseX=T.mouseY=0;T.mouseLeft=false;
            ui.GetMethod("Open",flags).Invoke(null,null);
            bool zh=(bool)book.GetProperty("Zh",flags).GetValue(null);
            foreach(int i in new[]{0,9,15,19,20}){
                Set("selected",Math.Min(i,19));Set("chapter",Math.Min(i/5,3));Set("habitat",i==20);
                device.SetRenderTarget(target);device.Clear(new Color(15,22,35));
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                if(i==20)Aftertides.TideWindow.Clouds(batch,W,H,T.screenPosition,43,1,true);
                else Aftertides.TideWindow.Paint(batch,W,H,T.screenPosition,i,1,44,1,0);
                ui.GetMethod("DrawHud",flags).Invoke(null,null);
                Save("Guide_"+(zh?"zh":"en")+"_"+i);
            }
            Write("Native atlas rendering in "+(zh?"Chinese":"English")+" PASS.");
        }finally{Set("open",false);T.myPlayer=prev;T.screenWidth=w;T.screenHeight=h;}
    }
}
