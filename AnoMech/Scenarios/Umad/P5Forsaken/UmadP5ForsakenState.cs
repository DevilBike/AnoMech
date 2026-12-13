using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P5Forsaken;

public sealed class UmadP5ForsakenState(Rng rng)
{
    public IReadOnlyList<PartyRole> BaitTargets { get; } = Enumerable.Range(0, 4).Select(_ => rng.NextRole()).ToList();
    public IReadOnlyList<PartyRole> BondsTargets { get; } = Enumerable.Range(0, 4).Select(_ => rng.NextRole()).ToList();
}
