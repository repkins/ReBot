namespace ReBot.Main.AI.State.Disguise;

internal class DisguiseActionSystem
{
    static readonly string ReleaseReloadDummyActionName = $"{ActionName.Reload}->Release";
    static readonly string HoldReloadDummyActionName = $"{ActionName.Reload}->Hold";

    public static void Process()
    {
        for (var botIdx = 0; botIdx < BotStore.Bots.Count; botIdx++)
        {
            var disguiseRef = BotStore.Bots[botIdx].DisguiseStore.DisguiseRef;
            var wantsDisguise = disguiseRef.Value;
            disguiseRef.Value = default;

            var revealRef = BotStore.Bots[botIdx].DisguiseStore.RevealRef;
            var wantsReveal = revealRef.Value;
            revealRef.Value = default;

            var isHeld = BotStore.Bots[botIdx].DisguiseStore.IsHeld;

            if (wantsDisguise || wantsReveal)
            {
                if (!isHeld)
                {
                    BotStore.Bots[botIdx].ActionStore.WantSet.Add(HoldReloadDummyActionName);
                    BotStore.Bots[botIdx].DisguiseStore.IsHeld = true;
                }
            }
            else
            {
                if (isHeld)
                {
                    BotStore.Bots[botIdx].ActionStore.WantSet.Add(ReleaseReloadDummyActionName);
                    BotStore.Bots[botIdx].DisguiseStore.IsHeld = false;
                }
            }
        }
    }
}
