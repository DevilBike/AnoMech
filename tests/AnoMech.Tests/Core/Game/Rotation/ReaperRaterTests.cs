using AnoMech.Core.Game.Rotation;

namespace AnoMech.Tests;

public class ReaperRaterTests
{
    private const uint Slice = 24373, Waxing = 24374, Infernal = 24375, ShadowOfDeath = 24378, SoulSlice = 24380;
    private const uint Gluttony = 24393, Enshroud = 24394, Communio = 24398, ArcaneCircle = 24405;

    private static RotationLog Filler(float duration, float gcd = 2.5f)
    {
        var log = new RotationLog { Job = ReaperRater.ReaperJob, Duration = duration };
        uint[] combo = [Slice, Waxing, Infernal];
        var i = 0;
        for (var t = 0f; t < duration; t += gcd, i++)
            log.Presses.Add((t, i % 12 == 0 ? ShadowOfDeath : combo[i % 3]));
        return log;
    }

    [Test]
    public void AnUnbrokenGcdChainRollsTheWholeTime()
    {
        var report = ReaperRater.Rate(Filler(60f));
        Assert.That(report.Components.Single(c => c.Name == "GCD uptime").Score, Is.EqualTo(1f).Within(0.01f));
    }

    [Test]
    public void AGapInTheGcdsIsListedAsLostTime()
    {
        var log = Filler(60f);
        log.Presses.RemoveAll(p => p.At is > 20f and < 30f);
        var report = ReaperRater.Rate(log);
        Assert.That(report.Losses.Any(l => l.What == "GCD not rolling" && l.Seconds > 7f), Is.True);
        Assert.That(report.Components.Single(c => c.Name == "GCD uptime").Score, Is.LessThan(1f));
    }

    [Test]
    public void TimeWithNothingToHitIsNotHeldAgainstThePlayer()
    {
        var log = Filler(60f);
        log.Presses.RemoveAll(p => p.At is > 20f and < 30f);
        log.Downtime.Add((20f, 30f));
        var report = ReaperRater.Rate(log);
        Assert.That(report.Losses.Where(l => l.What == "GCD not rolling"), Is.Empty);
    }

    [Test]
    public void SoulSpentPastAHundredIsWasted()
    {
        var log = new RotationLog { Job = ReaperRater.ReaperJob, Duration = 10f, StartSoul = 80 };
        log.Presses.Add((0f, SoulSlice));
        var report = ReaperRater.Rate(log);
        Assert.That(report.Components.Single(c => c.Name == "Gauge overcap").Detail, Does.StartWith("30 Soul"));
    }

    [Test]
    public void ArcaneCircleWithTheBurstInsideThePartyBuffsScoresFull()
    {
        var log = Filler(40f);
        log.Presses.Add((5f, ArcaneCircle));
        log.Presses.Add((6f, Enshroud));
        log.Presses.Add((7f, Gluttony));
        log.Presses.Add((15f, Communio));
        log.PartyBuffs.Add((4f, 24f));
        var report = ReaperRater.Rate(log);
        Assert.That(report.Components.Single(c => c.Name == "Burst alignment").Score, Is.EqualTo(1f));
    }

    [Test]
    public void ACooldownLeftReadyIsDrift()
    {
        var log = Filler(120f);
        log.StartingRecasts[ArcaneCircle] = 200f;
        log.StartingRecasts[SoulSlice] = 200f;
        log.Presses.Add((70f, Gluttony));
        var report = ReaperRater.Rate(log);
        Assert.That(report.Losses.Any(l => l.What == "Gluttony held off cooldown" && l.Seconds >= 69f), Is.True);
    }

    [Test]
    public void DeathsDesignFallsOffWhenTheBossChanges()
    {
        var log = new RotationLog { Job = ReaperRater.ReaperJob, Duration = 30f };
        for (var t = 0f; t < 30f; t += 2.5f) log.Presses.Add((t, t == 0f ? ShadowOfDeath : Slice));
        log.BossChanges.Add(10f);
        var report = ReaperRater.Rate(log);
        Assert.That(report.Components.Single(c => c.Name == "Death's Design").Score, Is.EqualTo(0f));
        Assert.That(report.Losses.Any(l => l.What == "Death's Design down" && l.At == 10f), Is.True);
    }
}
