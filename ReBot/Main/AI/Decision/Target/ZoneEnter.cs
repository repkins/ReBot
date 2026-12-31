using ReBot.Main.AI.Decision.Abilities.Target;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Target;

internal struct ZoneEnter(BotRef botRef) : ITarget
{
    public NativeList<Vector3> Positions { get; } = ZoneStore.ZoneEnterPositions;

    public ActionEnum Enum { get; } = ActionEnum.ZoneEnter;
}
