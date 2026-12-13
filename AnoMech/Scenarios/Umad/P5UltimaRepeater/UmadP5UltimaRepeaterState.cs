using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Scenarios.Umad.P5UltimaRepeater;

public sealed class UmadP5UltimaRepeaterState(Rng rng, int swings)
{
    public IReadOnlyList<FellForcesTargets> Swings { get; } = Enumerable.Range(0, swings).Select(_ => FellForcesTargets.Roll(rng)).ToList();
}
