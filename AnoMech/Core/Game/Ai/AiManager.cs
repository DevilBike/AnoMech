using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Core.Native.Interfaces;

namespace AnoMech.Core.Game.Ai;

// Drives slot-ordered party movement from a scenario's position functions.
// Owns jitter, run speed, and event scheduling. Position functions return an
// AiMove whose entries are scenario-local XZ coords — same space MoveTo
// consumes, so AiManager forwards them as-is. Eye-spawn flip and slot
// reordering are handled inside the AiMove before it reaches here.
public sealed class AiManager
{
    // Measured in-game.
    public const float RunSpeed = 6.5f;
    public const float SprintSpeed = 8.3f;
    private const float DefaultJitter = 0.3f;
    // Move's deadline math leaves zero margin, and a move needing speed within a hair of RunSpeed
    // arrives short. Only ever makes arrival earlier.
    private const float MoveDeadlineSafetyMargin = 0.25f;

    private readonly SimWorld world;
    private readonly List<float> moveTimes = [];

    private readonly bool leaveLate;

    // leaveLate: a move with no arrivalTime of its own counts the next move as its deadline when
    // the user has BotsMoveLate on. Only for strats whose every hit lands at or after the move
    // that follows it; a hit between the two would catch the bot on its way.
    public AiManager(SimWorld world, bool leaveLate = false)
    {
        this.world = world;
        this.leaveLate = leaveLate;
    }

    /// <summary>Schedule bots movement</summary> 
    /// <param name="arrivalTime">If not empty, this is expected arrival time for bots. They will sprint if there is not enough time to walk, and they will leave as late as possible otherwise</param>
    /// <param name="sprint">Ignored if arrivalTime is set. Sprint towards target instead of walking</param>
    /// <param name="leaveLate">False keeps this move prompt even on a leaveLate manager: a turn to face a gaze, or a spot that must be left at once.</param>
    public void Move(float time, Func<IAiMove> positions, float jitter = DefaultJitter, float? arrivalTime = null, bool sprint = false, bool leaveLate = true,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        moveTimes.Add(time);
        world.Events.Add(time, () =>
        {
            var deadline = arrivalTime ?? (this.leaveLate && leaveLate && Plugin.Config.BotsMoveLate ? NextMoveAfter(time) : null);
            var move = positions();
            for (int i = 0; i < 8; i++)
            {
                if (move[i] is not { } local) continue;
                var member = world.Party.Get(i);
                if (member == null || !member.IsAlive()) continue;
                var target = Jitter(new Vector3(local.X, 0f, local.Y), jitter);
                var partyMember = member as ISimPartyMember;
                var role = partyMember?.Role.ToString() ?? $"slot{i}";
                var dist = Vector2.Distance(new Vector2(member.Position.X, member.Position.Z), new Vector2(target.X, target.Z));
                var (sprinting, delay) = deadline is { } arrival
                    ? PlanArrival(dist, arrival - time - MoveDeadlineSafetyMargin, sprint && arrivalTime is null)
                    : (sprint, 0f);
                var speed = sprinting ? SprintSpeed : RunSpeed;

                if (sprinting) partyMember?.UseSprint(dist / SprintSpeed + 1f);
                // `for`: the spot before the jitter, which each client rolls on its own stream.
                AnoMech.Core.DiagnosticLog.Info($"[AiManager] Move@{time:F1}: {role} ({member.Position.X:F1},{member.Position.Z:F1}) -> ({target.X:F1},{target.Z:F1}) for ({local.X:F2},{local.Y:F2}) {dist:F1}y{(sprinting ? " sprinting" : "")}{(delay > 0f ? $", leaving in {delay:F2}s" : "")}.");
                if (delay > 0f) world.Events.Add(delay, () => member.MoveTo(target, speed: speed), file, line);
                else member.MoveTo(target, speed: speed);
            }
        }, file, line);
    }

    // For strats that steer bots themselves: with BotsMoveLate on, the walk starts as late as
    // still reaches `to` within `secondsLeft`.
    public static void MoveBefore(SimWorld world, SimCharacter member, Vector3 to, float speed, float secondsLeft)
    {
        var walk = Vector2.Distance(new Vector2(member.Position.X, member.Position.Z), new Vector2(to.X, to.Z)) / speed;
        var delay = Plugin.Config.BotsMoveLate ? secondsLeft - MoveDeadlineSafetyMargin - walk : 0f;
        if (delay > 0f) world.Events.Add(delay, () => { if (member.IsAlive()) member.MoveTo(to, speed: speed); });
        else member.MoveTo(to, speed: speed);
    }

    // Walk, leaving as late as still arrives in time; sprint now if walking can't make it.
    private static (bool Sprint, float Delay) PlanArrival(float dist, float available, bool sprint = false)
    {
        var slack = available - dist / (sprint ? SprintSpeed : RunSpeed);
        return slack >= 0f ? (sprint, slack) : (true, 0f);
    }

    private float? NextMoveAfter(float time)
    {
        float? next = null;
        foreach (var t in moveTimes)
            if (t > time && (next is null || t < next)) next = t;
        return next;
    }

    // `target` is read when the press happens and a null one skips it; no `target` presses on
    // themselves.
    public void UseAction(float time, PartyRole role, uint actionId, Func<SimCharacter?>? target = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => UseAction(time, role, _ => actionId, target, file, line);

    // The action picked from the member's job, e.g. Arm's Length or Surecast.
    public void UseAction(float time, PartyRole role, Func<byte, uint> actionForJob, Func<SimCharacter?>? target = null,
        [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        => world.Events.Add(time, () =>
        {
            if (world.Party.Get(role) is not ISimPartyMember member) return;
            var at = target?.Invoke();
            if (target is not null && at is null) return;
            member.UseAction(actionForJob(member.ClassJob), at);
        }, file, line);

    public void Automarker(float time, Func<Dictionary<PartyRole, Sign>> mapping, [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
    {
        world.Events.Add(time, () =>
        {
            world.Party.ClearMarks();
            var marks = mapping();
            AnoMech.Core.DiagnosticLog.Info($"[AiManager] Automarker@{time:F1}: [{string.Join(", ", marks.Select(kv => $"{kv.Key}={kv.Value}"))}].");
            foreach (var (role, sign) in marks)
                if (world.Party.Get(role) is { } member && member.IsAlive())
                    world.Party.Mark(sign, member);
        }, file, line);
    }

    private Vector3 Jitter(Vector3 target, float radius)
    {
        var rng = world.Stream("ai-jitter");
        var theta = rng.NextDouble() * 2.0 * Math.PI;
        var r = radius * MathF.Sqrt((float)rng.NextDouble());
        return new Vector3(
            target.X + r * MathF.Cos((float)theta),
            target.Y,
            target.Z + r * MathF.Sin((float)theta));
    }
}
