using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    // Only constructed inside the isolated, no-remote-player checks. Use the
    // same encoder and FNA read-back as the main combat lab. One row in a
    // sidecar is one decoded movie frame, never a subsample of the action.
    sealed class WildTake:IDisposable
    {
        readonly Probe lab;
        readonly bool enabled=Environment.GetEnvironmentVariable("AFTERTIDES_WILD_TAKE")=="1";
        internal bool Enabled=>enabled;
        StreamWriter notes;
        string channel,cut;
        int from,previous=-1;
        internal bool Active=>cut!=null;
        internal Vector2? WorldMark;
        internal WildTake(Probe owner)=>lab=owner;
        internal void Begin(string reel,string action)
        {
            if(!enabled)return;
            End();
            if(channel!=reel)
            {
                Dispose();
                lab.OpenMovie(reel,60);
                channel=reel;
                notes=new StreamWriter(Path.Combine(Log,reel+".tsv"),false,new UTF8Encoding(false));
                notes.WriteLine("frame\tpart\ttick\tstate\tclock\tx\ty\tplayerX\tplayerY\tframeY\tshotX\tshotY\tflash");
            }
            from=lab.captured;previous=-1;cut=action;WorldMark=null;
        }
        internal void Add(int tick,NPC subject,Projectile shot,int flash)
        {
            if(!Active)return;
            if(previous>=0&&tick!=previous+1)
                throw new Exception($"Nonconsecutive capture {channel} {cut} previous={previous} tick={tick}");
            if(T.GameUpdateCount!=(uint)tick)throw new Exception("unmatched in-engine clock");
            int index=lab.captured;
            lab.Frame();
            Vector2 hero=lab.actor.Center-T.screenPosition;
            Vector2 body=WorldMark.HasValue?WorldMark.Value-T.screenPosition:
                subject==null?hero:subject.Center-T.screenPosition;
            Vector2 bolt=shot==null?new Vector2(-1):shot.Center-T.screenPosition;
            notes.WriteLine(FormattableString.Invariant($"{index}\t{cut}\t{tick}\t{subject?.ai[0]??-1}\t{subject?.ai[1]??-1}\t{body.X:F3}\t{body.Y:F3}\t{hero.X:F3}\t{hero.Y:F3}\t{subject?.frame.Y??-1}\t{bolt.X:F3}\t{bolt.Y:F3}\t{flash}"));
            previous=tick;
        }
        internal void End()
        {
            if(!Active)return;
            lab.Write($"REEL {channel} {cut} [{from},{lab.captured}) consecutive frames at 60 Hz");
            cut=null;
        }
        public void Dispose()
        {
            if(channel==null)return;
            End();
            try{notes?.Dispose();}
            finally
            {
                notes=null;channel=null;
                lab.FinishMovie();
            }
        }
    }
}
