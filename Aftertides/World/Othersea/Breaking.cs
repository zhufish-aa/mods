using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static Aftertides.Othersea;
using static Aftertides.Atlas;

namespace Aftertides;

// A window cut into the player's own sky, behind houses, creatures and tiles.
// Stop the prologue immediately if a boss arrives. Never take camera control.
internal static partial class OtherseaArt
{
    internal static int Revelation;
    internal static void Fracture(SpriteBatch b,Player p){
        bool coast=Available&&AtSea(p)&&p.HeldItem.ModItem is InnerLantern;
        if(!coast&&Revelation<=0||!NPC.downedMoonlord||p.dead||Busy())return;
        float t=Clock;
        float f=coast?1:MathHelper.SmoothStep(0,1,Math.Clamp(Math.Min(Revelation/87f,(420-Revelation)/74f),0,1));
        if(f<=0)return;
        var tex=Ink.Art("Othersea/Harbour");
        int side=p.Center.X<Main.maxTilesX*8?-1:1;
        float length=MathF.Min(W*.31f,H*.43f)*f;
        Vector2 focus=new(W*(coast?.5f+.226f*side:.5f),H*(coast?.36f:.247f));
        var c=Hue(0);
        int height=(int)(length*(coast?1.15f:.59f));
        if(height<3)return;
        Ink.Haze(b,focus,c,.36f*f,length*1.35f);
        Vector2 left=default,right=default;
        for(int y=-height;y<=height;y+=2){
            float u=(float)y/height;
            float swell=MathF.Pow(MathF.Max(0,1-u*u),1.35f);
            float wave=5*MathF.Sin(u*26+t)+2*MathF.Sin(71*u-2*t);
            float width=MathF.Max(1,swell*((coast?.46f:1f)*length+wave));
            var a=focus+new Vector2(-u*length*.48f+wave,y);
            var l=a-new Vector2(width,0);var r=a+new Vector2(width,0);
            float zoom=length/462;
            var src=new Rectangle(490-(int)(width/zoom),252+(int)(u*224),(int)(width*2/zoom)+1,3);
            b.Draw(tex,new Rectangle((int)l.X,(int)l.Y,(int)(width*2)+1,2),src,Color.White*f);
            if(y> -height){
                Ink.Line(b,left,l,2,Ink.Add(c,f));Ink.Line(b,right,r,2,Ink.Add(Gold,f));
            }
            if((y+height)%40==0)Ink.Cross(b,l,c,10+5*MathF.Sin(t+y),.7f*f,t*.8f);
            left=l;right=r;
        }
    }
}
