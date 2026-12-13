using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P5MaddeningOrchestra;

public sealed class UmadP5MaddeningOrchestraStateOverrides
{
    // One non-tank always among the first Holy's three; null rolls all three.
    public PartyRole? FirstHolyOn { get; set; }
}
