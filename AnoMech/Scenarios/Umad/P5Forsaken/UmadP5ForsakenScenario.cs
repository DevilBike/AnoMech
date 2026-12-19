using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P5Forsaken;

// The enrage sequence. Four sets, each an 8y bait dropped on the cardinal or inner intercardinal
// nearest a random player, two 8y black holes that stay for the rest of the fight, and a stack on
// the whole party. Only the west cell is left untouched; Forsaken Null follows. The black holes are
// the same every pull.
public sealed class UmadP5ForsakenScenario(Func<SimEnemy?>? lentKefka = null, bool fullEnrageCast = false) : IScenario
{
    public string Name => "Forsaken";
    public IPhase Phase => UmadZone.P5;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UmadP5ForsakenAi()];

    internal static readonly float[] SetStarts = [13.28f, 21.48f, 29.63f, 37.78f];
    private const float BondsAfterSet = 5.04f;
    private const float BlackHoleRadius = 8f;

    internal static readonly Vector3[][] BlackHoles =
    [
        [new(0f, 0f, 0f), new(-13.5f, 0f, 13.5f)],
        [new(13.5f, 0f, 13.5f), new(13.5f, 0f, -13.5f)],
        [new(0f, 0f, -13.5f), new(-13.5f, 0f, -13.5f)],
        [new(0f, 0f, 13.5f), new(13.5f, 0f, 0f)],
    ];

    private static readonly Vector3[] BaitSpots =
    [
        new(0f, 0f, -13.5f), new(13.5f, 0f, 0f), new(0f, 0f, 13.5f), new(-13.5f, 0f, 0f),
        new(6.75f, 0f, -6.75f), new(6.75f, 0f, 6.75f), new(-6.75f, 0f, 6.75f), new(-6.75f, 0f, -6.75f),
    ];

    private SimWorld world = null!;
    private SimEnemy? kefka;
    private readonly List<Vector3> openBlackHoles = [];

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        openBlackHoles.Clear();
        var state = new UmadP5ForsakenState(world.Rng);

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UmadP5ForsakenState>)AiStrats[idx]).Run(state, world);

        world.Events.Add(0f, SpawnKefka);
        world.Events.Add(3.13f, () => DirectorBeat(0x28U));
        world.Events.Add(3.21f, () => kefka?.Cast(UmadActions.ForsakenP5));
        for (var set = 0; set < SetStarts.Length; set++)
        {
            var s = set;
            var start = SetStarts[s];
            if (s > 0) world.Events.Add(start - 0.09f, () => kefka?.Cast(ActionId.ForsakenP5Echo, animationLock: 1.1f));
            world.Events.Add(start - 0.08f, () => MarkBonds(state.BondsTargets[s]));
            world.Events.Add(start, () => DropBaitAndBlackHoles(state.BaitTargets[s], BlackHoles[s]));
            world.Events.Add(start + BondsAfterSet, () => ResolveBonds(state.BondsTargets[s]));
        }
        AddArenaEffects();
        world.Events.Add(NullCastAt, () => kefka?.Cast(ActionId.ForsakenNull, animationLock: 1.1f));
        world.Events.Add(fullEnrageCast ? EnrageLandsAt - 0.1f : NullCastAt + 5f, EndBeforeTheEnrageLands);
    }

    public void OnActionResolved(ActionResolved resolved)
    {
        if (resolved.Action.ActionId == ActionId.ForsakenGround) openBlackHoles.Add(resolved.Origin.Position);
    }

    public void Tick(float delta, float elapsed)
    {
        if (openBlackHoles.Count == 0) return;
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            if (openBlackHoles.Any(hole => DistanceXZ(member.Position, hole) < BlackHoleRadius))
                member.Die(ActionId.ForsakenGround, "walked into a black hole");
        }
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

    private void MarkBonds(PartyRole role)
    {
        if (world.Party.Get(role) is { } target && target.IsAlive()) target.AttachLockonVfx(LockonId.Stack);
    }

    private void DropBaitAndBlackHoles(PartyRole baiter, Vector3[] blackHoles)
    {
        var from = world.Party.Get(baiter) is { } b && b.IsAlive() ? b.Position : BaitSpots[2];
        var bait = BaitSpots.MinBy(spot => DistanceXZ(spot, from));
        kefka?.CastFromHelper(UmadActions.ForsakenBait, bait, at: new Placement(bait, 0f));
        foreach (var hole in blackHoles)
            kefka?.CastFromHelper(UmadActions.ForsakenGround, hole, at: new Placement(hole, 0f));
    }

    private void ResolveBonds(PartyRole role)
    {
        var target = world.Party.Get(role) is { } t && t.IsAlive()
            ? t
            : PerRole.All.Select(world.Party.Get).FirstOrDefault(m => m.IsAlive());
        if (target is not null) kefka?.CastFromHelper(UmadActions.ForsakenBonds, target);
    }

    // Forsaken Null only wipes a party that hasn't killed him; the drill stops at its cast.
    // Forsaken Null's cast end: a clear kills Kefka before it.
    private const float NullCastAt = 47.9f;
    public const float EnrageLandsAt = NullCastAt + 26f;

    private void EndBeforeTheEnrageLands()
    {
        kefka?.CancelCast(CastCancelReason.Cancelled);
        if (lentKefka is null) kefka?.Despawn();
    }

    private void DirectorBeat(uint step)
    {
        if (kefka is { } boss) world.Map.DirectorUpdate(0x80000027U, step, 0x2U, 0x1BDBU, boss.EntityId);
    }

    private void AddArenaEffects()
    {
        (float At, byte Index)[] effects =
        [
            (15.20f, 0x1D), (18.85f, 0x1C), (18.85f, 0x14),
            (23.40f, 0x1E), (27.05f, 0x19), (27.05f, 0x1A),
            (31.55f, 0x1F), (35.20f, 0x16), (35.20f, 0x1B),
            (39.70f, 0x20), (43.35f, 0x18), (43.35f, 0x15),
        ];
        foreach (var (at, index) in effects)
            world.Events.Add(at, () => world.Map.AddEffect(packetFlags: 0x00200010U, index: index));
        world.Events.Add(21.30f, () => DirectorBeat(0x29U));
        world.Events.Add(29.46f, () => DirectorBeat(0x2AU));
        world.Events.Add(37.61f, () => DirectorBeat(0x2BU));
    }

    private static float DistanceXZ(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
}
