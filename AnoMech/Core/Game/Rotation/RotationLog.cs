using System.Collections.Generic;

namespace AnoMech.Core.Game.Rotation;

// What a rotation practice run recorded, in run seconds: the player's presses, when there was
// nothing to hit, the party's raid buff windows on the player, and when the boss changed (a new
// actor carries none of the old one's debuffs).
public sealed class RotationLog
{
    public byte Job { get; init; }
    public float Duration { get; set; }
    public byte StartSoul { get; init; }
    public byte StartShroud { get; init; }
    public List<(float At, uint ActionId)> Presses { get; } = [];
    public List<(float Start, float End)> Downtime { get; } = [];
    public List<(float Start, float End)> PartyBuffs { get; } = [];
    public List<float> BossChanges { get; } = [];
    public List<(float At, string What)> Issues { get; } = [];
    // Recast groups already running at the start, by action: seconds until ready.
    public Dictionary<uint, float> StartingRecasts { get; } = [];
}
