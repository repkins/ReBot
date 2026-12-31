using MapGeneration;
using ReBot.Navigation;
using System;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.State.Spacial;

internal struct ZoneStore() : IDisposable
{
    public static NativeList<Vector3> ZoneEnterPositions = NavigationStore.ZoneEnterPositions;

    public static NativeList<ZoneEnterRef> SurfaceZoneEnterRefs = NavigationStore.SurfaceZoneEnterRefs;

    public FacilityZone ZoneWithin;

    public void Dispose()
    {
    }
}
