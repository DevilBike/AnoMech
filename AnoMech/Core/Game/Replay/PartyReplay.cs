using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Replay;

// Bots press what their seat pressed in a real pull, at the same moments, and the raid buffs those
// presses grant land on the party (the player included) or the enemy they aimed at. The player's
// own seat is left alone. Movement stays with the scenario's strat.
public static class PartyReplay
{
    // `from`: how far into the recording this run starts. A buff pressed shortly before is
    // already up, with what was left of it.
    public static void Schedule(SimWorld world, IReadOnlyList<PartyReplayPress> presses, float from, float until = float.MaxValue)
    {
        foreach (var press in presses)
        {
            if (press.At < from)
            {
                if (PartyBuffs.ByAction.TryGetValue(press.ActionId, out var buff) && press.At + buff.Duration > from + 0.5f)
                {
                    var remaining = press.At + buff.Duration - from;
                    world.Events.Add(0.1f, () => Grant(world, press, buff, remaining));
                }
                continue;
            }
            if (press.At > until) break;
            world.Events.Add(press.At - from, () => Press(world, press));
        }
    }

    private static void Press(SimWorld world, PartyReplayPress press)
    {
        if (world.Party.Get(press.Role) is not { } member || member is SimPlayer) return;
        if (member is not ISimPartyMember seat || seat.Dead) return;
        var target = Resolve(world, member, press.Target);
        if (press.Target.Kind != ReplayTargetKind.Self && target is null) return;
        if (!seat.UseAction(press.ActionId, target)) return;
        if (PartyBuffs.ByAction.TryGetValue(press.ActionId, out var buff))
            Grant(world, press, buff, buff.Duration, target);
    }

    private static void Grant(SimWorld world, PartyReplayPress press, PartyBuffs.Buff buff, float duration, SimCharacter? target = null)
    {
        if (world.Party.Get(press.Role) is SimPlayer) return;
        if (buff.To == PartyBuffs.Receiver.Enemy)
        {
            (target as SimEnemy ?? NearestEnemy(world, world.Party.Get(press.Role)))?.AddStatus(buff.StatusId, duration);
            return;
        }
        foreach (var member in world.Party.ActiveMembers())
            member.AddStatus(buff.StatusId, duration);
    }

    private static SimCharacter? Resolve(SimWorld world, SimCharacter self, ReplayTarget target) => target.Kind switch
    {
        ReplayTargetKind.Enemy => NearestEnemy(world, self),
        ReplayTargetKind.Ally => world.Party.Get(target.AllyRole) is { } ally && ally.IsAlive() ? ally : null,
        _ => null,
    };

    public static SimEnemy? NearestEnemy(SimWorld world, SimCharacter? from)
        => world.Children.OfType<SimEnemy>()
            .Where(e => e.IsActive && e.Targetable && !e.Dead)
            .OrderBy(e => from is null ? 0f : System.Numerics.Vector3.DistanceSquared(e.Position, from.Position))
            .FirstOrDefault();
}
