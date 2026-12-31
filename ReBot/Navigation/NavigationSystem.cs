using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using LabApi.Events.Arguments.ServerEvents;
using LabApi.Events.Handlers;
using MapGeneration;
using MapGeneration.RoomConnectors;
using MapGeneration.StaticHelpers;
using MEC;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Unity.AI.Navigation;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ReBot.Navigation
{
    internal class NavigationSystem
    {
        public static readonly NavigationSystem Instance = new();

        public string BaseDir { get; set; }
        public bool Initialized { get; private set; } = false;
        public event Action OnMeshesConnected;
        public event Action OnMeshesReset;

        public void Init()
        {
            ServerEvents.MapGenerated += OnMapGenerated;
            ServerEvents.RoundRestarted += OnRoundRestarted;

            if (SeedSynchronizer.MapGenerated)
            {
                InitializeMeshes();
            }

            Initialized = true;
        }

        public void Teardown()
        {
            ServerEvents.MapGenerated -= OnMapGenerated;
            ServerEvents.RoundRestarted -= OnRoundRestarted;

            Initialized = false;

            ResetMeshes();
        }

        private void OnMapGenerated(MapGeneratedEventArgs args)
        {
            Timing.RunCoroutine(LoadConnectMeshesAsync());
        }

        private void OnRoundRestarted()
        {
            ResetMeshes();
        }

        private IEnumerator<float> LoadConnectMeshesAsync()
        {
            yield return Timing.WaitUntilTrue(() => SeedSynchronizer.MapGenerated);

            InitializeMeshes();
        }

        public void InitializeMeshes()
        {
            var mapgenRoot = GameObject.Find("MapgenRoot");

            Debug.Log($"Adding NavMeshModifiers to doors and make areas non-walkable at locked doors");

            var stringBuilder = new StringBuilder();
            foreach (var door in DoorVariant.AllDoors)
            {
                if (door is CheckpointDoor)
                {
                    continue;
                }

                var doorGameObject = door.gameObject;
                var navMeshModifier = doorGameObject.AddComponent<NavMeshModifier>();
                navMeshModifier.ignoreFromBuild = true;

                if (door.ActiveLocks > 0)
                {
                    var navMeshModifierVolume = mapgenRoot.AddComponent<NavMeshModifierVolume>();
                    navMeshModifierVolume.area = NavMesh.GetAreaFromName("Not Walkable");
                    navMeshModifierVolume.center = door.transform.position;
                    navMeshModifierVolume.size = door.transform.right * 2f + Vector3.up + door.transform.forward * 0.1f;
                }
            }

            var elevatorGroups = Enum.GetValues(typeof(ElevatorGroup));
            foreach (ElevatorGroup group in elevatorGroups)
            {
                if (!ElevatorChamber.TryGetChamber(group, out var chamber))
                {
                    Debug.LogWarning($"Could not get elevator chamber of group {group}");
                    continue;
                }

                var elevatorGameObject = chamber.gameObject;

                var elevatorNavMeshSurface = elevatorGameObject.AddComponent<NavMeshSurface>();
                elevatorNavMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                elevatorNavMeshSurface.collectObjects = CollectObjects.Children;
                elevatorNavMeshSurface.layerMask = LayerMask.GetMask("Default", "Fence");
                elevatorNavMeshSurface.BuildNavMesh();

                var navMeshModifier = elevatorGameObject.AddComponent<NavMeshModifier>();
                navMeshModifier.ignoreFromBuild = true;
            }

            var mapNavMeshSurface = mapgenRoot.AddComponent<NavMeshSurface>();
            mapNavMeshSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            mapNavMeshSurface.collectObjects = CollectObjects.All;
            mapNavMeshSurface.layerMask = LayerMask.GetMask("Default", "Fence", "Glass", "InvisibleCollider");
            mapNavMeshSurface.generateLinks = true;

            Debug.Log($"navMeshSurface.useGeometry = {mapNavMeshSurface.useGeometry}");
            Debug.Log($"navMeshSurface.collectObjects = {mapNavMeshSurface.collectObjects}");
            Debug.Log($"navMeshSurface.layerMask = {mapNavMeshSurface.layerMask}");
            Debug.Log($"navMeshSurface.generateLinks = {mapNavMeshSurface.generateLinks}");

            var buildSettings = mapNavMeshSurface.GetBuildSettings();
            Debug.Log($"buildSettings.agentRadius = {buildSettings.agentRadius}");
            Debug.Log($"buildSettings.agentHeight = {buildSettings.agentHeight}");
            Debug.Log($"buildSettings.agentClimb = {buildSettings.agentClimb}");
            Debug.Log($"buildSettings.agentSlope = {buildSettings.agentSlope}");
            Debug.Log($"buildSettings.ledgeDropHeight = {buildSettings.ledgeDropHeight}");
            Debug.Log($"buildSettings.maxJumpAcrossDistance = {buildSettings.maxJumpAcrossDistance}");
            Debug.Log($"buildSettings.minRegionArea = {buildSettings.minRegionArea}");

            Debug.Log($"Building navigation mesh.");
            mapNavMeshSurface.BuildNavMesh();

            Debug.Log($"Adding door obstacles.");
            foreach (var door in DoorVariant.AllDoors)
            {
                if (door is CheckpointDoor or ElevatorDoor)
                {
                    continue;
                }

                if (door.Rooms.Length == 2)
                {
                    if (door.Rooms[0].Zone == FacilityZone.Surface)
                    {
                        Debug.Log($"Skipping door {door.gameObject.name} because one room is located on the surface zone.");
                        continue;
                    }

                    var doorCenterPosition = door.transform.position + Vector3.up;  // assuming pivot point is located at the bottom of all doors
                    var doorForward = door.transform.forward;

                    // Add to obstacles
                    var doorInstanceId = door.GetEntityId();
                    NavigationStore.SolidObstaclesByInstancedIds.Add(doorInstanceId, (door.transform, default));

                    // Add to connections
                    Span<(RoomIdentifier From, RoomIdentifier To)> roomPairs = [
                        (door.Rooms[0], door.Rooms[1]),
                        (door.Rooms[1], door.Rooms[0])
                    ];

                    if (!RoomUtils.TryGetRoom(doorCenterPosition + doorForward, out var roomAtDoorForward))
                    {
                        Debug.LogWarning($"Could not get room at door forward position {doorCenterPosition + doorForward} for door {door.gameObject.name}");
                        continue;
                    }

                    foreach (var (fromRoom, toRoom) in roomPairs)
                    {
                        var roomDirection = roomAtDoorForward == toRoom ? doorForward : -doorForward;
                        var roomEnterPosition = doorCenterPosition + roomDirection;
                        var roomExitPosition = doorCenterPosition - roomDirection;
                        var withinPosition = doorCenterPosition;
                        var isElevation = false;

                        NavigationStore.RoomConnectionsByRoom.Add(fromRoom.GetEntityId(), (toRoom.GetEntityId(), roomEnterPosition, roomExitPosition, withinPosition, isElevation));

                        Debug.Log($"Door room connection added from {fromRoom.gameObject.name} at {roomExitPosition} to {toRoom.gameObject.name} at {roomEnterPosition}");
                    }
                }
                else
                {
                    var emergencyRelease = door.Rooms[0].GetComponentsInChildren<EmergencyDoorRelease>()
                        .FirstOrDefault(c => c && Vector3.Distance(c.transform.position, door.transform.position) < 5f);

                    Debug.Log($"{door.Rooms[0].gameObject.name}, {door.gameObject.name}, {door.RequiredPermissions.RequiredPermissions}, {(DoorLockReason)door.ActiveLocks}, {emergencyRelease?.gameObject.name}");

                    var doorInstanceId = door.GetEntityId();
                    NavigationStore.SolidObstaclesByInstancedIds.Add(doorInstanceId, (door.transform, emergencyRelease));
                }
            }

            Debug.Log($"Adding connections between rooms.");
            foreach (var connector in RoomConnector.AllConnectors)
            {
                var connectionPosition = connector.transform.position + Vector3.up;  // assuming pivot point is located at the bottom of all connectors

                var spawnableConnector = connector.GetComponent<SpawnableRoomConnector>();
                if (spawnableConnector.SpawnData.ConnectorType == SpawnableRoomConnectorType.ClutterTankSupportedShelf)
                {
                    connectionPosition -= connector.transform.right;
                }

                // Add to connections
                Span<(RoomIdentifier From, RoomIdentifier To)> roomPairs = [
                    (connector.Rooms[0], connector.Rooms[1]),
                    (connector.Rooms[1], connector.Rooms[0])
                ];

                foreach (var (fromRoom, toRoom) in roomPairs)
                {
                    var roomDirection = Vector3.Normalize(toRoom.transform.position - fromRoom.transform.position);
                    var roomEnterPosition = connectionPosition + roomDirection;
                    var roomExitPosition = connectionPosition - roomDirection;
                    var withinPosition = connectionPosition;
                    var isElevation = false;

                    NavigationStore.RoomConnectionsByRoom.Add(fromRoom.GetEntityId(), (toRoom.GetEntityId(), roomEnterPosition, roomExitPosition, withinPosition, isElevation));

                    Debug.Log($"Room connection added from {fromRoom.gameObject.name} at {roomExitPosition} to {toRoom.gameObject.name} at {roomEnterPosition}");
                }
            }

            Debug.Log($"Adding elevation connections between rooms.");

            if (!RoomUtils.TryFindRoom(RoomName.SzExterior, null, null, out var exteriorRoom))
            {
                Debug.LogWarning($"Could not find room identifier component for room name {RoomName.SzExterior}");
            }
            else
            {
                NavigationStore.ExteriorRoom = exteriorRoom;
            }

            ElevatorGroup[] surfaceElevatorGroups = [
                ElevatorGroup.GateB,
                ElevatorGroup.GateA01,
                ElevatorGroup.GateA02
            ];

            var roomConnections = new NativeParallelMultiHashMap<(EntityId FromRoomId, EntityId ToRoomId), (Vector3 ToEnterPosition, Vector3 FromExitPosition, Vector3 ExitWithinPosition, bool EnterIsSurface)>(elevatorGroups.Length, Allocator.Temp);
            var roomConnectionsKeys = new NativeHashSet<(EntityId FromRoomId, EntityId ToRoomId)>(elevatorGroups.Length, Allocator.Temp);
            var roomsByInstanceId = new Dictionary<EntityId, RoomIdentifier>();

            foreach (ElevatorGroup group in elevatorGroups)
            {
                if (surfaceElevatorGroups.Contains(group) && !NavigationStore.ExteriorRoom)
                {
                    continue;
                }

                var elevatorDoors = ElevatorDoor.GetDoorsForGroup(group);
                if (elevatorDoors.Count != 2)
                {
                    continue;
                }

                var noRoomAssociated = false;
                for (int idx = 0; idx < elevatorDoors.Count; idx++)
                {
                    if (elevatorDoors[idx].Rooms.Length != 1)
                    {
                        Debug.LogWarning($"No room associated to elevator door ({elevatorDoors[idx]}) at level {idx} of group {group}");
                        noRoomAssociated = true;
                    }
                }

                if (noRoomAssociated)
                {
                    continue;
                }

                if (elevatorDoors[0].Rooms[0] == elevatorDoors[1].Rooms[0])
                {
                    continue;
                }

                // Add to connections
                Span<Vector3> doorPositions = stackalloc Vector3[2];
                Span<Vector3> doorForwards = stackalloc Vector3[2];
                Span<EntityId> doorRoomIds = stackalloc EntityId[2];

                for (var idx = 0; idx < 2; idx++)
                {
                    if (group == ElevatorGroup.GateB && idx == 0)
                    {
                        // Diagonal elevator destination door at entrance zone is located at opposite side of floor connection.
                        // Hopefully Northwood will put it at correct spot.
                        doorForwards[idx] = elevatorDoors[idx].transform.forward * -1f;
                        doorPositions[idx] = elevatorDoors[idx].transform.position + doorForwards[idx] * 8f;
                    }
                    else
                    {
                        doorForwards[idx] = elevatorDoors[idx].transform.forward;
                        doorPositions[idx] = elevatorDoors[idx].transform.position;
                    }

                    var doorRoom = elevatorDoors[idx].Rooms[0];
                    if (doorRoom.Zone == FacilityZone.Surface && doorRoom.Name != RoomName.SzExterior)
                    {
                        Debug.Log($"Replacing door room {doorRoom.gameObject.name} with {exteriorRoom.gameObject.name}");
                        doorRoom = NavigationStore.ExteriorRoom;
                    }

                    doorRoomIds[idx] = doorRoom!.GetEntityId();
                    roomsByInstanceId[doorRoomIds[idx]] = doorRoom;
                }

                Span<(int FromIdx, int ToIdx)> doorPairsIdx = [
                    (0, 1),
                    (1, 0)
                ];

                foreach (var (fromDoorIdx, toDoorIdx) in doorPairsIdx)
                {
                    var toDoorPosition = doorPositions[toDoorIdx] + Vector3.up;    // assuming pivot point is located at the bottom of all doors
                    var fromDoorPosition = doorPositions[fromDoorIdx] + Vector3.up;    // assuming pivot point is located at the bottom of all doors

                    var roomEnterPosition = toDoorPosition + doorForwards[toDoorIdx] * 2f;
                    var roomExitPosition = fromDoorPosition + doorForwards[fromDoorIdx];
                    var exitWithinPosition = fromDoorPosition - doorForwards[fromDoorIdx] * 1f;

                    var fromRoomIdx = doorRoomIds[fromDoorIdx];
                    var toRoomIdx = doorRoomIds[toDoorIdx];

                    var enterIsSurface = false;
                    if (roomsByInstanceId[doorRoomIds[toDoorIdx]].Zone == FacilityZone.Surface)
                    {
                        enterIsSurface = true;
                    }

                    roomConnections.Add((fromRoomIdx, toRoomIdx), (roomEnterPosition, roomExitPosition, exitWithinPosition, enterIsSurface));
                    roomConnectionsKeys.Add((fromRoomIdx, toRoomIdx));
                }
            }

            foreach (var connectionKey in roomConnectionsKeys)
            {
                var withinPositionSum = Vector3.zero;
                var count = 0;

                foreach (var (_, _, fromExitWithinPosition, _) in roomConnections.GetValuesForKey(connectionKey))
                {
                    withinPositionSum += fromExitWithinPosition;
                    count++;
                }

                var meanWithinPosition = withinPositionSum / count;

                foreach (var (toEnterPosition, fromExitPosition, _, enterIsSurface) in roomConnections.GetValuesForKey(connectionKey))
                {
                    var isElevation = true;
                    NavigationStore.RoomConnectionsByRoom.Add(connectionKey.FromRoomId, (connectionKey.ToRoomId, toEnterPosition, fromExitPosition, meanWithinPosition, isElevation));

                    var fromRoom = roomsByInstanceId[connectionKey.FromRoomId];
                    var toRoom = roomsByInstanceId[connectionKey.ToRoomId];
                    Debug.Log($"Elevation room connection added from {fromRoom.gameObject.name} at {fromExitPosition} to {toRoom.gameObject.name} at {toEnterPosition}");

                    if (enterIsSurface)
                    {
                        var zoneEnterIdx = NavigationStore.ZoneEnterPositions.Length;
                        NavigationStore.ZoneEnterPositions.Add(toEnterPosition);
                        NavigationStore.SurfaceZoneEnterRefs.Add(new(zoneEnterIdx));

                        Debug.Log($"Elevation zone connection added from {fromRoom.Zone} to {toRoom.Zone} at {toEnterPosition}");
                    }
                }
            }

            Debug.Log($"Adding tesla gate obstacles");
            foreach (var teslaGate in TeslaGate.AllGates)
            {
                Debug.Log($"{teslaGate.Room.gameObject.name}, {teslaGate.gameObject.name}");

                var instanceId = teslaGate.GetEntityId();
                NavigationStore.TeslaGateObstaclesByInstanceId.Add(instanceId, teslaGate.transform);
            }

            Debug.Log($"Connecting elevator destinations and adding elevation obstacles.");
            foreach (ElevatorGroup group in elevatorGroups)
            {
                var elevatorDoors = ElevatorDoor.GetDoorsForGroup(group);
                if (elevatorDoors.Count != 2)
                {
                    Debug.LogWarning($"Irregular elevator level count ({elevatorDoors.Count}) of group {group}");
                    continue;
                }

                Span<ElevatorPanel> panelsAt = [
                    elevatorDoors[0].GetComponentInChildren<ElevatorPanel>(),
                    elevatorDoors[1].GetComponentInChildren<ElevatorPanel>()
                ];

                var noCallPanel = false;
                for (int idx = 0; idx < panelsAt.Length; idx++)
                {
                    if (!panelsAt[idx])
                    {
                        Debug.LogWarning($"No call panel associated to elevator door ({elevatorDoors[idx]}) at level {idx} of group {group}");
                        noCallPanel = true;
                    }
                }

                if (noCallPanel)
                {
                    continue;
                }

                if (!ElevatorChamber.TryGetChamber(group, out var chamber))
                {
                    Debug.LogWarning($"Could not get elevator chamber of group {group}");
                    continue;
                }

                Span<Vector3> doorPositions = stackalloc Vector3[2];
                Span<Vector3> doorForwards = stackalloc Vector3[2];

                for (var idx = 0; idx < 2; idx++)
                {
                    if (group == ElevatorGroup.GateB && idx == 0)
                    {
                        // Diagonal elevator destination door at entrance zone is located at opposite side of floor connection.
                        // Hopefully Northwood will put it at correct spot.
                        doorForwards[idx] = elevatorDoors[idx].transform.forward * -1f;
                        doorPositions[idx] = elevatorDoors[idx].transform.position + doorForwards[idx] * 8f;
                    }
                    else
                    {
                        doorForwards[idx] = elevatorDoors[idx].transform.forward;
                        doorPositions[idx] = elevatorDoors[idx].transform.position;
                    }
                }

                var chamberLinkPosition = chamber.transform.position;
                if (group == ElevatorGroup.GateB)
                {
                    chamberLinkPosition += Vector3.up;
                }

                // 
                // Connect
                //

                Span<Vector3> linksPositionInside = stackalloc Vector3[2];
                Span<Vector3> linksPositionOutside = stackalloc Vector3[2];
                for (var idx = 0; idx < 2; idx++)
                {
                    linksPositionInside[idx] = chamberLinkPosition;
                    linksPositionOutside[idx] = doorPositions[idx] + doorForwards[idx];
                }

                var chamberNavMeshLinkObject = new GameObject($"{group} Elevation NavMeshLink");
                chamberNavMeshLinkObject.transform.parent = chamber.transform;
                chamberNavMeshLinkObject.transform.position = chamberLinkPosition;

                Span<(EntityId In, EntityId Out)> navMeshLinkInstanceIds = stackalloc (EntityId, EntityId)[2];
                for (var idx = 0; idx < 2; idx++)
                {
                    // Entering
                    var elevationMeshLink = mapgenRoot.AddComponent<NavMeshLink>();
                    elevationMeshLink.startPoint = mapgenRoot.transform.InverseTransformPoint(linksPositionOutside[idx]);
                    elevationMeshLink.endTransform = chamberNavMeshLinkObject.transform;
                    elevationMeshLink.costModifier = 0f;
                    elevationMeshLink.bidirectional = false;
                    elevationMeshLink.autoUpdate = true;

                    navMeshLinkInstanceIds[idx].In = elevationMeshLink.GetEntityId();

                    var elevationMeshLinkValid = NavMesh.IsLinkValid(elevationMeshLink.Instance);
                    Debug.Log($"{group} elevation entering nav link added between {linksPositionOutside[idx]} and {linksPositionInside[idx]} which is {(elevationMeshLinkValid ? "valid" : "invalid")}");

                    // Exiting
                    elevationMeshLink = mapgenRoot.AddComponent<NavMeshLink>();
                    elevationMeshLink.startTransform = chamberNavMeshLinkObject.transform;
                    elevationMeshLink.endPoint = mapgenRoot.transform.InverseTransformPoint(linksPositionOutside[idx]);
                    elevationMeshLink.costModifier = 0f;
                    elevationMeshLink.bidirectional = false;
                    elevationMeshLink.autoUpdate = true;

                    navMeshLinkInstanceIds[idx].Out = elevationMeshLink.GetEntityId();

                    elevationMeshLinkValid = NavMesh.IsLinkValid(elevationMeshLink.Instance);
                    Debug.Log($"{group} elevation exiting nav link added between {linksPositionInside[idx]} and {linksPositionOutside[idx]} which is {(elevationMeshLinkValid ? "valid" : "invalid")}");
                }

                //
                // Add elevation obstacles
                //

                var travelPanel = chamber.GetComponentInChildren<ElevatorPanel>();

                var inside0Position = doorPositions[0] - doorForwards[0] * 2f + Vector3.up;
                var inside1Position = doorPositions[1] - doorForwards[1] * 2f + Vector3.up;

                NavigationStore.ElevationObstacles.Add(((linksPositionOutside[0], inside0Position, navMeshLinkInstanceIds[0].Out), (linksPositionOutside[1], inside1Position, navMeshLinkInstanceIds[1].In), panelsAt[1], travelPanel));
                NavigationStore.ElevationObstacles.Add(((linksPositionOutside[1], inside1Position, navMeshLinkInstanceIds[1].Out), (linksPositionOutside[0], inside0Position, navMeshLinkInstanceIds[0].In), panelsAt[0], travelPanel));

                Debug.Log($"{group} elevation obstacles added between call panels at {panelsAt[0].transform.position} and {panelsAt[1].transform.position} with travel panel at {travelPanel.transform.position}");
            }
            Debug.Log($"Adding obstacles and connecting rooms finished.");

            OnMeshesConnected?.Invoke();
        }

        public void ResetMeshes()
        {
            Debug.Log($"Resetting navigation mesh.");

            var mapgenRoot = GameObject.Find("MapgenRoot");
            var navMeshSurface = mapgenRoot.gameObject.GetComponent<NavMeshSurface>();
            if (navMeshSurface)
            {
                navMeshSurface.RemoveData();
                UnityEngine.Object.Destroy(navMeshSurface);
            }

            var navMeshLinks = mapgenRoot.gameObject.GetComponents<NavMeshLink>();
            foreach (var link in navMeshLinks)
            {
                UnityEngine.Object.Destroy(link);
            }

            NavigationStore.SolidObstaclesByInstancedIds.Clear();
            NavigationStore.RoomConnectionsByRoom.Clear();
            NavigationStore.ElevationObstacles.Clear();
            NavigationStore.TeslaGateObstaclesByInstanceId.Clear();

            OnMeshesReset?.Invoke();
        }
    }
}