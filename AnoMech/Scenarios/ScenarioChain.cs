using System.Collections.Generic;
using System.Linq;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios;

// Several scenarios played as one pull: each part starts at its real offset into the fight, in
// one run, so nothing a run start resets (recasts, gauge, statuses) is reset between them. A
// part whose phase differs from the one before switches weather, music and arena on its start,
// and the actors the previous part left behind go when the next one starts.
public abstract class ScenarioChain : IScenario
{
    public sealed record Part(float At, IScenario Scenario);

    public abstract string Name { get; }
    public IPhase Phase => Parts[0].Scenario.Phase;
    public bool SupportsSolo => true;
    public float BgmSecondsAtStart => Parts[0].Scenario.BgmSecondsAtStart;
    public abstract IReadOnlyList<IScenarioAi> AiStrats { get; }

    protected abstract IReadOnlyList<Part> Parts { get; }

    // How far into the run the chain counts itself finished: past every part's own timeline.
    protected abstract float End { get; }

    private readonly List<(float At, IScenario Scenario)> started = [];
    private HashSet<ISimObject> before = [];
    private IPhase? currentPhase;
    private SimWorld world = null!;

    public IReadOnlyList<float> PartStarts => Parts.Select(p => p.At).ToList();

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        started.Clear();
        currentPhase = null;
        before = [.. world.Children];
        foreach (var part in Parts)
            world.Events.Add(part.At, () => StartPart(part, selectedAi));
        world.Events.Add(End, DespawnLeftovers);
        RunStrat(world, selectedAi);
    }

    // The chain's own strat layer, on top of each part's NA strat.
    protected virtual void RunStrat(SimWorld world, int? selectedAi) { }

    private void StartPart(Part part, int? selectedAi)
    {
        DespawnLeftovers();
        if (currentPhase is not null && part.Scenario.Phase != currentPhase)
            SwitchPhase(part.Scenario);
        currentPhase = part.Scenario.Phase;
        DiagnosticLog.Info($"[ScenarioChain] {Name}: starting {part.Scenario.DisplayName()} at t={part.At:F2}.");
        started.Add((part.At, part.Scenario));
        part.Scenario.RunInstanceEvents(world);
        part.Scenario.Run(world, selectedAi is null ? null : NaStrat(part.Scenario));
    }

    private void DespawnLeftovers()
    {
        foreach (var child in world.Children.ToList())
            if (child is SimEnemy or SimEventObject or SimTether && !before.Contains(child))
                child.Despawn();
        before = [.. world.Children.Where(c => c.IsActive)];
    }

    private void SwitchPhase(IScenario next)
    {
        var phase = next.Phase;
        if (phase.Weather is { } weather) world.Map.SetWeather(weather);
        var states = phase.Zone.DutyInitData.MapEffectSnapshot.ToArray();
        if (states.Length > 0)
        {
            foreach (var (slot, state) in phase.ArenaMapEffectOverrides) states[slot] = state;
            world.Map.SetEffectSnapshot(states, zoneIn: false);
        }
        phase.Run(world);
        if (!Plugin.Config.SuppressBgm && phase.Bgm != 0) world.PlayBgm(phase.Bgm, next.BgmSecondsAtStart);
    }

    private static int NaStrat(IScenario scenario)
    {
        for (var i = 0; i < scenario.AiStrats.Count; i++)
            if (scenario.AiStrats[i].Group == "NA") return i;
        return 0;
    }

    public void Tick(float delta, float elapsed)
    {
        foreach (var (at, part) in started) part.Tick(delta, elapsed - at);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        foreach (var (_, part) in started) part.OnActionResolved(resolved);
    }

    public void OnStatusAdded(StatusAdded added)
    {
        foreach (var (_, part) in started) part.OnStatusAdded(added);
    }

    public void OnStatusLost(StatusLost lost)
    {
        foreach (var (_, part) in started) part.OnStatusLost(lost);
    }

    public void OnTetherEnded(TetherEnded ended)
    {
        foreach (var (_, part) in started) part.OnTetherEnded(ended);
    }

    public void OnPlayerActed(PlayerActed acted)
    {
        foreach (var (_, part) in started) part.OnPlayerActed(acted);
    }
}
