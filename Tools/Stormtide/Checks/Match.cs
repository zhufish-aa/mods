using System;
using System.Globalization;
using System.IO;
using System.Text.Json;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

// Matched replays use only inputs. Neither positions nor timings from
// the recording feed the simulation. The release build has no trace calls.
public sealed partial class Studio
{
    sealed class Witness
    {
        readonly string[] moves;
        readonly int[][][] boxes;
        readonly int serial;
        readonly int excerpt;
        int samples;
        internal Witness(string source,int id)
        {
            serial=id;
            string file=Path.Combine(source,"w"+id);
            moves=File.ReadAllLines(file+".csv");
            boxes=JsonSerializer.Deserialize<int[][][]>(File.ReadAllText(file+".boxes"));
            excerpt=ReadNum("MATCH_TICKS",0);
            Check(excerpt==0 || excerpt==boxes.Length,"wrong length for matching excerpt");
            Check(moves.Length==boxes.Length+1 && boxes.Length>0 &&
                moves[0]=="tick,phase,count,move,frame,actorX,actorY,vx,vy,face,playerX,playerY,health,shots",
                "invalid recording "+file);
            Check(JsonSerializer.Deserialize<int[][]>(File.ReadAllText(file+".hurt")).Length==0,
                "expected a clean flight");
        }
        internal void Compare(int tick,NPC n,int[][] live)
        {
            if(excerpt>0 && tick>=excerpt)return;
            Check(tick<boxes.Length,$"flight {serial} longer than recording");
            string[] m=moves[tick+1].Split(',');
            int I(int i)=>int.Parse(m[i],CultureInfo.InvariantCulture);
            float F(int i)=>float.Parse(m[i],CultureInfo.InvariantCulture);
            int count=0;
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is StormHazard)++count;
            Check(m.Length==14 && tick==I(0) && n.ai[1]==I(1) &&
                State(n,"Count")==I(2) && State(n,"MoveIndex")==I(3) && State(n,"Frame")==I(4) &&
                n.spriteDirection==I(9) && sailor.statLife==I(12) && count==I(13),
                $"flight {serial} t{tick} changed action, health or live projectile count");
            // The film contains camera-local coordinates printed to two decimals.
            var d=n.Center-sailor.Center;
            Check(Math.Abs(d.X-(F(5)-F(10)))<.011f && Math.Abs(d.Y-(F(6)-F(11)))<.011f &&
                Math.Abs(n.velocity.X-F(7))<.006f && Math.Abs(n.velocity.Y-F(8))<.006f,
                $"flight {serial} t{tick} changed relative position or velocity");
            var film=boxes[tick];
            Check(live.Length==film.Length && live.Length>0 && live[0][0]==0 && film[0][0]==0,
                $"flight {serial} t{tick} changed active hazards");
            // Cancel camera scroll by matching rectangles relative to the
            // player's top left. AABB samples identify the contributing
            // projectiles. The actual curved/line hit tests run in game.
            int x=live[0][1]-film[0][1], y=live[0][2]-film[0][2];
            for(int k=0;k<live.Length;k++) {
                var a=live[k]; var b=film[k];
                Check(a.Length==5 && b.Length==5 && a[0]==b[0] &&
                    a[1]-b[1]==x && a[2]-b[2]==y && a[3]==b[3] && a[4]==b[4],
                    $"flight {serial} t{tick} actor/shot {k} changed bounds");
                if(a[0]==3)samples++;
            }
        }
        internal void Finish(int ticks)
        {
            Check((excerpt>0?ticks>=excerpt:ticks==boxes.Length) && samples>0,"incomplete recording comparison");
            Log($"Match {serial} {boxes.Length} ticks {samples} armed projectile samples");
        }
    }
}
