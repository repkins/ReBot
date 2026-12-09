# SCP: Secret Laboratory ReBot

Adds goal-oriented AI to dummies to game server running on Unity Engine. Rewrite of previous SCPSL bot plugin.

## Features

 - **Complete rewrite** into data-oriented design to enable better CPU utilization and flexibility.
 - **GOAP inspired decision making system** which enables performing actions **optimally** using action path-finding algorithm.
 - Supports _currently_ the following roles:
   - **SCP 049**
   - **SCP 106**
   - **SCP 939**
   - **SCP 096**
   - **SCP 173**
 - Support for **other roles** will be added later.
 - Supported SCP roles **terminates enemies** by attacking sensed enemies. **Finds enemies** by visiting different rooms.
 - **Opens doors**, **uses emergency door overrides**, **uses elevators** to try reach destinations.
 - **Uses Unity built-in navigation system** (requires mesh collider conversion to readable in shipped assets).

## Dependencies

 - [Harmony 2.3](https://github.com/pardeike/Harmony)
 - Unity AI Navigation

## Installation

 1. Download plugin archive from releases.
 2. Put contents of the archive to the relevant LabAPI plugins sub-directory (ex. `LabAPI/plugins/global`).

## License

MIT
