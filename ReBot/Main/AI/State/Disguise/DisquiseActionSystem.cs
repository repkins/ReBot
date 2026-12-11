namespace ReBot.Main.AI.State.Disguise;

internal class DisguiseActionSystem
{
    static readonly string ReleaseToggleFlashlightDummyActionName = $"{ActionName.ToggleFlashlight}->Release";
    static readonly string HoldToggleFlashlightDummyActionName = $"{ActionName.ToggleFlashlight}->Hold";

    static readonly string ReleaseReloadDummyActionName = $"{ActionName.Reload}->Release";
    static readonly string HoldReloadDummyActionName = $"{ActionName.Reload}->Hold";

    public static void Process()
    {
        for (var botIdx = 0; botIdx < BotStore.Bots.Count; botIdx++)
        {
            var disguiseRef = BotStore.Bots[botIdx].DisguiseStore.DisguiseRef;
            var wantsDisguise = disguiseRef.Value;
            disguiseRef.Value = default;

            if (!wantsDisguise)
            {
                BotStore.Bots[botIdx].ActionStore.WantSet.Add(ReleaseReloadDummyActionName);
            }
            else
            {
                BotStore.Bots[botIdx].ActionStore.WantSet.Add(HoldReloadDummyActionName);
            }
        }

        for (var botIdx = 0; botIdx < BotStore.Bots.Count; botIdx++)
        {
            var revealRef = BotStore.Bots[botIdx].DisguiseStore.RevealRef;
            var wantsReveal = revealRef.Value;
            revealRef.Value = default;

            if (!wantsReveal)
            {
                BotStore.Bots[botIdx].ActionStore.WantSet.Add(ReleaseToggleFlashlightDummyActionName);
            }
            else
            {
                BotStore.Bots[botIdx].ActionStore.WantSet.Add(HoldToggleFlashlightDummyActionName);
            }
        }
    }
}
