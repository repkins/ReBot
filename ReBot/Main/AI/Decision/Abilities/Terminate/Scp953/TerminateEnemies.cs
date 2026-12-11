using Unity.Collections;
using UnityEngine;

namespace ReBot.Main.AI.Decision.Abilities.Terminate.Scp953;

internal struct TerminateEnemies(BotRef botRef)
{
    bool isDisguised = botRef.Value.DisguiseStore.IsDisguised;

    NativeList<Vector3> enemyPositions = botRef.Value.TerminationStore.EnemyPositions;

    public void Enabling(NativeList<BeliefRef> beliefsToEnable)
    {
        if (!isDisguised)
        {
            if (enemyPositions.Length > 0)
            {
                for (var enemyIdx = 0; enemyIdx < enemyPositions.Length; enemyIdx++)
                {
                    beliefsToEnable.Add(new(BeliefEnum.TerminatedEnemy, enemyIdx));
                }
            }
            else
            {
                beliefsToEnable.Add(new(BeliefEnum.Disguised, default));
            }
        }
        else if (isDisguised)
        {
            beliefsToEnable.Add(new(BeliefEnum.Revealed, default));
        }
        else
        {
            beliefsToEnable.Add(new(BeliefEnum.SightedEnemies, default));
        }
    }
}
