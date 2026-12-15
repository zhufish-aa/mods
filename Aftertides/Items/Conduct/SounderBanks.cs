using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// Read only the actual conducted fish. No forecast, no prediction from target AI,
// no projectile searches in draw and no retained game objects across worlds.
public sealed partial class WakeFriend
{
    readonly record struct Entry(int IndexPlusOne,int Identity);
    static readonly Entry[] LeaderOf=new Entry[Main.maxPlayers];
    void LeadCurrent(){
        // Keep this pair of integers even in a headless world. No client
        // graphics are touched, and draw-only mirrors may read an AI snapshot.
        if(Slot==27&&(uint)Projectile.owner<LeaderOf.Length)
            LeaderOf[Projectile.owner]=new(Projectile.whoAmI+1,Projectile.identity);
    }
    KeelWake OtherBank(){
        int owner=Projectile.owner;
        if((uint)owner>=LeaderOf.Length||Slot!=27||concert?.Claimed==true)return default;
        var entry=LeaderOf[owner];
        int id=entry.IndexPlusOne-1;
        if((uint)id>=Main.maxProjectiles||id==Projectile.whoAmI)return default;
        var p=Main.projectile[id];
        if(p is not {active:true}||p.identity!=entry.Identity||p.type!=Projectile.type||
            p.owner!=owner||p.ModProjectile is not WakeFriend {Slot:27} first||
            first.concert?.Claimed!=true)return default;
        return first.concert.Bank();
    }
}

internal sealed partial class Lead
{
    internal KeelWake Bank(){
        if(Age<=7||Age>=Settle+6)return default;
        float rise=EaseInCubic(U(Age,7,13));
        float recede=1-EaseInOutQuint(U(Age,Settle,Settle+6));
        float returnLoad=EaseInOutQuint(U(Age,25,Throw));
        float crest=FoldOut(Settle-2,5)*returnLoad;
        float cover=rise*recede*(.47f+.26f*crest);
        // Heel is upstream of the visible tooth, on the already measured side.
        bool back=Age>=Throw-1;
        float face=back?-heading:heading;
        var fore=Hot?(To-From).SafeNormalize(new Vector2(face,0)):new Vector2(face,0);
        var above=Normal(fore)*((back&&Route==1)?face:-face);
        var heel=At-fore*(10+6*crest)+above*(4+6*crest);
        var end=heel-fore*(11+8*crest)+above*(4+6*crest);
        // This tongue follows only the recent path; it never samples Lash(u+du).
        var drag=Hot&&trail>1?wake[System.Math.Min(2,trail-1)]-here:Vector2.Zero;
        float len=drag.LengthSquared();
        if(len>40*40)drag*=40/Sqrt(len);
        return new KeelWake(At+fore*7,end+drag*.49f,36+8*crest,cover);
    }
}

// Sparse cross section in the existing screen-space page. Alpha is smooth over
// the whole interval to keep individual strokes connected and the dark ground
// behind actual incoming warnings. A default sample changes no pixels.
internal readonly struct KeelWake
{
    readonly Vector2 start,axis;
    readonly float along,square,amplitude;
    internal bool Active=>amplitude>0;
    internal KeelWake(Vector2 from,Vector2 to,float radius,float strength){
        start=from;
        axis=to-from;
        float length=axis.LengthSquared();
        along=length>.001f?1/length:0;
        square=radius>0?1/(radius*radius):0;
        amplitude=PrimitiveTrail.Finite(from)&&PrimitiveTrail.Finite(to)&&
            float.IsFinite(strength+length+square)&&square>0?Min(.75f,Max(0,strength)):0;
    }
    internal float Read(Vector3 p){
        if(!Active)return 0;
        Vector2 d=new Vector2(p.X,p.Y)-start;
        d-=axis*Unit(Vector2.Dot(d,axis)*along);
        float x=1-d.LengthSquared()*square;
        return x>0?amplitude*x*x*(3-2*x):0;
    }
}

internal static partial class TideFX
{
    // Scope begins after the fish itself, birth spark and foreground impact.
    // It cannot touch another slot, a spark queue, or a prior/future draw call.
    internal readonly ref struct Banks
    {
        readonly KeelWake shade;
        readonly int begin;
        readonly uint frame;
        internal Banks(KeelWake bank){
            shade=bank;frame=Main.GameUpdateCount;
            begin=tick==frame?top:0;
        }
        public void Dispose(){
            if(!shade.Active||frame!=tick||frame!=Main.GameUpdateCount)return;
            for(int k=begin;k<top;k++){
                ref readonly var d=ref entries[k];
                if(d.shape!=Sigil.NoiseRibbon&&d.shape!=Sigil.ChoirKeel&&d.shape!=Sigil.ChoirGear)continue;
                int first=d.head,last=first+d.count;
                if(d.flow.W==1&&d.shape==Sigil.NoiseRibbon){
                    for(int i=first;i+1<last;i+=2){
                        var a=page[i].Position;var b=page[i+1].Position;
                        float m=shade.Read((a+b)*.5f);
                        Yield(i,Max(shade.Read(a),m));
                        Yield(i+1,Max(shade.Read(b),m));
                    }
                }else{
                    float dot=d.count==4?shade.Read((page[first].Position+page[last-1].Position)*.5f):0;
                    for(int i=first;i<last;i++)Yield(i,Max(dot,shade.Read(page[i].Position)));
                }
            }
        }
        static void Yield(int i,float amount){
            if(amount<=0)return;
            var paint=page[i].Color;
            paint.A=(byte)(paint.A*(1-amount)+.5f);
            page[i].Color=paint;
        }
    }
}
