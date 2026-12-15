using System;
using Microsoft.Xna.Framework;
using Aftertides;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        sealed partial class TerminalProof
        {
            int wax, charge, accepted, aligned, peakPartial, choosing;
            Vector2 seal;
            bool parked;
            enum Printing { Approach, Cross, Return, Direct }
            Printing printing;
            static int Recipient => Convert.ToInt32(GetPass("Recipient"));
            static int Letter => Convert.ToInt32(GetPass("Letter"));

            void StartMail()
            {
                wax = trek.mode == "port20" ? 0 : 1;
                printing = trek.mode == "terminals" ? Printing.Approach : Printing.Direct;
                Check(Recipient == -1 && Letter == -1 && !Landfall.Has(19), "neither addressee has been preselected");
                trek.Write($"TREK-MAIL #20 prior=0x{Landfall.Passport:X5} choice={(wax == 0 ? "self" : "newcomer")} alignment={printing}");
            }

            Vector2 MailGoal(string kind, Vector2 guide)
            {
                Check(Letter == -1 && Recipient == (stage <= 3 ? -1 : wax) && !Landfall.Has(19),
                    "sealed address is provisional until real delivery");
                var p = trek.actor;
                if (kind == "Seal")
                {
                    var left = spot.X < guide.X ? spot : guide;
                    var right = spot.X < guide.X ? guide : spot;
                    float cx = ((Vector2)GetPass("Center")).X;
                    Check(left.X < cx && right.X > cx && right.X - left.X > 2 * radius,
                        "two physically distinct seals in world order");
                    Check(spot == left && guide == right, "left means self regardless of route direction");
                    choosing = ActiveStat("Elapsed");
                    charge = ActiveStat("Value");
                    seal = wax == 0 ? left : right;
                    if (trek.mode == "waxhold" && !parked)
                    {
                        parked = Math.Abs(p.Center.X - cx) <= 12 && p.velocity.Y == 0 &&
                            Math.Abs(p.velocity.X) < .4f && choosing >= 20;
                        if (!parked)
                            return (Vector2)GetPass("Center");
                    }
                    return seal;
                }
                if (kind != "Register")
                    return spot;
                charge = ActiveStat("Value");
                Check((spot.X < ((Vector2)GetPass("Center")).X) == (wax == 0),
                    "the selected addressee determines the matching half");
                if (printing == Printing.Approach && p.Center.X < spot.X - 85 &&
                    p.velocity.Y == 0 && ActiveStat("Elapsed") >= 0)
                    printing = Printing.Cross;
                float dx = printing switch { Printing.Approach => -120, Printing.Cross => 120, _ => 0 };
                return spot + new Vector2(dx, 0);
            }

            // If the last letter was high over the other seal, fly across the
            // wrong one. Land on the chosen side instead of following the boat.
            public bool ClearOtherSeal()
            {
                var p = trek.actor;
                if (trek.mode == "waxhold")
                {
                    float middle = ((Vector2)GetPass("Center")).X;
                    return !parked && Math.Abs(p.Center.X - middle) > 60 && p.Center.Y > seal.Y - 94 && p.velocity.Y > -1;
                }
                return Math.Abs(p.Center.X - seal.X) > 105 && p.Center.Y > seal.Y - 94 && p.velocity.Y > -1;
            }

            void ObserveMail(string kind, bool done)
            {
                var p = trek.actor;
                if (kind == "Seal" && done)
                {
                    bool press = p.velocity.Y > 1.2f && p.Center.Y < seal.Y;
                    bool hold = charge == 23 && Math.Abs(p.velocity.X) <= .4f && Math.Abs(p.velocity.Y) <= .6f;
                    Check(Recipient == wax && Letter == -1 && choosing >= 19 && (press || hold) &&
                        Vector2.DistanceSquared(p.Center, seal) <= radius * radius,
                        "a physical landing or full stationary hold chooses the specified seal");
                    if (trek.mode == "waxhold")
                        Check(parked && hold && !press, "choose by a 24-frame hold, no jump required");
                    Snapshot();
                    trek.Write($"TREK-SEAL #20 side={(wax == 0 ? "L" : "R")} recipient={Recipient} input={(press ? "press" : "hold")} at={p.Center / 16}");
                }
                if (kind != "Register")
                    return;
                float dx = Math.Abs(p.Center.X - spot.X);
                float dy = Math.Abs(p.Bottom.Y - spot.Y - 21);
                bool near = dx <= 29 && dy <= 50;
                aligned = near ? aligned + 1 : 0;
                int value = done ? 24 : ActiveStat("Value");
                if (!near)
                    Check(value == 0, "leaving the screen edge resets exposure on this frame");
                if (printing == Printing.Cross)
                {
                    peakPartial = Math.Max(peakPartial, value);
                    if (p.Center.X > spot.X + 40 && value == 0)
                    {
                        Check(peakPartial > 0 && peakPartial < 24, "partial exposure lost on crossing the frame");
                        printing = Printing.Return;
                        trek.Write($"TREK-REALIGN #20 partial={peakPartial} reset=0 dx={dx:F1}");
                    }
                }
                if (!done)
                    return;
                Check(limit == 24 && aligned >= 24 && charge == 23 && near &&
                    printing is Printing.Return or Printing.Direct && Letter == -1 && Recipient == wax,
                    "only 24 consecutive, physically aligned frames finish the negative");
                accepted = charge + 1;
                trek.Write($"TREK-REGISTER #20 held={accepted} at={p.Center / 16} dx={dx:F1} dy={dy:F1}");
            }

            void ConfirmMail()
            {
                Check(accepted == 24 && Letter == wax && (trek.mode != "terminals" || printing == Printing.Return),
                    "delivered letter retains chosen addressee, including zero");
                trek.Write($"TREK-DELIVERY #20 wax={Letter} uninterrupted={accepted} interrupted={peakPartial}");
            }
        }
    }
}
