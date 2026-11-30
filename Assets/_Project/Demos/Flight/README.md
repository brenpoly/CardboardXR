# Flight Simulator

Native Unity/VR port of the user-provided `擬真飛行模擬器.html`.

The port keeps the original design's Cessna-like six-degree-of-freedom aerodynamics, propeller
thrust, fuel burn, stalls, sprung landing gear, wind, two airports, and automatic A-to-B flight.
It does not embed a web view or depend on Three.js.

## Controls

- No controller: starts in stable cruise, then automatically flies the route, approach, landing
  and braking. Manual runway physics remains part of the model.
- Bluetooth gamepad: left stick pitch/roll, right stick yaw, triggers throttle, B brakes,
  D-pad up/down flaps, Start toggles autopilot, Select resets.
- Unity Editor: arrows pitch/roll, A/D rudder, W/S throttle, Space brakes, F/V flaps,
  X toggles autopilot, R resets.

Basketball remains in source control for recovery, but is removed from the demo catalog and build.
