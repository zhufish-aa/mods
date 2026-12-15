using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Aftertides;

internal sealed partial class Thalweg
{
    // Keep the unmodified perimeter of each surveyed square unless there is a
    // safe neighbour. Near the wall the last two possible cells are lining.
    bool AirSafe(int x,int y) => Usable(x-2,y-2) && Usable(x+2,y-2)
        && Usable(x-2,y+2) && Usable(x+2,y+2);
    void Change(int x,int y,Rock kind,int band = -1)
    {
        if (!Usable(x,y)) return;
        if (kind != Rock.Bank && !AirSafe(x,y)) return;
        Shape[x,y] = kind;
        if (band >= 0) Belt[x,y] = (byte)band;
    }
    void Carve(int x,int y,int a,int b,int phase)
    {
        // A swept cavity, not a row of identical discs. Scatter the chalk ends
        // along a slanted bedding plane; roof teeth never dictate clear height.
        float skew = (Hash(x,y,phase) % 11 - 5) * .08f;
        for (int u = -a; u <= a; u++)
        {
            double wave = .91 + .14*Math.Sin((x+u)*.25 + phase) + .09*Math.Sin((x+u)*.57);
            double falloff = Math.Sqrt(Math.Max(0,1 - u*u / (float)(a*a)));
            double ripple=.21*Math.Sin(.23*(x+u)+phase)+.115*Math.Cos(.11*(x+u)+phase*.37);
            int baseY = y + (int)(skew*u + b*ripple);
            int t = baseY - (int)(b * falloff * wave) + Hash(x+u,y,phase)%2;
            int bottom = baseY + (int)(b * falloff * (.68 + .22*Math.Cos((x+u)*.31)));
            for (int v = t; v <= bottom; v++) if (Feather(x+u,v,phase)) Change(x+u,v,Rock.Air);
        }
    }

    void Cavities()
    {
        double offset = (salt & 127) * .17;
        for (int i = 0; i < W; i++)
        {
            double a = H*.318 + Math.Sin(i*.025+offset)*H*.038 + Math.Sin(i*.071)*4;
            double b = H*.668 + Math.Sin(i*.032+offset)*H*.031 + Math.Sin(i*.117)*3;
            for (int j = 0; j < H; j++)
                Belt[i,j] = (byte)(j < a ? 0 : j < b ? 1 : 2);
        }
        foreach (Point n in glades)
        {
            Point p = C(n);
            int variant = Hash(p.X,p.Y,201), x = p.X, y = p.Y;
            if (Belt[x,y] == 0)
            {
                Carve(x,y-5,13+variant%15,6+(variant>>4)%9,42);
                if ((variant & 1) == 0) Carve(x-5,y,5+(variant>>5)%8,17,32);
            }
            else if (Belt[x,y] == 1)
            {
                Carve(x,y+4,20+variant%29,12+(variant>>3)%16,83);
                Carve(x+6,y-8,7+variant%13,7,12);
            }
            else
            {
                Carve(x,y-2,12+variant%15,9+(variant>>6)%13,29);
                Carve(x-10,y-8,10+variant%13,6,34);
            }
        }
        foreach (Point n in sites)
        {
            Point p = C(n);
            int paths = road[n.X,n.Y];
            if (paths == 0) continue;
            int k = Hash(n.X,n.Y,61);
            if ((paths & R) != 0) Carve(p.X+3,p.Y-3,7+k%4,5+k%6,4);
            if ((paths & D) != 0) Carve(p.X,p.Y+2,4+k%6,10+k%11,2);
        }

        foreach (Point n in sites)
        {
            int paths = road[n.X,n.Y];
            if (paths == 0) continue;
            Point p = C(n);
            int l = p.X - ((paths & L) != 0 ? 4 : 1);
            int r = p.X + ((paths & R) != 0 ? 4 : 2);
            // The main passage has walking ledges. Side galleries sometimes
            // lose an arch to erosion, asking for a jump or a placed platform.
            bool trunk = main[n.X,n.Y];
            if (!trunk) continue;
            for (int x = l; x <= r; x++)
            {
                int y = p.Y + Drift(x,p.Y);
                for (int j = y-4; j <= y; j++) Change(x,j,Rock.Air);
                int end = y+2+Hash(x,n.Y,96)%2;
                for (int j = y+1; j <= end; j++) Change(x,j,Rock.Bank);
            }
        }
        for (int cx = 0; cx < Columns; cx++)
        for (int cy = 0; cy < Rows; cy++)
        {
            if ((road[cx,cy] & D) == 0 || (road[cx,cy] & U) != 0) continue;
            int bottom = cy;
            bool trunk = false;
            while (bottom < Rows-1 && (road[cx,bottom]&D) != 0)
            {
                trunk |= main[cx,bottom]; bottom++;
            }
            trunk |= main[cx,bottom];
            Point a = C(cx,cy), b = C(cx,bottom);
            // Trunks always have a living handhold. In side fissures the vine
            // may end at a broken ledge; sometimes an entire hanging rock spur
            // has collapsed. Staggered shelves keep the descent recoverable.
            bool continuous = trunk || (b.Y-a.Y >= 28 && Hash(cx,cy,308)%7 == 0);
            if (!continuous && b.Y-a.Y>=16) continue;
            int signSide = Hash(cx,cy,43)%2 == 0 ? -1 : 1;
            for (int j = a.Y-4; j <= b.Y; j++)
            {
                for (int x = a.X-1; x <= a.X+1; x++) if (continuous || Feather(x,j,31)) Change(x,j,Rock.Air);
                if (continuous) Change(a.X,j,Rock.Climber);
                else if (j > a.Y && j < b.Y-4 && (j-a.Y) % 5 == 1) {
                    int ledge = (j-a.Y)/5;
                    int dir = ledge % 2 == 0 ? signSide : -signSide;
                    for (int d = 1; d < 4; d++)
                        Change(a.X+d*dir,j,Rock.Bank);
                }
            }
            if (trunk && b.Y - a.Y >= 16)
                ColumnsOfWater.Add(new Rectangle(a.X-1,a.Y-2,3,b.Y-a.Y+3));
            int sign = a.X-3;
            if (continuous && a.Y < H*.30 && sign > 3 && Room(new Rectangle(sign-1,a.Y-8,3,10))
                && Marks[0].Count < 20 && Marks[0].TrueForAll(old => Range(old,a)>30))
                Marks[0].Add(new Point(sign,a.Y));
        }
    }

    void Ledge(Point p, int band, int clearance)
    {
        // Shift a ropeladder landing one cell, never block the vine itself.
        for (int x = p.X-1; x <= p.X+1; x++)
        {
            for (int y = p.Y-clearance+1; y <= p.Y; y++)
                Change(x,y,Shape[x,y] == Rock.Climber ? Rock.Climber : Rock.Air,band);
            for (int y = p.Y+1; y <= p.Y+2; y++) Change(x,y,Rock.Bank,band);
        }
    }

    void FillBowl(Bowl b)
    {
        int l = b.Lip.X, y = b.Lip.Y, length = b.Length;
        bool linked = Shape[l,y-15] == Rock.Climber || Shape[l,y-14] == Rock.Climber;
        var vents = new List<int>{11};
        for (int a = 29; a < length - 3; a += 17) vents.Add(a);
        for (int j = y-8; j <= y+2; j++)
            for (int x = l-2; x <= l+2; x++)
                Change(x,j,j <= y ? Rock.Air : Rock.Bank,1);
        // A continuously sealed two-block cup. A straight air column rises
        // above every vent. Between columns, limestone arches dip 3-5 tiles
        // into the water, putting an actual ceiling over the swimmer's head.
        for (int i = 0; i <= length + 1; i++)
        {
            int depth = Math.Min(b.Depth,Math.Min((i-1)*2,(length-i-1)*2));
            if (i == 1 || i == 0 || i >= length-1) depth = 0;
            else depth = Math.Max(1,depth - (int)(1.5f*(Math.Sin(i*.34)+1)));
            int nearest = 999;
            foreach (int vent in vents) nearest = Math.Min(nearest,Math.Abs(i-vent));
            if (nearest <= 2) depth = b.Depth;
            int roof = -4 - (int)(4*Math.Max(0,1-nearest/7f)) - Hash(l+i,y,89)%2;
            bool open = i <= 4 || i >= length - 3 || nearest <= 5;
            if (!open && i >= 15 && i < vents[^1]-5)
                roof = Math.Min(4, Math.Min(depth-5,(nearest - 5)*2));
            for (int j = Math.Min(roof,-3); j <= b.Depth+2; j++)
            {
                Rock kind = j < roof ? Rock.Bank : j <= 0 ? Rock.Air : j <= depth ? Rock.Pool : Rock.Bank;
                // Ceiling over a submerged arch may never spring a leak from
                // underneath if an earlier side gallery passed through here.
                Change(l+i,y+j,kind,1);
            }
            for (int j = roof-2; j < roof; j++) Change(l+i,y+j,Rock.Bank,1);
        }
        // A bypass, not a teleporter. Follow the high shelf above the arch or
        // climb down the living ropes and swim through its wavering shadow.
        int alt = y-11;
        for (int i = 1; i <= length; i++)
        {
            for (int dy = -4; dy <= 0; dy++) Change(l+i,alt+dy,Rock.Air,1);
            Change(l+i,alt+1,Rock.Bank,1);
        }
        foreach (int i in new[] { 0, length })
        {
            for (int j = (i == 0 && linked) ? alt-4 : alt-2; j <= y; j++)
            {
                for (int q = -1; q <= 1; q++) Change(l+i+q,j,q==0 && j < y ? Rock.Climber : Rock.Air,1);
            }
        }
        foreach (int i in vents) Marks[1].Add(new Point(l+i,y));
    }

    void FillWhale()
    {
        int floor = Whale.Bottom - 1;
        for (int i = 0; i < Whale.Width; i++)
        {
            int x = Whale.X+i;
            float t = i/(float)(Whale.Width-1);
            // Keep the original cutout's skull, spine and tail uncovered. A
            // raised roof follows the *body*, not the rectangle of the atlas.
            float ridge = MathF.Max(0f,.76f-MathF.Abs(t-.47f)*1.82f);
            float side = (t-.5f)*(t-.5f)*4;
            float tooth = MathF.Sin(i*.37f)+.77f*MathF.Sin(i*.82f);
            int ceiling = Whale.Top - 1 +
                (int)(Whale.Height * (.235f*side-.09f*ridge) + tooth);
            int relief = i > 4 && i < Whale.Width-5 ? (int)Math.Round(Math.Sin(i*.27f)) : 0;
            foreach (int m in new[]{14,47,79})
                if (Math.Abs(i-Whale.Width*m/100)<=3) relief=0;
            for (int j = ceiling; j <= floor+relief; j++) Change(x,j,Rock.Air,2);
            for (int j = floor+relief+1; j <= floor+4; j++) Change(x,j,Rock.Bank,2);
            for (int j = ceiling-2; j < ceiling; j++) Change(x,j,Rock.Bank,2);
        }
        Marks[2].Add(Heart);
        Marks[2].Add(new Point(Whale.X + Whale.Width * 47 / 100,floor));
        Marks[2].Add(new Point(Whale.X + Whale.Width * 79 / 100,floor));
    }

    void CloseSkin()
    {
        // Any open cell is two cells from a protected boundary. Enclose the
        // perimeter, not the entire survey rectangle. Original stone, ores and
        // caves in unselected gaps underneath the footprint remain untouched.
        for (int i = 2; i < W-2; i++)
            for (int j = 2; j < H-2; j++)
            {
                if (Shape[i,j] is Rock.Keep or Rock.Bank) continue;
                for (int x = i-2; x <= i+2; x++)
                    for (int y = j-2; y <= j+2; y++)
                        if (Shape[x,y] == Rock.Keep && Usable(x,y)) Shape[x,y] = Rock.Bank;
            }
    }

    bool Walkable(int x,int y)
    {
        if (x < 1 || y < 3 || x >= W-1 || y >= H-1) return false;
        for (int i = x; i <= x+1; i++)
            for (int j = y-2; j <= y; j++)
                if (Shape[i,j] is not (Rock.Air or Rock.Climber)) return false;
        return true;
    }
    bool Check()
    {
        int l = W, r = 0, t = H, b = 0;
        for (int x = 1; x < W-1; x++)
            for (int y = 1; y < H-1; y++)
            {
                Rock k = Shape[x,y];
                if (k == Rock.Keep) continue;
                l = Math.Min(l,x); r = Math.Max(r,x);
                t = Math.Min(t,y); b = Math.Max(b,y);
                Area++;
                if (k != Rock.Bank) Volume++;
                if (k == Rock.Climber) Ropes++;
                if (k != Rock.Pool) continue;
                Water++;
                if (Shape[x-1,y] is not (Rock.Pool or Rock.Bank) ||
                    Shape[x+1,y] is not (Rock.Pool or Rock.Bank) ||
                    Shape[x,y+1] is not (Rock.Pool or Rock.Bank))
                    { Reject = "leaky pool"; return false; }
            }
        Bounds = new Rectangle(l,t,r-l+1,b-t+1);
        if (Volume < W*H*.082 || Area < W*H*.135 || Bounds.Width < W*.57 ||
            Bounds.Height < H*.71 || Water < 135 || Ropes < 40) { Reject = "extent"; return false; }
        if (!Walkable(Mouth.X,Mouth.Y)) { Reject = "headroom"; return false; }
        // Full player width and height; this rejects isolated caverns or
        // corridors too narrow to pass. Actual physics is validated separately.
        var open = new Queue<Point>();
        var seen = new bool[W,H];
        seen[Mouth.X,Mouth.Y] = true; open.Enqueue(Mouth);
        while (open.TryDequeue(out var p))
            foreach (Point d in Dir)
            {
                int x = p.X + d.X, y = p.Y + d.Y;
                if (seen[x,y] || !Walkable(x,y)) continue;
                seen[x,y] = true; open.Enqueue(new Point(x,y));
            }
        foreach (Point p in new[] { Midpoint,Source,Heart })
            if (!seen[p.X,p.Y] || Shape[p.X,p.Y+1] != Rock.Bank)
                { Reject = p == Midpoint ? "midpoint" : p == Source ? "spring" : "heart"; return false; }
        Marks[0].RemoveAll(p => !seen[p.X,p.Y]);
        if (ColumnsOfWater.Count==0) { Reject="no updraft";return false; }
        if (ColumnsOfWater.Count > 48) ColumnsOfWater.RemoveRange(48,ColumnsOfWater.Count-48);
        return true;
    }
    internal bool Design(int inlet)
    {
        if (!Landmarks(inlet)) return false;
        Cavities();
        foreach (Bowl b in pools) FillBowl(b);
        FillWhale();
        Marks[0].RemoveAll(p => Range(p,Mouth) < 16);
        Marks[0].Insert(0,Mouth);
        for (int i=Math.Min(Mouth.X,RootNode.X); i<=Math.Max(Mouth.X,RootNode.X);i++)
        {
            for (int y=Mouth.Y-5;y<=Mouth.Y;y++) if (Shape[i,y]!=Rock.Climber) Change(i,y,Rock.Air,0);
            if (Math.Abs(i-RootNode.X)>1) Change(i,Mouth.Y+1,Rock.Bank,0);
        }
        foreach (var p in Marks[0]) Ledge(p,0,8);
        Ledge(Midpoint,1,7); Ledge(Source,1,8);
        HangingLakes();
        RestoreWalk();
        Tides();
        CloseSkin();
        // OpenCrown is written after the bedrock. In that physical footprint
        // a climbing tile would later be cleared (or buried under a collar).
        // Check the final intersection before claiming a usable path.
        if(testShaft!=null)
        {
            int half=Fissure?1:2;
            for(int x=Mouth.X-half;x<=Mouth.X+half;x++)
            for(int y=0;y<=Mouth.Y;y++)
            {
                if(Math.Abs(x-Mouth.X)==2 && y>=Mouth.Y-6)continue;
                if(Shape[x,y]==Rock.Climber && main[x/Scale,y/Scale])
                    { Reject="ladder under well";return false; }
                if(Shape[x,y]==Rock.Climber)Shape[x,y]=Rock.Air;
            }
        }
        if (!Check() || !SupportedWalk()) return false;
        Reject = null;
        return true;
    }
}
