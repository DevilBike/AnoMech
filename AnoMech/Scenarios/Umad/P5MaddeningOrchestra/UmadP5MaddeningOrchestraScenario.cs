using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P5MaddeningOrchestra;

// Maddening Orchestra, then the Fell Forces autos that follow it: two after the first, three after
// the second. Set 1: Holy on three non-tanks
// and a Flare on each tank, which marks the first-enmity tank with Surprise Flare and the second
// with Surprise Holy. Set 2: Holy on the three non-tanks nearest Kefka and a shared Flare on the
// tanks. The two marks then go off: Flare Diffusion, a 25y defamation, and Chaotic Holy, a small
// buster.
public sealed class UmadP5MaddeningOrchestraScenario(int swings = 3, Func<SimEnemy?>? lentKefka = null) : IScenario
{
    public string Name => "Maddening Orchestra";
    public IPhase Phase => UmadZone.P5;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UmadP5MaddeningOrchestraAi()];

    public void DrawSettings() => settingsWindow.Draw();
    public object SettingsOverrides => settingsWindow.Overrides;
    private readonly UmadP5MaddeningOrchestraSettingsWindow settingsWindow = new();

    internal const float FirstSet = 6.9f;
    private const float SecondCast = 9.2f;
    internal const float SecondSet = 10.1f;
    internal const float MarksExpire = 13.6f;
    internal const float FirstSwing = 18.2f;
    internal const float SwingInterval = 3.1f;

    private SimWorld world = null!;
    private SimParty party = null!;
    private SimEnemy? kefka;

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = worldParam.Party;
        var state = new UmadP5MaddeningOrchestraState(world.Rng, swings, settingsWindow.Overrides);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UmadP5MaddeningOrchestraState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnKefka);
        world.Events.Add(1.0f, () => kefka?.Cast(ActionId.MaddeningOrchestra, animationLock: 1.1f));
        world.Events.Add(FirstSet, () => FirstHolyAndFlares(state));
        world.Events.Add(SecondCast, () => kefka?.Cast(ActionId.MaddeningOrchestraSecond, animationLock: 1.1f));
        world.Events.Add(SecondSet, SecondHolyAndSharedFlare);
        world.Events.Add(MarksExpire, ResolveMarks);
        for (var i = 0; i < state.Swings.Count; i++)
        {
            var targets = state.Swings[i];
            world.Events.Add(FirstSwing + i * SwingInterval, () => UmadP5FellForces.Swing(kefka, party, targets));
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

    private void FirstHolyAndFlares(UmadP5MaddeningOrchestraState state)
    {
        var duration = MarksExpire - FirstSet;
        if (Alive(PartyRole.MainTank) is { } mt)
        {
            kefka?.CastFromHelper(UmadActions.OrchestraFlare, mt);
            mt.AddStatus(StatusId.SurpriseFlare, duration);
        }
        if (Alive(PartyRole.OffTank) is { } ot)
        {
            kefka?.CastFromHelper(UmadActions.OrchestraFlare, ot);
            ot.AddStatus(StatusId.SurpriseHoly, duration);
        }
        foreach (var role in state.FirstHolyTargets)
            if (Alive(role) is { } target) kefka?.CastFromHelper(UmadActions.OrchestraHoly, target);
    }

    private void SecondHolyAndSharedFlare()
    {
        if (Alive(PartyRole.MainTank) is { } mt) kefka?.CastFromHelper(UmadActions.ChaoticFlare, mt);
        var nearest = UmadP5MaddeningOrchestraState.NonTanks
            .Select(Alive)
            .OfType<SimCharacter>()
            .OrderBy(m => new Vector2(m.Position.X, m.Position.Z).Length())
            .Take(3);
        foreach (var target in nearest) kefka?.CastFromHelper(UmadActions.OrchestraHoly, target);
    }

    private void ResolveMarks()
    {
        if (Alive(PartyRole.MainTank) is { } flare) kefka?.CastFromHelper(UmadActions.FlareDiffusion, flare);
        if (Alive(PartyRole.OffTank) is { } holy) kefka?.CastFromHelper(UmadActions.ChaoticHoly, holy);
    }

    private SimCharacter? Alive(PartyRole role) => party.Get(role) is { } m && m.IsAlive() ? m : null;
}
