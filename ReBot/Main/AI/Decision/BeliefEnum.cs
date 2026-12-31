namespace ReBot.Main.AI.Decision;

internal enum BeliefEnum : byte
{
    TerminatedEnemy,
    WithinEnemy,
    SightedEnemies,

    UnobstructingObstacle,

    WithinRoomExit,
    WithinZoneEnter,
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