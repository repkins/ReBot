using DrawableLine;
using Interactables.Interobjects;
using PlayerRoles.FirstPersonControl;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;
using Utils;

namespace ReBot.Main.AI.State.Movement.Pathfinding;

internal static class PathfindingSystem
{
    const float SineOfJumpThresholdAngles = 0.5f;    // 30 degrees

    public static void Initialize()
    {
        ElevatorChamber.OnElevatorMoved += OnElevatorMoved;
    }

    public static void Teardown()
    {
        ElevatorChamber.OnElevatorMoved -= OnElevatorMoved;
    }

    public static void Process(NativeList<(BotRef, Vector3, bool)> outClosestPositions)
    {
        foreach (var (botRef, goalPos) in PathfindingStore.DestinationPositions)
        {
            var bot = botRef.Value;
            var botIdx = botRef.Idx;

            var playerPos = bot.PlayerStore.Position;

            if (bot.Hub.GetComponent<NavMeshAgent>() is not NavMeshAgent navMeshAgent)
            {
                if (bot.Hub.roleManager.CurrentRole is not FpcStandardRoleBase fpcRole || !fpcRole.FpcModule.IsGrounded)
                {
                    Debug.LogWarning($"Agent is not of fpc role or not grounded");
                    continue;
                }

                navMeshAgent = bot.Hub.gameObject.AddComponent<NavMeshAgent>();

                if (!navMeshAgent.isOnNavMesh)
                {
                    Debug.LogWarning($"Agent is not on navmesh {navMeshAgent}. Destroying agent.");
                    Object.Destroy(navMeshAgent);
                    continue;
                }

                navMeshAgent.baseOffset = playerPos.y - bot.Hub.transform.position.y;
                navMeshAgent.updatePosition = false;
                navMeshAgent.updateRotation = false;

                Debug.Log($"navMeshAgent.baseOffset = {navMeshAgent.baseOffset}");
            }
            else
            {
                var isGrounded = bot.Hub.roleManager.CurrentRole is FpcStandardRoleBase fpcRole && fpcRole.FpcModule.IsGrounded;
                if (isGrounded)
                {
                    if (NavMesh.SamplePosition(playerPos, out var hit, 2f, NavMesh.AllAreas))
                    {
                        var sampledPosition = hit.position;
                        var newBaseOffset = playerPos.y - sampledPosition.y;
                        if (newBaseOffset != navMeshAgent.baseOffset)
                        {
                            navMeshAgent.baseOffset = newBaseOffset;
                        }
                    }
                }
            }


            var targetPos = goalPos;
            var previousGoalPos = PathfindingStore.GoalPositions[botIdx];

            var needsNewPath = false;
            if (targetPos != previousGoalPos)
            {
                needsNewPath = true;
            }
            else if (navMeshAgent.hasPath
                && navMeshAgent.isOnOffMeshLink && !navMeshAgent.currentOffMeshLinkData.valid)
            {
                needsNewPath = true;
                Debug.Log($"Agent {navMeshAgent} is on an invalid off mesh link. Requesting new path.");
            }
            else if (!navMeshAgent.hasPath && !navMeshAgent.pathPending)
            {
                needsNewPath = true;
                Debug.Log($"Agent {navMeshAgent} has no path found. Requesting new path.");
            }

            if (needsNewPath)
            {
                if (!navMeshAgent.isOnNavMesh)
                {
                    Debug.Log($"Agent is not on navmesh anymore {navMeshAgent}");
                }

                if (NavMesh.SamplePosition(targetPos, out var hit, 1f, NavMesh.AllAreas))
                {
                    targetPos = hit.position;
                }
                else
                {
                    Debug.Log($"Could not sample position {targetPos} for agent {navMeshAgent}");
                }

                navMeshAgent.Warp(playerPos);

                if (navMeshAgent.SetDestination(targetPos))
                {
                    navMeshAgent.isStopped = true;
                    PathfindingStore.GoalPositions[botIdx] = goalPos;
                }
                else
                {
                    Debug.Log($"Could not set destination {targetPos} for agent {navMeshAgent}");
                }
            }

            // Do not move if bot is riding in elevator. Perhaps make exception if both bot position and target position are inside the same elevator bounds, then move to target directly.
            if (Time.timeSinceLevelLoad - PathfindingStore.LastElevatorRideTimes[botIdx] < 0.2f)
            {
                continue;
            }

            if (navMeshAgent.hasPath)
            {
                var steeringTarget = navMeshAgent.steeringTarget;
                var playerPositionYAligned = playerPos with { y = steeringTarget.y };
                if (navMeshAgent.isOnOffMeshLink && Vector3.Distance(playerPositionYAligned, steeringTarget) < .5f)
                {
                    Debug.Log($"Completing off mesh link for agent {navMeshAgent}");

                    navMeshAgent.CompleteOffMeshLink();
                    navMeshAgent.isStopped = true;
                }

                var needsJump = false;
                var closestPosition = navMeshAgent.steeringTarget;
                outClosestPositions.Add((new(botIdx), closestPosition, needsJump));

                DrawableLines.GenerateLine(Color.green, navMeshAgent.path.corners);
            }
            // move directly to target only if located on the same elevation level as player
            else if (Mathf.Abs(targetPos.y - playerPos.y) < 50f)
            {
                outClosestPositions.Add((new(botIdx), targetPos, default));

                DrawableLines.GenerateLine(Color.red, playerPos, targetPos);
            }
        }
    }

    private static void OnElevatorMoved(in RelativeBounds elevatorBounds, ElevatorChamber chamber, Vector3 deltaPos, Quaternion deltaRot)
    {
        for (var idx = 0; idx < PathfindingStore.LastElevatorRideTimes.Count; idx++)
        {
            var playerPosition = BotStore.Bots[idx].PlayerStore.Position;
            if (elevatorBounds.Contains(playerPosition))
            {
                PathfindingStore.LastElevatorRideTimes[idx] = Time.timeSinceLevelLoad;
            }
        }
    }
}
