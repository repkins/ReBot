using Unity.Collections;

namespace ReBot.Main.AI.Decision.Abilities.Disguise;

internal struct Reveal(BotRef botRef)
{
    NativeReference<bool> revealRef = botRef.Value.DisguiseStore.RevealRef;

    public void Impacting(NativeList<ImpactingAction> impactingActions)
    {
        var cost = 5f;  // leaving disguised cost

        impactingActions.Add(cost, ActionEnum.Reveals, default);
    }

    public void Enabling()
    {
        revealRef.Value = true;
    }
}
