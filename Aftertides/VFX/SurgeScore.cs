using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // Accents are taken from each actual chart, not from an approximation.
    static bool Downbeat(int id,int tick,int phase)
    {
        if(tick<0)return false;
        bool ex=Main.expertMode;
        switch(id)
        {
            // S is setup. A delayed strand reaches its first dangerous
            // update at S+Clock-1 (it was already Age=1 on S). Never
            // recoil on S just because the audio Pulse was played there.
            case >=0 and <=4: return TideLord.FirstBar(id,tick,phase,ex);
            case >=5 and <=9: return TideLord.HighBar(id,tick,phase,ex);
            case >=10 and <=12:return TideLord.CanticleBeat(id,tick,phase);
            case >=13 and <=15: return TideLord.MasqueBar(id,tick,phase);
            case >=16 and <=18:return TideLord.ZenithBar(id,tick,phase);
            case 19:return TideLord.MiraneAccent(tick,phase);
        }
        return false;
    }
    // Reconstructed, not integrated: rendering the same world tick twice cannot
    // advance an animation or re-run gameplay. No per-NPC allocations.
    readonly struct Accent
    {
        internal readonly int Age,Lead;
        internal readonly float Load,Push,Unfold,Dissolve,Force;
        internal Accent(int id,int tick,int phase,float pulse,int rest=-1)
        {
            int a=1000,f=1000;
            if(tick>=0){
                for(int j=0;j<=28;j++)if(tick-j!=rest&&Downbeat(id,tick-j,phase)){a=j;break;}
                for(int j=1;j<=16;j++)if(tick+j!=rest&&Downbeat(id,tick+j,phase)){f=j;break;}
            }
            Age=a;Lead=f;
            Load=EaseInCubic(1-f/17f);
            Push=1-EaseInOutQuint(a/13f);
            if(id==19)Push=Max(Push,Unit(pulse)*.52f);
            Unfold=EaseOutExpo(a/17f);
            Dissolve=EaseInOutQuint((a-7)/20f);
            // The shoulders can gather before a release. The full painted
            // profile is reserved for Push; Load alone cannot switch it on.
            Force=Max((id==19?1:.37f)*Load,Push);
        }
    }
}

