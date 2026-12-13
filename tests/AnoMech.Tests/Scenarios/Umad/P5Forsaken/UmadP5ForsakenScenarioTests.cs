using AnoMech.Scenarios.Umad.P5Forsaken;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;

namespace AnoMech.Tests;

// The party stacks at C (0,13.5) and walks C-4-1-2-3 one spot per set, after each bait has dropped.
// Black holes open at 18.0 (centre, SW corner), 26.2 (SE, NE corners), 34.35 (N, NW corner) and
// 42.5 (S, E) and stay open.
public class UmadP5ForsakenScenarioTests
{
    [Test]
    public void StayingOnTheBaitDies()
        => Negative<UmadP5ForsakenScenario>(MeleeDpsA)
            .FreezeAt(13.5f)
            .ShouldKill(ActionId.ForsakenBait, MeleeDpsA);

    [Test]
    public void WalkingIntoAnOpenBlackHoleDies()
        => Negative<UmadP5ForsakenScenario>(CasterDps)
            .TeleportAt(24f, to: new(-1f, 1f))
            .ShouldKill(ActionId.ForsakenGround, CasterDps);

    [Test]
    public void LeavingTheStackKillsEveryone()
        => Negative<UmadP5ForsakenScenario>(RegenHealer)
            .TeleportAt(16f, to: new(-14f, 0f))
            .ShouldKillSomeone(ActionId.ForsakenBonds);
}
