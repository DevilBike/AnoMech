using AnoMech.Scenarios.Umad.P5UltimaRepeater;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;

namespace AnoMech.Tests;

// Role stacks 5.5y out: tanks N, healers SW, DPS SE. Fell Forces swings at 11, 14 and 17.
public class UmadP5UltimaRepeaterScenarioTests
{
    [Test]
    public void ADpsInTheHealerStackBreaksTheDpsStack()
        => Negative<UmadP5UltimaRepeaterScenario>(CasterDps)
            .TeleportAt(10f, to: new(-3.9f, 3.9f))
            .ShouldKillSomeone(ActionId.FellForcesDps);
}
