using Unity.Collections;

namespace ReBot.Main.AI.Decision.Abilities.Disguise;

internal struct Disguise(BotRef botRef)
{
    NativeReference<bool> disguiseRef = botRef.Value.DisguiseStore.DisguiseRef;

    public void Impacting(NativeList<ImpactingAction> impactingActions)
    {
        var cost = 5f;  // entering disguise cost

        impactingActions.Add(cost, ActionEnum.Disguises, default);
    }

    public void Enabling()
    {
        disguiseRef.Value = true;
    }
}
