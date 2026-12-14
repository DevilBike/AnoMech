using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

using static AnoMech.Scenarios.Umad.P5MaddeningOrchestra.UmadP5MaddeningOrchestraScenario;

namespace AnoMech.Scenarios.Umad.P5MaddeningOrchestra;

public sealed class UmadP5MaddeningOrchestraAi : IScenarioAi<UmadP5MaddeningOrchestraState>
{
    public string Name => "Clock spots";

    private const float Speed = 6.5f;
    private const float ClockRadius = 11f;
    private const float BaitRadius = 4f;

    private static readonly Dictionary<PartyRole, float> ClockDegrees = new()
    {
        [PartyRole.MainTank] = 22.5f,
        [PartyRole.PhysRangedDps] = 112.5f,
        [PartyRole.CasterDps] = 67.5f,
        [PartyRole.MeleeDpsB] = 157.5f,
        [PartyRole.MeleeDpsA] = 202.5f,
        [PartyRole.ShieldHealer] = 247.5f,
        [PartyRole.RegenHealer] = 292.5f,
        [PartyRole.OffTank] = 337.5f,
    };

    private static readonly float[] BaitCardinals = [270f, 180f, 90f];

    public void Run(UmadP5MaddeningOrchestraState state, SimWorld world)
    {
        world.Events.Add(SpreadAt, () => SpreadToClockSpots(world, FirstSet - SpreadAt));
        world.Events.Add(StepInAt, () => UnhitStepInAndTanksPairUp(world, state, SecondSet - StepInAt));
        world.Events.Add(SplitAt, () => SplitForMarks(world, MarksExpire - SplitAt));
        world.Events.Add(ReturnAt, () => ReturnToRoleStacks(world, FirstSwing - ReturnAt));
    }

    private const float SpreadAt = 1.5f;
    private const float StepInAt = FirstSet + 0.2f;
    private const float SplitAt = SecondSet + 0.3f;
    private const float ReturnAt = MarksExpire + 0.3f;

    private static void SpreadToClockSpots(SimWorld world, float within)
    {
        foreach (var (role, degrees) in ClockDegrees)
            Send(world, role, Compass(degrees, ClockRadius), within);
    }

    private static void UnhitStepInAndTanksPairUp(SimWorld world, UmadP5MaddeningOrchestraState state, float within)
    {
        var free = BaitCardinals.ToList();
        foreach (var role in UmadP5MaddeningOrchestraState.NonTanks.Except(state.FirstHolyTargets))
        {
            var preferred = PreferredCardinal(role);
            var spot = free.Contains(preferred) ? preferred : free[0];
            free.Remove(spot);
            Send(world, role, Compass(spot, BaitRadius), within);
        }
        Send(world, PartyRole.MainTank, new Vector3(0.6f, 0f, -5.5f), within);
        Send(world, PartyRole.OffTank, new Vector3(-0.6f, 0f, -5.5f), within);
    }

    private static void SplitForMarks(SimWorld world, float within)
    {
        foreach (var (role, i) in UmadP5MaddeningOrchestraState.NonTanks.Select((r, i) => (r, i)))
            Send(world, role, new Vector3(0f, 0f, 10f) + Compass(i * 60f, 1f), within);
        Send(world, PartyRole.MainTank, new Vector3(0f, 0f, -18f), within);
        Send(world, PartyRole.OffTank, new Vector3(0f, 0f, -3f), within);
    }

    private static void ReturnToRoleStacks(SimWorld world, float within)
    {
        foreach (var role in PerRole.All)
            Send(world, role, UmadP5FellForces.RoleStackSpot(role), within);
    }

    private static float PreferredCardinal(PartyRole role) => role switch
    {
        PartyRole.RegenHealer or PartyRole.ShieldHealer => 270f,
        PartyRole.MeleeDpsA or PartyRole.MeleeDpsB => 180f,
        _ => 90f,
    };

    private static Vector3 Compass(float degrees, float radius)
    {
        var rad = degrees * MathF.PI / 180f;
        return new Vector3(MathF.Sin(rad), 0f, -MathF.Cos(rad)) * radius;
    }

    private static void Send(SimWorld world, PartyRole role, Vector3 to, float within)
    {
        if (world.Party.Get(role) is { } member && member.IsAlive()) AiManager.MoveBefore(world, member, to, Speed, within);
    }
}
