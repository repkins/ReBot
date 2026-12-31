using MapGeneration;
using ReBot.Main.AI.State.Detonation;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;

namespace ReBot.Main.AI.Decision.Abilities.Detonation;

internal struct EscapeDetonation(BotRef botRef)
{
    bool WarheadDetonationInProgress = WarheadDetonationStore.InProgress;
    //WarheadScenarioType WarheadDetonationScenarioType = WarheadDetonationStore.ScenarioType;

    NativeList<ZoneEnterRef> SurfaceZoneEnterRefs = ZoneStore.SurfaceZoneEnterRefs;

    public bool Enabling(NativeList<BeliefRef> beliefsToEnable)
    {
        if (WarheadDetonationInProgress)
        {
            for (var idx = 0; idx < SurfaceZoneEnterRefs.Length; idx++)
            {
                var surfaceZoneEnterRef = SurfaceZoneEnterRefs[idx];

                beliefsToEnable.Add(new BeliefRef(BeliefEnum.WithinZoneEnter, surfaceZoneEnterRef.Idx));
            }

            //if (WarheadDetonationScenarioType != WarheadScenarioType.DeadmanSwitch)
            //{
            //    beliefsToEnable.Add(new BeliefRef(BeliefEnum.WarheadDetonationCancelled, default));
            //}

            return true;
        }

        return false;
    }
}
