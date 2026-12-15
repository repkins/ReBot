using PlayerRoles.PlayableScps.Scp953;
using UnityEngine;

namespace ReBot.Main.AI.State.Disguise;

internal struct DisguisePerception(int botCount)
{
    public void Process()
    {
        for (var botIdx = 0; botIdx < botCount; botIdx++)
        {
            var bot = BotStore.Bots[botIdx];
            var hub = bot.Hub;

            if (hub.roleManager.CurrentRole is not Scp953Role scp953Role)
            {
                continue;
            }

            bot.DisguiseStore.IsDisguised = scp953Role.FullyDisguised;

            if (!scp953Role.SubroutineModule.TryGetSubroutine<Scp953QuickDisguiseAbility>(out var scp953QuickDisguiseAbility))
            {
                Debug.LogWarning($"Could not get {nameof(Scp953QuickDisguiseAbility)} for bot {botIdx} of role SCP 953.");
                continue;
            }

            bot.DisguiseStore.CanChangeDisguise = scp953QuickDisguiseAbility.AbilityKeyInteractable;
        }
    }
}
