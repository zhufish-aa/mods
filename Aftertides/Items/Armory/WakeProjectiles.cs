using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public abstract partial class WakeFigure
{
    private protected const int GustSegments=9;

    // Warp the 144px local wake along the actual collision polyline, from tip back to tail.
    // Prism samples one correction every 12 local pixels. Never join separate casts or verses.
    void BentWake(string name,Vector2 head,int segments,float alpha)
    {
        var back=ribbons[0].A-head;
        float length=back.Length();
        if(length<2)return;
        Span<Vector2> offsets=stackalloc Vector2[13];
        for(int k=0;k<offsets.Length;k++){
            float u=k/12f;
            float index=(1-u)*segments;
            int i=Math.Min(segments-1,(int)index);
            ref var edge=ref ribbons[i];
            offsets[k]=Vector2.Lerp(edge.A,edge.B,index-i)-head-back*u;
        }
        TideFX.Prism(name,(Frame-1)%24,head-Main.screenPosition,-back/length,
            new(length/144f,Min(1,length/38f)),alpha,offsets);
    }

    private protected void DrawGlaze(bool flying,float alpha)
    {
        var head=knots[0].At;
        var at=head-Main.screenPosition;
        if(flying){
            float span=Min(144,Vector2.Distance(Origin,head));
            TideFX.Prism("Shot_GlazeWake",Frame%24,at,D,new(span/144f,Min(1,span/36)),alpha);
            TideFX.Prism("Shot_GlazeHead",Frame%24,at,D,Vector2.One,alpha);
            return;
        }
        // These pieces still deal damage after arrival. The contact burst is independent.
        if(gems==1){
            BentWake("Shot_GlazeWake",head,count,alpha*.74f);
            TideFX.Prism("Shot_Chip",0,at,Ray(knots[0].Angle),new(36,16+6*Cos(Frame*.49f)),alpha);
            return;
        }
        // Third beat: leave gaps between the pieces, even when the rim is fully open.
        for(int j=0;j<gems;j++){
            ref var edge=ref ribbons[2*j];
            var along=edge.B-edge.A;
            float span=along.Length();
            var point=knots[j].At-Main.screenPosition;
            var axis=Ray(knots[j].Angle);
            float turn=Sin(Frame*.32f+j*2);
            float open=Sat(span/95);
            TideFX.Prism("Shot_Shell",0,point+along*(.3f+.04f*turn),along/span,
                new(span*.46f,(19+6*turn)*open),alpha);
            TideFX.Prism("Shot_Chip",0,point+along*.68f,Ray(knots[j].Angle-.44f+turn*.3f),
                new(Min(41,span*.28f),open*(15-5*turn)),alpha);
            TideFX.Prism("Shot_Shell",0,point+along*.84f,along/span,new(span*.2f,-11*open),alpha*.84f);
            float radius=Vector2.Distance(Focus,knots[j].At);
            TideFX.Prism("Shot_Shell",0,point-axis*(radius*.54f),axis,new(radius*.86f,-17*open),alpha*.74f);
            TideFX.Prism("Shot_Chip",0,point,axis,new(28,15+4*Cos(Frame*.42f+j)),alpha);
        }
    }

    private protected void DrawGale(bool variation,float alpha)
    {
        // The right-click recovery has two non-damaging plumes, no active tip.
        if(gems==0){
            for(int i=0;i<panels;i++){
                ref var feather=ref relief[i];
                TideFX.Prism("Shot_Down",0,feather.At-Main.screenPosition,Ray(feather.Angle),feather.Scale*64,alpha);
            }
            return;
        }
        var head=knots[0].At;
        var at=head-Main.screenPosition;
        int t=(Frame-1)%24;
        if(variation){
            float length=Vector2.Distance(Origin,head);
            TideFX.Prism("Shot_Wind",0,at-D*(length*.5f),D,new(length,35),alpha);
            TideFX.Prism("Shot_GaleWake",t,at,D,new(Min(1,length/144f),1),alpha);
        }else if(Frame>1+Verse*Spec.Repeat){
            BentWake("Shot_GaleWake",head,GustSegments,alpha);
        }
        TideFX.Prism("Shot_GaleHead",t,at,Ray(knots[0].Angle),Vector2.One,alpha);
    }
}
