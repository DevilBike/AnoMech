using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3LimitCut;

namespace AnoMech.Scenarios.Umad.P3Bowels;

using static UmadConstants;

// Dancing Mad P3 from its first second (The Decisive Battle) through the first half of Bowels of
// Agony, ending where Limit Cut starts. Every wind is kept for Vacuum Wave, as with a tank LB3.
public sealed class UmadP3BowelsScenario(UmadP3LimitCutScenario? limitCut = null) : IScenario
{
    public string Name => "Bowels of Agony";
    public IPhase Phase => UmadZone.P3;
    public bool SupportsSolo => true;
    public IReadOnlyList<IScenarioAi> AiStrats => [new UmadP3BowelsAi()];

    public const float End = 68.8f;
    public const float DebuffsAt = 20.4f;
    public const float FirstPuddlesAt = 39.47f;
    public const float FirstCrystalAt = 40.5f;
    public const float ExdeathCircleAt = 32.62f;
    public const float FirstThunderAt = 48.82f;
    public const float SecondThunderAt = 51.87f;
    public const float ImplosionAt = 56.64f;
    public const float FirstShockwaveAt = 62.37f;
    public const float SecondShockwaveAt = 64.39f;
    public const float SecondPuddlesAt = 66.49f;
    public const float SecondCrystalAt = 67.52f;

    private const float FirstSeconds = FirstPuddlesAt - DebuffsAt;
    private const float SecondSeconds = SecondPuddlesAt - DebuffsAt;
    private const float WindSeconds = 68f;

    private static readonly float[] ChaosAutoAt = [4.06f, 7.10f, 10.14f, 13.18f, 21.37f, 24.41f, 27.45f, 30.49f, 33.53f, 36.57f, 39.61f, 42.65f, 45.69f, 48.73f, 51.77f, 54.81f, 63.2f, 66.24f];
    private static readonly float[] ExdeathAutoAt = [4.10f, 7.14f, 10.18f, 13.22f, 16.26f, 19.30f, 22.34f, 25.38f, 28.42f, 31.46f, 53.9f, 56.94f, 59.98f, 63.02f, 66.06f];

    private SimWorld world = null!;
    private SimParty party = null!;
    private UmadP3BowelsState state = null!;
    private SimEventObject? fireCrystal, waterCrystal, windCrystal;

    public UmadP3BowelsState? LastState { get; private set; }

    public void Run(SimWorld worldParam, int? selectedAi)
    {
        world = worldParam;
        party = world.Party;
        var winds = limitCut?.Prepare(world) ?? new UmadP3LimitCutState(world.Rng, party, new UmadP3LimitCutStateOverrides());
        state = new UmadP3BowelsState(world.Rng, winds);
        LastState = state;
        DiagnosticLog.Info(
            $"[UmadP3Bowels] Roll: wind crystal {UmadP3LimitCutState.SpotName(state.WindSpot)}, fire {(state.FireClockwiseOfWind ? "clockwise" : "counter-clockwise")} of it, "
            + $"{(state.FireFirst ? "fire" : "water")} first, Entropy {string.Join("/", state.EntropyHolders)}, Fluid {string.Join("/", state.FluidHolders)}, "
            + $"{(state.Implosion == ActionId.LatitudinalImplosion ? "Latitudinal" : "Longitudinal")} Implosion.");

        if (selectedAi is { } idx && idx < AiStrats.Count)
            ((IScenarioAi<UmadP3BowelsState>)AiStrats[idx]).Run(state, world);

        SpawnBosses();

        world.Events.Add(0.94f, ResolveDecisiveBattle);
        world.Events.Add(1.0f, FollowTanks);
        foreach (var at in ChaosAutoAt)
            world.Events.Add(at, () => state.Objects.Chaos?.Cast(UmadActions.ChaosAutoAttack, party.Get(PartyRole.MainTank)));
        foreach (var at in ExdeathAutoAt)
            world.Events.Add(at, () => state.Objects.Exdeath?.Cast(UmadActions.ExdeathAutoAttack, party.Get(PartyRole.OffTank)));

        world.Events.Add(15.40f, () => state.Objects.Chaos?.Cast(UmadActions.BowelsOfAgony));
        world.Events.Add(DebuffsAt, ApplyBowelsDebuffs);
        world.Events.Add(DebuffsAt, SpawnCrystals);
        world.Events.Add(32.31f, () => world.Map.AddEffect(packetFlags: 0x00020001U, index: (byte)0x22));
        world.Events.Add(32.50f, ClearDecisiveBattle);
        world.Events.Add(ExdeathCircleAt - 0.1f, () => state.Objects.Exdeath?.Follow());
        world.Events.Add(ExdeathCircleAt, () => state.Objects.Exdeath?.Cast(UmadActions.ExdeathThunderIII));
        world.Events.Add(state.FireFirst ? FirstPuddlesAt : SecondPuddlesAt, ResolveEntropy);
        world.Events.Add(state.FireFirst ? FirstCrystalAt : SecondCrystalAt, FireCrystalErupts);
        world.Events.Add(43.67f, () => world.Map.AddEffect(packetFlags: 0x00080004U, index: (byte)0x22));
        world.Events.Add(43.76f, () => state.Objects.Exdeath?.Cast(ActionId.ThunderIII_Cast, animationLock: 3.1f));
        world.Events.Add(FirstThunderAt, ResolveThunder);
        world.Events.Add(SecondThunderAt, ResolveThunder);
        world.Events.Add(52.3f, () => state.Objects.Exdeath?.Follow(party.Get(PartyRole.OffTank)));
        world.Events.Add(56.30f, HoldChaosFacingCentre);
        world.Events.Add(56.55f, () => state.Objects.Kefka?.Cast(ActionId.Trance, animationLock: 3.1f));
        world.Events.Add(ImplosionAt, CastImplosion);
        world.Events.Add(60.63f, () => state.Objects.Kefka?.AddStatusParam(StatusId.KefkaTrance, 0x1FF));
        world.Events.Add(state.FireFirst ? SecondPuddlesAt : FirstPuddlesAt, ResolveFluid);
        world.Events.Add(state.FireFirst ? SecondCrystalAt : FirstCrystalAt, WaterCrystalErupts);
        world.Events.Add(End, () => windCrystal?.Despawn());
    }

    private void SpawnBosses()
    {
        var objects = state.Objects;
        objects.Kefka = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.KefkaP3, NameId: BNpcNameId.Kefka, Level: 100,
            Targetable: false, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.KefkaP3,
            Placement: new Placement(new Vector3(0f, 0f, -10f), 0f)));
        objects.Chaos = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.ChaosP3, NameId: BNpcNameId.Chaos, Level: 100,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.ChaosP3,
            Placement: new Placement(new Vector3(-8f, 0f, 0f), MathF.PI / 2f)));
        objects.Exdeath = world.SpawnEnemy(new EnemySpawnConfig(
            BNpcBaseId: BNpcBaseId.Exdeath, NameId: BNpcNameId.Exdeath, Level: 100,
            Targetable: true, EnemyList: EnemyListMode.Always, Visibility: SpawnVisibility.Visible,
            LayoutId: BNpcLayoutId.Exdeath,
            Placement: new Placement(new Vector3(8f, 0f, 0f), -MathF.PI / 2f)));
        world.Events.Add(0.5f, () => objects.Kefka?.SetAnimationState(0, 1));
    }

    private void FollowTanks()
    {
        state.Objects.Chaos?.Follow(party.Get(PartyRole.MainTank));
        state.Objects.Exdeath?.Follow(party.Get(PartyRole.OffTank));
    }

    private void ResolveDecisiveBattle()
    {
        state.Objects.Chaos?.AddStatus(StatusId.EpicVillain);
        state.Objects.Exdeath?.AddStatus(StatusId.FatedVillain);
        foreach (var role in Enum.GetValues<PartyRole>())
            if (party.Get(role) is { } member && member.IsAlive())
                member.AddStatus(UmadP3BowelsState.OnChaosSide(role) ? StatusId.EpicHero : StatusId.FatedHero);
    }

    private void ClearDecisiveBattle()
    {
        state.Objects.Chaos?.RemoveStatus(StatusId.EpicVillain);
        state.Objects.Exdeath?.RemoveStatus(StatusId.FatedVillain);
        party.ForEachActive(member =>
        {
            member.RemoveStatus(StatusId.EpicHero);
            member.RemoveStatus(StatusId.FatedHero);
        });
    }

    private void ApplyBowelsDebuffs()
    {
        foreach (var role in Enum.GetValues<PartyRole>())
        {
            if (party.Get(role) is not { } member || !member.IsAlive()) continue;
            member.AddStatus(state.Winds[role] == Wind.Headwind ? StatusId.Headwind : StatusId.Tailwind, WindSeconds);
            if (state.EntropyHolders.Contains(role)) member.AddStatus(StatusId.EntropyP3, state.FireFirst ? FirstSeconds : SecondSeconds);
            if (state.FluidHolders.Contains(role)) member.AddStatus(StatusId.DynamicFluidP3, state.FireFirst ? SecondSeconds : FirstSeconds);
        }
    }

    // UNVERIFIED: the fire and water crystals' layout instances were never captured, so they spawn
    // unbound and may not show.
    private void SpawnCrystals()
    {
        fireCrystal = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.FireCrystal, TargetableStatus = 5,
            Placement = new Placement(state.FireCrystalPos, state.FireHeading + MathF.PI),
        });
        waterCrystal = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.WaterCrystal, TargetableStatus = 5,
            Placement = new Placement(state.WaterCrystalPos, state.WaterHeading + MathF.PI),
        });
        windCrystal = world.SpawnEventObject(new EventObjectSpawnConfig
        {
            EObjId = EObjId.WindCrystal, LayoutId = WindCrystalLayoutId, TargetableStatus = 5, Arg2 = EObjId.WindCrystalArg2,
            Placement = new Placement(state.WindCrystalPos, state.WindHeading + MathF.PI),
        });
    }

    private uint WindCrystalLayoutId => state.WindSpot switch
    {
        1 => EObjId.WindCrystalSeLayoutId,
        3 => EObjId.WindCrystalNeLayoutId,
        5 => EObjId.WindCrystalNwLayoutId,
        _ => EObjId.WindCrystalSwLayoutId,
    };

    private IEnumerable<SimCharacter> Holding(ushort statusId)
        => party.ActiveMembers().Where(m => m.IsAlive() && m.HasStatus(statusId)).ToList();

    private void ResolveEntropy()
    {
        foreach (var holder in Holding(StatusId.EntropyP3))
            state.Objects.Chaos?.CastFromHelper(UmadActions.StrayFlames, holder, at: new Placement(holder.Position, 0f));
    }

    private void FireCrystalErupts()
    {
        state.Objects.Chaos?.CastFromHelper(UmadActions.InfernoFromCrystal, at: new Placement(state.FireCrystalPos, 0f));
        fireCrystal?.FadeOut();
    }

    private void ResolveThunder()
    {
        if (state.Objects.Exdeath is not { } exdeath) return;
        exdeath.CastFromHelper(UmadActions.ThunderIII, party.Find.Closest(exdeath.Position), at: new Placement(exdeath.Position, 0f));
    }

    private void HoldChaosFacingCentre()
    {
        if (state.Objects.Chaos is not { } chaos) return;
        chaos.Follow();
        chaos.Face(Vector3.Zero);
    }

    // The shockwaves keep the facing Chaos casts Implosion with.
    private void CastImplosion()
    {
        if (state.Objects.Chaos is not { } chaos) return;
        var from = chaos.Placement();
        chaos.Cast(state.Implosion, animationLock: 6.1f);
        var axis = state.Implosion == ActionId.LongitudinalImplosion ? 0f : MathF.PI / 2f;
        for (var i = 0; i < 2; i++)
        {
            var turn = axis + i * MathF.PI;
            world.Events.Add(FirstShockwaveAt - ImplosionAt, () => chaos.CastFromHelper(UmadActions.ImplosionShockwave, at: from.AddToRotation(turn)));
            world.Events.Add(SecondShockwaveAt - ImplosionAt, () => chaos.CastFromHelper(UmadActions.ImplosionShockwave, at: from.AddToRotation(turn + MathF.PI / 2f)));
        }
        world.Events.Add(SecondShockwaveAt + 0.6f - ImplosionAt, () => chaos.Follow(party.Get(PartyRole.MainTank)));
    }

    private void ResolveFluid()
    {
        foreach (var holder in Holding(StatusId.DynamicFluidP3))
            state.Objects.Chaos?.CastFromHelper(UmadActions.StraySpray, holder, at: new Placement(holder.Position, 0f));
    }

    private void WaterCrystalErupts()
    {
        foreach (var target in party.Find.ClosestN(state.WaterCrystalPos, 2))
            state.Objects.Chaos?.CastFromHelper(UmadActions.TsunamiFromCrystal, target, at: new Placement(target.Position, 0f));
        waterCrystal?.FadeOut();
    }
}
