using AnoMech.Scenarios.Umad.P5MaddeningOrchestra;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Tests.NegativeRun;
using ActionId = AnoMech.Scenarios.Umad.UmadConstants.ActionId;

namespace AnoMech.Tests;

// Clock spots 11y out: MT NNE, OT NNW. Set 1 at 6.3, set 2 at 9.5, the tanks' marks at 16.0 with MT
// on the north wall (0,-18).
public class UmadP5MaddeningOrchestraScenarioTests
{
    [Test]
    public void StandingInATankFlareDies()
        => Negative<UmadP5MaddeningOrchestraScenario>(MeleeDpsA)
            .TeleportAt(5.5f, to: new(4f, -9f))
            .ShouldKill(ActionId.Flare, MeleeDpsA);

    // Seed 1 sends the unhit ShieldHealer to the west bait spot the player steps onto, so each takes
    // the other's Holy as well; the player already carries the first Holy's vuln.
    [Test]
    public void TakingBothHoliesDies()
        => Negative<UmadP5MaddeningOrchestraScenario>(RegenHealer)
            .Overrides<UmadP5MaddeningOrchestraStateOverrides>(o => o.FirstHolyOn = RegenHealer)
            .Seed(1)
            .TeleportAt(7f, to: new(-4f, 0f))
            .ShouldKill(ActionId.Holy, RegenHealer, ShieldHealer);

    [Test]
    public void StandingInFlareDiffusionDies()
        => Negative<UmadP5MaddeningOrchestraScenario>(CasterDps)
            .TeleportAt(12.5f, to: new(0f, 2f))
            .ShouldKill(ActionId.FlareDiffusion, CasterDps);
}
