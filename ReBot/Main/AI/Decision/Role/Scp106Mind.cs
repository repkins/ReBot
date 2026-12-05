using Interactables.Interobjects.DoorUtils;
using ReBot.Main.AI.Decision.Abilities;
using ReBot.Main.AI.Decision.Abilities.CallElevator;
using ReBot.Main.AI.Decision.Abilities.Interact;
using ReBot.Main.AI.Decision.Abilities.MoveTo;
using ReBot.Main.AI.Decision.Abilities.Passthrough;
using ReBot.Main.AI.Decision.Abilities.Terminate;
using ReBot.Main.AI.Decision.Abilities.TravelOnElevator;
using ReBot.Main.AI.Decision.Target;
using ReBot.Main.AI.State.Spacial;
using Unity.Collections;

namespace ReBot.Main.AI.Decision.Role;

internal struct Scp106Mind(BotRef botRef) : IMind
{
    TerminateEnemies terminateEnemies = new(botRef);
    CaptureEnemy captureEnemy = new(botRef);
    MoveTo<Enemy> moveToEnemy = new(botRef, new(botRef));
    SearchRoom searchRoom = new(botRef);

    MoveTo<Room> moveToRoom = new(botRef, new(botRef));

    InteractObstacle interactObstacle = new(botRef, DoorPermissionFlags.ScpOverride);
    MoveTo<Obstacle> moveToObstacle = new(botRef, new());

    PassthroughObstacle passthroughObstacle = new(botRef);

    TravelOnElevator travelOnElevator = new(botRef);
    MoveTo<Elevator> moveToElevator = new(botRef, new());

    CallElevator callElevator = new(botRef);
    MoveTo<ElevatorCall> moveToElevatorCall = new(botRef, new());

    public void ProcessGoals(NativeList<BeliefRef> beliefsToEnable)
    {
        terminateEnemies.Enabling(beliefsToEnable);
    }

    public void ProcessImpactingAction(ActionRef action, NativeList<BeliefRef> beliefsToEnable)
    {
        switch (action.Enum)
        {
            case ActionEnum.Attacks | ActionEnum.Enemy:
                captureEnemy.Enabling(new(action.Idx), beliefsToEnable);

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
            case ActionEnum.PassesThrough | ActionEnum.Obstacle:
                passthroughObstacle.Enabling(action.Idx, beliefsToEnable);

                break;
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
        };
    }

    public void ProcessEnablingBelief(BeliefRef beliefRef, NativeList<ImpactingAction> impactingActions)
    {
        switch (beliefRef.Enum)
        {
            case BeliefEnum.TerminatedEnemy:
                captureEnemy.Impacting(new(beliefRef.Idx), impactingActions);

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
                else
                {
                    interactObstacle.Impacting(new(beliefRef.Idx), impactingActions);
                    passthroughObstacle.Impacting(new(beliefRef.Idx), impactingActions);
                }

                break;
            case BeliefEnum.WithinObstacle:
                moveToObstacle.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.WithinElevator:
                moveToElevator.Impacting(beliefRef.Idx, impactingActions);

                break;
            case BeliefEnum.WithinElevatorCall:
                moveToElevatorCall.Impacting(beliefRef.Idx, impactingActions);

                break;
        };
    }

    public struct Factory : IMind.IFactory<Scp106Mind>
    {
        public readonly Scp106Mind Create(BotRef botRef)
        {
            return new Scp106Mind(botRef);
        }
    }
}
