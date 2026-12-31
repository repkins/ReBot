using System;

namespace ReBot.Main.AI.State.Detonation;

internal struct WarheadDetonationStore() : IDisposable
{
    public static bool InProgress;
    public static WarheadScenarioType ScenarioType;

    public void Dispose()
    {

    }
}
