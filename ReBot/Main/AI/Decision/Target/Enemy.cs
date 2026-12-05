using ReBot.Main.AI.Decision.Abilities.Target;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Target;

internal struct Enemy(BotRef botRef) : ITarget
{
    public NativeList<Vector3> Positions { get; } = botRef.Value.TerminationStore.EnemyPositions;

    public ActionEnum Enum { get; } = ActionEnum.Enemy;
}
