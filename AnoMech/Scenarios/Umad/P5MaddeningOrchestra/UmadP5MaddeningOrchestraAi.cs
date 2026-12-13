using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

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
        world.Events.Add(1.5f, () => SpreadToClockSpots(world));
        world.Events.Add(UmadP5MaddeningOrchestraScenario.FirstSet + 0.2f, () => UnhitStepInAndTanksPairUp(world, state));
        world.Events.Add(UmadP5MaddeningOrchestraScenario.SecondSet + 0.3f, () => SplitForMarks(world));
        world.Events.Add(UmadP5MaddeningOrchestraScenario.MarksExpire + 0.3f, () => ReturnToRoleStacks(world));
    }

    private static void SpreadToClockSpots(SimWorld world)
    {
        foreach (var (role, degrees) in ClockDegrees)
            Send(world, role, Compass(degrees, ClockRadius));
    }

    private static void UnhitStepInAndTanksPairUp(SimWorld world, UmadP5MaddeningOrchestraState state)
    {
        var free = BaitCardinals.ToList();
        foreach (var role in UmadP5MaddeningOrchestraState.NonTanks.Except(state.FirstHolyTargets))
        {
            var preferred = PreferredCardinal(role);
            var spot = free.Contains(preferred) ? preferred : free[0];
            free.Remove(spot);
            Send(world, role, Compass(spot, BaitRadius));
        }
        Send(world, PartyRole.MainTank, new Vector3(0.6f, 0f, -5.5f));
        Send(world, PartyRole.OffTank, new Vector3(-0.6f, 0f, -5.5f));
    }

    private static void SplitForMarks(SimWorld world)
    {
        foreach (var (role, i) in UmadP5MaddeningOrchestraState.NonTanks.Select((r, i) => (r, i)))
            Send(world, role, new Vector3(0f, 0f, 10f) + Compass(i * 60f, 1f));
        Send(world, PartyRole.MainTank, new Vector3(0f, 0f, -18f));
        Send(world, PartyRole.OffTank, new Vector3(0f, 0f, -3f));
    }

    private static void ReturnToRoleStacks(SimWorld world)
    {
        foreach (var role in PerRole.All)
            Send(world, role, UmadP5FellForces.RoleStackSpot(role));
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

    private static void Send(SimWorld world, PartyRole role, Vector3 to)
    {
        if (world.Party.Get(role) is { } member && member.IsAlive()) member.MoveTo(to, Speed);
    }
}
