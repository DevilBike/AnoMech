using System.Collections.Generic;
using AnoMech.Core.Game;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;
using static AnoMech.Core.Game.Party.PartyRole;
using static AnoMech.Scenarios.Umad.P5FullFight.UmadP5FullFightScenario;

namespace AnoMech.Scenarios.Umad.P5FullFight;

public sealed class UmadP5FullFightAi : IScenarioAi
{
    public string Name => "NA, ikuyamitty mit";
    public string Group => "NA";

    private sealed record MitCall(float At, string Mechanic, Dictionary<PartyRole, string> Use);

    private static readonly MitCall[] Plan =
    [
        new(UltimaRepeaterStart + 4.5f, "Ultima Repeater", new()
        {
            [MainTank] = "Reprisal", [OffTank] = "Party mit",
            [RegenHealer] = "Plenary Indulgence (WHM) / Collective Unconscious (AST)",
            [ShieldHealer] = "Spreadlo + Sacred Soil (SCH) / Zoe + Holos + Kerachole (SGE)",
            [PhysRangedDps] = "Party mit",
        }),
        new(FloodStart + 5.5f, "Chaotic Flood", new()
        {
            [RegenHealer] = "Temperance (WHM) / Neutral Sect (AST)",
            [ShieldHealer] = "Expedient (SCH) / Panhaima, then Holos (SGE)",
        }),
        new(FirstOrchestraStart + 5.0f, "Maddening Orchestra", new()
        {
            [OffTank] = "Reprisal",
            [RegenHealer] = "Divine Caress, then Temperance (WHM) / Sun Sign (AST)",
            [ShieldHealer] = "Sacred Soil + Fey Illumination, then Expedient (SCH) / Kerachole (SGE)",
            [MeleeDpsB] = "Feint",
        }),
        new(CelestriadStart + 1.0f, "Celestriad", new()
        {
            [MainTank] = "Party mit",
            [ShieldHealer] = "Seraph (SCH)",
        }),
        new(SecondUltimaRepeaterStart + 4.5f, "Ultima Repeater", new()
        {
            [MainTank] = "Reprisal", [OffTank] = "Party mit",
            [RegenHealer] = "Plenary Indulgence (WHM) / Collective Unconscious (AST)",
            [ShieldHealer] = "Sacred Soil (SCH) / Kerachole (SGE)",
            [MeleeDpsA] = "Feint",
            [PhysRangedDps] = "Party mit",
        }),
        new(ExaflaresStart + 7.5f, "Stray Entropy", new()
        {
            [OffTank] = "Reprisal",
        }),
        new(SecondOrchestraStart + 5.0f, "Maddening Orchestra", new()
        {
            [ShieldHealer] = "Sacred Soil (SCH) / Kerachole (SGE)",
        }),
        new(SecondOrchestraStart + 15.0f, "Fell Forces", new()
        {
            [RegenHealer] = "Help heal the tanks",
        }),
        new(ForsakenStart + 11.5f, "Forsaken, 1st hit", new()
        {
            [MainTank] = "Reprisal + Party mit",
            [RegenHealer] = "Temperance + Liturgy of the Bell (WHM) / Neutral Sect + Collective Unconscious (AST)",
            [ShieldHealer] = "Spreadlo + Fey Illumination + Sacred Soil (SCH) / Zoe + Holos + Kerachole (SGE)",
            [MeleeDpsB] = "Feint",
        }),
        new(ForsakenStart + 16.8f, "Forsaken, 2nd hit", new()
        {
            [ShieldHealer] = "Seraphism (SCH) / Philosophia (SGE)",
        }),
        new(ForsakenStart + 19.9f, "Forsaken, 3rd hit", new()
        {
            [RegenHealer] = "Macrocosmos (AST)",
            [ShieldHealer] = "Expedient (SCH) / Panhaima (SGE)",
        }),
        new(ForsakenStart + 28.0f, "Forsaken, 5th hit", new()
        {
            [OffTank] = "Reprisal + Party mit",
            [RegenHealer] = "Divine Caress (WHM) / Sun Sign (AST)",
            [MeleeDpsA] = "Feint",
            [PhysRangedDps] = "Party mit",
        }),
        new(ForsakenStart + 33.2f, "Forsaken, 6th hit", new()
        {
            [RegenHealer] = "Plenary Indulgence (WHM)",
        }),
        new(ForsakenStart + 36.2f, "Forsaken, 7th hit", new()
        {
            [ShieldHealer] = "Seraph (SCH)",
        }),
        new(ForsakenStart + 41.3f, "Forsaken, 8th hit", new()
        {
            [ShieldHealer] = "Seraph + Sacred Soil (SCH) / Kerachole (SGE)",
        }),
    ];

    public void Run(SimWorld world)
    {
        foreach (var call in Plan)
            world.Events.Add(call.At, () => CallOutOwnCooldown(world.Party, call));
    }

    private static void CallOutOwnCooldown(SimParty party, MitCall call)
    {
        foreach (var (role, use) in call.Use)
            Callouts.Show(party, role, $"{use} ({call.Mechanic})");
    }
}
