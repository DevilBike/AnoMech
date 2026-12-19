using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3LimitCut;
using static AnoMech.Scenarios.Umad.P3Bowels.UmadP3BowelsScenario;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P3Bowels;

public sealed class UmadP3BowelsAi : IScenarioAi<UmadP3BowelsState>
{
    public string Name => "Tank LB3";
    public string Group => "NA";

    private UmadP3BowelsState state = null!;

    public void Run(UmadP3BowelsState stateParam, SimWorld world)
    {
        state = stateParam;
        var ai = new AiManager(world, leaveLate: true);

        ai.Move(0.5f, SplitToBosses);
        ai.Move(22.0f, DragBossesTowardWindCrystal, arrivalTime: 30f);
        ai.Move(33.0f, OffTankLeavesExdeath, arrivalTime: 37f);
        ai.Move(41.0f, RegroupWithOffTankOnExdeath, arrivalTime: 46f);
        ai.Move(52.4f, GatherInFrontOfChaos, arrivalTime: 56f);
        ai.Move(57.0f, DodgeFirstShockwave, jitter: 0f, arrivalTime: FirstShockwaveAt - 0.4f);
        ai.Move(FirstShockwaveAt + 0.15f, DodgeSecondShockwave, jitter: 0f, arrivalTime: SecondShockwaveAt - 0.3f);
        ai.Move(SecondShockwaveAt + 0.15f, SecondPuddlesAndCrystal, jitter: 0f, arrivalTime: SecondPuddlesAt - 0.3f);
    }

    private static Vector2 Flat(Vector3 v) => new(v.X, v.Z);

    private Vector3 At(float forward, float right)
        => UmadP3LimitCutState.OnCircle(state.WindHeading, forward) + UmadP3LimitCutState.OnCircle(state.WindHeading + MathF.PI / 2f, right);

    private static IAiMove AllTo(Vector3?[] spots)
        => AiMove.Create(spots.Select(s => s is { } p ? (Vector2?)Flat(p) : null).ToArray()).NaturalOrder();

    private static Vector3?[] GroupSpots(Vector3 centre)
    {
        var spots = new Vector3?[8];
        for (var slot = 0; slot < 8; slot++)
        {
            var angle = slot * MathF.PI / 4f;
            spots[slot] = centre + new Vector3(MathF.Sin(angle), 0f, MathF.Cos(angle)) * 1.2f;
        }
        return spots;
    }

    private IAiMove SplitToBosses()
    {
        var spots = new Vector3?[8];
        spots[(int)PartyRole.MainTank] = new Vector3(-6f, 0f, 0f);
        spots[(int)PartyRole.RegenHealer] = new Vector3(-4f, 0f, 1.5f);
        spots[(int)PartyRole.MeleeDpsA] = new Vector3(-6f, 0f, 1.5f);
        spots[(int)PartyRole.MeleeDpsB] = new Vector3(-6f, 0f, -1.5f);
        spots[(int)PartyRole.OffTank] = new Vector3(6f, 0f, 0f);
        spots[(int)PartyRole.ShieldHealer] = new Vector3(4f, 0f, -1.5f);
        spots[(int)PartyRole.PhysRangedDps] = new Vector3(4f, 0f, 1.5f);
        spots[(int)PartyRole.CasterDps] = new Vector3(3f, 0f, 0f);
        return AllTo(spots);
    }

    private Vector3 FirstHolderSpot(PartyRole role)
    {
        var first = state.FirstHolders[0] == role;
        return state.FireFirst ? At(10f, first ? 6f : -6f) : At(10f, first ? 1f : -1f);
    }

    private Vector3?[] GroupOrFirstHolderSpots()
    {
        var spots = GroupSpots(At(6f, 0f));
        foreach (var holder in state.FirstHolders) spots[(int)holder] = FirstHolderSpot(holder);
        if (!state.FireFirst)
        {
            var baiters = WaterBaiters(state.FirstHolders);
            for (var i = 0; i < baiters.Length; i++) spots[(int)baiters[i]] = WaterBaitSpot(i);
        }
        return spots;
    }

    private Vector3 WaterBaitSpot(int i)
    {
        var water = state.WaterCrystalPos;
        var inward = Vector3.Normalize(-water);
        var across = new Vector3(-inward.Z, 0f, inward.X);
        return water - inward * 4f + across * (i == 0 ? 4f : -4f);
    }

    private IAiMove DragBossesTowardWindCrystal()
    {
        var spots = GroupOrFirstHolderSpots();
        if (!state.FirstHolders.Contains(PartyRole.MainTank)) spots[(int)PartyRole.MainTank] = At(11f, 0f);
        spots[(int)PartyRole.OffTank] = At(-17f, 0f);
        return AllTo(spots);
    }

    private IAiMove OffTankLeavesExdeath()
    {
        var spots = new Vector3?[8];
        spots[(int)PartyRole.OffTank] = GroupOrFirstHolderSpots()[(int)PartyRole.OffTank];
        return AllTo(spots);
    }

    private IAiMove RegroupWithOffTankOnExdeath()
    {
        var spots = GroupSpots(At(6f, 0f));
        spots[(int)PartyRole.MainTank] = At(11f, 0f);
        spots[(int)PartyRole.OffTank] = At(-12f, 0f);
        return AllTo(spots);
    }

    private IAiMove GatherInFrontOfChaos()
    {
        var spots = GroupSpots(Front(4f));
        spots[(int)PartyRole.MainTank] = null;
        return AllTo(spots);
    }

    private Vector3 ChaosPosition => state.Objects.Chaos?.Position ?? At(9f, 0f);

    private Vector3 TowardCentre
    {
        get
        {
            var c = ChaosPosition;
            return c.LengthSquared() > 1e-4f ? Vector3.Normalize(-c) : -At(1f, 0f);
        }
    }

    private Vector3 TowardWater
    {
        get
        {
            var f = TowardCentre;
            var side = new Vector3(-f.Z, 0f, f.X);
            return Vector3.Dot(side, state.WaterCrystalPos - ChaosPosition) >= 0f ? side : -side;
        }
    }

    private Vector3 Front(float distance) => ChaosPosition + TowardCentre * distance;

    private Vector3?[] FrontSpots()
    {
        var spots = new Vector3?[8];
        for (var slot = 0; slot < 8; slot++)
            spots[slot] = Front(4f + slot / 4) + TowardWater * ((slot % 4 - 1.5f) * 0.8f);
        return spots;
    }

    private Vector3?[] SideSpots(Vector3 side)
    {
        var spots = new Vector3?[8];
        for (var slot = 0; slot < 8; slot++)
            spots[slot] = ChaosPosition + side * (5f + slot / 4) + TowardCentre * ((slot % 4 - 1.5f) * 0.8f);
        return spots;
    }

    private bool FrontSafeFirst => state.Implosion == ActionId.LatitudinalImplosion;

    private IAiMove DodgeFirstShockwave() => AllTo(FrontSafeFirst ? FrontSpots() : SideSpots(TowardWater));

    private IAiMove DodgeSecondShockwave() => AllTo(FrontSafeFirst ? SideSpots(TowardWater) : FrontSpots());

    private static PartyRole[] WaterBaiters(IReadOnlyList<PartyRole> fluidHolders)
        => new[] { PartyRole.PhysRangedDps, PartyRole.CasterDps, PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.RegenHealer, PartyRole.ShieldHealer }
            .Where(role => !fluidHolders.Contains(role)).Take(2).ToArray();

    private IAiMove SecondPuddlesAndCrystal() => state.FireFirst ? BaitWaterCrystalWithFluidInGroup() : SpreadEntropyAwayFromFire();

    private IAiMove BaitWaterCrystalWithFluidInGroup()
    {
        var spots = SideSpots(-TowardWater);
        var baiters = WaterBaiters(state.FluidHolders);
        for (var i = 0; i < baiters.Length; i++) spots[(int)baiters[i]] = WaterBaitSpot(i);
        return AllTo(spots);
    }

    private IAiMove SpreadEntropyAwayFromFire()
    {
        var spots = SideSpots(TowardWater);
        var groupCentre = ChaosPosition + TowardWater * 5.5f;
        for (var i = 0; i < state.EntropyHolders.Count; i++)
            spots[(int)state.EntropyHolders[i]] = groupCentre + TowardCentre * (i == 0 ? 7.5f : -7.5f);
        return AllTo(spots);
    }
}
