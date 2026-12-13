using AnoMech.Scenarios.Umad.P5FullFight;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using static AnoMech.Scenarios.Umad.P5FullFight.UmadP5FullFightScenario;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;

namespace AnoMech.Tests;

// Each part runs at its own start, so a part's drill times shift by that start.
public class UmadP5FullFightScenarioTests
{
    [Test]
    public void TheFirstOrchestraFlaresStillHit()
        => Negative<UmadP5FullFightScenario>(CasterDps)
            .TeleportAt(FirstOrchestraStart + 5.5f, to: new(4f, -9f))
            .ShouldKill(ActionId.Flare, CasterDps);

    [Test]
    public void ForsakenBlackHolesStillOpenAtTheEnd()
        => Negative<UmadP5FullFightScenario>(CasterDps)
            .TeleportAt(ForsakenStart + 24f, to: new(-1f, 1f))
            .ShouldKill(ActionId.ForsakenGround, CasterDps);
}
