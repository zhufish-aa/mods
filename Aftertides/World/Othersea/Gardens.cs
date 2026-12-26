using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.Othersea;

namespace Aftertides;

public sealed partial class Othersea
{
    public override void PostDrawTiles(){
        if(Reflection.Here||!Active||Main.dedServ||Main.gameMenu||Main.mapFullscreen||Main.myPlayer>=Main.maxPlayers)return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Main.Transform);
        OtherseaArt.Overhangs(b);
        b.End();
    }
}

internal static partial class OtherseaArt
{
    // Plants belong behind the player. Roots, chains and mineral outcrops
    // overlap the lip of solid basalt but never the walkable surface.
    static void Garden(SpriteBatch b,Vector2 at,int region,float size,int sign,bool old){
        if(!InFrame(at,248))return;
        if(!old){Hamlet(b,at,region,size,sign,false);return;}
        var src=new Rectangle(512*region,0,512,432);
        Color tint=Color.White;
        b.Draw(Ink.Art("Othersea/Gardens"),at,src,tint,0,new Vector2(256,430),size,
            sign>0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        float t=Clock;
        for(int i=0;i<11;i++){
            float cycle=Wrap(t*.22f+i*.371f,1);
            var start=new Vector2(172*Sin(i*8)-sign*58,region==1?-84:-296);
            var p=at+size*(start+new Vector2(131*cycle+32*Sin(5*cycle+i),cycle*(region==1?-299:270)));
            var col=region==2?new Color(255,157,191):region==1?Hue(1):Gold;
            float power=Sin(cycle*MathHelper.Pi)*(old?1:.68f);
            if(i%3==1)Ink.Haze(b,p,col,power*.46f,9);
            Ink.Line(b,p,p+new Vector2(2.8f,2*Cos(i+4*t)),2,Ink.Add(col,power));
        }
    }
    static void Roots(SpriteBatch b,Vector2 at,int region,float size,bool flip,float opacity){
        if(!InFrame(at,360))return;
        var centre=at+Main.screenPosition;
        if(!TwoShores.Living((int)centre.X/16,(int)centre.Y/16))return;
        var src=new Rectangle(512*region,492,512,500);
        b.Draw(Ink.Art("Othersea/Gardens"),at,src,new Color(183,197,226)*opacity,0,new Vector2(256,5),size,
            flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
    internal static void Overhangs(SpriteBatch b){
        Meadow(b);
        Vector2 cam=Main.screenPosition;
        for(int i=0;i<Ports.Length;i++){
            var a=Ports[i];var deck=a.Floor-cam;
            if(!InFrame(deck,1250))continue;
            if(i%3==1)Roots(b,deck+new Vector2(-109*a.Side,2),a.Region,.31f,i%2==0,.91f);
            Roots(b,deck+new Vector2(106*a.Side,4),a.Region,.34f,i%2!=0,.95f);
            for(int j=0;j<3;j++){
                var pos=a.Find(j)+new Vector2(0,24)-cam;
                if((i+j)%3==0)Roots(b,pos+new Vector2(25*a.Side,5),a.Region,.38f,j==1,.96f);
            }
        }
        for(int j=0;j<Islets.Length;j++){
            if(j%3==1)continue;
            var p=Bottle(j)+new Vector2(0,20);
            Roots(b,p-cam,p.Y<480*16?2:p.Y>920*16?1:0,.41f,j%2==1,.93f);
        }
    }
}

internal static partial class OtherseaArt
{
    static void Hamlet(SpriteBatch b,Vector2 v,int region,float scale,int sign,bool old){
        var src=new Rectangle(region*512,old?513:0,512,old?482:500);
        b.Draw(Ink.Art("Othersea/Remnants"),v,src,old?Color.White:new Color(124,153,190),0,
            new Vector2(256,old?459:477),scale,sign==1?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        if(!old)return;
        for(int i=0;i<6;i++){
            float t=Clock*(1+i*.07f);
            var flight=v+scale*new Vector2(226*Sin(t*.87f+i*3),-188-124*Sin(t*1.34f+i*.7f)-18*Cos(t*3));
            float spread=1+Abs(Sin(t*13))*3;
            Color c=i%2==1?new Color(255,252,173):new Color(125,252,255);
            for(int d=-1;d<=1;d+=2)Ink.Line(b,flight,flight+new Vector2(d*spread,-3*Cos(t*9)),2,c);
        }
    }
    // Read real exposed surfaces, including new stairs and roof holes. Vines
    // never sprout from the vanished top of a ruin or in the middle of a wall.
    static void Meadow(SpriteBatch b){
        Vector2 cam=Main.screenPosition;
        var flowers=Ink.Art("Othersea/Bloom");
        int x0=(int)Max(cam.X/16-1,3),x1=(int)Min((cam.X+W)/16+2,Main.maxTilesX-3);
        int y0=(int)Max(cam.Y/16-1,3),y1=(int)Min((cam.Y+H)/16+3,Main.maxTilesY-3);
        int grass=Terraria.ModLoader.ModContent.TileType<LivingLoam>(),step=Terraria.ModLoader.ModContent.TileType<LostStair>(),
            stone=Terraria.ModLoader.ModContent.TileType<Thalassite>();
        for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++){
            var t=Main.tile[x,y];
            if(!t.HasUnactuatedTile||!TwoShores.Living(x,y)||Main.tile[x,y-1].HasUnactuatedTile)continue;
            if(t.TileType!=grass&&t.TileType!=step&&t.TileType!=stone)continue;
            Vector2 v=new Vector2(x*16+8,y*16+1)-cam;
            int k=(int)((uint)(x*39472917+y*1221803)%12);
            if(k==1||k==4||k==11)continue;
            int region=y<480?2:y>920?1:0;
            float angle=.085f*Sin(Clock*2.4f+.128f*x)+.04f*Sin(Clock*4+k);
            b.Draw(flowers,v,new Rectangle(k*28,region*32,28,32),Color.White,angle,new Vector2(14,29),
                new Vector2(.94f,(t.TileType==step?.32f:.42f)+.046f*k),SpriteEffects.None,0);
        }
    }
}
