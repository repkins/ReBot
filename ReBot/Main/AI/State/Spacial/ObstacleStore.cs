using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.State.Spacial;

internal struct ObstacleStore() : IDisposable
{
    public static readonly NativeList<Vector3> ObstaclePositions = new(Allocator.Persistent);
    public static readonly NativeList<DoorPermissionFlags> DoorObstaclePermissions = new(Allocator.Persistent);
    public static readonly NativeList<bool> DoorObstacleEmergencyReleaseHasPositions = new(Allocator.Persistent);
    public static readonly NativeList<Vector3> DoorObstacleEmergencyReleasePositions = new(Allocator.Persistent);

    public static readonly NativeHashMap<EntityId, ObstacleRef> ObstaclesByInstanceId = new(8, Allocator.Persistent);
    public static readonly Dictionary<ObstacleRef, EntityId> InstanceIdsByObstacle = [];

    public static readonly NativeHashMap<EntityId, ObstacleRef> ElevationTravelObstaclesByLink = new(5, Allocator.Persistent);
    public static readonly NativeList<ObstacleRef> ElevationTravelObstacles = new(Allocator.Persistent);
    public static readonly NativeList<Vector3> ElevationTravelInsidePositions = new(Allocator.Persistent);
    [Obsolete]
    public static readonly NativeList<Vector3> ElevationTravelOutsidePositions = new(Allocator.Persistent);
    public static readonly List<ElevatorPanel> ElevationTravelInteractPanels = [];
    public static NativeList<Vector3> ElevationTravelInteractPositions = new(Allocator.Persistent);
    public static NativeList<bool> ElevationTravelInteractAbles = new(Allocator.Persistent);
    public static NativeList<Vector3> ElevationTravelChamberPositions = new(Allocator.Persistent);

    [Obsolete]
    public static readonly NativeHashMap<Vector3, ObstacleRef> ElevationCallObstaclesByInsidePosition = new(5, Allocator.Persistent);
    public static readonly NativeHashMap<EntityId, ObstacleRef> ElevationCallObstaclesByLink = new(5, Allocator.Persistent);
    public static readonly NativeList<ObstacleRef> ElevationCallObstacles = new(Allocator.Persistent);
    public static readonly NativeList<Vector3> ElevationCallInteractPositions = new(Allocator.Persistent);
    public static readonly List<ElevatorPanel> ElevationCallInteractPanels = [];
    public static NativeList<bool> ElevationCallInteractAbles = new(Allocator.Persistent);

    public static readonly NativeList<ObstacleRef> TeslaGateObstacles = new(Allocator.Persistent);
    public static readonly List<TeslaGate> TeslaGates = [];
    public static readonly NativeList<Bounds> TeslaGatePassageBounds = new(Allocator.Persistent);
    public static NativeList<bool> TeslaGateIsBursting = new(Allocator.Persistent);
    public static NativeList<bool> TeslaGatePrevIsBursting = new(Allocator.Persistent);

    public NativeHashMap<Vector3, ObstacleRef> ObstaclesByTarget = new(1, Allocator.Persistent);

    public void Dispose()
    {
        ObstaclesByTarget.Dispose();
    }
}
