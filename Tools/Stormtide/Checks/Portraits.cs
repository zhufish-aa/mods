using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using T=Terraria.Main;

namespace HarbourCheck;

// Keep portraits on boss bars, trophies and pets consistent with the
// in-game puppets. This pass never records an attack. Generate the old
// 16 idle cells expected by the HUD without touching live drawing code.
public sealed partial class Studio
{
    void Portraits()
    {
        string dest=root+"/build/portraits";
        Directory.CreateDirectory(dest);
        Init();
        Causeway();
        T.drawToScreen=true;
        T.mapEnabled=false;
        TimeLogger.Initialize(); Lighting.Initialize();
        T.tileColor=Color.White;
        foreach(int serial in Actors) {
            var n=FightAt(serial,1,0);
            for(int t=0;t<64;t++) {
                Keys(0,false);AdvanceCast(true);
            }
            var actor=Fight(n);
            var kind=TypeOf("StormFight");
            var advance=kind.GetMethod("Advance",All);
            var gait=kind.GetField("Gait",All);
            var face=kind.GetProperty("Face",All);
            var opacity=kind.GetProperty("Charge",All);
            n.velocity=Vector2.Zero;
            n.Opacity=1;
            n.spriteDirection=-1;
            face.SetValue(actor,-1);
            opacity.SetValue(actor,0f);
            sailor.Center=n.Center-new Vector2(250,0);
            // Two idle cycles to settle pendulums, then one clean loop.
            // Use the actual joint solver and production atlas parts.
            var origin=n.Center;
            float unit=serial is 1 or 6 ? 47:MathF.PI*2;
            float zoom=serial is 5 or 8 or 10 or 13 or 14?1.25f:2;
            var field=T.screenPosition=origin-new Vector2(W*.5f,H*.5f)/zoom;
            var rgba=new Color[W*H];
            for(int t=0;t<48;t++) {
                float u=t%16/16f;
                float phase=unit*u;
                gait.SetValue(actor,phase);
                kind.GetProperty("Age",All).SetValue(actor,(int)(u*74)-76);
                kind.GetField("Time",All).SetValue(actor,-9);
                advance.Invoke(actor,null);
                if(t<32) continue;
                try {
                    T.dedServ=false;
                    T.GlobalTimeWrappedHourly=16+u;
                    g.SetRenderTarget(target);g.Clear(Color.Transparent);
                    batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.CreateScale(zoom));
                    n.ModNPC.PreDraw(batch,field,Color.White);
                    batch.End();
                    g.SetRenderTarget(null);
                    target.GetData(rgba);
                } finally { T.dedServ=true; }
                for(int k=0;k<rgba.Length;k++){
                    var s=rgba[k];int a=s.A;
                    if (a<28) {pixels[k*4]=pixels[k*4+1]=pixels[k*4+2]=pixels[k*4+3]=0;continue;}
                    pixels[k*4]=(byte)Math.Min(255,(s.R*255+a/2)/a);
                    pixels[k*4+1]=(byte)Math.Min(255,(s.G*255+a/2)/a);
                    pixels[k*4+2]=(byte)Math.Min(255,(s.B*255+a/2)/a);
                    pixels[k*4+3]=s.A;
                }
                File.WriteAllBytes(dest+"/"+n.ModNPC.Name+"-"+(t%16)+".rgba",pixels);
            }
            Log("Idle set "+n.ModNPC.Name);
        }
    }
}
