using PlayerRoles.PlayableScps.Scp953;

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
        }
    }
}
