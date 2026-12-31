using Interactables.Interobjects;
using MapGeneration;
using ReBot.Main.AI.State.Spacial;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Navigation;

using DestinationTuple = (Vector3 Outside, Vector3 Inside, EntityId LinkInstanceId);
using RoomConnection = (EntityId InstanceId, Vector3 EnterPosition, Vector3 ExitPosition, Vector3 WithinPosition, bool IsElevation);

internal static class NavigationStore
{
    public const float StandardRoomConnectionFromExitWithinExtents = 1f;
    public const float ElevationRoomConnectionFromExitWithinExtents = 5f;

    public static readonly Dictionary<EntityId, (Transform, EmergencyDoorRelease)> SolidObstaclesByInstancedIds = [];
    public static readonly NativeParallelMultiHashMap<EntityId, RoomConnection> RoomConnectionsByRoom = new(16, Allocator.Persistent);
    public static readonly List<(DestinationTuple ToDestination, DestinationTuple FromDestination, ElevatorPanel ToCallPanel, ElevatorPanel TravelPanel)> ElevationObstacles = [];
    public static readonly Dictionary<EntityId, Transform> TeslaGateObstaclesByInstanceId = [];
    public static RoomIdentifier ExteriorRoom;

    public static NativeList<Vector3> ZoneEnterPositions = new(Allocator.Persistent);
    public static NativeList<ZoneEnterRef> SurfaceZoneEnterRefs = new(Allocator.Persistent);
}
