using MapGeneration;
using System;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.State.Spacial;

internal struct RoomStore() : IDisposable
{
    public RoomIdentifier PrevRoomWithin;
    public NativeHashMap<int, float> RoomLastVisitTime = new(10, Allocator.Persistent);

    public NativeList<int> RoomConnectionToInstanceIds = new(Allocator.Persistent);
    public NativeList<Vector3> RoomConnectionToEnterLocations = new(Allocator.Persistent);
    public NativeList<Vector3> RoomConnectionFromExitLocations = new(Allocator.Persistent);
    public NativeList<Vector3> RoomConnectionFromWithinPositions = new(Allocator.Persistent);
    public NativeList<bool> RoomConnectionIsElevations = new(Allocator.Persistent);


    public void Dispose()
    {
        RoomLastVisitTime.Dispose();
        RoomConnectionToInstanceIds.Dispose();
        RoomConnectionToEnterLocations.Dispose();
        RoomConnectionFromExitLocations.Dispose();
        RoomConnectionFromWithinPositions.Dispose();
        RoomConnectionIsElevations.Dispose();
    }
}
