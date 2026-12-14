using AnoMech.Core.Game.Replay;

namespace AnoMech.Core.Game.Rotation;

// A scenario that rates the player's rotation, starting them with a real pull's resources.
public interface IRotationPractice
{
    // Null starts from the job's usual pull-start resources.
    RotationSeed? RotationStart { get; }
    // When rating stops, in run seconds.
    float RotationEnd { get; }
}
