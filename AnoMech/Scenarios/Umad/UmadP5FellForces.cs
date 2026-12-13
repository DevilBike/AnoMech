using System;
using System.Numerics;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Scenarios.Umad;

// Kefka's P5 auto-attack: one stack each on a tank, a healer and a DPS, every time he swings.
public readonly record struct FellForcesTargets(PartyRole Tank, PartyRole Healer, PartyRole Dps)
{
    public static FellForcesTargets Roll(Rng rng) => new(rng.NextTankRole(), rng.NextHealerRole(), rng.NextDpsRole());
}

public static class UmadP5FellForces
{
    // Tanks north, healers south-west, DPS south-east, all just outside Kefka's hitbox.
    private const float StackRadius = 5.5f;
    private const float ClumpRadius = 0.7f;

    public static void Swing(SimEnemy? kefka, SimParty party, FellForcesTargets targets)
    {
        if (kefka is null) return;
        if (party.Get(targets.Tank) is { } tank && tank.IsAlive()) kefka.Cast(UmadActions.FellForcesTank, tank);
        if (party.Get(targets.Healer) is { } healer && healer.IsAlive()) kefka.Cast(UmadActions.FellForcesHealer, healer);
        if (party.Get(targets.Dps) is { } dps && dps.IsAlive()) kefka.Cast(UmadActions.FellForcesDps, dps);
    }

    public static Vector3 RoleStackSpot(PartyRole role)
    {
        var (centre, index) = role switch
        {
            PartyRole.MainTank or PartyRole.OffTank => (new Vector3(0f, 0f, -StackRadius), (int)role),
            PartyRole.RegenHealer or PartyRole.ShieldHealer => (Diagonal(-1f), (int)role - 2),
            _ => (Diagonal(1f), (int)role - 4),
        };
        var angle = index * MathF.PI / 2f;
        return centre + new Vector3(MathF.Sin(angle), 0f, MathF.Cos(angle)) * ClumpRadius;
    }

    private static Vector3 Diagonal(float east) => new Vector3(east, 0f, 1f) * (StackRadius / MathF.Sqrt(2f));
}
