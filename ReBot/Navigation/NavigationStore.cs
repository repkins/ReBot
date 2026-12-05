using Interactables.Interobjects;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Navigation;

using DestinationTuple = (Vector3 Outside, Vector3 Inside, int LinkInstanceId);
using RoomConnection = (int ToInstanceId, Vector3 EnterPosition, Vector3 ExitPosition, bool IsElevation, Vector3 WithinPosition);

internal static class NavigationStore
{
    public static readonly Dictionary<int, (Transform, EmergencyDoorRelease)> SolidObstaclesByInstancedIds = [];
    public static readonly NativeParallelMultiHashMap<int, RoomConnection> RoomConnectionsByRoom = new(16, Allocator.Persistent);
    public static readonly List<(DestinationTuple ToDestination, DestinationTuple FromDestination, ElevatorPanel ToCallPanel, ElevatorPanel TravelPanel)> ElevationObstacles = [];
    public static readonly Dictionary<int, Transform> TeslaGateObstaclesByInstanceId = [];
}
