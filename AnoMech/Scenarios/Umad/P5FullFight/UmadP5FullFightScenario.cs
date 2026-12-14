using System;
using System.Collections.Generic;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;
using AnoMech.Scenarios.Umad.P5Forsaken;
using AnoMech.Scenarios.Umad.P5MaddeningOrchestra;
using AnoMech.Scenarios.Umad.P5UltimaRepeater;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P5FullFight;

// All of P5 as one pull: a single Kefka stays up and every mechanic starts where the real fight
// puts it, so the gaps and overlaps between them are the fight's own. Each part schedules its
// own timeline when it starts, counted from that start.
public sealed class UmadP5FullFightScenario : IScenario
{
    public string Name => "Full Fight";
    public IPhase Phase => UmadZone.P5;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UmadP5FullFightAi()];

    internal const float UltimaRepeaterStart = 0f;
    internal const float FloodStart = 18.0f;
    internal const float FirstOrchestraStart = 30.0f;
    internal const float CelestriadStart = 55.7f;
    internal const float SecondUltimaRepeaterStart = 81.9f;
    internal const float ExaflaresStart = 98.5f;
    internal const float SecondOrchestraStart = 142.1f;
    internal const float ForsakenStart = 174.4f;
    internal const float End = ForsakenStart + UmadP5ForsakenScenario.EnrageLandsAt;

    private readonly (float At, IScenario Part)[] parts;
    private readonly List<IScenario> started = [];
    private SimWorld world = null!;
    private SimEnemy? kefka;

    public UmadP5FullFightScenario()
    {
        SimEnemy? Kefka() => kefka;
        parts =
        [
            (UltimaRepeaterStart, new UmadP5UltimaRepeaterScenario(swings: 3, lentKefka: Kefka)),
            (FloodStart, new UmadP5FloodScenario(lentKefka: Kefka)),
            (FirstOrchestraStart, new UmadP5MaddeningOrchestraScenario(swings: 2, lentKefka: Kefka)),
            (CelestriadStart, new UmadP5CelestriadScenario(lentKefka: Kefka)),
            (SecondUltimaRepeaterStart, new UmadP5UltimaRepeaterScenario(swings: 2, lentKefka: Kefka)),
            (ExaflaresStart, new UmadP5ExaflaresScenario(lentKefka: Kefka)),
            (SecondOrchestraStart, new UmadP5MaddeningOrchestraScenario(swings: 3, lentKefka: Kefka)),
            (ForsakenStart, new UmadP5ForsakenScenario(lentKefka: Kefka, fullEnrageCast: true)),
        ];
    }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        started.Clear();
        kefka = null;

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((UmadP5FullFightAi)AiStrats[idx]).Run(world);

        world.Events.Add(0f, SpawnKefka);
        foreach (var (at, part) in parts)
            world.Events.Add(at, () => StartPart(part, selectedAi));
        world.Events.Add(End, () => kefka?.Despawn());
    }

    public void RunInstanceEvents(SimWorld instanceWorld)
    {
        foreach (var (_, part) in parts) part.RunInstanceEvents(instanceWorld);
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var part in started) part.Tick(delta, elapsed);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        foreach (var part in started) part.OnActionResolved(resolved);
    }

    public void OnStatusAdded(StatusAdded added)
    {
        foreach (var part in started) part.OnStatusAdded(added);
    }

    public void OnStatusLost(StatusLost lost)
    {
        foreach (var part in started) part.OnStatusLost(lost);
    }

    public void OnTetherEnded(TetherEnded ended)
    {
        foreach (var part in started) part.OnTetherEnded(ended);
    }

    public void OnPlayerActed(PlayerActed acted)
    {
        foreach (var part in started) part.OnPlayerActed(acted);
    }

    private void StartPart(IScenario part, int? selectedAi)
    {
        started.Add(part);
        part.Run(world, selectedAi is null ? null : NaStrat(part));
    }

    private static int NaStrat(IScenario scenario)
    {
        for (var i = 0; i < scenario.AiStrats.Count; i++)
            if (scenario.AiStrats[i].Group == "NA") return i;
        return 0;
    }

    private void SpawnKefka()
    {
        kefka = world.SpawnEnemy(new EnemySpawnConfig(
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
