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
            if (playerPosition.TryGetRoom(out var roomWithin))
            {
                if (roomWithin.Zone == FacilityZone.Surface && roomWithin.Name != RoomName.SzExterior)
                {
                    roomWithin = NavigationStore.ExteriorRoom;
                }

                if (prevRoomWithin == roomWithin)
                {
                    continue;
                }

                if (prevRoomWithin != null)
                {
                    bot.RoomStore.RoomLastVisitTime[prevRoomWithin.GetEntityId()] = Time.time;
                }

                bot.RoomStore.RoomConnectionToInstanceIds.Clear();
                bot.RoomStore.RoomConnectionToEnterPositions.Clear();
                bot.RoomStore.RoomConnectionFromExitPositions.Clear();
                bot.RoomStore.RoomConnectionFromWithinPositions.Clear();
                bot.RoomStore.RoomConnectionIsElevations.Clear();

                foreach (var roomConnection in NavigationStore.RoomConnectionsByRoom.GetValuesForKey(roomWithin.GetEntityId()))
                {
                    bot.RoomStore.RoomConnectionToInstanceIds.Add(roomConnection.InstanceId);
                    bot.RoomStore.RoomConnectionToEnterPositions.Add(roomConnection.EnterPosition);
                    bot.RoomStore.RoomConnectionFromExitPositions.Add(roomConnection.ExitPosition);
                    bot.RoomStore.RoomConnectionFromWithinPositions.Add(roomConnection.WithinPosition);
                    bot.RoomStore.RoomConnectionIsElevations.Add(roomConnection.IsElevation);
                }
            }

            prevRoomWithin = roomWithin;
            bot.RoomStore.PrevRoomWithin = prevRoomWithin;
        }
    }
}
