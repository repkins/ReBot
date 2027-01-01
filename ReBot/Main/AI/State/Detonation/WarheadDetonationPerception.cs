namespace ReBot.Main.AI.State.Detonation;

internal struct WarheadDetonationPerception
{
    public void Process()
    {
        WarheadDetonationStore.InProgress = AlphaWarheadController.InProgress;
        WarheadDetonationStore.ScenarioType = AlphaWarheadController.Singleton?.Info.ScenarioType ?? default;
    }
}
