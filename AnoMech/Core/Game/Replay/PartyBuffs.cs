using System.Collections.Generic;

namespace AnoMech.Core.Game.Replay;

// The raid buffs a press grants beyond its caster, which JobActions leaves out: who receives
// them and for how long.
public static class PartyBuffs
{
    public enum Receiver { Party, Enemy }

    public sealed record Buff(ushort StatusId, float Duration, Receiver To);

    public static readonly IReadOnlyDictionary<uint, Buff> ByAction = new Dictionary<uint, Buff>
    {
        [25801] = new(2703, 20f, Receiver.Party),   // Searing Light
        [7436]  = new(1221, 20f, Receiver.Enemy),   // Chain Stratagem
        [3557]  = new(786, 20f, Receiver.Party),    // Battle Litany
        [16552] = new(1878, 20f, Receiver.Party),   // Divination
        [7396]  = new(1185, 20f, Receiver.Party),   // Brotherhood
        [118]   = new(141, 20f, Receiver.Party),    // Battle Voice
        [7520]  = new(1297, 20f, Receiver.Party),   // Embolden
        [24405] = new(2599, 20f, Receiver.Party),   // Arcane Circle
        [25785] = new(2964, 20f, Receiver.Party),   // Radiant Finale
        [34675] = new(3685, 20f, Receiver.Party),   // Starry Muse
        [36957] = new(3849, 20f, Receiver.Enemy),   // Dokumori
        [16196] = new(1822, 20f, Receiver.Party),   // Technical Finish
    };

    public static bool IsRaidBuff(uint actionId) => ByAction.ContainsKey(actionId);
}
