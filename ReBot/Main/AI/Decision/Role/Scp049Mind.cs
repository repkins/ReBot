using Interactables.Interobjects.DoorUtils;
using ReBot.Main.AI.Decision.Abilities;
using ReBot.Main.AI.Decision.Abilities.CallElevator;
using ReBot.Main.AI.Decision.Abilities.Detonation;
using ReBot.Main.AI.Decision.Abilities.Interact;
using ReBot.Main.AI.Decision.Abilities.MoveTo;
using ReBot.Main.AI.Decision.Abilities.Terminate;
using ReBot.Main.AI.Decision.Abilities.TravelOnElevator;
using ReBot.Main.AI.Decision.Abilities.WaitAt;
using ReBot.Main.AI.Decision.Target;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;

namespace ReBot.Main.AI.Decision.Role;

using TeslaGate = Target.TeslaGate;

internal struct Scp049Mind(BotRef botRef) : IMind
{
    EscapeDetonation escapeDetonation = new(botRef);
    MoveTo<ZoneEnter> moveToZone = new(botRef, new(botRef));

    TerminateEnemies terminateEnemies = new(botRef);
    CardiacEnemy cardiacEnemy = new(botRef);
    MoveTo<Enemy> moveToEnemy = new(botRef, new(botRef));
    SearchRoom searchRoom = new(botRef);

    MoveTo<Room> moveToRoom = new(botRef, new(botRef));

    InteractObstacle interactObstacle = new(botRef, DoorPermissionFlags.ScpOverride);
    MoveTo<Obstacle> moveToObstacle = new(botRef, new());

    WaitAtTeslaGate waitAtTeslaGate = new(botRef);
    MoveTo<TeslaGate> moveToTeslaGate = new(botRef, new());

    InteractEmergencyRelease interactEmergencyRelease = new(botRef);
    MoveTo<EmergencyRelease> moveToEmergencyRelease = new(botRef, new());

    TravelOnElevator travelOnElevator = new(botRef);
    MoveTo<Elevator> moveToElevator = new(botRef, new());

    CallElevator callElevator = new(botRef);
    MoveTo<ElevatorCall> moveToElevatorCall = new(botRef, new());

    public void ProcessGoals(NativeList<BeliefRef> beliefsToEnable)
    {
        if (!escapeDetonation.Enabling(beliefsToEnable))
        {
            terminateEnemies.Enabling(beliefsToEnable);
        }
    }

    public void ProcessImpactingAction(ActionRef action, NativeList<BeliefRef> beliefsToEnable)
    {
        switch (action.Enum)
        {
            case ActionEnum.Attacks | ActionEnum.Enemy:
                cardiacEnemy.Enabling(new(action.Idx), beliefsToEnable);
                
                break;
            case ActionEnum.MovesTo | ActionEnum.Enemy:
                moveToEnemy.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.Searches | ActionEnum.Room:
                searchRoom.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.MovesTo | ActionEnum.Room:
                moveToRoom.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.InteractsWith | ActionEnum.Obstacle:
                interactObstacle.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.MovesTo | ActionEnum.Obstacle:
                moveToObstacle.Enabling(action.Idx, beliefsToEnable);

                break;
            case ActionEnum.InteractsWith | ActionEnum.EmergencyRelease:
                interactEmergencyRelease.Enabling(action.Idx, beliefsToEnable);

                break;
            case ActionEnum.MovesTo | ActionEnum.EmergencyRelease:
                moveToEmergencyRelease.Enabling(action.Idx, beliefsToEnable);

                break;
            case ActionEnum.WaitsAt | ActionEnum.TeslaGate:
                waitAtTeslaGate.Enabling(action.Idx, beliefsToEnable);

                break;
            case ActionEnum.MovesTo | ActionEnum.TeslaGate:
                moveToTeslaGate.Enabling(action.Idx, beliefsToEnable);

                break;;
            case ActionEnum.TravelsOn | ActionEnum.Elevator:
                travelOnElevator.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.MovesTo | ActionEnum.Elevator:
                moveToElevator.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.Calls | ActionEnum.Elevator:
                callElevator.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.MovesTo | ActionEnum.ElevatorCall:
                moveToElevatorCall.Enabling(action.Idx, beliefsToEnable);
                
                break;
            case ActionEnum.MovesTo | ActionEnum.ZoneEnter:
                moveToZone.Enabling(action.Idx, beliefsToEnable);

                break;
        };
    }

    public void ProcessEnablingBelief(BeliefRef beliefRef, NativeList<ImpactingAction> impactingActions)
    {
        switch (beliefRef.Enum)
        {
            case BeliefEnum.WithinZoneEnter:
                moveToZone.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.TerminatedEnemy:
                cardiacEnemy.Impacting(new(beliefRef.Idx), impactingActions);

                break;
            case BeliefEnum.WithinEnemy: 
                moveToEnemy.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.SightedEnemies:
                searchRoom.Impacting(impactingActions);

                break;
            case BeliefEnum.WithinRoomExit: 
                moveToRoom.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.UnobstructingObstacle:
                if (travelOnElevator.TryGetElevationIdx(new ObstacleRef(beliefRef.Idx), out var elevationIdx))
                {
                    travelOnElevator.Impacting(elevationIdx, impactingActions);
                }
                else if (callElevator.TryGetElevationCallIdx(new ObstacleRef(beliefRef.Idx), out var elevationCallIdx))
                {
                    callElevator.Impacting(elevationCallIdx, impactingActions);
                }
                else if (waitAtTeslaGate.TryGetTeslaGateIdx(new ObstacleRef(beliefRef.Idx), out var teslaGateIdx))
                {
                    waitAtTeslaGate.Impacting(teslaGateIdx, impactingActions);
                }
                else
                {
                    interactObstacle.Impacting(new(beliefRef.Idx), impactingActions);
                    interactEmergencyRelease.Impacting(new(beliefRef.Idx), impactingActions);
                }

                break;
            case BeliefEnum.WithinObstacle: 
                moveToObstacle.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.WithinEmergencyRelease:
                moveToEmergencyRelease.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.WithinTeslaGate:
                moveToTeslaGate.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.WithinElevator: 
                moveToElevator.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.WithinElevatorCall: 
                moveToElevatorCall.Impacting(beliefRef.Idx, impactingActions);

                break;
        };
    }

    public struct Factory : IMind.IFactory<Scp049Mind>
    {
        public readonly Scp049Mind Create(BotRef botRef)
        {
            return new Scp049Mind(botRef);
        }
    }
}
