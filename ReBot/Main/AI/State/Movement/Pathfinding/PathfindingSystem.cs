using DrawableLine;
using PlayerRoles.FirstPersonControl;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ReBot.Main.AI.State.Movement.Pathfinding;

internal static class PathfindingSystem
{
    const float SineOfJumpThresholdAngles = 0.5f;    // 30 degrees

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

            //if (needsNewPath && !navMeshAgent.pathPending)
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

                navMeshAgent.ResetPath();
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

            if (navMeshAgent.pathPending)
            {
                continue;
            }

            if (navMeshAgent.hasPath)
            {
                var playerPositionWithOffset = playerPos + Vector3.down * navMeshAgent.baseOffset;
                if (navMeshAgent.isOnOffMeshLink && Vector3.Distance(playerPositionWithOffset, navMeshAgent.steeringTarget) < .1f)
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
            else
            {
                outClosestPositions.Add((new(botIdx), targetPos, default));

                DrawableLines.GenerateLine(Color.red, playerPos, targetPos);
            }
        }
    }
}
