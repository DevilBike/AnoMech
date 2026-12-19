using System;

namespace AnoMech.Core.Native.Interfaces;

// The player's own presses resolved client-side (Core/UserActions), as far as a run drives it.
public interface IUserActions : IDisposable
{
    bool Enabled { get; }
    void Enable();
    void Disable();

    // A true zone entry: snapshots the real job gauge for OnSessionEnd to restore.
    void OnSessionStart();
    void OnScenarioStart();
    void OnSessionEnd();

    void Tick(float deltaSeconds);

    // Puts the player's gauge and recast groups where a real pull had them, as the server would
    // send them. Skipped when the player is on another job. Recasts are (group index, elapsed, total).
    void SeedResources(byte job, byte[] gauge, (int Group, float Elapsed, float Total)[] recasts);

    // Each step the server would show the rest of the party, whether the module is on or not:
    // the player's own client has already played it for them.
    event Action<PlayerAction>? Acted;
}
