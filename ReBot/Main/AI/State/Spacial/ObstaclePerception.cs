using Interactables.Interobjects;
using Interactables.Interobjects.DoorUtils;
using MEC;
using ReBot.Collections;
using ReBot.Main.AI.State.Movement.Pathfinding;
using ReBot.Navigation;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.AI;

namespace ReBot.Main.AI.State.Spacial;

internal struct ObstaclePerception(int botCount, float maxSightRadius, LayerMask sightLayerMask)
{
    enum TargetObstacleStatus
    {
        Unspecified,
        Obstructing,
        Unobstructing
    }

    struct ObstacleBot()
    {
        public NativeList<ObstacleRef> targetObstacleRefs = new(Allocator.Temp);
        public NativeList<Vector3> targetObstacleDestinations = new(Allocator.Temp);
        public NativeList<TargetObstacleStatus> targetObstacleStatuses = new(Allocator.Temp);

        public NativeList<int> sightObstacleTargetObstacles = new(Allocator.Temp);
        public NativeList<Vector3> sightObstaclePositions = new(Allocator.Temp);
        public NativeList<RaycastHit> sightObstacleRaycastResults = new(Allocator.Temp);
        public NativeList<int> withinFovSightObstacles = new(Allocator.Temp);

        public NativeList<int> elevationTravelObstacleTargetObstacles = new(Allocator.Temp);
        public NativeList<int> elevationCallObstacleSightObstacles = new(Allocator.Temp);
        public NativeList<int> teslaGateObstacleSightObstacles = new(Allocator.Temp);

        public int AddSightObstacle(in ObstacleRef obstacleRef, in Vector3 currentGoalPos, Vector3 obstaclePosition)
        {
            var targetObstacleIdx = AddTargetObstacle(obstacleRef, currentGoalPos);

            var sightObstacleIdx = sightObstacleTargetObstacles.Length;

            sightObstacleTargetObstacles.Add(targetObstacleIdx);
            sightObstaclePositions.Add(obstaclePosition);
            sightObstacleRaycastResults.Add(default);

            return sightObstacleIdx;
        }

        public void AddElevationTravelObstacle(in ObstacleRef obstacleRef, in Vector3 currentGoalPos)
        {
            var targetObstacleIdx = AddTargetObstacle(obstacleRef, currentGoalPos);

            elevationTravelObstacleTargetObstacles.Add(targetObstacleIdx);
        }

        public void AddElevationCallObstacle(in ObstacleRef obstacleRef, in Vector3 currentGoalPos, in Vector3 obstaclePosition)
        {
            var sightObstacleIdx = AddSightObstacle(obstacleRef, currentGoalPos, obstaclePosition);

            elevationCallObstacleSightObstacles.Add(sightObstacleIdx);
        }

        public void AddTeslaGateObstacle(in ObstacleRef obstacleRef, in Vector3 currentGoalPos, in Vector3 obstaclePosition)
        {
            var sightObstacleIdx = AddSightObstacle(obstacleRef, currentGoalPos, obstaclePosition);

            teslaGateObstacleSightObstacles.Add(sightObstacleIdx);
        }

        private int AddTargetObstacle(ObstacleRef obstacleRef, Vector3 currentGoalPos)
        {
            var targetObstacleIdx = targetObstacleRefs.Length;

            targetObstacleRefs.Add(obstacleRef);
            targetObstacleDestinations.Add(currentGoalPos);
            targetObstacleStatuses.Add(default);

            return targetObstacleIdx;
        }
    }

    private NativeArray<ObstacleBot> obstacleBots = NativeArray<ObstacleBot>.CreateConstructed(botCount, Allocator.Temp);

    public static void Initialize()
    {
        NavigationSystem.Instance.OnMeshesConnected += UpdateStaticState;
        NavigationSystem.Instance.OnMeshesReset += ResetStaticState;

        DoorEvents.OnDoorAction += ProcessDoorAction;
        TeslaGate.OnBursted += ProcessTeslaGateBurst;
    }

    public static void Teardown()
    {
        TeslaGate.OnBursted -= ProcessTeslaGateBurst;
        DoorEvents.OnDoorAction -= ProcessDoorAction;

        NavigationSystem.Instance.OnMeshesReset -= ResetStaticState;
        NavigationSystem.Instance.OnMeshesConnected -= UpdateStaticState;
    }

    private static void UpdateStaticState()
    {
        Debug.Log("Updating bot static state");

        foreach (var (instanceId, (solidObstacleTransform, emergencyRelease)) in NavigationStore.SolidObstaclesByInstancedIds)
        {
            var obstacleRef = new ObstacleRef(ObstacleStore.ObstaclePositions.Length);
            var obstaclePosition = solidObstacleTransform.position + Vector3.up;
            var doorVariant = solidObstacleTransform.GetComponentInParent<CheckpointDoor>() ?? solidObstacleTransform.GetComponent<DoorVariant>();
            var doorObstaclePermissions = doorVariant.RequiredPermissions.RequiredPermissions;
            var doorObstacleEmergencyReleasePosition = emergencyRelease?.GetComponent<Collider>().bounds.center;
            ObstacleStore.ObstaclePositions.Add(obstaclePosition);
            ObstacleStore.DoorObstaclePermissions.Add(doorObstaclePermissions);
            ObstacleStore.DoorObstacleEmergencyReleaseHasPositions.Add(doorObstacleEmergencyReleasePosition.HasValue);
            ObstacleStore.DoorObstacleEmergencyReleasePositions.Add(doorObstacleEmergencyReleasePosition ?? default);
            ObstacleStore.ObstaclesByInstanceId.Add(instanceId, obstacleRef);
            ObstacleStore.InstanceIdsByObstacle.Add(obstacleRef, instanceId);
        }

        foreach (var (toDestination, fromDestination, fromCallPanel, travelPanel) in NavigationStore.ElevationObstacles)
        {
            var travelObstacleRef = new ObstacleRef(ObstacleStore.ObstaclePositions.Length);
            var travelObstaclePosition = toDestination.Inside;
            ObstacleStore.ObstaclePositions.Add(travelObstaclePosition);
            ObstacleStore.DoorObstaclePermissions.Add(default);
            ObstacleStore.ElevationTravelObstaclesByLink.Add(toDestination.LinkInstanceId, travelObstacleRef);

            var travelInsidePosition = fromDestination.Inside;
            ObstacleStore.ElevationTravelObstacles.Add(travelObstacleRef);

            ObstacleStore.ElevationTravelInsidePositions.Add(travelInsidePosition);
            ObstacleStore.ElevationTravelInteractPanels.Add(travelPanel);
            ObstacleStore.ElevationTravelInteractAbles.Add(default);
            ObstacleStore.ElevationTravelInteractPositions.Add(default);
            ObstacleStore.ElevationTravelChamberPositions.Add(default);


            var callObstaclePosition = fromDestination.Inside + Vector3.down;
            var callObstacleRef = new ObstacleRef(ObstacleStore.ObstaclePositions.Length);
            ObstacleStore.ObstaclePositions.Add(callObstaclePosition);
            ObstacleStore.DoorObstaclePermissions.Add(default);
            ObstacleStore.ElevationCallObstaclesByLink.Add(fromDestination.LinkInstanceId, callObstacleRef);

            var callInteractPosition = fromCallPanel.GetComponent<Collider>().bounds.center;
            ObstacleStore.ElevationCallObstacles.Add(callObstacleRef);
            ObstacleStore.ElevationCallInteractPositions.Add(callInteractPosition);
            ObstacleStore.ElevationCallInteractPanels.Add(fromCallPanel);
            ObstacleStore.ElevationCallInteractAbles.Add(default);
        }

        foreach (var (instanceId, teslaGateTransform) in NavigationStore.TeslaGateObstaclesByInstanceId)
        {
            var obstacleRef = new ObstacleRef(ObstacleStore.ObstaclePositions.Length);
            var obstaclePosition = teslaGateTransform.position + Vector3.up;
            var teslaGate = teslaGateTransform.GetComponent<TeslaGate>();

            var height = 4f;
            var width = 4f;
            var depth = 3f;
            var center = teslaGate.transform.position + Vector3.up * (height / 2f);

            var size = teslaGate.transform.forward.Abs() * height
                + teslaGate.transform.right.Abs() * width
                + teslaGate.transform.up.Abs() * depth;

            ObstacleStore.ObstaclePositions.Add(obstaclePosition);
            ObstacleStore.DoorObstaclePermissions.Add(default);
            ObstacleStore.ObstaclesByInstanceId.Add(instanceId, obstacleRef);
            ObstacleStore.InstanceIdsByObstacle.Add(obstacleRef, instanceId);
            ObstacleStore.TeslaGateObstacles.Add(obstacleRef);
            ObstacleStore.TeslaGates.Add(teslaGate);
            ObstacleStore.TeslaGatePassageBounds.Add(new(center, size));
            ObstacleStore.TeslaGateIsBursting.Add(false);
            ObstacleStore.TeslaGatePrevIsBursting.Add(false);
        }

        Debug.Log("Updating bot static state finished");
    }

    private static void ResetStaticState()
    {
        Debug.Log("Resetting bot static state started");

        ObstacleStore.ObstaclePositions.Clear();
        ObstacleStore.DoorObstaclePermissions.Clear();
        ObstacleStore.DoorObstacleEmergencyReleaseHasPositions.Clear();
        ObstacleStore.DoorObstacleEmergencyReleasePositions.Clear();
        ObstacleStore.ObstaclesByInstanceId.Clear();
        ObstacleStore.InstanceIdsByObstacle.Clear();

        ObstacleStore.ElevationTravelObstaclesByLink.Clear();
        ObstacleStore.ElevationTravelObstacles.Clear();
        ObstacleStore.ElevationTravelInsidePositions.Clear();
        ObstacleStore.ElevationTravelInteractPanels.Clear();
        ObstacleStore.ElevationTravelInteractAbles.Clear();
        ObstacleStore.ElevationTravelInteractPositions.Clear();
        ObstacleStore.ElevationTravelChamberPositions.Clear();

        ObstacleStore.ElevationCallObstaclesByLink.Clear();
        ObstacleStore.ElevationCallObstacles.Clear();
        ObstacleStore.ElevationCallInteractPositions.Clear();
        ObstacleStore.ElevationCallInteractPanels.Clear();
        ObstacleStore.ElevationCallInteractAbles.Clear();

        ObstacleStore.TeslaGateObstacles.Clear();
        ObstacleStore.TeslaGates.Clear();
        ObstacleStore.TeslaGatePassageBounds.Clear();
        ObstacleStore.TeslaGateIsBursting.Clear();
        ObstacleStore.TeslaGatePrevIsBursting.Clear();

        Debug.Log("Resetting bot static state finished");
    }

    public void ProcessSharedState()
    {
        for (var elevationTravelIdx = 0; elevationTravelIdx < ObstacleStore.ElevationTravelInteractPanels.Count; elevationTravelIdx++)
        {
            var travelPanel = ObstacleStore.ElevationTravelInteractPanels[elevationTravelIdx];
            var chamber = travelPanel.AssignedChamber;

            ObstacleStore.ElevationTravelInteractPositions[elevationTravelIdx] = travelPanel.GetComponent<Collider>().bounds.center;
            ObstacleStore.ElevationTravelChamberPositions[elevationTravelIdx] = chamber.transform.position + Vector3.up;
            ObstacleStore.ElevationTravelInteractAbles[elevationTravelIdx] = chamber.IsReadyForUserInput;
        }

        for (var elevationCallIdx = 0; elevationCallIdx < ObstacleStore.ElevationCallInteractPanels.Count; elevationCallIdx++)
        {
            var callPanel = ObstacleStore.ElevationTravelInteractPanels[elevationCallIdx];

            if (callPanel.Target is not ElevatorChamber chamber)
            {
                Debug.LogWarning($"Elevator call panel \"{callPanel}\" interaction target is not instance of {nameof(ElevatorChamber)}");
                continue;
            }

            ObstacleStore.ElevationCallInteractAbles[elevationCallIdx] = chamber.IsReadyForUserInput;
        }

        for (var teslaGateIdx = 0; teslaGateIdx < ObstacleStore.TeslaGates.Count; teslaGateIdx++)
        {
            ObstacleStore.TeslaGatePrevIsBursting[teslaGateIdx] = ObstacleStore.TeslaGateIsBursting[teslaGateIdx];
        }
    }

    public JobHandle PrepareSensableObstacles()
    {
        ProcessStoredObstacles();
        ProcessNavigationPath();
        var raycastBatchHandles = ProcessSightObstacles();

        return JobHandle.CombineDependencies(raycastBatchHandles);
    }

    private void ProcessStoredObstacles()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var receivedObstacles = BotStore.Bots[botIdx].ObstacleStore.ObstaclesByTarget;

            foreach (var pair in receivedObstacles)
            {
                pair.GetKeyValue(out var receivedGoalPos, out var receiveObstacleRef);

                if (ObstacleStore.ElevationTravelObstacles.Contains(receiveObstacleRef))
                {
                    obstacleBots[botIdx].AddElevationTravelObstacle(receiveObstacleRef, receivedGoalPos);
                }
                else if (ObstacleStore.ElevationCallObstacles.Contains(receiveObstacleRef))
                {
                    var obstaclePosition = ObstacleStore.ObstaclePositions[receiveObstacleRef.Idx];
                    obstacleBots[botIdx].AddElevationCallObstacle(receiveObstacleRef, receivedGoalPos, obstaclePosition);
                }
                else if (ObstacleStore.TeslaGateObstacles.Contains(receiveObstacleRef))
                {
                    var obstaclePosition = ObstacleStore.ObstaclePositions[receiveObstacleRef.Idx];
                    obstacleBots[botIdx].AddTeslaGateObstacle(receiveObstacleRef, receivedGoalPos, obstaclePosition);
                }
                else
                {
                    var obstaclePosition = ObstacleStore.ObstaclePositions[receiveObstacleRef.Idx];
                    obstacleBots[botIdx].AddSightObstacle(receiveObstacleRef, receivedGoalPos, obstaclePosition);
                }
            }
        }
    }

    private void ProcessNavigationPath()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            if (BotStore.Bots[botIdx].Hub.GetComponent<NavMeshAgent>() is NavMeshAgent navMeshAgent
                && !navMeshAgent.pathPending && navMeshAgent.hasPath)
            {
                var currentGoalPos = PathfindingStore.GoalPositions[botIdx];

                var navMeshLinkData = navMeshAgent.isOnOffMeshLink ? navMeshAgent.currentOffMeshLinkData : navMeshAgent.nextOffMeshLinkData;
                if (navMeshLinkData.valid)
                {
                    if (ObstacleStore.ElevationCallObstaclesByLink.TryGetValue(navMeshLinkData.owner.GetEntityId(), out var callObstacleRef))
                    {
                        var obstaclePosition = ObstacleStore.ObstaclePositions[callObstacleRef.Idx];
                        obstacleBots[botIdx].AddElevationCallObstacle(callObstacleRef, currentGoalPos, obstaclePosition);
                    }
                    else if (ObstacleStore.ElevationTravelObstaclesByLink.TryGetValue(navMeshLinkData.owner.GetEntityId(), out var travelObstacleRef))
                    {
                        obstacleBots[botIdx].AddElevationTravelObstacle(travelObstacleRef, currentGoalPos);
                    }
                }

                var navMeshCorners = navMeshAgent.path.corners;

                var navMeshCornersWithOffset = new Vector3[navMeshCorners.Length];
                for (int idx = 0; idx < navMeshCorners.Length; idx++)
                {
                    navMeshCornersWithOffset[idx] = navMeshCorners[idx] + Vector3.up * navMeshAgent.baseOffset;
                }

                for (int idx = 0; idx < navMeshCornersWithOffset.Length - 1; idx++)
                {
                    var cornerPositionWithOffset = navMeshCornersWithOffset[idx];
                    var nextCornerPositionWithOffset = navMeshCornersWithOffset[idx + 1];

                    for (int teslaGateIdx = 0; teslaGateIdx < ObstacleStore.TeslaGates.Count; teslaGateIdx++)
                    {
                        var bounds = ObstacleStore.TeslaGatePassageBounds[teslaGateIdx];

                        if (!bounds.Contains(cornerPositionWithOffset) 
                            && bounds.IntersectRay(new(cornerPositionWithOffset, nextCornerPositionWithOffset - cornerPositionWithOffset), out var dist)
                            && Mathf.Pow(dist, 2) < Vector3.SqrMagnitude(nextCornerPositionWithOffset - cornerPositionWithOffset)
                            && ObstacleStore.ObstaclesByInstanceId.TryGetValue(ObstacleStore.TeslaGates[teslaGateIdx].GetEntityId(), out var obstacleRef))
                        {
                            var obstaclePosition = ObstacleStore.ObstaclePositions[obstacleRef.Idx];
                            if (obstaclePosition == currentGoalPos)
                            {
                                continue;
                            }

                            obstacleBots[botIdx].AddTeslaGateObstacle(obstacleRef, currentGoalPos, obstaclePosition);
                        }
                    }
                }

                for (int idx = navMeshCornersWithOffset.Length - 1; idx >= 1; idx--)
                {
                    var cornerPositionWithOffset = navMeshCornersWithOffset[idx];
                    var prevCornerPositionWithOffset = navMeshCornersWithOffset[idx - 1];

                    if (Physics.Linecast(prevCornerPositionWithOffset, cornerPositionWithOffset, out var hitInfo, LayerMask.GetMask("Door"))
                        && hitInfo.collider.GetComponentInParent<DoorVariant>() is DoorVariant door
                        && ObstacleStore.ObstaclesByInstanceId.TryGetValue(door.GetEntityId(), out var obstacleRef))
                    {
                        var obstaclePosition = ObstacleStore.ObstaclePositions[obstacleRef.Idx];
                        if (obstaclePosition == currentGoalPos)
                        {
                            continue;
                        }

                        obstacleBots[botIdx].AddSightObstacle(obstacleRef, currentGoalPos, obstaclePosition);
                    }
                }
            }
        }
    }

    private NativeArray<JobHandle> ProcessSightObstacles()
    {
        var raycastBatchHandles = new NativeArray<JobHandle>(botCount, Allocator.Temp);

        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var cameraPosition = BotStore.Bots[botIdx].PlayerStore.CameraPosition;
            var cameraForward = BotStore.Bots[botIdx].PlayerStore.CameraForward;

            var sightObstaclePositions = obstacleBots[botIdx].sightObstaclePositions;

            var withinFovSightObstacles = obstacleBots[botIdx].withinFovSightObstacles;
            withinFovSightObstacles.SetCapacity(sightObstaclePositions.Length);

            var sightObstacleRaycastCommands = new NativeArray<RaycastCommand>(sightObstaclePositions.Length, Allocator.Temp);

            var withinFovJob = new WithinFovJob
            {
                fromPosition = cameraPosition,
                facingDirection = cameraForward,
                targetPositions = sightObstaclePositions.AsArray(),

                outWithinFovTargets = withinFovSightObstacles,

                outRaycastCommands = sightObstacleRaycastCommands,
                sightDistance = maxSightRadius,
                raycastMask = sightLayerMask
            };
            var withinFovJobHandle = withinFovJob.Schedule(sightObstaclePositions.Length, default);

            var sightObstacleRaycastResults = obstacleBots[botIdx].sightObstacleRaycastResults;
            var raycastBatchHandle = RaycastCommand.ScheduleBatch(sightObstacleRaycastCommands, sightObstacleRaycastResults.AsArray(), sightObstacleRaycastCommands.Length, withinFovJobHandle);

            raycastBatchHandles[botIdx] = raycastBatchHandle;
        }

        return raycastBatchHandles;
    }

    public void ProcessSensedObstacleResults()
    {
        ProcessSightedObstacleResults();
        ProcessSolidObstacleProximity();
        ProcessElevationTravelResults();
        ProcessObstacleStatusResults();
        ProcessObstacleChangedTargetPositionResults();
    }

    private void ProcessSightedObstacleResults()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var playerPosition = BotStore.Bots[botIdx].PlayerStore.Position;

            var targetObstacleRefs = obstacleBots[botIdx].targetObstacleRefs;
            var targetObstacleStatuses = obstacleBots[botIdx].targetObstacleStatuses;

            var sightObstacleTargetObstacles = obstacleBots[botIdx].sightObstacleTargetObstacles;

            var withinFovSightObstacles = obstacleBots[botIdx].withinFovSightObstacles;
            var sightObstacleRaycastResults = obstacleBots[botIdx].sightObstacleRaycastResults;

            var elevationCallObstacleSightObstacles = obstacleBots[botIdx].elevationCallObstacleSightObstacles;
            var teslaGateObstacleSightObstacles = obstacleBots[botIdx].teslaGateObstacleSightObstacles;

            for (var withinFovResultIdx = 0; withinFovResultIdx < withinFovSightObstacles.Length; withinFovResultIdx++)
            {
                var sightObstacleIdx = withinFovSightObstacles[withinFovResultIdx];
                var targetObstacleIdx = sightObstacleTargetObstacles[sightObstacleIdx];
                var hit = sightObstacleRaycastResults[sightObstacleIdx];
                var obstacleRef = targetObstacleRefs[targetObstacleIdx];

                if (elevationCallObstacleSightObstacles.Contains(sightObstacleIdx))
                {
                    // platform (elevator) obstacle
                    if (hit.collider is null)
                    {
                        targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Obstructing;
                    }
                    else if (hit.collider.GetComponentInParent<ElevatorDoor>() is ElevatorDoor elevatorDoor)
                    {
                        targetObstacleStatuses[targetObstacleIdx] = elevatorDoor.IsConsideredOpen()
                            ? TargetObstacleStatus.Unobstructing
                            : TargetObstacleStatus.Obstructing;
                    }
                    else if (hit.collider.GetComponentInParent<ElevatorChamber>() is ElevatorChamber elevatorChamber)
                    {
                        var obstaclePosition = ObstacleStore.ObstaclePositions[obstacleRef.Idx];
                        var elevatorTravelPanelPosition = elevatorChamber.GetComponentInChildren<ElevatorPanel>().transform.position;

                        //DrawableLines.GenerateLine(hit.point, obstaclePosition);

                        targetObstacleStatuses[targetObstacleIdx] = Mathf.Abs(elevatorTravelPanelPosition.y - obstaclePosition.y) < 2f
                            ? TargetObstacleStatus.Unobstructing
                            : TargetObstacleStatus.Obstructing;
                    }
                    else
                    {
                        continue;
                    }
                }
                else if (teslaGateObstacleSightObstacles.Contains(sightObstacleIdx))
                {
                    // tesla gate obstacle
                    if (hit.collider is not null)
                    {
                        continue;
                    }

                    var teslaGateIdx = ObstacleStore.TeslaGateObstacles.IndexOf(obstacleRef);
                    var teslaGateBounds = ObstacleStore.TeslaGatePassageBounds[teslaGateIdx];
                    var teslaGateIsBursting = ObstacleStore.TeslaGateIsBursting[teslaGateIdx];
                    var teslaGatePrevIsBursting = ObstacleStore.TeslaGatePrevIsBursting[teslaGateIdx];

                    if (teslaGateBounds.Contains(playerPosition) && !teslaGateIsBursting && teslaGatePrevIsBursting)
                    {
                        targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Unobstructing;
                    }
                    else
                    {
                        targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Obstructing;
                    }
                }
                else
                {
                    // solid obstacle
                    if (hit.collider is null)
                    {
                        targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Unobstructing;
                        continue;
                    }

                    var instanceId = ObstacleStore.InstanceIdsByObstacle[obstacleRef];
                    var (obstacleTransform, _) = NavigationStore.SolidObstaclesByInstancedIds[instanceId];
                    if (!obstacleTransform.gameObject.GetComponentsInChildren<Collider>().Contains(hit.collider))
                    {
                        continue;
                    }

                    targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Obstructing;
                }
            }
        }
    }

    private void ProcessSolidObstacleProximity()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var playerPosition = BotStore.Bots[botIdx].PlayerStore.Position;

            var sightObstacleTargetObstacles = obstacleBots[botIdx].sightObstacleTargetObstacles;
            var elevationCallObstacleSightObstacles = obstacleBots[botIdx].elevationCallObstacleSightObstacles;
            var teslaGateObstacleSightObstacles = obstacleBots[botIdx].teslaGateObstacleSightObstacles;

            var targetObstacleRefs = obstacleBots[botIdx].targetObstacleRefs;
            var targetObstacleStatuses = obstacleBots[botIdx].targetObstacleStatuses;

            for (var sightObstacleIdx = 0; sightObstacleIdx < sightObstacleTargetObstacles.Length; sightObstacleIdx++)
            {
                if (!elevationCallObstacleSightObstacles.Contains(sightObstacleIdx)
                    && !teslaGateObstacleSightObstacles.Contains(sightObstacleIdx))
                {
                    // solid obstacle
                    var targetObstacleIdx = sightObstacleTargetObstacles[sightObstacleIdx];
                    var obstacleRef = targetObstacleRefs[targetObstacleIdx];

                    var obstaclePosition = ObstacleStore.ObstaclePositions[obstacleRef.Idx];

                    if (Vector3.Distance(obstaclePosition, playerPosition) < .3f)
                    {
                        targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Unobstructing;
                    }
                }
            }
        }
    }

    private void ProcessElevationTravelResults()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var playerPosition = BotStore.Bots[botIdx].PlayerStore.Position;

            var targetObstacleRefs = obstacleBots[botIdx].targetObstacleRefs;
            var targetObstacleStatuses = obstacleBots[botIdx].targetObstacleStatuses;

            var elevationTravelObstacleTargetObstacles = obstacleBots[botIdx].elevationTravelObstacleTargetObstacles;

            for (var elevationTravelObstacleIdx = 0; elevationTravelObstacleIdx < elevationTravelObstacleTargetObstacles.Length; elevationTravelObstacleIdx++)
            {
                var targetObstacleIdx = elevationTravelObstacleTargetObstacles[elevationTravelObstacleIdx];
                var obstacleRef = targetObstacleRefs[targetObstacleIdx];
                var obstaclePosition = ObstacleStore.ObstaclePositions[obstacleRef.Idx];

                // Is arrived at destination level
                if (Mathf.Abs(playerPosition.y - obstaclePosition.y) < .5f)
                {
                    targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Unobstructing;
                    continue;
                }

                targetObstacleStatuses[targetObstacleIdx] = TargetObstacleStatus.Obstructing;
            }
        }
    }

    private void ProcessObstacleStatusResults()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var targetObstacleRefs = obstacleBots[botIdx].targetObstacleRefs;
            var targetObstacleStatuses = obstacleBots[botIdx].targetObstacleStatuses;

            var obstacles = BotStore.Bots[botIdx].ObstacleStore.ObstaclesByTarget;
            var targetObstacleDestinations = obstacleBots[botIdx].targetObstacleDestinations;

            for (var targetObstacleIdx = 0; targetObstacleIdx < targetObstacleRefs.Length; targetObstacleIdx++)
            {
                var obstacleRef = targetObstacleRefs[targetObstacleIdx];
                var goalPos = targetObstacleDestinations[targetObstacleIdx];

                switch (targetObstacleStatuses[targetObstacleIdx])
                {
                    case TargetObstacleStatus.Unobstructing:
                        if (!obstacles.TryGetValue(goalPos, out var storedObstacleRef) || storedObstacleRef == obstacleRef)
                        {
                            obstacles.Remove(goalPos);
                        }

                        break;
                    case TargetObstacleStatus.Obstructing:
                        if (obstacles.ContainsKey(goalPos))
                        {
                            continue;
                        }

                        obstacles[goalPos] = obstacleRef;

                        break;
                }
            }
        }
    }

    private void ProcessObstacleChangedTargetPositionResults()
    {
        for (int botIdx = 0; botIdx < botCount; botIdx++)
        {
            var obstacles = BotStore.Bots[botIdx].ObstacleStore.ObstaclesByTarget;

            foreach (var (oldPosition, newPosition) in BotStore.Bots[botIdx].TerminationStore.ChangedTargetPositions)
            {
                if (!obstacles.TryGetValue(oldPosition, out var obstacleRef))
                {
                    continue;
                }

                obstacles.Remove(oldPosition);
                obstacles[newPosition] = obstacleRef;
            }
            BotStore.Bots[botIdx].TerminationStore.ChangedTargetPositions.Clear();
        }
    }

    private static void ProcessDoorAction(DoorVariant door, DoorAction doorAction, ReferenceHub hub)
    {
        if (doorAction != DoorAction.Opened)
        {
            return;
        }

        var doorInstanceId = door.GetEntityId();

        for (int botIdx = 0; botIdx < BotStore.Bots.Count; botIdx++)
        {
            var doorPosition = door.transform.position + Vector3.up;
            var playerPosition = BotStore.Bots[botIdx].PlayerStore.Position;

            if (Vector3.Distance(doorPosition, playerPosition) > 10f)
            {
                continue;
            }

            var obstacleRef = ObstacleStore.ObstaclesByInstanceId[doorInstanceId];
            var obstaclesByTarget = BotStore.Bots[botIdx].ObstacleStore.ObstaclesByTarget;

            foreach (var pair in obstaclesByTarget)
            {
                pair.GetKeyValue(out var goalPos, out var storedObstacleRef);

                if (storedObstacleRef == obstacleRef)
                {
                    obstaclesByTarget.Remove(goalPos);
                }
            }
        }
    }

    private static void ProcessTeslaGateBurst(TeslaGate burstingTeslaGate)
    {
        var teslaGateIdx = ObstacleStore.TeslaGates.IndexOf(burstingTeslaGate);

        ObstacleStore.TeslaGateIsBursting[teslaGateIdx] = true;

        const float burstDuration = 0.5f;
        Timing.CallDelayed(burstDuration, () =>
        {
            ObstacleStore.TeslaGateIsBursting[teslaGateIdx] = false;
        });
    }
}
