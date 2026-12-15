using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using T=Terraria.Main;
using Aftertides;
namespace SoundingLab;

public sealed partial class Probe
{
    // Supplement the script that exercises every packet with real movement.
    // This pass reads bodies, live cells, water levels and the native draw
    // data after Player.Update. The signed reply takes effect between two
    // native updates. The companion owner sequence covers the exact age 0.
    void RecordWalk(WildTake recorder,Vector2 origin,int page,ShoreHand hand,object walk)
    {
        var rng=T.rand;bool dedicated=T.dedServ;
        int me=T.myPlayer;var old=T.screenPosition;
        bool direct=T.drawToScreen;
        const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
        Vector2 Pin(string f)=>(Vector2)walk.GetType().GetField(f,flags)!.GetValue(walk);
        object State(string name)=>hand.GetType().GetField(name,flags)?.GetValue(hand)??hand.GetType().GetProperty(name,flags)!.GetValue(hand);
        bool signed=(bool)State("Finished"),worn=(int)State("Worn")==page;
        try
        {
            T.rand=visualSeed;T.myPlayer=0;T.drawToScreen=true;
            T.screenPosition=new Vector2(MathF.Round(actor.Center.X-W*.5f),MathF.Round(actor.Center.Y-H*.5f));
            ActorTextures();T.dedServ=false;
            var fx=ProgramType("TideFX");
            device.SetRenderTarget(target);
            device.Clear(new Color(17,34,57));
            void Begin()=>batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            Begin();
            var visible=new Rectangle((int)(origin.X/16)-39,(int)(origin.Y/16)-5,79,20);
            var meter=new FieldTally();
            // Isolated sky fixtures use the existing study backdrop. No
            // artificial tile, character or water surface is drawn here.
            TideWindow.Passage(batch,W,H,T.screenPosition,page,T.GlobalTimeWrappedHourly,1);
            FieldTiles(visible,meter);
            Check(meter.Missing==0,"shore field asset missing");
            if(hand.Page>=0||signed||worn)Call(typeof(ShoreBook),"PaintShore",batch,T.screenPosition,hand,T.GlobalTimeWrappedHourly);
            batch.End();
            Call(fx,"Flush",device,Matrix.Identity);
            Begin();
            DrawTestActor();
            if(hand.Page>=0||signed)Call(typeof(TideHud),"ShoreStrip",hand,W,H);
            batch.End();
            device.SetRenderTarget(null);
            Vector2 interest=page switch{
                0 when hand.Stage>0=>Pin("A")-new Vector2(0,24),
                3 when hand.Stage>1=>Pin("B")-new Vector2(0,48),
                10 when hand.Stage>0=>Pin("A")+new Vector2(0,56),
                15 when hand.Stage>2=>Pin("B"),
                15 when hand.Stage==2=>Pin("C"),
                _=>actor.Center
            };
            if(signed||worn){
                Vector2 Follow(string name)=>(Vector2)hand.GetType().GetMethod(name,flags)!.Invoke(hand,new object[]{T.GlobalTimeWrappedHourly});
                interest=!signed?Follow("Pocket"):page switch{
                    1=>Pin("C")-new Vector2(0,39),
                    10=>Pin("A")-new Vector2(0,14),
                    15=>Pin("B"),
                    _=>Follow("Souvenir")
                };
            }else if(page==1&&hand.Stage>=1)interest=Pin(hand.Stage==1?"A":"B");
            recorder.WorldMark=interest;
            recorder.Add((int)T.GameUpdateCount,null,null,signed&&(int)State("SplashTime")>38?1:0);
        }
        finally{
            T.dedServ=dedicated;T.rand=rng;T.drawToScreen=direct;
            T.myPlayer=me;T.screenPosition=old;
        }
    }
}
