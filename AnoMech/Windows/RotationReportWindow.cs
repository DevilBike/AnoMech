using System;
using System.Numerics;
using AnoMech.Core.Game.Rotation;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace AnoMech.Windows;

// Opens on its own when a rotation practice run ends.
internal sealed class RotationReportWindow : Window, IDisposable
{
    private readonly Core.Game.Game game;
    private RotationReport? report;

    public RotationReportWindow(Core.Game.Game game) : base("Rotation report##AnoMechRotation")
    {
        this.game = game;
        Size = new Vector2(560, 520);
        SizeCondition = ImGuiCond.FirstUseEver;
        game.RotationRated += OnRated;
    }

    private void OnRated(RotationReport rated)
    {
        report = rated;
        IsOpen = true;
    }

    public override void Draw()
    {
        if (report is not { } r)
        {
            ImGui.TextUnformatted("Finish a rotation practice run to see its report.");
            return;
        }
        ImGui.TextUnformatted($"Score {r.Score:F0}/100 over {RotationReport.Clock(r.Duration)}");
        ImGui.Separator();
        if (ImGui.BeginTable("components", 3, ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            foreach (var c in r.Components)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(c.Name);
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(c.Weight > 0f ? $"{c.Score * 100f:F0}" : "n/a");
                ImGui.TableNextColumn();
                ImGui.TextWrapped(c.Detail);
            }
            ImGui.EndTable();
        }
        if (r.Issues.Count > 0)
        {
            ImGui.Spacing();
            ImGui.TextUnformatted("Deaths and mechanic failures (not in the score)");
            foreach (var (at, what) in r.Issues) ImGui.BulletText($"{RotationReport.Clock(at)}  {what}");
        }
        ImGui.Spacing();
        ImGui.TextUnformatted("Where time was lost");
        if (ImGui.BeginChild("losses", Vector2.Zero, true))
        {
            if (r.Losses.Count == 0) ImGui.TextUnformatted("Nothing worth listing.");
            foreach (var loss in r.Losses) ImGui.BulletText($"{RotationReport.Clock(loss.At)}  {loss.What} ({loss.Seconds:F1}s)");
        }
        ImGui.EndChild();
    }

    public void Dispose() => game.RotationRated -= OnRated;
}
