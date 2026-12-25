using ReBot.Main.AI.Decision.Abilities.Target;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Target;

internal struct TeslaGate() : ITarget
{
    public NativeList<Vector3> Positions { get; } = ObstacleStore.ObstaclePositions;

    public ActionEnum Enum { get; } = ActionEnum.TeslaGate;
}
