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
        [PartyRole.MeleeDpsB] = 67.5f,
        [PartyRole.CasterDps] = 112.5f,
        [PartyRole.ShieldHealer] = 157.5f,
        [PartyRole.RegenHealer] = 202.5f,
        [PartyRole.PhysRangedDps] = 247.5f,
        [PartyRole.MeleeDpsA] = 292.5f,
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
        var unhit = UmadP5MaddeningOrchestraState.NonTanks.Except(state.FirstHolyTargets)
            .Where(role => world.Party.Get(role) is { } m && m.IsAlive())
            .ToList();
        foreach (var (role, spot) in ClosestBaitSpots(world, unhit))
            Send(world, role, spot, within);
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

    private static IEnumerable<(PartyRole Role, Vector3 Spot)> ClosestBaitSpots(SimWorld world, List<PartyRole> unhit)
    {
        var spots = BaitCardinals.Select(degrees => Compass(degrees, BaitRadius)).ToArray();
        var from = unhit.Select(role => world.Party.Get(role)!.Position).ToArray();
        var best = Permutations(Enumerable.Range(0, spots.Length).ToArray())
            .MinBy(order => from.Select((p, i) => Vector2.Distance(new(p.X, p.Z), new(spots[order[i]].X, spots[order[i]].Z))).Sum())!;
        return unhit.Select((role, i) => (role, spots[best[i]]));
    }

    private static IEnumerable<int[]> Permutations(int[] items)
    {
        if (items.Length <= 1) { yield return items; yield break; }
        foreach (var first in items)
            foreach (var rest in Permutations(items.Where(x => x != first).ToArray()))
                yield return [first, .. rest];
    }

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
