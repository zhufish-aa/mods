using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace Aftertides;

// Shared Atlas furniture. All surfaces use the caller's current UI transform,
// blend, clip and sampler. No End/Begin pairs, runtime rasterisation or ReadPixels.
public sealed partial class TideHud
{
    internal enum Plate
    {
        Locked, Key, Hover, Chosen,
        Sheet, Turned, Tab, Ribbon,
        Slot, Selected, Rim, LeafEdge,
        Veil, Tide, Glaze, Underlay
    }
    internal static Texture2D Station => Ink.Art("UI/Stations");

    // GameInterfaceLayer already gives us the scaled screen and pointer.
    // The journals share one binding, but never share live input state.
    internal const int PageWidth=906, PageHeight=578;
    internal static float PageScale(float width,float height)
        => Math.Min(1.12f,Math.Min((width-36)/(PageWidth+16),(height-28)/(PageHeight+16)));

    internal static void Binding(SpriteBatch batch, Rectangle page, float scale)
    {
        var shadow=page;
        shadow.Offset((int)(5*scale),(int)(7*scale));
        batch.Draw(Ink.Art("FX/Pixel"),new Rectangle(0,0,Main.screenWidth,Main.screenHeight),new Color(3,8,21)*.46f);
        Surface(batch,shadow,scale,Plate.Underlay,Color.Black*.6f);
        batch.Draw(Ink.Art("FX/Chart"),page,Color.White);
        int trim=(int)MathF.Round(8*scale);
        page.Inflate(trim,trim);
        batch.Draw(Ink.Art("UI/Binding"),page,Color.White);
    }

    static void Mount(Plate plate,int x,int y,int width,int height,float alpha=1f)
        => Mount(plate,x,y,width,height,Color.White*alpha);

    static void Mount(Plate plate,int x,int y,int width,int height,Color color)
        => Surface(Batch,R(x,y,width,height),z,plate,color);

    // Other UI layers supply their own coordinates and batch. Never borrow
    // TideHud's live cursor or zoom when the sky desk opens over a page.
    internal static void Surface(SpriteBatch batch,Rectangle slot,float scale,Plate plate,Color color)
    {
        // Intersect in destination pixels *after* scaling. Widths that end on
        // half pixels at 800x600 must not show seams or double-painted folds.
        int sw=Math.Min(slot.Width/2,(int)MathF.Round(16*scale));
        int sh=Math.Min(slot.Height/2,(int)MathF.Round(12*scale));
        var art=Station;
        int sx=(int)plate%4*128+4, sy=(int)plate/4*64+2;
        for(int row=0;row<3;row++)
        {
            int py=row==0?slot.Top:row==1?slot.Top+sh:slot.Bottom-sh;
            int ph=row==1?slot.Height-2*sh:sh;
            int v=sy+(row==0?0:row==1?12:48);
            if(ph<=0)continue;
            for(int col=0;col<3;col++)
            {
                if(plate==Plate.LeafEdge&&col!=0)continue;
                if(plate==Plate.Rim&&row==1&&col==1)continue;
                int px=col==0?slot.Left:col==1?slot.Left+sw:slot.Right-sw;
                int pw=col==1?slot.Width-2*sw:sw;
                int u=sx+(col==0?0:col==1?16:104);
                if(pw<=0)continue;
                batch.Draw(art,new Rectangle(px,py,pw,ph),
                    new Rectangle(u,v,col==1?88:16,row==1?36:12),color);
            }
        }
    }
    internal enum Enamel { Swallow, Fry, Rain, Letter }
    internal static Texture2D Atelier => Ink.Art("UI/Atelier");

    internal static void Insignia(SpriteBatch batch,Enamel seal,Vector2 center,float size,float opacity=1)
    {
        // The compact reduction preserves highlights at desk-tab sizes.
        var frame=size<47f?new Rectangle((int)seal*64+10,426,44,44)
            :new Rectangle((int)seal*128+22,22,84,84);
        var anchor=new Vector2(frame.Width/2);
        batch.Draw(Atelier,center,frame,Color.White*opacity,0,anchor,
            size/(frame.Width-4),SpriteEffects.None,0);
    }
    // These labels also appear on landings in world space. The destination
    // anchors come from the host's rules; no endpoint is moved for decoration.
    internal static void Filament(SpriteBatch batch,Vector2 start,Vector2 end,Color tint,
                                  float width,bool light=false,int section=0,int count=1)
    {
        var delta=end-start;
        float length=delta.Length();
        if(length<.5f||width<=0)return;
        int x0=section*160/count,x1=(section+1)*160/count;
        var sample=new Rectangle(304+x0,light?438:312,x1-x0,light?20:16);
        batch.Draw(Atelier,start,sample,tint,MathF.Atan2(delta.Y,delta.X),
            new Vector2(0,sample.Height*.5f),new Vector2(length/sample.Width,width/sample.Height),
            SpriteEffects.None,0);
    }
    internal static void Plinth(SpriteBatch batch,Vector2 center,float width,Color tint)
    {
        var src=new Rectangle(304,176,160,32);
        batch.Draw(Atelier,center,src,tint,0,new Vector2(80,16),
            new Vector2(width/160f,MathF.Min(width/240f,.39f)),SpriteEffects.None,0);
    }
    internal static void TargetClasp(SpriteBatch batch,Vector2 at,float diameter,Color accent)
    {
        var src=new Rectangle(2,334,78,78);
        batch.Draw(Station,at,src,accent,0,new Vector2(39),diameter/72f,SpriteEffects.None,0);
    }
    static void Rule(int x,int y,int length,bool vertical=false)
    {
        var art=Station;
        for(int side=0;side<3;side++)
        {
            int start=side==0?0:side==1?10:length-10;
            int size=side==1?length-20:10;
            int from=side==0?0:side==1?10:54;
            int span=side==1?44:10;
            if(size<=0)continue;
            var source=vertical?new Rectangle(80,260+from,10,span):new Rectangle(from,260,span,10);
            var here=vertical?R(x-4,y+start,10,size):R(x+start,y-4,size,10);
            Batch.Draw(art,here,source,Color.White*.79f);
        }
    }
    static void KeyFace(int x,int y,int width,int height,Color tint,bool enabled,bool hot)
    {
        var mode=!enabled?Plate.Locked:hot?Plate.Hover:tint==Bone?Plate.Chosen:Plate.Key;
        Mount(mode,x,y,width,height);
        if(enabled&&tint!=Mist&&tint!=Sea&&tint!=Bone)
            Mount(Plate.Glaze,x,y,width,height,tint*(hot?.50f:.33f));
    }
    static void TabFace(int x,int y,int width,int height,bool current,bool hot)
    {
        Mount(current?Plate.Ribbon:hot?Plate.Slot:Plate.Tab,x,y,width,height,
            current?1f:hot?.94f:.48f);
        if(!current&&hot)Mount(Plate.Glaze,x,y,width,height,Sea*.61f);
    }

    // Atlas6 is a 2 x 2 sheet, one landscape per volume. Keep the
    // horizon in frame when cropping a tall portrait or a wide tab.
    static void VolumeArt(int volume,int x,int y,int w,int h,float strength)
    {
        var tex=Ink.Art("Atlas6");
        int cw=tex.Width/2,ch=tex.Height/2;
        int sw=Math.Min(cw-4,(ch-4)*w/h),sh=Math.Min(ch-4,(cw-4)*h/w);
        int left=cw*(volume%2)+(cw-sw)*(volume==0||volume==2?1:3)/4;
        var src=new Rectangle(left,ch*(volume/2)+(ch-sh)*2/3,sw,sh);
        Batch.Draw(tex,R(x,y,w,h),src,Color.White*strength);
    }

    static void Chevron(int x,int y,bool back,bool hot)
    {
        Batch.Draw(Station,V(x,y),new Rectangle(back?416:398,260,12,16),Color.White*(hot?1f:.75f),
            0,new Vector2(6,8),z*.81f,SpriteEffects.None,0);
    }

    static void Orrery(Vector2 centre,float time)
    {
        var dial=Ink.Art("UI/Orrery");
        if(Glass.Quiet)time=0;
        Batch.Draw(dial,centre,new Rectangle(320,0,320,320),Color.White*.8f,-time*.062f,
            new Vector2(160),z*.828f,SpriteEffects.None,0);
        Batch.Draw(dial,centre,new Rectangle(0,0,320,320),Color.White*.88f,time*.034f,
            new Vector2(160),z*.828f,SpriteEffects.None,0);
    }
    static void CameoAt(Vector2 centre,float scale)
    {
        Batch.Draw(Station,centre,new Rectangle(2,334,78,78),Color.White,0,new Vector2(39),scale*z,SpriteEffects.None,0);
    }

    // Bearings share the same two-line enamel surface. Never point to an
    // invalid location (all callers validate their destination first).
    static void ShowBearing(int w,int h,Vector2 delta,bool near,string heading,string copy,
                            string stamp=null,int route=-1)
    {
        if(Main.mapFullscreen||ShoreBook.Current>=0)return;
        z=Math.Clamp(Math.Min(w/1250f,h/770f),.84f,1.08f);
        ox=w/2;oy=Math.Max(77,(int)(h*.125f));
        if(Main.mapStyle==1)ox=Math.Max(12+(int)(200*z),Math.Min(ox,w-Math.Min(269,w/3)-(int)(200*z)));
        Batch.Draw(Ink.Art("UI/Bearing"),R(-200,0,400,88),Color.White);
        var pivot=V(-157,43);
        if(near||delta.LengthSquared()<.001f)
        {
            if(route>=0)Crossing.Sign(Batch,route,pivot,z*.71f);
            else if(stamp!=null)Stamp(Ink.Art(stamp),-157,43,34);
        }
        else
        {
            float angle=MathF.Atan2(delta.Y,delta.X);
            Batch.Draw(Station,pivot,new Rectangle(106,360,52,22),Color.White,angle,
                new Vector2(25,11),z*.91f,SpriteEffects.None,0);
        }
        Txt(heading,-108,22,.83f,White,0,283);
        Txt(copy,-108,45,.75f,near?Bone:Sea,0,283);
    }
    static void ChartSections(int x,int y,int w,int h,int surface,int stone,int left,int right,int bottom,int from,int to)
    {
        var sheet=Ink.Art("UI/Bathymetry");
        void Draw(int py,int range,int start,int count)
        {
            if(range>0)Batch.Draw(sheet,R(x,py,w,range),new Rectangle(0,start,506,count),Color.White);
        }
        Draw(y,surface-y,0,52);
        Draw(surface,stone-surface,54,46);
        Draw(stone,y+h-stone,102,94);
        int samples=Landfall.Samples;
        for(int j=0;j<samples;j++)
        {
            int a=left+j*(right-left)/samples,b=left+(j+1)*(right-left)/samples;
            int floor=Landfall.Survey[j]>0?Math.Clamp(from+(int)MathF.Round((to-from)*Landfall.Survey[j]/(float)Main.maxTilesY),from,to):surface;
            int depth=bottom-floor;
            if(depth<=0)continue;
            Batch.Draw(sheet,R(a,floor,b-a,depth),new Rectangle(j%16*6,350,4,Math.Min(depth,142)),Color.White);
        }
        Draw(y,h,200,140);
        Mount(Plate.Rim,x,y,w,h);
    }

    // A sequence of printed chart arrows is only a bearing. The endpoint and
    // distance always come from actual world coordinates, not a cosmetic path.
    static void GuideMarks(Vector2 a,Vector2 b,float time,bool secondary)
    {
        float d=Vector2.Distance(a,b);
        if(d<=12)return;
        var art=Station;
        float spin=MathF.Atan2(b.Y-a.Y,b.X-a.X);
        float shift=Glass.Quiet||secondary?0:time*13%18;
        for(float progress=9+shift;progress<d-12;progress+=18)
        {
            var pt=Vector2.Lerp(a,b,progress/d);
            Batch.Draw(art,V(pt.X,pt.Y),new Rectangle(372,260,16,10),
                Color.White*(secondary?.49f:.91f),spin,new Vector2(8,5),z*.76f,SpriteEffects.None,0);
        }
    }
}
