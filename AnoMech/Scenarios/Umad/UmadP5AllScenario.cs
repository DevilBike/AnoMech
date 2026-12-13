using System;
using System.Collections.Generic;
using AnoMech.Core.Game.Ai;
using AnoMech.Core.SimObjects;
using AnoMech.Scenarios.Umad.P5Celestriad;
using AnoMech.Scenarios.Umad.P5Exaflares;
using AnoMech.Scenarios.Umad.P5Flood;
using AnoMech.Scenarios.Umad.P5Forsaken;
using AnoMech.Scenarios.Umad.P5MaddeningOrchestra;
using AnoMech.Scenarios.Umad.P5UltimaRepeater;

namespace AnoMech.Scenarios.Umad;

// All of P5 in fight order. Ultima Repeater and Maddening Orchestra come twice and share one
// instance each, so both passes keep the same settings.
public sealed class UmadP5AllScenario(IReadOnlyList<IScenario> scenarios) : IScenarioSequence
{
    public static IReadOnlyList<IScenario> CreateCatalog()
    {
        var repeater = new UmadP5UltimaRepeaterScenario();
        var flood = new UmadP5FloodScenario();
        var orchestra = new UmadP5MaddeningOrchestraScenario();
        var celestriad = new UmadP5CelestriadScenario();
        var exaflares = new UmadP5ExaflaresScenario();
        var forsaken = new UmadP5ForsakenScenario();
        return
        [
            new UmadP5AllScenario([repeater, flood, orchestra, celestriad, repeater, exaflares, orchestra, forsaken]),
            repeater, flood, orchestra, celestriad, exaflares, forsaken,
        ];
    }

    public string Name => "P5 Full";
    public IPhase Phase => UmadZone.P5;
    public IReadOnlyList<IScenario> Scenarios { get; } = scenarios;
    public IReadOnlyList<IScenarioAi> AiStrats { get; } = [new NaAi()];

    public void Run(SimWorld world, int? selectedAi) => throw new InvalidOperationException("Game runs a sequence's steps, never the sequence.");

    private sealed class NaAi : IScenarioAi
    {
        public string Name => "NA";
        public string Group => "NA";
    }
}
