using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Aftertides;

internal sealed partial class Thalweg
{
    bool NearShelf(int x,int y)
    {
        if (Math.Abs(y-Source.Y)<=4 && Math.Abs(x-Source.X)<8) return true;
        if (Math.Abs(y-Mouth.Y)<=4 && Math.Abs(x-RootNode.X)<10) return true;
        if (Math.Abs(y-Midpoint.Y)<=4 && Math.Abs(x-Midpoint.X)<8) return true;
        if (Math.Abs(y-Heart.Y)<=4 && x>=Whale.Left-6 && x<=Whale.Right+6) return true;
        foreach (Bowl b in pools)
            if (Math.Abs(y-b.Lip.Y)<4 && Math.Abs(x-b.Lip.X)<8) return true;
        return false;
    }

    int Drift(int x,int y)
    {
        if (NearShelf(x,y)) return 0;
        int a=x/8, b=y/8;
        for (int u=Math.Max(0,a-1);u<=Math.Min(Columns-1,a+1);u++)
            if ((backbone[u,b] & (U|D))!=0 && Math.Abs(C(u,b).X-x)<=3) return 0;
        return Math.Sin(.131*x+.35*y)+.41*Math.Sin(.219*x-.27*y) > .08 ? -1 : 0;
    }

    // Reassert only the narrow, dry playable spine after the independent
    // erosion and water passes. A spur is not allowed to sever a ladder merely
    // because it meets one end of that ladder at the same coarse site.
    void RestoreWalk()
    {
        void Foot(int x,int y)
        {
            for(int j=y-3;j<=y;j++) Change(x,j,Rock.Air);
            Change(x,y+1,Rock.Bank);
        }
        foreach (var n in sites)
        {
            int k=backbone[n.X,n.Y];
            if(k==0) continue;
            var p=C(n);
            for (int x=p.X-((k&L)!=0 ? 4 : 2); x<=p.X+((k&R)!=0 ? 4 : 2); x++)
            {
                if(x<2 || x>=W-2) continue;
                // Wet walls are sealed by a different pass. The approach
                // always enters a pool from its dry side or upper shaft.
                if (Shape[x,p.Y+1]==Rock.Pool) continue;
                Foot(x,p.Y+Drift(x,p.Y));
            }
        }
        for(int x=Math.Min(Mouth.X-1,RootNode.X-1);x<=Math.Max(Mouth.X+1,RootNode.X+1);x++) Foot(x,Mouth.Y);
        for(int x=Midpoint.X-1;x<=Midpoint.X+4;x++) Foot(x,Midpoint.Y);
        foreach(var p in Marks[2])for(int x=p.X-1;x<=p.X+1;x++) Foot(x,p.Y);
        for(int x=Source.X-1;x<=Source.X+1;x++)Foot(x,Source.Y);

        foreach(var n in sites)
        {
            if((backbone[n.X,n.Y]&D)==0) continue;
            var p=C(n);
            for (int j=p.Y-3;j<=p.Y+8;j++)
                for (int i=p.X-1;i<=p.X+1;i++)
                    Change(i,j,i==p.X ? Rock.Climber : Rock.Air);
        }
        // A rope from the high causeway lands on the dry bank, not above
        // a one-cell gap that forces a jump before the first dive.
        if((backbone[Source.X/8,Source.Y/8]&U)==0)
            for(int j=Source.Y-11;j<Source.Y;j++)Change(Source.X,j,Rock.Climber,1);
    }

    // A stricter, generation-only veto. Full 20x42 standing box at half-tile
    // X precision, one-tile walking steps, free hands on a continuous vine.
    // No jump, teleport, slope, fluid, ability, tool or passing through a
    // shaft wall is assumed. A separate live client/trek is still needed.
    bool SupportedWalk()
    {
        const byte Clear=1, Foot=2, Grip=4;
        var masks=new byte[2*W,H];
        var ready=new Queue<(int u,int y,byte mode)>();
        var seen=new byte[2*W,H];
        byte At(int u,int y)
        {
            if(u<4 || u>=2*W-4 || y<3 || y>=H-2)return 0;
            if(masks[u,y]!=0)return masks[u,y];
            int lo=(u*8-10)>>4, hi=(u*8+9)>>4;
            byte mask=Clear;
            for (int x=lo;x<=hi;x++)
            {
                for(int v=y-2;v<=y;v++)
                    if(Shape[x,v] is not (Rock.Air or Rock.Climber))
                        return masks[u,y]=8;
                if(Shape[x,y+1]==Rock.Bank)mask|=Foot;
            }
            if((u&1)==1 && Shape[u/2,y-1]==Rock.Climber)mask|=Grip;
            return masks[u,y]=mask;
        }
        void Reach(int u,int y,byte mode)
        {
            if((At(u,y)&mode)==0 || (seen[u,y]&mode)!=0)return;
            seen[u,y]|=mode; ready.Enqueue((u,y,mode));
        }
        // A 20 px wide box can appear to stand while resting on two pixels
        // of the adjacent lip. The landing marker itself must bear weight:
        // the miner should be safe on the exact axis of the opened cap.
        if(Shape[Mouth.X,Mouth.Y+1]!=Rock.Bank)
            { Reject="overhanging mouth";return false; }
        Reach(2*Mouth.X+1,Mouth.Y,Foot);
        while(ready.TryDequeue(out var k))
        {
            if(k.mode==Grip) { Reach(k.u,k.y-1,Grip); Reach(k.u,k.y+1,Grip); }
            for(int dy=-1;dy<=1;dy++)
            {
                int row=k.y+dy, high=Math.Min(row,k.y);
                byte alt=k.mode==Grip ? Foot : Grip;
                if((At(k.u,high)&Clear)==0)continue;
                Reach(k.u,row,alt);
                for(int sign=-1;sign<=1;sign+=2)
                    for(int dist=1;dist<=6;dist++)
                    {
                        int u=k.u+sign*dist;
                        if((At(u,high)&Clear)==0)break;
                        if(k.mode==Foot && dist==1) Reach(u,row,Foot);
                        Reach(u,row,alt);
                    }
            }
        }
        bool Has(Point p) => (seen[2*p.X+1,p.Y]&Foot)!=0;
        if(!Has(Midpoint)) { Reject="dry ridge";return false; }
        if(!Has(Source)) { Reject="dry bank";return false; }
        if(!Marks[2].TrueForAll(Has)) { Reject="dry ribs";return false; }
        return true;
    }

    bool Feather(int x,int y,int k)
    {
        if (!AirSafe(x,y)) return false;
        int d=3+(int)(1.43*(1+Math.Sin(x*.29+y*.17+k)))+Hash(x/2,y/3,k)%2;
        return Usable(x-d,y) && Usable(x+d,y) && Usable(x,y-d) && Usable(x,y+d);
    }

    // A second, lower strand of the sea seeks out long undisturbed bands
    // below airborne grottos. Each cross-section is shaped by the available
    // depth. Ridges, shallow shelves and fully submerged vaults share one
    // physically level surface. Exclude the primary walk and its approach.
    void HangingLakes()
    {
        int count=H>=384 ? 3 : 2;
        for(int lane=0;lane<count;lane++)
        {
            int y=(int)(H*(.394f+.19f*lane/(count-1))) + Hash(lane,H,28)%7;
            int depth=Math.Clamp(H/15,15,27);
            int width=0;
            for(int x=3;x<W-1;x++)
            {
                bool available=x<W-4;
                for(int z=y-8;z<=y+depth+3 && available;z++)
                {
                    int cx=x/8, cy=z/8;
                    if (!AirSafe(x,z) || main[cx,cy] || Shape[x,z] is Rock.Pool or Rock.Climber ||
                        Whale.Contains(x,z)) available=false;
                }
                foreach (var b in pools)
                    if (x>=b.Lip.X-6 && x<=b.Lip.X+b.Length+4 && y+depth+4>=b.Lip.Y-16 &&
                        y-8<=b.Lip.Y+b.Depth+4) available=false;
                if (available) { width++; continue; }
                if (width>=19) WetRift(x-width+1,x-2,y,depth);
                width=0;
            }
        }
    }

    void WetRift(int left,int right,int line,int depth)
    {
        int width=right-left+1;
        float phase=Hash(left,line,531)%170;
        for(int i=left;i<=right;i++)
        {
            int edge=Math.Min(i-left,right-i);
            int deep=Math.Max(0,Math.Min((edge-1)*2,(int)(depth*(.8f+.18f*MathF.Sin(phase+i*.127f)))))
                - Hash(i,line,421)%2;
            if (edge>=4 && edge<width*.24f) deep=Math.Max(4,deep-2);
            int vault=-3-(int)(2.5f*MathF.Sin(i*.23f+phase))-Hash(i,line,19)%2;
            if (width>38 && edge>12 && MathF.Sin(phase+i*.184f)>.51f)
                vault=Math.Min(deep-6,(int)(MathF.Sin(phase+i*.184f)*6));
            if (edge<5) vault=-4;
            for(int j=Math.Min(-1,vault);j<=depth+2;j++)
                Change(i,line+j,j<vault || j>deep ? Rock.Bank : j<=0 ? Rock.Air : Rock.Pool,1);
            if (vault>=0)
                for(int j=vault-2;j<vault;j++) Change(i,line+j,Rock.Bank,1);
        }
    }

    // The seafloor is not a rectangular arena. Pockets that can settle below
    // the nearest spill level become continuous channels. A dry opening forces
    // the tile directly above it and both side neighbours to stay dry, not the
    // tile below it. Follow the reverse drainage graph until it stops changing.
    void Tides()
    {
        var dry=new bool[W,H];
        var wave=new Queue<Point>();
        void Protect(int x,int y)
        {
            if ((uint)x>=W || (uint)y>=H || dry[x,y] || Shape[x,y] is Rock.Bank or Rock.Keep or Rock.Pool) return;
            dry[x,y]=true; wave.Enqueue(new Point(x,y));
        }

        for (int x=1;x<W-1;x++)
        for (int y=1;y<H-1;y++)
        {
            Rock v=Shape[x,y];
            if (v is Rock.Keep or Rock.Bank or Rock.Pool) continue;
            if (Belt[x,y]!=1 || v==Rock.Climber ||
                y < H*.35 + 5*Math.Sin(x*.023) || y>H*.686) Protect(x,y);
        }
        foreach (Point n in sites)
        {
            if (!main[n.X,n.Y]) continue;
            Point p=C(n);
            for (int x=p.X-4;x<=p.X+4;x++)
            {
                if (x<1 || x>=W-1) continue;
                int at=p.Y+Drift(x,p.Y);
                for (int dy=-4;dy<=1;dy++) Protect(x,at+dy);
            }
        }
        foreach (Point anchor in new[] { Mouth,Midpoint,Heart,Source })
            for (int x=anchor.X-6;x<=anchor.X+6;x++)
                for (int y=anchor.Y-7;y<=anchor.Y;y++) Protect(x,y);
        foreach (Bowl b in pools)
            for (int x=b.Lip.X-3;x<=b.Lip.X+b.Length+3;x++)
                for (int y=b.Lip.Y-16;y<=b.Lip.Y;y++) Protect(x,y);
        while (wave.TryDequeue(out var p))
        {
            Protect(p.X-1,p.Y); Protect(p.X+1,p.Y); Protect(p.X,p.Y-1);
        }

        // Fill all connected depressions. The subsequent conservation check
        // rejects the whole plan if a single cell could leak.
        for (int x=1;x<W-1;x++)
        for (int y=1;y<H-1;y++)
        {
            if (dry[x,y] || Shape[x,y]!=Rock.Air) continue;
            Shape[x,y]=Rock.Pool;
        }
        // Museum-scale water chambers need multiple readable air windows.
        // Only index surfaces with six wet cells below and dry headroom.
        for (int i=4;i<W-4;i++)
        for (int j=6;j<H-8;j++)
        {
            if (Shape[i,j]!=Rock.Air || Shape[i,j+1]!=Rock.Pool || Belt[i,j]!=1) continue;
            bool room=true;
            for (int a=i-1; a<=i+1 && room; a++)
            for (int b=-3;b<=6;b++)
                if (Shape[a,j+b]!=(b>0 ? Rock.Pool : Rock.Air)) { room=false; break; }
            if (!room || Marks[1].Count>=52) continue;
            var q=new Point(i,j);
            if (Marks[1].TrueForAll(m=>Range(q,m)>14)) Marks[1].Add(q);
        }
    }
}
