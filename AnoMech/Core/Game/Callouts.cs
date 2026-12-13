using Dalamud.Game.Text;
using AnoMech.Core.Game.Party;
using AnoMech.Core.SimObjects;

namespace AnoMech.Core.Game;

// A prompt only the seat it names sees, such as a cooldown a mit plan assigns to that role.
public static class Callouts
{
    public static void Show(SimParty party, PartyRole role, string text)
    {
        if (party.PlayerRole != role) return;
        Plugin.ToastGui.ShowQuest(text);
        Plugin.ChatGui.Print(new XivChatEntry { Type = XivChatType.Echo, Message = $"[Kmech] {text}" });
    }
}
