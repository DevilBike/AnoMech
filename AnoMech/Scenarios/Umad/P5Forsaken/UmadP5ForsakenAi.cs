using System;
using System.Numerics;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad.P5Forsaken;

public sealed class UmadP5ForsakenAi : IScenarioAi<UmadP5ForsakenState>
{
    public string Name => "C-4-1-2-3";

    private const float Speed = 6.5f;
    private const float ClumpRadius = 0.6f;
    private const float LeaveAfterBaitAppears = 0.3f;

    private static readonly Vector3 C = new(0f, 0f, 13.5f);
    private static readonly Vector3 Four = new(-6.75f, 0f, 6.75f);
    private static readonly Vector3 One = new(-6.75f, 0f, -6.75f);
    private static readonly Vector3 Two = new(6.75f, 0f, -6.75f);
    private static readonly Vector3 Three = new(6.75f, 0f, 6.75f);

    private static readonly Vector3[][] Routes =
    [
        [Four],
        [new(-10f, 0f, 3f), new(-10f, 0f, -3f), One],
        [new(-3f, 0f, -10f), new(3f, 0f, -10f), Two],
        [new(10f, 0f, -3f), new(10f, 0f, 3f), Three],
    ];

    public void Run(UmadP5ForsakenState state, SimWorld world)
    {
        world.Events.Add(2.2f, () => StackAt(world, C));
        for (var set = 0; set < Routes.Length; set++)
            WalkWithoutCuttingThroughBlackHoles(world, UmadP5ForsakenScenario.SetStarts[set] + LeaveAfterBaitAppears, set == 0 ? C : Routes[set - 1][^1], Routes[set]);
    }

    private static void WalkWithoutCuttingThroughBlackHoles(SimWorld world, float leaveAt, Vector3 from, Vector3[] waypoints)
    {
        var at = leaveAt;
        foreach (var waypoint in waypoints)
        {
            var to = waypoint;
            world.Events.Add(at, () => StackAt(world, to));
            at += new Vector2(to.X - from.X, to.Z - from.Z).Length() / Speed + 0.15f;
            from = to;
        }
    }

    private static void StackAt(SimWorld world, Vector3 spot)
    {
        foreach (var role in PerRole.All)
        {
            if (world.Party.Get(role) is not { } member || !member.IsAlive()) continue;
            var angle = (int)role * MathF.PI / 4f;
            member.MoveTo(spot + new Vector3(MathF.Sin(angle), 0f, MathF.Cos(angle)) * ClumpRadius, Speed);
        }
    }
}
