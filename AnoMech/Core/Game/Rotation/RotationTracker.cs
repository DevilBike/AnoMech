using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Replay;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game.Rotation;

// Watches one rotation practice run: what the player pressed and when, when nothing could be hit,
// when the party's raid buffs were up, and when the boss became another actor.
public sealed class RotationTracker
{
    private static readonly HashSet<ushort> RaidBuffStatuses =
        PartyBuffs.ByAction.Where(b => b.Key != 24405).Select(b => b.Value.StatusId).ToHashSet();

    private static readonly Dictionary<int, uint> ReaperGroups = new()
    {
        [8] = 24380,   // Soul Slice
        [12] = 24393,  // Gluttony
        [21] = 24405,  // Arcane Circle
    };

    private readonly RotationLog log;
    private readonly float end;
    private float now;
    private float? downSince, buffSince;
    private (float At, uint ActionId)? casting;
    private HashSet<SimEnemy> bosses = [];

    public RotationTracker(byte job, RotationSeed? seed, float end)
    {
        this.end = end;
        var gauge = seed?.Gauge ?? [];
        log = new RotationLog
        {
            Job = job,
            StartSoul = gauge.Length > 0 ? gauge[0] : (byte)0,
            StartShroud = gauge.Length > 1 ? gauge[1] : (byte)0,
        };
        foreach (var recast in seed?.Recasts ?? [])
            if (ReaperGroups.TryGetValue(recast.Group, out var action))
                log.StartingRecasts[action] = recast.Total - recast.Elapsed;
    }

    public bool Rates => log.Job == ReaperRater.ReaperJob;

    public void CastStarted(uint actionId) => casting = (now, actionId);
    public void CastInterrupted() => casting = null;

    public void Resolved(uint actionId)
    {
        if (now > end) return;
        var at = casting is { } c && c.ActionId == actionId ? c.At : now;
        casting = null;
        log.Presses.Add((at, actionId));
    }

    public void Issue(string what) => log.Issues.Add((now, what));

    public void Tick(float deltaSeconds, SimWorld world)
    {
        if (now > end) return;
        now += deltaSeconds;
        var enemies = world.Children.OfType<SimEnemy>().Where(e => e.IsActive && e.Targetable && !e.Dead).ToHashSet();

        Toggle(ref downSince, enemies.Count == 0, log.Downtime);
        var buffed = world.Party.Player is { } player && player.ActiveStatuses.Any(s => RaidBuffStatuses.Contains(s.StatusId))
                     || enemies.Any(e => e.ActiveStatuses.Any(s => RaidBuffStatuses.Contains(s.StatusId)));
        Toggle(ref buffSince, buffed, log.PartyBuffs);

        if (enemies.Count > 0 && !enemies.Overlaps(bosses))
        {
            if (bosses.Count > 0) log.BossChanges.Add(now);
            bosses = enemies;
        }
        else if (enemies.Count > 0) bosses.UnionWith(enemies);
    }

    private void Toggle(ref float? since, bool on, List<(float Start, float End)> windows)
    {
        if (on) since ??= now;
        else if (since is { } s)
        {
            windows.Add((s, now));
            since = null;
        }
    }

    public RotationReport Finish()
    {
        if (downSince is { } d) log.Downtime.Add((d, now));
        if (buffSince is { } b) log.PartyBuffs.Add((b, now));
        downSince = buffSince = null;
        log.Duration = now < end ? now : end;
        return ReaperRater.Rate(log);
    }
}
