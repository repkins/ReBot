using ReBot.Main.AI.Decision;
using Unity.Collections;

namespace ReBot.Main.AI.Decision.Abilities.MoveTo;

internal interface IMoveTo
{
    void Impacting(int targetPositionIdx, NativeList<ImpactingAction> impactingActions);
    void Enabling(int targetPositionIdx, NativeList<BeliefRef> beliefsToEnable);
}
