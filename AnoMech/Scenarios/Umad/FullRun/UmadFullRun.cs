using System.Collections.Generic;
using System.Linq;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.Game.Replay;
using AnoMech.Core.Game.Rotation;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3BlackHole;
using AnoMech.Scenarios.Umad.P3Bowels;
using AnoMech.Scenarios.Umad.P3LimitCut;
using AnoMech.Scenarios.Umad.P4KefkaSays;
using AnoMech.Scenarios.Umad.P5FullFight;

namespace AnoMech.Scenarios.Umad.FullRun;

public sealed record UmadFullRunStrat(string Name, bool ReplaysStatic) : IScenarioAi
{
    public string? Group => "NA";
}

// The fight from a phase start to the end of P5 in one pull, for rotation practice: no reset of
// recasts or gauge between mechanics. Offsets are seconds from the start of P3.
public abstract class UmadFullRun : ScenarioChain, IRotationPractice
{
    public const float LimitCutAt = 68.80f;
    public const float BlackHoleAt = 123.82f;
    public const float P4At = 308.03f;
    // A P4 that meets the DPS check casts its second Ultima Upsurge 127s after Kefka Says starts,
    // and P5's first Ultima Repeater starts 34.1s after that.
    public const float P5At = P4At + 161.5f;
    public const float P5Length = UmadP5FullFightScenario.End;
    public const float FightEnd = P5At + P5Length;

    public override IReadOnlyList<IScenarioAi> AiStrats =>
    [
        new UmadFullRunStrat("Your static (log replay)", ReplaysStatic: true),
        new UmadFullRunStrat("Bots without rotations", ReplaysStatic: false),
    ];

    public IReadOnlyDictionary<PartyRole, (byte Job, string Name)>? BotJobs => new Dictionary<PartyRole, (byte, string)>
    {
        [PartyRole.MainTank] = (32, "Dark Knight"),
        [PartyRole.OffTank] = (19, "Paladin"),
        [PartyRole.RegenHealer] = (24, "White Mage"),
        [PartyRole.ShieldHealer] = (28, "Scholar"),
        [PartyRole.MeleeDpsA] = (34, "Samurai"),
        [PartyRole.MeleeDpsB] = (39, "Reaper"),
        [PartyRole.PhysRangedDps] = (31, "Machinist"),
        [PartyRole.CasterDps] = (27, "Summoner"),
    };

    // Where this run starts, in P3 seconds.
    protected abstract float StartsAt { get; }
    public abstract RotationSeed? RotationStart { get; }
    public float RotationEnd => FightEnd - StartsAt;
    protected override float End => FightEnd - StartsAt + 2f;

    protected override void RunStrat(SimWorld world, int? selectedAi)
    {
        if (selectedAi is not { } idx || idx >= AiStrats.Count || !((UmadFullRunStrat)AiStrats[idx]).ReplaysStatic) return;
        PartyReplay.Schedule(world, UmadStaticReplayData.Presses.Concat(EstimatedP5Buffs()).OrderBy(p => p.At).ToList(), StartsAt);
    }

    // UNVERIFIED: the recording ends in P4, so P5 raid buffs follow the same jobs' 2-minute
    // cadence from their last recorded use, held until P5 has a boss to hit.
    private static IEnumerable<PartyReplayPress> EstimatedP5Buffs()
    {
        foreach (var group in UmadStaticReplayData.Presses.Where(p => PartyBuffs.IsRaidBuff(p.ActionId) && p.Role != PartyRole.MeleeDpsB)
                     .GroupBy(p => (p.Role, p.ActionId)))
        {
            var last = group.Max(p => p.At);
            var target = group.First().Target;
            for (var at = System.MathF.Max(last + 120f, P5At + 7f); at < FightEnd; at += 120f)
                yield return new PartyReplayPress(at, group.Key.Role, group.Key.ActionId, target);
        }
    }

    protected static UmadP4KefkaSaysScenario P4() => new(enrage: false);
}

public sealed class UmadP3ToEndScenario : UmadFullRun
{
    private readonly IReadOnlyList<Part> parts;

    public UmadP3ToEndScenario()
    {
        var limitCut = new UmadP3LimitCutScenario();
        parts =
        [
            new(0f, new UmadP3BowelsScenario(limitCut)),
            new(LimitCutAt, limitCut),
            new(BlackHoleAt, new UmadP3BlackHoleScenario()),
            new(P4At, P4()),
            new(P5At, new UmadP5FullFightScenario()),
        ];
    }

    public override string Name => "P3 to End (rotation practice)";
    protected override IReadOnlyList<Part> Parts => parts;
    protected override float StartsAt => 0f;
    public override RotationSeed? RotationStart => UmadStaticReplayData.P3Start;
}

public sealed class UmadP4ToEndScenario : UmadFullRun
{
    private readonly IReadOnlyList<Part> parts =
    [
        new(0f, P4()),
        new(P5At - P4At, new UmadP5FullFightScenario()),
    ];

    public override string Name => "P4 to End (rotation practice)";
    protected override IReadOnlyList<Part> Parts => parts;
    protected override float StartsAt => P4At;
    public override RotationSeed? RotationStart => UmadStaticReplayData.P4Start;
}
