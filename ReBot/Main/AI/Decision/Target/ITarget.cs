using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Abilities.Target;

internal interface ITarget
{
    NativeList<Vector3> Positions { get; }
    ActionEnum Enum { get; }
}
