using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad.P5UltimaRepeater;

public sealed class UmadP5UltimaRepeaterAi : IScenarioAi<UmadP5UltimaRepeaterState>
{
    public string Name => "Role stacks";

    public void Run(UmadP5UltimaRepeaterState state, SimWorld world)
        => world.Events.Add(1.5f, () => GoToRoleStacks(world));

    private static void GoToRoleStacks(SimWorld world)
    {
        foreach (var role in PerRole.All)
            if (world.Party.Get(role) is { } member && member.IsAlive())
                member.MoveTo(UmadP5FellForces.RoleStackSpot(role), 6f);
    }
}
