using MapGeneration;
using ReBot.Navigation;
using UnityEngine;

namespace ReBot.Main.AI.State.Spacial;

internal struct RoomPerception(int botCount)
{
    public void Process()
    {
        for (var botIdx = 0; botIdx < botCount; botIdx++)
        {
            var bot = BotStore.Bots[botIdx];

            var prevRoomWithin = bot.RoomStore.PrevRoomWithin;

            var playerPosition = bot.PlayerStore.Position;
            if (playerPosition.TryGetRoom(out var roomWithin) && prevRoomWithin != roomWithin)
            {
                if (prevRoomWithin != null)
                {
                    bot.RoomStore.RoomLastVisitTime[prevRoomWithin.GetInstanceID()] = Time.time;
                }

                bot.RoomStore.RoomConnectionToInstanceIds.Clear();
                bot.RoomStore.RoomConnectionToEnterLocations.Clear();
                bot.RoomStore.RoomConnectionFromExitLocations.Clear();
                bot.RoomStore.RoomConnectionFromWithinPositions.Clear();
                bot.RoomStore.RoomConnectionIsElevations.Clear();

                foreach (var roomConnection in NavigationStore.RoomConnectionsByRoom.GetValuesForKey(roomWithin.GetInstanceID()))
                {
                    bot.RoomStore.RoomConnectionToInstanceIds.Add(roomConnection.InstanceId);
                    bot.RoomStore.RoomConnectionToEnterLocations.Add(roomConnection.EnterPosition);
                    bot.RoomStore.RoomConnectionFromExitLocations.Add(roomConnection.ExitPosition);
                    bot.RoomStore.RoomConnectionFromWithinPositions.Add(roomConnection.WithinPosition);
                    bot.RoomStore.RoomConnectionIsElevations.Add(roomConnection.IsElevation);
                }
            }

            prevRoomWithin = roomWithin;
            bot.RoomStore.PrevRoomWithin = prevRoomWithin;
        }
    }
}
