using ReBot.Main.AI.Decision.Abilities.Target;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Target;

internal struct Elevator() : ITarget
{
    public NativeList<Vector3> Positions { get; } = ObstacleStore.ElevationTravelInsidePositions;

    public ActionEnum Enum { get; } = ActionEnum.Elevator;
}
