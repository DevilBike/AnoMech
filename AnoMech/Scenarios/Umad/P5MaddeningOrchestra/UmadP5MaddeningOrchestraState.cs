using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;

namespace AnoMech.Scenarios.Umad.P5MaddeningOrchestra;

public sealed class UmadP5MaddeningOrchestraState
{
    public static readonly PartyRole[] NonTanks =
    [
        PartyRole.RegenHealer, PartyRole.ShieldHealer,
        PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps,
    ];

    public IReadOnlyList<PartyRole> FirstHolyTargets { get; }
    public IReadOnlyList<FellForcesTargets> Swings { get; }

    public UmadP5MaddeningOrchestraState(Rng rng, int swings, UmadP5MaddeningOrchestraStateOverrides overrides)
    {
        var order = rng.Shuffle(NonTanks);
        if (overrides.FirstHolyOn is { } forced)
            order = [forced, .. order.Where(r => r != forced)];
        FirstHolyTargets = order.Take(3).ToList();
        Swings = Enumerable.Range(0, swings).Select(_ => FellForcesTargets.Roll(rng)).ToList();
    }
}
