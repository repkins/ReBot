using MapGeneration;

namespace ReBot.Main.AI.State.Spacial;

internal struct ZonePerception(int botCount)
{
    public void Process()
    {
        for (var botIdx = 0; botIdx < botCount; botIdx++)
        {
            var bot = BotStore.Bots[botIdx];

            var playerPosition = bot.PlayerStore.Position;
            var zoneWithin = playerPosition.GetZone();

            bot.ZoneStore.ZoneWithin = zoneWithin;
        }
    }
}
