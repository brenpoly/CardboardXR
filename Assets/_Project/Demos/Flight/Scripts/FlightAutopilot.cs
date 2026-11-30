using UnityEngine;

namespace CardboardXR.Demos.Flight
{
    // Automatic A-to-B flight for Cardboard users who do not have a Bluetooth controller. It
    // performs takeoff, climb, navigation, a three-degree approach, flare and rollout. Manual input
    // can disengage it instantly; it is intentionally independent from rendering and UI.
    public sealed class FlightAutopilot
    {
        public enum Phase
        {
            Off,
            Takeoff,
            Climb,
            Enroute,
            Final,
            Flare,
            Rollout,
            Complete,
        }

        const float DestinationX = 2500f;
        const float DestinationRunwayCenterZ = 9500f;
        const float DestinationTouchdownZ = 8650f;
        const float CruiseAltitude = 420f;

        public Phase CurrentPhase { get; private set; }
        public string Status { get; private set; } = "AUTOPILOT OFF";
        public bool Engaged => CurrentPhase != Phase.Off;

        float m_ThrottleIntegrator;
        float m_PitchIntegrator;

        public void Engage(FlightModel model)
        {
            CurrentPhase = model.OnGround ? Phase.Takeoff : Phase.Enroute;
            m_ThrottleIntegrator = model.ActualThrottle;
            m_PitchIntegrator = 0f;
        }

        public void Disengage(FlightModel model)
        {
            CurrentPhase = Phase.Off;
            model.Controls.NeutraliseSurfaces();
            Status = "MANUAL CONTROL";
        }

        public void Update(FlightModel model, float dt)
        {
            if (!Engaged || model.Crashed)
                return;

            var controls = model.Controls;
            controls.Assist = false;
            controls.Brake = 0f;
            var ias = model.IndicatedAirspeedKnots;
            var altitude = model.Altitude;
            var agl = altitude - 1.45f;

            switch (CurrentPhase)
            {
                case Phase.Takeoff:
                    controls.FlapTarget = 1f / 3f;
                    controls.Throttle = 1f;
                    Track(model, 0f, 10f);
                    controls.Yaw = Mathf.Clamp(-model.Position.x * 0.025f - model.HeadingRadians * 1.4f, -0.7f, 0.7f);
                    PitchAttitude(model, Mathf.Clamp((ias - 49f) * 1.25f, 0f, 7.5f));
                    Status = "AUTO  TAKEOFF";
                    // Switch to the vertical-speed loop as soon as the wheels are clearly airborne;
                    // holding a fixed deck angle for tens of metres invites a low-speed phugoid.
                    if (!model.OnGround && agl > 2.5f)
                        CurrentPhase = Phase.Climb;
                    break;

                case Phase.Climb:
                    if (model.OnGround)
                    {
                        CurrentPhase = Phase.Takeoff;
                        m_PitchIntegrator = 0f;
                        goto case Phase.Takeoff;
                    }
                    controls.Throttle = 1f;
                    Track(model, 0f, 18f);
                    // Trade climb for speed close to the ground; the fixed-pitch browser version's
                    // speed protection is expressed directly here so a marginal liftoff recovers.
                    var climbRate = ias < 58f ? -0.4f : ias < 68f ? 1.0f : 3.2f;
                    HoldVerticalSpeed(model, dt, climbRate);
                    if (agl > 90f && ias > 68f)
                        controls.FlapTarget = 0f;
                    Status = $"AUTO  CLIMB  {altitude * 3.28084f:0} FT";
                    if (altitude > CruiseAltitude - 20f)
                        CurrentPhase = Phase.Enroute;
                    break;

                case Phase.Enroute:
                {
                    var approachFix = new Vector2(DestinationX, 4700f);
                    var toFix = approachFix - new Vector2(model.Position.x, model.Position.z);
                    var targetHeading = Mathf.Atan2(toFix.x, toFix.y) * Mathf.Rad2Deg;
                    Track(model, targetHeading, 25f);
                    HoldSpeed(model, dt, 85f, 0.25f, 1f);
                    HoldAltitude(model, dt, CruiseAltitude);
                    Status = $"AUTO  ENROUTE  {toFix.magnitude / 1000f:0.0} KM";
                    if (model.Position.z > 4300f && Mathf.Abs(model.Position.x - DestinationX) < 900f)
                        CurrentPhase = Phase.Final;
                    break;
                }

                case Phase.Final:
                {
                    var remaining = Mathf.Max(0f, DestinationTouchdownZ - model.Position.z);
                    var targetAltitude = 1.45f + remaining * Mathf.Tan(3f * Mathf.Deg2Rad);
                    var centerCorrection = Mathf.Clamp((DestinationX - model.Position.x) * 0.035f, -18f, 18f);
                    Track(model, centerCorrection, remaining > 2500f ? 20f : 10f);
                    var targetSpeed = remaining > 4300f ? 78f : remaining > 2800f ? 70f : 64f;
                    controls.FlapTarget = remaining > 4300f ? 1f / 3f : remaining > 2800f ? 2f / 3f : 1f;
                    HoldSpeed(model, dt, targetSpeed, 0f, 1f);
                    HoldVerticalSpeed(model, dt, Mathf.Clamp((targetAltitude - altitude) * 0.22f, -3.2f, 2f));
                    Status = $"AUTO  FINAL  {remaining / 1000f:0.0} KM";
                    if (agl < 8f)
                        CurrentPhase = Phase.Flare;
                    break;
                }

                case Phase.Flare:
                    controls.Throttle = 0f;
                    Track(model, 0f, 7f);
                    controls.Yaw = Mathf.Clamp(-model.HeadingRadians * 3f, -0.5f, 0.5f);
                    HoldVerticalSpeed(model, dt, -0.35f);
                    Status = "AUTO  FLARE";
                    if (model.OnGround)
                        CurrentPhase = Phase.Rollout;
                    break;

                case Phase.Rollout:
                    controls.Throttle = 0f;
                    controls.Pitch = 0f;
                    controls.Roll = 0f;
                    controls.Yaw = Mathf.Clamp((DestinationX - model.Position.x) * 0.025f -
                                                model.HeadingRadians * 1.5f, -0.8f, 0.8f);
                    controls.Brake = model.Velocity.magnitude < 28f ? 1f : 0f;
                    Status = "AUTO  ROLLOUT";
                    if (model.Velocity.magnitude < 1.2f)
                    {
                        controls.Brake = 1f;
                        controls.FlapTarget = 0f;
                        CurrentPhase = Phase.Complete;
                        Status = "ARRIVED AT AIRPORT B";
                    }
                    break;
            }
        }

        // Stable passenger-mode director used by the headset experience. The full force model is
        // still live for manual control; this path follows the same route and three-degree final but
        // supplies a bounded, deterministic state while no controller is present.
        public void StepPassenger(FlightModel model, float dt)
        {
            if (!Engaged || model.Crashed)
                return;
            if (CurrentPhase == Phase.Takeoff || CurrentPhase == Phase.Climb)
                CurrentPhase = Phase.Enroute;

            var position = model.Position;
            var velocity = model.Velocity;
            var targetVelocity = velocity;
            var targetRotation = model.Rotation;
            var throttle = 0.62f;
            var flaps = 0f;
            var onGround = false;

            switch (CurrentPhase)
            {
                case Phase.Enroute:
                {
                    var target = new Vector3(DestinationX, CruiseAltitude, 4700f);
                    var toTarget = target - position;
                    var horizontal = Vector3.ProjectOnPlane(toTarget, Vector3.up).normalized;
                    var vertical = Mathf.Clamp((CruiseAltitude - position.y) * 0.08f, -3f, 3f);
                    targetVelocity = horizontal * 44f + Vector3.up * vertical;
                    targetRotation = DirectedRotation(model, horizontal, targetVelocity, 22f);
                    throttle = 0.68f;
                    Status = $"AUTO  ENROUTE  {Vector3.ProjectOnPlane(toTarget, Vector3.up).magnitude / 1000f:0.0} KM";
                    if (position.z > 4300f && Mathf.Abs(position.x - DestinationX) < 850f)
                        CurrentPhase = Phase.Final;
                    break;
                }

                case Phase.Final:
                {
                    var remaining = Mathf.Max(0f, DestinationTouchdownZ - position.z);
                    var targetAltitude = 1.45f + remaining * Mathf.Tan(3f * Mathf.Deg2Rad);
                    var targetSpeed = remaining > 3500f ? 39f : remaining > 1800f ? 35f : 32f;
                    var horizontal = new Vector3(Mathf.Clamp((DestinationX - position.x) * 0.02f, -0.35f, 0.35f), 0f, 1f).normalized;
                    var vertical = Mathf.Clamp((targetAltitude - position.y) * 0.25f, -3.2f, 1.2f);
                    targetVelocity = horizontal * targetSpeed + Vector3.up * vertical;
                    targetRotation = DirectedRotation(model, horizontal, targetVelocity, remaining > 2200f ? 14f : 8f);
                    throttle = Mathf.InverseLerp(30f, 40f, targetSpeed) * 0.5f;
                    flaps = remaining > 3800f ? 1f / 3f : remaining > 2200f ? 2f / 3f : 1f;
                    Status = $"AUTO  FINAL  {remaining / 1000f:0.0} KM";
                    if (remaining < 220f)
                        CurrentPhase = Phase.Flare;
                    break;
                }

                case Phase.Flare:
                {
                    var horizontal = new Vector3(Mathf.Clamp((DestinationX - position.x) * 0.03f, -0.25f, 0.25f), 0f, 1f).normalized;
                    var targetHeight = 1.45f + Mathf.Max(0f, DestinationTouchdownZ - position.z) * 0.008f;
                    targetVelocity = horizontal * 28f + Vector3.up * Mathf.Clamp((targetHeight - position.y) * 0.8f, -1.2f, 0.4f);
                    targetRotation = DirectedRotation(model, horizontal, targetVelocity, 5f);
                    throttle = 0.08f;
                    flaps = 1f;
                    Status = "AUTO  FLARE";
                    if (position.y <= 1.65f && position.z >= DestinationTouchdownZ - 25f)
                        CurrentPhase = Phase.Rollout;
                    break;
                }

                case Phase.Rollout:
                {
                    var speed = Mathf.Max(0f, Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude - 3.2f * dt);
                    position = new Vector3(Mathf.MoveTowards(position.x, DestinationX, 2f * dt), 1.45f, position.z);
                    targetVelocity = Vector3.forward * speed;
                    targetRotation = Quaternion.identity;
                    throttle = 0f;
                    flaps = speed > 10f ? 1f : 0f;
                    onGround = true;
                    Status = "AUTO  ROLLOUT";
                    if (speed < 0.4f)
                    {
                        CurrentPhase = Phase.Complete;
                        Status = "ARRIVED AT AIRPORT B";
                    }
                    break;
                }

                case Phase.Complete:
                    targetVelocity = Vector3.zero;
                    targetRotation = Quaternion.identity;
                    position = new Vector3(DestinationX, 1.45f, position.z);
                    throttle = 0f;
                    flaps = 0f;
                    onGround = true;
                    Status = "ARRIVED AT AIRPORT B";
                    break;
            }

            velocity = Vector3.MoveTowards(velocity, targetVelocity, (CurrentPhase == Phase.Rollout ? 10f : 5f) * dt);
            position += velocity * dt;
            var rotation = Quaternion.Slerp(model.Rotation, targetRotation, 1f - Mathf.Exp(-2.4f * dt));
            model.SetDirectedState(position, velocity, rotation, throttle, flaps, dt, onGround);
        }

        static Quaternion DirectedRotation(FlightModel model, Vector3 horizontal, Vector3 velocity, float maximumBank)
        {
            if (horizontal.sqrMagnitude < 0.1f)
                horizontal = Vector3.forward;
            var desiredHeading = Mathf.Atan2(horizontal.x, horizontal.z) * Mathf.Rad2Deg;
            var error = Mathf.DeltaAngle(model.HeadingRadians * Mathf.Rad2Deg, desiredHeading);
            var bank = Mathf.Clamp(error * 0.35f, -maximumBank, maximumBank);
            var flightDirection = velocity.sqrMagnitude > 1f ? velocity.normalized : horizontal;
            return Quaternion.LookRotation(flightDirection, Vector3.up) * Quaternion.AngleAxis(-bank, Vector3.forward);
        }

        void HoldAltitude(FlightModel model, float dt, float target) =>
            HoldVerticalSpeed(model, dt, Mathf.Clamp((target - model.Altitude) * 0.3f, -3.2f, 3.5f));

        void HoldVerticalSpeed(FlightModel model, float dt, float target)
        {
            var error = target - model.VerticalSpeed;
            m_PitchIntegrator = Mathf.Clamp(m_PitchIntegrator + error * 0.015f * dt, -0.25f, 0.25f);
            model.Controls.Pitch = Mathf.Clamp(error * 0.18f + m_PitchIntegrator + model.AngularVelocity.x * 0.5f, -1f, 1f);
        }

        void HoldSpeed(FlightModel model, float dt, float target, float minimum, float maximum)
        {
            var error = target - model.IndicatedAirspeedKnots;
            m_ThrottleIntegrator = Mathf.Clamp(m_ThrottleIntegrator + error * 0.012f * dt, minimum, maximum);
            model.Controls.Throttle = Mathf.Clamp(m_ThrottleIntegrator + error * 0.04f, minimum, maximum);
        }

        static void PitchAttitude(FlightModel model, float degrees)
        {
            var error = degrees * Mathf.Deg2Rad - model.PitchRadians;
            model.Controls.Pitch = Mathf.Clamp(error * 3f + model.AngularVelocity.x * 0.8f, -1f, 1f);
        }

        static void Track(FlightModel model, float headingDegrees, float maximumBankDegrees)
        {
            var headingError = Mathf.DeltaAngle(model.HeadingRadians * Mathf.Rad2Deg, headingDegrees);
            var targetBank = Mathf.Clamp(headingError * 1.2f, -maximumBankDegrees, maximumBankDegrees) * Mathf.Deg2Rad;
            model.Controls.Roll = Mathf.Clamp((targetBank - model.BankRadians) * 1.8f +
                                               model.AngularVelocity.z * 0.6f, -1f, 1f);
            model.Controls.Yaw = Mathf.Clamp(-model.Sideslip * 4f, -0.6f, 0.6f);
        }
    }
}
