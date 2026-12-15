using Terraria;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Reflection;
using System.Linq;
using T=Terraria.Main;
using Aftertides;
namespace SoundingLab;
public sealed partial class Probe {
    // Simulated button frames in the dedicated harness only, never OS or Steam input.
    void ChartTraffic(bool locked)
    {
        if(font==null||device==null) {if(!locked)Check((bool)Ask("TryCall",actor,0),"repeat");return;}
        var ui=typeof(TideHud);
        var modes=BindingFlags.Static|BindingFlags.NonPublic;
        object Get(string k)=>ui.GetField(k,modes).GetValue(null);
        void Set(string k,object v)=>ui.GetField(k,modes).SetValue(null,v);
        int prev=T.myPlayer,w=T.screenWidth,h=T.screenHeight,oldX=T.mouseX,oldY=T.mouseY;
        bool oldPressed=T.mouseLeft,wasPicking=actor.mouseInterface;
        void Draw(int x,int y,bool down)
        {
            var z=(float)Get("z");
            T.mouseX=(int)Get("ox")+(int)(x*z);T.mouseY=(int)Get("oy")+(int)(y*z);T.mouseLeft=down;
            device.SetRenderTarget(target);device.Clear(new Color(13,23,26));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            try{ui.GetMethod("DrawHud",modes).Invoke(null,null);}
            finally{batch.End();device.SetRenderTarget(null);}
        }
        void Tap(int x,int y){Draw(x,y,false);Draw(x,y,true);}
        try{
            T.myPlayer=0;T.screenWidth=locked?800:W;T.screenHeight=locked?600:H;
            ui.GetMethod("Open",modes).Invoke(null,null);
            Draw(10,10,false);Check((bool)Get("open"),"book open");
            for(int j=3;j>=0;j--){
                Tap(332+j*142,43);
                Check((int)Get("chapter")==j,"chapter "+j);
                for(int k=4;k>=0;k--){
                    Tap(110+170*k,139);
                    Check((int)Get("selected")==j*5+k,"tab "+j+":"+k);
                }
            }
            Tap(120,30);Check((bool)Get("habitat"),"reef page");
            Tap(120,30);Check(!(bool)Get("habitat"),"return navigation");
            Tap(785,340);Check((bool)Get("outfitting"),"open boss pattern folio");
            for(int j=0;j<4;j++)for(int slot=0;slot<5;slot++){
                Tap(140+74*slot,303+j*65);
                Check((int)Get("school")==j&&(int)Get("readPart")==slot,"pattern selector "+j+"."+slot);
            }
            Tap(84,229);Check(!(bool)Get("outfitting"),"close pattern folio");
            Tap(777,509);Check((bool)Get("worldChart"),"world chart from guardian");
            Tap(435,525);Check(!(bool)Get("worldChart"),"local route practice");
            Tap(84,229);Check((bool)Get("worldChart"),"world chart from local");
            Tap(769,462);Check(!(bool)Get("outfitting"),"mode does not open loadout");
            Tap(633,462);Check((bool)Get("outfitting"),"world pattern folio");
            Tap(85,228);Tap(84,225);
            Check(!(bool)Get("passage"),"return to boss page");
            if(locked){
                Tap(758,40);Tap(790,135);Check((int)Get("selected")==19,"select final");
                Tap(600,505);Check(!(bool)Ask("Busy")&&(bool)Get("open"),"locked chapter refused");
                Tap(867,42);Check(!(bool)Get("open"),"close chart");
            }else{
                Tap(600,505);
                Check((bool)Ask("Busy")&&!(bool)Get("open")&&T.npc.Any(n=>n.active&&n.ModNPC is TideLord t&&t.Index==0),"rematch from chart");
            }
            Write("Atlas simulated clicks "+T.screenWidth+"x"+T.screenHeight+" all tabs + habitat + "+(locked?"locked final, close":"first guardian live summon")+" PASS.");
        }finally{
            Set("open",false);Set("closing",false);Set("held",false);
            T.myPlayer=prev;T.screenWidth=w;T.screenHeight=h;
            T.mouseX=oldX;T.mouseY=oldY;T.mouseLeft=oldPressed;actor.mouseInterface=wasPicking;
        }
    }
}
