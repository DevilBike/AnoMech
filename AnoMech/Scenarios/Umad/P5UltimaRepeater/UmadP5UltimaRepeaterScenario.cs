using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P5UltimaRepeater;

// P5's opener, repeated after Celestriad: a four-hit raidwide, then Fell Forces autos taken in role
// stacks, three after the opener and two after the repeat.
public sealed class UmadP5UltimaRepeaterScenario(int swings = 3, Func<SimEnemy?>? lentKefka = null) : IScenario
{
    public string Name => "Ultima Repeater";
    public IPhase Phase => UmadZone.P5;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UmadP5UltimaRepeaterAi()];

    internal const float FirstSwing = 11f;
    internal const float SwingInterval = 3.15f;

    private static readonly float[] RepeaterHits = [6.1f, 6.8f, 7.5f, 8.2f];

    private SimWorld world = null!;
    private SimEnemy? kefka;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        var state = new UmadP5UltimaRepeaterState(world.Rng, swings);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UmadP5UltimaRepeaterState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnKefka);
        world.Events.Add(1.0f, () => kefka?.Cast(ActionId.UltimaRepeater, animationLock: 1.1f));
        foreach (var t in RepeaterHits)
            world.Events.Add(t, () => kefka?.Cast(UmadActions.UltimaRepeaterHit));
        for (var i = 0; i < state.Swings.Count; i++)
        {
            var targets = state.Swings[i];
            world.Events.Add(FirstSwing + i * SwingInterval, () => UmadP5FellForces.Swing(kefka, world.Party, targets));
        }
        world.Events.Add(FirstSwing + state.Swings.Count * SwingInterval, () => { if (lentKefka is null) kefka?.Despawn(); });
    }

    private void SpawnKefka()
    {
        kefka = lentKefka is not null ? lentKefka() : world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP5,
            NameId: BNpcNameId.Kefka,
            Level: 100,
            Targetable: true,
            EnemyList: EnemyListMode.Always,
            Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.KefkaP5,
            Placement: new Placement(Vector3.Zero, MathF.PI)));
    }
}
