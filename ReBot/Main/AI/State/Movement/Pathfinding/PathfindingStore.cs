using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ReBot.Main.AI.State.Movement.Pathfinding;

internal static class PathfindingStore
{
    public static readonly List<(BotRef, Vector3)> DestinationPositions = [];

    public static readonly List<Vector3> GoalPositions = [];

    public static readonly List<float> LastElevatorRideTimes = [];

    public static void AddBot(BotRef botRef)
    {
        GoalPositions.Add(default);

        LastElevatorRideTimes.Add(default);
    }

    public static void RemoveBot(BotRef botRef)
    {
        LastElevatorRideTimes.RemoveAt(botRef.Idx);

        GoalPositions.RemoveAt(botRef.Idx);
    }
}
