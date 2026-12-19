using System;
using System.Collections.Generic;
using System.Linq;

namespace AnoMech.Core.Game.Rotation;

public sealed record RotationLoss(float At, float Seconds, string What);

public sealed record RotationComponent(string Name, float Score, float Weight, string Detail);

public sealed record RotationReport(
    float Score,
    IReadOnlyList<RotationComponent> Components,
    IReadOnlyList<RotationLoss> Losses,
    IReadOnlyList<(float At, string What)> Issues,
    float Duration)
{
    public IEnumerable<string> Lines()
    {
        yield return $"Rotation score: {Score:F0}/100 over {Clock(Duration)}";
        foreach (var c in Components)
            yield return c.Weight > 0f ? $"  {c.Name}: {c.Score * 100f:F0}/100 (weight {c.Weight:F0}) - {c.Detail}" : $"  {c.Name}: n/a - {c.Detail}";
        if (Issues.Count > 0)
        {
            yield return "Deaths and mechanic failures (not in the score):";
            foreach (var (at, what) in Issues) yield return $"  {Clock(at)} {what}";
        }
        if (Losses.Count > 0)
        {
            yield return "Where time was lost:";
            foreach (var loss in Losses) yield return $"  {Clock(loss.At)} {loss.What} ({loss.Seconds:F1}s)";
        }
    }

    public static string Clock(float seconds) => $"{(int)(seconds / 60)}:{seconds % 60:00.0}";
}

// Rates a Reaper's presses against what the fight allowed. Pure arithmetic over a RotationLog,
// so it runs headless; the game's own numbers (potencies, crits) are out of scope.
public static class ReaperRater
{
    public const byte ReaperJob = 39;

    private const uint Slice = 24373, WaxingSlice = 24374, InfernalSlice = 24375, SpinningScythe = 24376, NightmareScythe = 24377;
    private const uint ShadowOfDeath = 24378, WhorlOfDeath = 24379, SoulSlice = 24380, SoulScythe = 24381;
    private const uint Gibbet = 24382, Gallows = 24383, Guillotine = 24384, PlentifulHarvest = 24385, Harpe = 24386, Soulsow = 24387, HarvestMoon = 24388;
    private const uint BloodStalk = 24389, UnveiledGibbet = 24390, UnveiledGallows = 24391, GrimSwathe = 24392, Gluttony = 24393, Enshroud = 24394;
    private const uint VoidReaping = 24395, CrossReaping = 24396, GrimReaping = 24397, Communio = 24398, ArcaneCircle = 24405;
    private const uint ExecutionersGibbet = 36970, ExecutionersGallows = 36971, ExecutionersGuillotine = 36972, Perfectio = 36973;

    private static readonly HashSet<uint> Gcds =
    [
        Slice, WaxingSlice, InfernalSlice, SpinningScythe, NightmareScythe, ShadowOfDeath, WhorlOfDeath, SoulSlice, SoulScythe,
        Gibbet, Gallows, Guillotine, PlentifulHarvest, Harpe, Soulsow, HarvestMoon, VoidReaping, CrossReaping, GrimReaping, Communio,
        ExecutionersGibbet, ExecutionersGallows, ExecutionersGuillotine, Perfectio,
    ];

    private static readonly HashSet<uint> Reapings = [VoidReaping, CrossReaping, GrimReaping];

    public static RotationReport Rate(RotationLog log)
    {
        var presses = log.Presses.Where(p => p.At <= log.Duration).OrderBy(p => p.At).ToList();
        var down = Merge(log.Downtime);
        var active = MathF.Max(1f, log.Duration - Overlap(down, 0f, log.Duration));
        var gcd = MeasuredGcd(presses);
        var losses = new List<RotationLoss>();

        var uptime = GcdUptime(presses, down, log.Duration, active, gcd, losses);
        var dd = DeathsDesignUptime(presses, down, log.BossChanges, log.Duration, active, losses);
        var (burstScore, burstDetail) = Burst(presses, log.PartyBuffs);
        var drift = CooldownDrift(log, presses, down, active, losses);
        var (wasted, overcapDetail) = Overcap(log, presses);

        var components = new List<RotationComponent>
        {
            new("GCD uptime", Clamp((uptime - 0.85f) / 0.15f), 35f, $"{uptime * 100f:F1}% rolling (GCD {gcd:F2}s)"),
            new("Death's Design", Clamp((dd - 0.85f) / 0.15f), 15f, $"{dd * 100f:F1}% uptime"),
            new("Burst alignment", burstScore ?? 0f, burstScore is null ? 0f : 20f, burstDetail),
            new("Cooldown drift", Clamp(1f - drift.Total / (active * 0.08f)), 15f, drift.Detail),
            new("Gauge overcap", Clamp(1f - wasted / 100f), 15f, overcapDetail),
        };
        var weight = components.Sum(c => c.Weight);
        var score = components.Sum(c => c.Score * c.Weight) / MathF.Max(1f, weight) * 100f;
        return new RotationReport(score, components, losses.OrderBy(l => l.At).ToList(), log.Issues.OrderBy(i => i.At).ToList(), log.Duration);
    }

    private static float Clamp(float v) => Math.Clamp(v, 0f, 1f);

    private static float MeasuredGcd(List<(float At, uint ActionId)> presses)
    {
        var gaps = new List<float>();
        for (var i = 1; i < presses.Count; i++)
        {
            var (prevAt, prevId) = presses[i - 1];
            if (!Gcds.Contains(prevId) || Reapings.Contains(prevId)) continue;
            var next = presses.Skip(i).FirstOrDefault(p => Gcds.Contains(p.ActionId));
            if (next.ActionId == 0) continue;
            var gap = next.At - prevAt;
            if (gap is >= 2.0f and <= 2.6f) gaps.Add(gap);
        }
        if (gaps.Count < 5) return 2.5f;
        gaps.Sort();
        return gaps[gaps.Count / 4];
    }

    private static float Recast(uint actionId, float gcd) => Reapings.Contains(actionId) ? gcd * 0.6f : gcd;

    private static float GcdUptime(List<(float At, uint ActionId)> presses, List<(float Start, float End)> down, float duration, float active, float gcd, List<RotationLoss> losses)
    {
        var gcds = presses.Where(p => Gcds.Contains(p.ActionId)).ToList();
        var lost = 0f;
        var rollingFrom = 0f;
        foreach (var (at, id) in gcds.Append((duration, 0u)))
        {
            var idle = at - rollingFrom - Overlap(down, rollingFrom, at);
            if (idle > 0.1f) lost += idle;
            if (idle >= 0.5f) losses.Add(new RotationLoss(rollingFrom, idle, id == 0 ? "no GCD until the end" : "GCD not rolling"));
            if (id != 0) rollingFrom = MathF.Max(rollingFrom, at + Recast(id, gcd));
        }
        return Clamp(1f - lost / active);
    }

    private static float DeathsDesignUptime(List<(float At, uint ActionId)> presses, List<(float Start, float End)> down, List<float> bossChanges, float duration, float active, List<RotationLoss> losses)
    {
        var events = presses.Where(p => p.ActionId is ShadowOfDeath or WhorlOfDeath).Select(p => (p.At, Apply: true))
            .Concat(bossChanges.Select(b => (At: b, Apply: false))).OrderBy(e => e.At).ToList();
        var covered = 0f;
        var ddEnd = 0f;
        var t = 0f;
        var gapStart = (float?)null;
        void Advance(float to)
        {
            if (to <= t) return;
            var upTo = MathF.Min(to, ddEnd);
            if (upTo > t) covered += upTo - t - Overlap(down, t, upTo);
            if (ddEnd < to)
            {
                var from = MathF.Max(t, ddEnd);
                var missing = to - from - Overlap(down, from, to);
                if (missing > 0.5f) gapStart ??= from;
            }
            t = to;
        }
        foreach (var (at, apply) in events)
        {
            Advance(at);
            if (apply)
            {
                if (gapStart is { } g && at - g >= 3f) losses.Add(new RotationLoss(g, at - g - Overlap(down, g, at), "Death's Design down"));
                gapStart = null;
                ddEnd = ddEnd > at ? MathF.Min(ddEnd + 30f, at + 60f) : at + 30f;
            }
            else ddEnd = MathF.Min(ddEnd, at);
        }
        Advance(duration);
        if (gapStart is { } last && duration - last >= 3f) losses.Add(new RotationLoss(last, duration - last - Overlap(down, last, duration), "Death's Design down"));
        return Clamp(covered / active);
    }

    private static (float? Score, string Detail) Burst(List<(float At, uint ActionId)> presses, List<(float Start, float End)> partyBuffs)
    {
        var circles = presses.Where(p => p.ActionId == ArcaneCircle).Select(p => p.At).ToList();
        if (circles.Count == 0) return (partyBuffs.Count > 0 ? 0f : null, "no Arcane Circle pressed");
        var aligned = partyBuffs.Count == 0 ? (int?)null : circles.Count(c => partyBuffs.Any(b => MathF.Abs(b.Start - c) <= 8f));
        var loaded = circles.Count(c =>
            presses.Any(p => p.ActionId == Enshroud && p.At >= c - 3f && p.At <= c + 12f)
            && presses.Any(p => p.ActionId is Perfectio or Communio && p.At >= c && p.At <= c + 20f));
        var share = (float)loaded / circles.Count;
        var detail = $"{loaded}/{circles.Count} Arcane Circles with an Enshroud burst inside";
        if (aligned is not { } a) return (share, detail);
        detail += $", {a}/{circles.Count} lined up with the party's buffs";
        return ((share + (float)a / circles.Count) / 2f, detail);
    }

    private sealed record Drift(float Total, string Detail);

    private static Drift CooldownDrift(RotationLog log, List<(float At, uint ActionId)> presses, List<(float Start, float End)> down, float active, List<RotationLoss> losses)
    {
        float Track(uint id, float recast, string name)
        {
            var ready = log.StartingRecasts.GetValueOrDefault(id, 0f);
            var drift = 0f;
            foreach (var (at, _) in presses.Where(p => p.ActionId == id))
            {
                var late = at - ready - Overlap(down, ready, at);
                if (late > 0f) drift += late;
                if (late >= 5f) losses.Add(new RotationLoss(ready, late, $"{name} held off cooldown"));
                ready = MathF.Max(ready, at) + recast;
            }
            var tail = log.Duration - ready - Overlap(down, ready, log.Duration);
            if (tail > 0f)
            {
                drift += tail;
                if (tail >= 5f) losses.Add(new RotationLoss(ready, tail, $"{name} ready and never pressed"));
            }
            return drift;
        }

        var circle = Track(ArcaneCircle, 120f, "Arcane Circle");
        var gluttony = Track(Gluttony, 60f, "Gluttony");
        var capped = SoulSliceCapped(log, presses, down, losses);
        return new Drift(circle + gluttony + capped,
            $"Arcane Circle {circle:F0}s, Gluttony {gluttony:F0}s late; Soul Slice sat on 2 charges {capped:F0}s");
    }

    private static float SoulSliceCapped(RotationLog log, List<(float At, uint ActionId)> presses, List<(float Start, float End)> down, List<RotationLoss> losses)
    {
        const float recharge = 30f;
        var fullAt = log.StartingRecasts.GetValueOrDefault(SoulSlice, 0f);
        var capped = 0f;
        foreach (var (at, _) in presses.Where(p => p.ActionId is SoulSlice or SoulScythe))
        {
            if (at > fullAt)
            {
                var wasted = at - fullAt - Overlap(down, fullAt, at);
                capped += wasted;
                if (wasted >= 5f) losses.Add(new RotationLoss(fullAt, wasted, "Soul Slice capped on charges"));
            }
            fullAt = MathF.Max(fullAt, at) + recharge;
        }
        if (log.Duration > fullAt) capped += log.Duration - fullAt - Overlap(down, fullAt, log.Duration);
        return capped;
    }

    private static (float Wasted, string Detail) Overcap(RotationLog log, List<(float At, uint ActionId)> presses)
    {
        int soul = log.StartSoul, shroud = log.StartShroud;
        int soulWaste = 0, shroudWaste = 0;
        foreach (var (_, id) in presses)
        {
            switch (id)
            {
                case Slice or WaxingSlice or InfernalSlice or SpinningScythe or NightmareScythe or HarvestMoon:
                    Gain(ref soul, 10, ref soulWaste); break;
                case SoulSlice or SoulScythe:
                    Gain(ref soul, 50, ref soulWaste); break;
                case BloodStalk or GrimSwathe or UnveiledGibbet or UnveiledGallows or Gluttony:
                    soul = Math.Max(0, soul - 50); break;
                case Gibbet or Gallows or Guillotine or ExecutionersGibbet or ExecutionersGallows or ExecutionersGuillotine:
                    Gain(ref shroud, 10, ref shroudWaste); break;
                case PlentifulHarvest:
                    Gain(ref shroud, 50, ref shroudWaste); break;
                case Enshroud:
                    shroud = Math.Max(0, shroud - 50); break;
            }
        }
        return (soulWaste + shroudWaste, $"{soulWaste} Soul and {shroudWaste} Shroud wasted");

        static void Gain(ref int gauge, int amount, ref int waste)
        {
            var total = gauge + amount;
            if (total > 100) waste += total - 100;
            gauge = Math.Min(100, total);
        }
    }

    private static List<(float Start, float End)> Merge(List<(float Start, float End)> windows)
    {
        var merged = new List<(float Start, float End)>();
        foreach (var w in windows.Where(w => w.End > w.Start).OrderBy(w => w.Start))
        {
            if (merged.Count > 0 && w.Start <= merged[^1].End)
                merged[^1] = (merged[^1].Start, MathF.Max(merged[^1].End, w.End));
            else merged.Add(w);
        }
        return merged;
    }

    private static float Overlap(List<(float Start, float End)> windows, float from, float to)
    {
        if (to <= from) return 0f;
        var sum = 0f;
        foreach (var (s, e) in windows)
            sum += MathF.Max(0f, MathF.Min(e, to) - MathF.Max(s, from));
        return sum;
    }
}
