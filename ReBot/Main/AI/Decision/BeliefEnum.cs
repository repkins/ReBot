namespace ReBot.Main.AI.Decision;

internal enum BeliefEnum : byte
{
    TerminatedEnemy,
    WithinEnemy,
    SightedEnemies,

    UnobstructingObstacle,

    WithinRoomExit,
    WithinObstacle,
    WithinEmergencyRelease,
    WithinElevator,
    WithinElevatorCall,
    WithinTeslaGate,

    Calmed,
    Enraged,

    Revealed,
    Disguised,
}