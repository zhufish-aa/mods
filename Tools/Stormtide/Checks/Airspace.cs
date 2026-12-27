using System;
using System.IO;
using System.Reflection;
using Terraria;
using Aftertides;

namespace HarbourCheck;

// Telemetry only. A bolt is counted once if its centre lies in a
// 1536 x 864 viewport centred on the player. Wind chests, jaws, beams,
// falling bodies, unarmed projectiles and scenery are excluded. Count
// *occupied heights*, not a bounding box joining two distant pellets.
public sealed partial class Studio
{
    sealed class Airspace : IDisposable
    {
        readonly StreamWriter report;
        int sample=-1,bandMask,leftMask,rightMask,touched,birth,harmful,total;
        int left,right,reach,announced,immediate;
        // Read the same arming policy as the shipped projectile. A
        // first active frame after a visible countdown is a different
        // event from a hit on an unannounced muzzle flash.
        static readonly FieldInfo Windup=typeof(StormHazard).GetField("Warning",All);
        static readonly PropertyInfo Ground=typeof(StormRound).GetProperty("AlongGround",All);
        readonly int[] oilSteps=new int[3];
        public string Oil => $"oil {oilSteps[0]}/{oilSteps[1]}/{oilSteps[2]}";
        readonly int number;
        public Airspace(string folder,int id,int p,int side,int route)
        {
            number=id;
            Directory.CreateDirectory(folder);
            report=new StreamWriter($"{folder}/{id}-{p}-{(side<0?"L":"R")}-{route}.csv");
            report.WriteLine("elapsed,action,shots,rows,left,right,opposed,extent,close,new,spawnHits,warned,newMuzzleHits");
        }
        public void Start(int tick)
        {
            sample=tick;bandMask=leftMask=rightMask=touched=birth=harmful=total=left=right=reach=announced=immediate=0;
        }
        public void Measure(Projectile q,StormHazard h,Player player,bool armed)
        {
            if(h is not StormRound and not TimeGrain)return;
            // Test the fronts on either side of the impact even when
            // outside the measurement viewport. They become dangerous on
            // the third segment if there's still ground beneath them.
            if(number==12 && h is StormRound && q.ai[2]>=0 && q.ai[2]<=2 && (bool)Ground.GetValue(h)){
                int i=(int)q.ai[2];
                Check(armed==(i==2),$"oil timing at tick {sample}, segment {i}, armed {armed}");
                oilSteps[i]++;
            }
            // Check both steps even outside the camera. The viewport
            // restriction applies only to the counts in the CSV.
            if(q.ai[2] is 0 or 1 && armed)
                Check((int)Windup.GetValue(h)>0,$"unannounced shot armed at {sample}, segment {q.ai[2]}");
            var offset=q.Center-player.Center;
            if(Math.Abs(offset.X)>=768 || Math.Abs(offset.Y)>=432)return;
            if(q.ai[2]==0) {
                birth++;
                bool warned=(int)Windup.GetValue(h)>0;
                if(warned)announced++;
                if(armed && h.Colliding(q.Hitbox,player.Hitbox)==true) {
                    harmful++;
                    if(!warned)immediate++;
                }
            }
            if(!armed)return;
            int row=(int)((offset.Y+432)/96);
            int bit=1<<Math.Clamp(row,0,8);
            bandMask|=bit;
            total++;
            if(offset.X<0){leftMask|=bit;left++;}
            else {rightMask|=bit;right++;}
            reach=Math.Max(reach,(int)Math.Abs(offset.X));
            if(offset.LengthSquared()<120*120)touched++;
        }
        public void Save(int move)
        {
            int Bits(int x)=>System.Numerics.BitOperations.PopCount((uint)x);
            report.WriteLine($"{sample},{move},{total},{Bits(bandMask)},{left},{right},{Bits(leftMask&rightMask)},{reach},{touched},{birth},{harmful},{announced},{immediate}");
        }
        public void Dispose()=>report.Dispose();
    }
}
