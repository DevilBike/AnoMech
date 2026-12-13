using System;
using AnoMech.Core.Game.Party;
using Dalamud.Bindings.ImGui;

namespace AnoMech.Scenarios.Umad.P5MaddeningOrchestra;

public sealed class UmadP5MaddeningOrchestraSettingsWindow
{
    public UmadP5MaddeningOrchestraStateOverrides Overrides { get; } = new();

    private static readonly string[] Labels =
        ["Random", "Regen healer", "Shield healer", "Melee A", "Melee B", "Phys ranged", "Caster"];

    public void Draw()
    {
        if (!SettingsGrid.Begin("##p5orchestra")) return;
        SettingsGrid.FightOnlyNote();
        SettingsGrid.Row("First Holy always on:");
        var idx = Overrides.FirstHolyOn is { } role ? Array.IndexOf(UmadP5MaddeningOrchestraState.NonTanks, role) + 1 : 0;
        SettingsGrid.ItemWidth(140);
        if (ImGui.Combo("##firstholy", ref idx, Labels, Labels.Length))
            Overrides.FirstHolyOn = idx == 0 ? null : UmadP5MaddeningOrchestraState.NonTanks[idx - 1];
        SettingsGrid.End();
    }
}
