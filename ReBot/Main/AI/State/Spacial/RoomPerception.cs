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
                // Room change check
                if (prevRoomWithin != null && prevRoomWithin != roomWithin)
                {
                    bot.RoomStore.RoomLastVisitTime[prevRoomWithin.GetInstanceID()] = Time.time;
                }

                bot.RoomStore.RoomEnterInstanceIds.Clear();
                bot.RoomStore.RoomEnterLocations.Clear();
                bot.RoomStore.RoomExitLocations.Clear();
                bot.RoomStore.RoomExitIsWithins.Clear();
                bot.RoomStore.RoomIsElevations.Clear();

                foreach (var (roomIntanceId, roomEnterPosition, roomExitPosition, isElevation, withinPosition) in NavigationStore.RoomConnectionsByRoom.GetValuesForKey(roomWithin.GetInstanceID()))
                {
                    bot.RoomStore.RoomEnterInstanceIds.Add(roomIntanceId);
                    bot.RoomStore.RoomEnterLocations.Add(roomEnterPosition);
                    bot.RoomStore.RoomExitLocations.Add(roomExitPosition);

                    var withinRadiusSqr = Vector3.SqrMagnitude(withinPosition - roomExitPosition) + Mathf.Pow(1f, 2f);
                    var roomExitIsWithin = Vector3.SqrMagnitude(playerPosition - withinPosition) < withinRadiusSqr;
                    bot.RoomStore.RoomExitIsWithins.Add(roomExitIsWithin);

                    var roomIsElevation = isElevation;
                    bot.RoomStore.RoomIsElevations.Add(roomIsElevation);
                }
            }

            prevRoomWithin = roomWithin;
            bot.RoomStore.PrevRoomWithin = prevRoomWithin;
        }
    }
}
