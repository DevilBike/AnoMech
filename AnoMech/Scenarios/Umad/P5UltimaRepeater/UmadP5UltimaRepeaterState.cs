using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Scenarios.Umad.P5UltimaRepeater;

public sealed class UmadP5UltimaRepeaterState(Rng rng)
{
    public IReadOnlyList<FellForcesTargets> Swings { get; } = Enumerable.Range(0, 3).Select(_ => FellForcesTargets.Roll(rng)).ToList();
}
