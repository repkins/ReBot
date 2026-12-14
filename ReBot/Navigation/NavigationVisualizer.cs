using DrawableLine;
using LabApi.Features.Wrappers;
using MEC;
using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using Unity.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace ReBot.Navigation;

internal static class NavigationVisualizer
{
    public static Player Player { get; private set; }
    public static Vector3? CachedPosition { get; set; }
    public static NavMeshPath TracePath { get; } = new NavMeshPath();

    private static readonly float linesDurationSeconds = 1.5f;

    private static CoroutineHandle handle;
    private static CoroutineHandle handle2;
    private static CoroutineHandle handle3;
    private static CoroutineHandle handle4;

    public static void Enable(Player player)
    {
        Player = player;

        handle = Timing.RunCoroutine(RunOncePerSecond(UpdateTriangulation));
        handle2 = Timing.RunCoroutine(RunOncePerSecond(UpdatePath));
        handle3 = Timing.RunCoroutine(RunOncePerSecond(UpdateConnectors));
        handle4 = Timing.RunCoroutine(RunOncePerSecond(UpdateDoorPassages));
    }

    public static void Disable()
    {
        Player = null;

        Timing.KillCoroutines(handle, handle2, handle3, handle4);
    }

    private static void UpdateTriangulation()
    {
        var triangulation = NavMesh.CalculateTriangulation();

        for (int idx = 0; idx < triangulation.indices.Length; idx += 3)
        {
            var triangleIdx = idx / 3;
            var areaIdx = triangulation.areas[triangleIdx];

            Span<int> vertexIndices = [
                triangulation.indices[idx + 0],
                triangulation.indices[idx + 1],
                triangulation.indices[idx + 2],
            ];
            Vector3[] vertexPositions = [
                triangulation.vertices[vertexIndices[0]],
                triangulation.vertices[vertexIndices[1]],
                triangulation.vertices[vertexIndices[2]],
                triangulation.vertices[vertexIndices[0]]
            ];

            if (Vector3.Distance(vertexPositions[0], Player.Position) > 10f)
            {
                continue;
            }

            var lineColor = areaIdx switch
            {
                0 => Color.green,   // Walkable
                1 => Color.red,     // Not Walkable
                2 => Color.blue,    // Jump
                _ => Color.gray,
            };

            DrawableLines.GenerateLine(linesDurationSeconds, lineColor, vertexPositions);
        }

        var mapgenRoot = GameObject.Find("MapgenRoot");
        var navMeshLinks = mapgenRoot.GetComponents<NavMeshLink>();
        foreach (var navMeshLink in navMeshLinks)
        {
            var startTransform = navMeshLink.startTransform ? navMeshLink.startTransform : navMeshLink.transform;
            var endTransform = navMeshLink.endTransform ? navMeshLink.endTransform : navMeshLink.transform;
            Vector3[] vertexPositions = [
                startTransform.TransformPoint(navMeshLink.startPoint),
                endTransform.TransformPoint(navMeshLink.endPoint)
            ];

            var lineColor = Color.yellow;

            if (!NavMesh.IsLinkValid(navMeshLink.Instance))
            {
                lineColor = Color.red;
            }

            DrawableLines.GenerateLine(linesDurationSeconds, lineColor, vertexPositions);
        }
    }

    private static void UpdatePath()
    {
        if (TracePath.corners.Length < 2)
        {
            return;
        }

        DrawableLines.GenerateLine(linesDurationSeconds, Color.blue, TracePath.corners);
    }

    private static void UpdateConnectors()
    {
        foreach (var keyValue in NavigationStore.RoomConnectionsByRoom)
        {
            keyValue.GetKeyValue(out var _, out var valueTuple);
            var (_, enterPos, exitPos, withinPos, isElevation) = valueTuple;

            DrawableLines.GenerateLine(linesDurationSeconds, enterPos, exitPos);

            var withinRadiusExtents = isElevation 
                ? NavigationStore.ElevationRoomConnectionFromExitWithinExtents 
                : NavigationStore.StandardRoomConnectionFromExitWithinExtents;
            var withinRadius = Vector3.Distance(withinPos, exitPos) + withinRadiusExtents;
            DrawableLines.GenerateSphere(withinPos, withinRadius, linesDurationSeconds);
        }
    }

    private static void UpdateDoorPassages()
    {
        var mapgenRoot = GameObject.Find("MapgenRoot");
        var navMeshVolumes = mapgenRoot.GetComponents<NavMeshModifierVolume>();

        foreach (var navMeshVolume in navMeshVolumes)
        {
            var center = navMeshVolume.center;
            var size = navMeshVolume.size;

            DrawableLines.GenerateBounds(new(center, size), linesDurationSeconds, Color.cyan);
        }
    }

    private static IEnumerator<float> RunEachFrame(Action action)
    {
        while (true)
        {
            action.Invoke();

            yield return Timing.WaitForOneFrame;
        }
    }

    private static IEnumerator<float> RunOncePerSecond(Action action)
    {
        while (true)
        {
            action.Invoke();

            yield return Timing.WaitForSeconds(1f);
        }
    }
}
