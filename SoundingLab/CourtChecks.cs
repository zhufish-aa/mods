using System;
using Microsoft.Xna.Framework;
using Terraria;
namespace SoundingLab;

public sealed partial class Probe { CourtRun currentCourt; }

internal sealed class CourtRun : IDisposable
{
    public CourtRun(string log, string label, string key, int lane, Action<string> write, Type tideFx, int shift) {}
    public void Begin(int k, Player actor) {}
    public void Control(ref int horizontal, ref bool rising) {}
    public Vector2 Aim(Vector2 lead) => lead;
    public void Sample(NPC boss) {}
    public void ForeStart() {}
    public void ForeEnd() {}
    public void BackStart() {}
    public void BackEnd() {}
    public void Dispose() {}
}
