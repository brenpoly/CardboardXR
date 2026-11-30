using System;
using UnityEngine;

namespace CardboardXR.Demos.Flight
{
    // The browser simulator supplied with this project used a Cessna-172-like six degree of
    // freedom model. This is its Unity port: SI units, body axes right/up/forward, aerodynamic
    // forces, propeller thrust, control moments, stall break, fuel, and three sprung wheels.
    // Rendering and input deliberately live elsewhere so the fixed-step model is testable.
    [Serializable]
    public sealed class FlightModel
    {
        public const float Gravity = 9.80665f;
        public const float SeaLevelDensity = 1.225f;
        public const float KnotsPerMetreSecond = 1.943844f;

        const float WingArea = 16.2f;
        const float WingSpan = 11f;
        const float Chord = 1.5f;
        const float EmptyMass = 1000f;
        const float FuelDensity = 0.72f;
        const float PitchInertia = 1825f;
        const float YawInertia = 2666f;
        const float RollInertia = 1285f;
        // Slightly stronger than a stock 172 so the simplified tyre/runway model still produces a
        // realistic few-hundred-metre takeoff roll instead of making a headset user wait a minute.
        const float MaximumPower = 150000f;
        const float StaticThrust = 3200f;

        static readonly Gear[] k_Gear =
        {
            new(new Vector3(0f, -1.45f, 1.55f), 38000f, 4200f, true, false),
            new(new Vector3(-1.25f, -1.45f, -0.25f), 70000f, 8000f, false, true),
            new(new Vector3(1.25f, -1.45f, -0.25f), 70000f, 8000f, false, true),
        };

        public sealed class ControlState
        {
            // Pitch is nose-up, roll is right-wing-down, yaw is nose-right.
            public float Pitch;
            public float Roll;
            public float Yaw;
            public float Throttle;
            public float Brake;
            public float FlapTarget;
            public float Trim;
            public bool Assist = true;

            public void NeutraliseSurfaces()
            {
                Pitch = 0f;
                Roll = 0f;
                Yaw = 0f;
                Brake = 0f;
            }
        }

        readonly struct Gear
        {
            public readonly Vector3 Position;
            public readonly float Spring;
            public readonly float Damper;
            public readonly bool Steer;
            public readonly bool Brake;

            public Gear(Vector3 position, float spring, float damper, bool steer, bool brake)
            {
                Position = position;
                Spring = spring;
                Damper = damper;
                Steer = steer;
                Brake = brake;
            }
        }

        public readonly ControlState Controls = new();

        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Quaternion Rotation { get; private set; } = Quaternion.identity;
        // Local Unity axes: +x pitches down, +y yaws right, +z rolls left.
        public Vector3 AngularVelocity { get; private set; }
        public float FuelLitres { get; private set; } = 120f;
        public float ActualThrottle { get; private set; }
        public float Flaps { get; private set; }
        public float Airspeed { get; private set; }
        public float IndicatedAirspeedKnots { get; private set; }
        public float AngleOfAttack { get; private set; }
        public float Sideslip { get; private set; }
        public float BankRadians { get; private set; }
        public float PitchRadians { get; private set; }
        public float HeadingRadians { get; private set; }
        public float Density { get; private set; } = SeaLevelDensity;
        public float StallAmount { get; private set; }
        public bool StallWarning { get; private set; }
        public bool OnGround { get; private set; } = true;
        public bool Crashed { get; private set; }
        public string CrashReason { get; private set; }
        public float Elapsed { get; private set; }
        public float VerticalSpeed => Velocity.y;
        public float Altitude => Position.y;
        public float Mass => EmptyMass + FuelDensity * FuelLitres;

        int m_StallDirection = 1;
        bool m_WasOnGround = true;
        float m_AirborneSeconds;
        float m_MaxAirborneHeight;
        float m_LastVerticalSpeed;

        public void PlaceOnRunway(Vector3 position, float headingDegrees = 0f)
        {
            Position = position;
            Velocity = Vector3.zero;
            Rotation = Quaternion.Euler(0f, headingDegrees, 0f);
            AngularVelocity = Vector3.zero;
            FuelLitres = 120f;
            ActualThrottle = 0f;
            Flaps = 0f;
            Controls.NeutraliseSurfaces();
            Controls.Throttle = 0f;
            Controls.FlapTarget = 0f;
            Controls.Trim = 0.1f;
            Controls.Brake = 1f;
            OnGround = m_WasOnGround = true;
            Crashed = false;
            CrashReason = null;
            Elapsed = m_AirborneSeconds = m_MaxAirborneHeight = 0f;
            UpdateAttitude();
        }

        public void PlaceInAir(Vector3 position, float headingDegrees, float knots)
        {
            Position = position;
            Rotation = Quaternion.Euler(0f, headingDegrees, 0f);
            Velocity = Rotation * Vector3.forward * (knots / KnotsPerMetreSecond);
            AngularVelocity = Vector3.zero;
            FuelLitres = 120f;
            ActualThrottle = Controls.Throttle = 0.62f;
            Flaps = Controls.FlapTarget = 0f;
            Controls.Trim = 0.05f;
            Controls.Brake = 0f;
            OnGround = m_WasOnGround = false;
            Crashed = false;
            CrashReason = null;
            Elapsed = 0f;
            m_AirborneSeconds = 10f;
            m_MaxAirborneHeight = position.y;
            UpdateAttitude();
        }

        public void Step(float dt, Vector3 wind, Func<float, float, float> groundHeight = null)
        {
            if (Crashed || dt <= 0f)
                return;

            dt = Mathf.Min(dt, 1f / 30f);
            Elapsed += dt;
            groundHeight ??= (_, _) => 0f;
            Flaps = Mathf.MoveTowards(Flaps, Controls.FlapTarget, 0.12f * dt);
            ActualThrottle = Mathf.MoveTowards(ActualThrottle, Controls.Throttle, 3f * dt);

            var engineOn = FuelLitres > 0f;
            var power = engineOn ? 0.07f + 0.93f * ActualThrottle : 0f;
            if (engineOn)
                FuelLitres = Mathf.Max(0f, FuelLitres - (6f + 38f * power) / 3600f * dt);

            Density = SeaLevelDensity * Mathf.Pow(Mathf.Max(0.2f, 1f - 2.2558e-5f * Position.y), 4.2559f);
            var inverse = Quaternion.Inverse(Rotation);
            var airBody = inverse * (Velocity - wind);
            Airspeed = airBody.magnitude;
            var dynamicPressure = 0.5f * Density * Airspeed * Airspeed;
            AngleOfAttack = Airspeed > 1f ? Mathf.Atan2(-airBody.y, airBody.z) : 0f;
            Sideslip = Airspeed > 1f ? Mathf.Asin(Mathf.Clamp(airBody.x / Airspeed, -1f, 1f)) : 0f;
            IndicatedAirspeedKnots = Airspeed * Mathf.Sqrt(Density / SeaLevelDensity) * KnotsPerMetreSecond;

            var over = Mathf.Max(AngleOfAttack - 0.28f, -0.24f - AngleOfAttack, 0f);
            StallAmount = SmoothStep(0f, 0.12f, over);
            StallWarning = !OnGround && Airspeed > 8f &&
                           (AngleOfAttack > 0.23f || AngleOfAttack < -0.19f);
            if (StallAmount > 0.05f && m_StallDirection == 0)
                m_StallDirection = UnityEngine.Random.value < 0.5f ? -1 : 1;
            if (StallAmount < 0.02f)
                m_StallDirection = 0;

            var forceBody = Vector3.zero;
            if (Airspeed > 1f)
            {
                // Slotted-flap lift is kept explicit: at the takeoff setting this lowers rotation
                // speed without requiring a stall-prone deck angle from the automatic pilot.
                var clLinear = 0.31f + 0.90f * Flaps + 4.6f * Mathf.Clamp(AngleOfAttack, -0.24f, 0.28f);
                var liftCoefficient = Mathf.Lerp(clLinear, Mathf.Sin(2f * AngleOfAttack), StallAmount);
                var dragCoefficient = 0.038f + 0.04f * Flaps + 0.055f * liftCoefficient * liftCoefficient +
                                      1.1f * Mathf.Sin(AngleOfAttack) * Mathf.Sin(AngleOfAttack) * StallAmount +
                                      0.6f * Mathf.Sin(Sideslip) * Mathf.Sin(Sideslip);
                var drag = -airBody.normalized * (dynamicPressure * WingArea * dragCoefficient);
                var liftDirection = Vector3.ProjectOnPlane(Vector3.up, airBody.normalized).normalized;
                if (liftDirection.sqrMagnitude < 0.5f)
                    liftDirection = Vector3.up;
                forceBody += drag + liftDirection * (dynamicPressure * WingArea * liftCoefficient);
                forceBody.x += dynamicPressure * WingArea * -0.31f * Sideslip;
            }

            var lapse = Mathf.Clamp(1.12f * Density / SeaLevelDensity - 0.12f, 0.3f, 1f);
            var thrust = engineOn
                ? Mathf.Min(StaticThrust * power * lapse, 0.82f * MaximumPower * power * lapse / Mathf.Max(Airspeed, 8f))
                : -60f;
            forceBody.z += thrust;

            UpdateAttitude();
            var pitchRate = -AngularVelocity.x;
            var yawRate = AngularVelocity.y;
            var rollRate = -AngularVelocity.z;
            var controlSpeed = Mathf.Sqrt(Airspeed * Airspeed + 144f * power * power);
            var controlPressure = 0.5f * Density * controlSpeed * controlSpeed;
            var speed = Mathf.Max(Airspeed, 12f);
            var pitchInput = Mathf.Clamp(Controls.Pitch, -1f, 1f);
            var rollInput = Mathf.Clamp(Controls.Roll, -1f, 1f);
            var yawInput = Mathf.Clamp(Controls.Yaw, -1f, 1f);

            if (Controls.Assist && !OnGround && Airspeed > 15f)
            {
                yawInput += Mathf.Clamp(3f * Sideslip, -0.5f, 0.5f);
                if (Mathf.Abs(rollInput) < 0.05f && Mathf.Abs(BankRadians) < 0.61f)
                    rollInput += Mathf.Clamp(-1.4f * BankRadians - 0.5f * rollRate, -0.7f, 0.7f);
            }

            var trimAlpha = 0.08f + 0.10f * Controls.Trim - 0.095f * Flaps;
            var cm = -1.05f * (AngleOfAttack - trimAlpha) - 12f * (pitchRate * Chord / (2f * speed)) -
                     0.15f * StallAmount;
            var pitchMoment = dynamicPressure * WingArea * Chord * cm +
                              controlPressure * WingArea * Chord * 0.28f * pitchInput * (1f - 0.3f * StallAmount);
            var cn = -0.075f * Sideslip - 0.20f * (yawRate * WingSpan / (2f * speed)) - 0.012f * rollInput;
            var yawMoment = dynamicPressure * WingArea * WingSpan * cn +
                            controlPressure * WingArea * WingSpan * 0.03f * yawInput -
                            700f * power * Mathf.Clamp01(1f - Airspeed / 45f);
            var cl = 0.09f * Sideslip - 0.47f * (rollRate * WingSpan / (2f * speed)) +
                     0.10f * (yawRate * WingSpan / (2f * speed));
            var rollMoment = dynamicPressure * WingArea * WingSpan * cl +
                             controlPressure * WingArea * WingSpan * 0.05f * rollInput * (1f - 0.8f * StallAmount);
            if (!OnGround && StallAmount > 0f)
                rollMoment += StallAmount * m_StallDirection * 0.05f * dynamicPressure * WingArea * WingSpan;

            // Convert pilot-positive moments to Unity local rotation axes.
            var torqueBody = new Vector3(-pitchMoment, yawMoment, -rollMoment);
            var forceWorld = Rotation * forceBody + Vector3.down * (Mass * Gravity);
            var torqueFromGear = Vector3.zero;
            var anyWheel = false;

            foreach (var gear in k_Gear)
            {
                var leverWorld = Rotation * gear.Position;
                var point = Position + leverWorld;
                var penetration = groundHeight(point.x, point.z) - point.y;
                if (penetration <= 0f)
                    continue;
                var angularWorld = Rotation * AngularVelocity;
                var pointVelocity = Velocity + Vector3.Cross(angularWorld, leverWorld);
                var normal = Mathf.Clamp(gear.Spring * Mathf.Min(penetration, 0.35f) - gear.Damper * pointVelocity.y,
                    0f, 7f * Mass * Gravity);
                if (normal <= 0f)
                    continue;
                anyWheel = true;
                var forward = Vector3.ProjectOnPlane(Rotation * Vector3.forward, Vector3.up).normalized;
                var right = Vector3.Cross(Vector3.up, forward);
                if (gear.Steer)
                {
                    var steer = Quaternion.AngleAxis(25f * yawInput, Vector3.up);
                    forward = steer * forward;
                    right = Vector3.Cross(Vector3.up, forward);
                }
                var longitudinal = Vector3.Dot(pointVelocity, forward);
                var lateral = Vector3.Dot(pointVelocity, right);
                var braking = gear.Brake ? Controls.Brake * 0.6f : 0f;
                var gearForce = Vector3.up * normal - forward * normal * (0.025f + braking) * (float)Math.Tanh(longitudinal / 0.25f) -
                                right * normal * 0.9f * (float)Math.Tanh(lateral / 0.35f);
                forceWorld += gearForce;
                torqueFromGear += inverse * Vector3.Cross(leverWorld, gearForce);
            }

            OnGround = anyWheel;
            if (anyWheel)
            {
                if (!m_WasOnGround && m_AirborneSeconds > 1f && m_MaxAirborneHeight > 15f &&
                    -m_LastVerticalSpeed > 5.5f)
                    Crash($"Landing gear failure ({-m_LastVerticalSpeed * 196.85f:0} fpm)");
                m_AirborneSeconds = 0f;
                m_MaxAirborneHeight = 0f;
            }
            else
            {
                m_AirborneSeconds += dt;
                m_MaxAirborneHeight = Mathf.Max(m_MaxAirborneHeight,
                    Position.y - groundHeight(Position.x, Position.z));
            }
            m_WasOnGround = anyWheel;

            m_LastVerticalSpeed = Velocity.y;
            Velocity += forceWorld / Mass * dt;
            Position += Velocity * dt;
            torqueBody += torqueFromGear;
            AngularVelocity += new Vector3(torqueBody.x / PitchInertia, torqueBody.y / YawInertia,
                torqueBody.z / RollInertia) * dt;
            AngularVelocity = Vector3.ClampMagnitude(AngularVelocity, 4f);
            var angularStep = AngularVelocity * dt;
            var angle = angularStep.magnitude;
            if (angle > 1e-7f)
                Rotation = (Rotation * Quaternion.AngleAxis(angle * Mathf.Rad2Deg, angularStep / angle)).normalized;

            // The three point springs model normal ground motion, while this broad belly stop keeps
            // accumulated numerical error from letting the whole aircraft tunnel through a flat
            // runway during a long takeoff roll. It releases naturally as soon as lift raises the CG.
            var minimumCgHeight = groundHeight(Position.x, Position.z) + 1.34f;
            if (Position.y < minimumCgHeight)
            {
                Position = new Vector3(Position.x, minimumCgHeight, Position.z);
                if (Velocity.y < 0f)
                    Velocity = new Vector3(Velocity.x, 0f, Velocity.z);
                AngularVelocity = new Vector3(AngularVelocity.x * 0.94f, AngularVelocity.y,
                    AngularVelocity.z * 0.94f);
                OnGround = true;
                m_WasOnGround = true;
                m_AirborneSeconds = 0f;
                m_MaxAirborneHeight = 0f;
            }

            // Before rotation speed the landing gear keeps a light aircraft essentially level.
            // Solving that rigid constraint through three soft springs alone is unnecessarily
            // fragile at a 120 Hz portable-game timestep, so hold pitch/roll while taxiing and
            // release the constraint just before the autopilot starts its takeoff rotation.
            if (OnGround)
            {
                var forward = Rotation * Vector3.forward;
                var heading = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
                var pitch = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f)) * Mathf.Rad2Deg;
                pitch = IndicatedAirspeedKnots < 52f ? 0f : Mathf.Clamp(pitch, -3f, 10f);
                Rotation = Quaternion.Euler(-pitch, heading, 0f);
                AngularVelocity = new Vector3(IndicatedAirspeedKnots < 52f ? 0f : AngularVelocity.x,
                    AngularVelocity.y, 0f);
            }

            UpdateAttitude();
            if (Position.y < groundHeight(Position.x, Position.z) - 0.6f)
                Crash("Fuselage struck the ground");
            if (Airspeed > 105f)
                Crash("Severe overspeed");
        }

        public void Crash(string reason)
        {
            Crashed = true;
            CrashReason = reason;
            Controls.Throttle = 0f;
        }

        // The no-controller VR route uses a deterministic flight director so it cannot depart into
        // an unrecoverable phugoid while the viewer is inside a headset. Disengaging the autopilot
        // hands this exact position, velocity and attitude back to the full aerodynamic integrator.
        public void SetDirectedState(Vector3 position, Vector3 velocity, Quaternion rotation,
            float throttle, float flaps, float dt, bool onGround = false)
        {
            Position = position;
            Velocity = velocity;
            Rotation = rotation.normalized;
            AngularVelocity = Vector3.zero;
            Controls.Throttle = Mathf.Clamp01(throttle);
            Controls.FlapTarget = Mathf.Clamp01(flaps);
            ActualThrottle = Mathf.MoveTowards(ActualThrottle, Controls.Throttle, 2f * dt);
            Flaps = Mathf.MoveTowards(Flaps, Controls.FlapTarget, 0.12f * dt);
            FuelLitres = Mathf.Max(0f, FuelLitres - (6f + 38f * ActualThrottle) / 3600f * dt);
            Density = SeaLevelDensity * Mathf.Pow(Mathf.Max(0.2f, 1f - 2.2558e-5f * Position.y), 4.2559f);
            Airspeed = Velocity.magnitude;
            IndicatedAirspeedKnots = Airspeed * Mathf.Sqrt(Density / SeaLevelDensity) * KnotsPerMetreSecond;
            var bodyVelocity = Quaternion.Inverse(Rotation) * Velocity;
            AngleOfAttack = Airspeed > 1f ? Mathf.Atan2(-bodyVelocity.y, bodyVelocity.z) : 0f;
            Sideslip = Airspeed > 1f ? Mathf.Asin(Mathf.Clamp(bodyVelocity.x / Airspeed, -1f, 1f)) : 0f;
            StallAmount = 0f;
            StallWarning = false;
            OnGround = m_WasOnGround = onGround;
            Crashed = false;
            CrashReason = null;
            Elapsed += dt;
            UpdateAttitude();
        }

        void UpdateAttitude()
        {
            var forward = Rotation * Vector3.forward;
            HeadingRadians = Mathf.Atan2(forward.x, forward.z);
            PitchRadians = Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f));
            var right = Rotation * Vector3.right;
            var up = Rotation * Vector3.up;
            BankRadians = Mathf.Atan2(-right.y, up.y);
        }

        static float SmoothStep(float from, float to, float value)
        {
            var t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }
    }
}
