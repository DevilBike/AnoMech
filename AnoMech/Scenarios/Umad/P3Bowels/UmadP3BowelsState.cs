using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using AnoMech.Core;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P3LimitCut;
using static AnoMech.Scenarios.Umad.UmadConstants;

namespace AnoMech.Scenarios.Umad.P3Bowels;

public sealed class UmadP3BowelsScenarioObjects
{
    public SimEnemy? Kefka { get; set; }
    public SimEnemy? Chaos { get; set; }
    public SimEnemy? Exdeath { get; set; }
}

// The winds and the wind crystal's spot belong to Limit Cut, which resolves them; when one
// follows, they are its roll, so both halves of Bowels agree.
public sealed class UmadP3BowelsState
{
    public UmadP3BowelsScenarioObjects Objects { get; } = new();
    public IReadOnlyDictionary<PartyRole, Wind> Winds { get; }
    public int WindSpot { get; }
    public bool FireClockwiseOfWind { get; }
    // Which pair of debuffs runs out first: Entropy with the fire crystal, or Dynamic Fluid with the water one.
    public bool FireFirst { get; }
    public IReadOnlyList<PartyRole> EntropyHolders { get; }
    public IReadOnlyList<PartyRole> FluidHolders { get; }
    public uint Implosion { get; }

    public float WindHeading => UmadP3LimitCutState.SpotHeading(WindSpot);
    public float FireHeading => WindHeading + (FireClockwiseOfWind ? -MathF.PI / 2f : MathF.PI / 2f);
    public float WaterHeading => WindHeading + (FireClockwiseOfWind ? MathF.PI / 2f : -MathF.PI / 2f);
    public Vector3 WindCrystalPos => UmadP3LimitCutState.OnCircle(WindHeading, CrystalRadius);
    public Vector3 FireCrystalPos => UmadP3LimitCutState.OnCircle(FireHeading, CrystalRadius);
    public Vector3 WaterCrystalPos => UmadP3LimitCutState.OnCircle(WaterHeading, CrystalRadius);

    public const float CrystalRadius = 14f;

    public UmadP3BowelsState(Rng rng, UmadP3LimitCutState winds)
    {
        Winds = winds.Winds;
        WindSpot = winds.BossSpot;
        FireClockwiseOfWind = rng.NextBool();
        FireFirst = rng.NextBool();
        var supports = rng.Shuffle(Supports).ToArray();
        var dps = rng.Shuffle(Dps).ToArray();
        EntropyHolders = [supports[0], dps[0]];
        FluidHolders = [supports[1], dps[1]];
        Implosion = rng.NextBool() ? ActionId.LatitudinalImplosion : ActionId.LongitudinalImplosion;
    }

    public IReadOnlyList<PartyRole> FirstHolders => FireFirst ? EntropyHolders : FluidHolders;
    public IReadOnlyList<PartyRole> SecondHolders => FireFirst ? FluidHolders : EntropyHolders;

    public static bool OnChaosSide(PartyRole role)
        => role is PartyRole.MainTank or PartyRole.RegenHealer or PartyRole.MeleeDpsA or PartyRole.MeleeDpsB;

    private static readonly PartyRole[] Supports = [PartyRole.MainTank, PartyRole.OffTank, PartyRole.RegenHealer, PartyRole.ShieldHealer];
    private static readonly PartyRole[] Dps = [PartyRole.MeleeDpsA, PartyRole.MeleeDpsB, PartyRole.PhysRangedDps, PartyRole.CasterDps];
}
