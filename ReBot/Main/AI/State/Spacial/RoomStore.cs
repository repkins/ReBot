using MapGeneration;
using System;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.State.Spacial;

internal struct RoomStore() : IDisposable
{
    public RoomIdentifier PrevRoomWithin;
    public NativeHashMap<EntityId, float> RoomLastVisitTime = new(10, Allocator.Persistent);

    public NativeList<EntityId> RoomConnectionToInstanceIds = new(Allocator.Persistent);
    public NativeList<Vector3> RoomConnectionToEnterPositions = new(Allocator.Persistent);
    public NativeList<Vector3> RoomConnectionFromExitPositions = new(Allocator.Persistent);
    public NativeList<Vector3> RoomConnectionFromWithinPositions = new(Allocator.Persistent);
    public NativeList<bool> RoomConnectionIsElevations = new(Allocator.Persistent);


    public void Dispose()
    {
        RoomLastVisitTime.Dispose();
        RoomConnectionToInstanceIds.Dispose();
        RoomConnectionToEnterPositions.Dispose();
        RoomConnectionFromExitPositions.Dispose();
        RoomConnectionFromWithinPositions.Dispose();
        RoomConnectionIsElevations.Dispose();
    }
}
