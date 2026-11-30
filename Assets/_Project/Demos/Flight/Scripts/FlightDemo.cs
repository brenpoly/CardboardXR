using System.Text;
using CardboardXR.Hands;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CardboardXR.Demos.Flight
{
    // A native Unity/VR version of the supplied realistic browser flight simulator. The head stays
    // inside the cockpit while the geographical world is transformed by the inverse aircraft pose,
    // so looking around never steers the aircraft. Automatic flight is the no-controller Cardboard
    // experience; a Bluetooth gamepad or the Editor keyboard can take over immediately.
    public sealed class FlightDemo : Demo
    {
        const float SimulationStep = 1f / 120f;
        const float ExtendedFarClip = 16000f;

        [SerializeField] Transform m_World;
        [SerializeField] Transform m_Cockpit;
        [SerializeField] Transform m_Propeller;
        [SerializeField] TMP_Text m_Hud;

        readonly FlightModel m_Model = new();
        readonly FlightAutopilot m_Autopilot = new();
        readonly StringBuilder m_Text = new(256);

        CoreServices m_Core;
        Vector3 m_CockpitOrigin;
        float m_Accumulator;
        float m_ThrottleCommand;
        float m_PreviousFarClip;
        float m_HudClock;
        float m_ResetClock;
        bool m_Active;
        AudioSource m_Engine;
        AudioClip m_EngineClip;

        public override void OnDemoEnter(CoreServices core)
        {
            m_Core = core;
            m_Active = true;
            m_CockpitOrigin = core.Head.position;
            m_Cockpit.position = m_CockpitOrigin;
            m_PreviousFarClip = core.Rig.FarClip;
            core.Rig.FarClip = ExtendedFarClip;
            core.Placer.ObjectPrefab = null;
            PinchRouter.Handler = null;
            ResetFlight();
            BuildEngineSound();
            Debug.Log("[Flight] Started native six-DoF flight model; automatic A-to-B flight engaged");
        }

        public override void OnDemoExit(CoreServices core)
        {
            m_Active = false;
            core.Rig.FarClip = m_PreviousFarClip;
            if (m_Engine != null)
                Destroy(m_Engine.gameObject);
            if (m_EngineClip != null)
                Destroy(m_EngineClip);
            Debug.Log("[Flight] Stopped");
        }

        void Update()
        {
            if (!m_Active)
                return;

            ReadInput(Time.unscaledDeltaTime);
            m_Accumulator = Mathf.Min(m_Accumulator + Time.unscaledDeltaTime, 0.2f);
            while (m_Accumulator >= SimulationStep)
            {
                if (m_Autopilot.Engaged)
                    m_Autopilot.StepPassenger(m_Model, SimulationStep);
                else
                    m_Model.Step(SimulationStep, WindAt(m_Model.Position, m_Model.Elapsed));
                m_Accumulator -= SimulationStep;
            }

            PlaceWorld();
            AnimateCockpit(Time.unscaledDeltaTime);
            m_HudClock -= Time.unscaledDeltaTime;
            if (m_HudClock <= 0f)
            {
                m_HudClock = 0.08f;
                UpdateHud();
            }

            if (m_Model.Crashed)
            {
                m_ResetClock += Time.unscaledDeltaTime;
                if (m_ResetClock > 5f)
                    ResetFlight();
            }
        }

        void ResetFlight()
        {
            // The headset experience starts in stable cruise, matching the source simulator's
            // "airborne 3,000 ft" option. Manual runway physics remains available in FlightModel,
            // while the automatic route begins immediately instead of making the user wait.
            m_Model.PlaceInAir(new Vector3(0f, 420f, -500f), 0f, 85f);
            m_ThrottleCommand = m_Model.Controls.Throttle;
            m_Accumulator = 0f;
            m_ResetClock = 0f;
            m_Autopilot.Engage(m_Model);
            PlaceWorld();
            UpdateHud();
        }

        void ReadInput(float dt)
        {
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            var reset = keyboard?.rKey.wasPressedThisFrame == true || gamepad?.selectButton.wasPressedThisFrame == true;
            if (reset)
            {
                ResetFlight();
                return;
            }

            var toggle = keyboard?.xKey.wasPressedThisFrame == true || gamepad?.startButton.wasPressedThisFrame == true;
            if (toggle)
            {
                if (m_Autopilot.Engaged)
                    m_Autopilot.Disengage(m_Model);
                else
                    m_Autopilot.Engage(m_Model);
            }

            var pitch = 0f;
            var roll = 0f;
            var yaw = 0f;
            var brake = 0f;
            var manual = false;

            if (gamepad != null)
            {
                var stick = gamepad.leftStick.ReadValue();
                pitch = -stick.y;
                roll = stick.x;
                yaw = gamepad.rightStick.x.ReadValue();
                m_ThrottleCommand += (gamepad.rightTrigger.ReadValue() - gamepad.leftTrigger.ReadValue()) * dt * 0.45f;
                brake = gamepad.buttonEast.isPressed ? 1f : 0f;
                manual = stick.sqrMagnitude > 0.02f || Mathf.Abs(yaw) > 0.15f ||
                         gamepad.rightTrigger.ReadValue() > 0.1f || gamepad.leftTrigger.ReadValue() > 0.1f;
                if (gamepad.dpad.down.wasPressedThisFrame)
                    m_Model.Controls.FlapTarget = Mathf.Clamp01(m_Model.Controls.FlapTarget + 1f / 3f);
                if (gamepad.dpad.up.wasPressedThisFrame)
                    m_Model.Controls.FlapTarget = Mathf.Clamp01(m_Model.Controls.FlapTarget - 1f / 3f);
            }

            if (keyboard != null)
            {
                pitch += keyboard.downArrowKey.isPressed ? 1f : keyboard.upArrowKey.isPressed ? -1f : 0f;
                roll += keyboard.rightArrowKey.isPressed ? 1f : keyboard.leftArrowKey.isPressed ? -1f : 0f;
                yaw += keyboard.dKey.isPressed ? 1f : keyboard.aKey.isPressed ? -1f : 0f;
                m_ThrottleCommand += (keyboard.wKey.isPressed ? 1f : keyboard.sKey.isPressed ? -1f : 0f) * dt * 0.35f;
                brake = Mathf.Max(brake, keyboard.spaceKey.isPressed ? 1f : 0f);
                manual |= Mathf.Abs(pitch) + Mathf.Abs(roll) + Mathf.Abs(yaw) > 0.05f ||
                          keyboard.wKey.isPressed || keyboard.sKey.isPressed;
                if (keyboard.fKey.wasPressedThisFrame)
                    m_Model.Controls.FlapTarget = Mathf.Clamp01(m_Model.Controls.FlapTarget + 1f / 3f);
                if (keyboard.vKey.wasPressedThisFrame)
                    m_Model.Controls.FlapTarget = Mathf.Clamp01(m_Model.Controls.FlapTarget - 1f / 3f);
            }

            if (manual && m_Autopilot.Engaged)
                m_Autopilot.Disengage(m_Model);
            if (!m_Autopilot.Engaged)
            {
                m_ThrottleCommand = Mathf.Clamp01(m_ThrottleCommand);
                m_Model.Controls.Pitch = Mathf.Clamp(pitch, -1f, 1f);
                m_Model.Controls.Roll = Mathf.Clamp(roll, -1f, 1f);
                m_Model.Controls.Yaw = Mathf.Clamp(yaw, -1f, 1f);
                m_Model.Controls.Throttle = m_ThrottleCommand;
                m_Model.Controls.Brake = brake;
                m_Model.Controls.Assist = true;
            }
            else
            {
                m_ThrottleCommand = m_Model.Controls.Throttle;
            }
        }

        void PlaceWorld()
        {
            var inverse = Quaternion.Inverse(m_Model.Rotation);
            m_World.SetPositionAndRotation(m_CockpitOrigin - inverse * m_Model.Position, inverse);
        }

        void AnimateCockpit(float dt)
        {
            if (m_Propeller != null)
                m_Propeller.Rotate(0f, 0f, (180f + m_Model.ActualThrottle * 1800f) * dt, Space.Self);
            if (m_Engine != null)
            {
                m_Engine.pitch = 0.55f + 1.15f * m_Model.ActualThrottle;
                m_Engine.volume = 0.08f + 0.24f * m_Model.ActualThrottle;
            }
        }

        void UpdateHud()
        {
            if (m_Hud == null)
                return;
            m_Text.Clear();
            if (m_Model.Crashed)
            {
                m_Text.AppendLine("     AIRCRAFT DAMAGED");
                m_Text.AppendLine(m_Model.CrashReason);
                m_Text.AppendLine("Resetting in 5 seconds...");
            }
            else
            {
                m_Text.Append(m_Autopilot.Status).AppendLine();
                m_Text.Append("IAS ").Append(m_Model.IndicatedAirspeedKnots.ToString("000")).Append(" KT    ALT ")
                    .Append((m_Model.Altitude * 3.28084f).ToString("0000")).AppendLine(" FT");
                m_Text.Append("HDG ").Append(NormalHeading().ToString("000")).Append("       VS ")
                    .Append((m_Model.VerticalSpeed * 196.85f).ToString("+0000;-0000;0000")).AppendLine(" FPM");
                m_Text.Append("THR ").Append((m_Model.ActualThrottle * 100f).ToString("00")).Append("%      FLAPS ")
                    .Append((m_Model.Flaps * 30f).ToString("00")).AppendLine(" DEG");
                if (m_Model.StallWarning)
                    m_Text.AppendLine("*** STALL WARNING ***");
                m_Text.AppendLine("START/X: AUTO   SELECT/R: RESET");
                m_Text.Append("PAD: left stick + triggers; B brakes");
            }
            m_Hud.text = m_Text.ToString();
            m_Hud.color = m_Model.StallWarning || m_Model.Crashed ? new Color(1f, 0.28f, 0.18f) : new Color(0.35f, 1f, 0.62f);
        }

        int NormalHeading()
        {
            var degrees = Mathf.RoundToInt(m_Model.HeadingRadians * Mathf.Rad2Deg) % 360;
            return degrees < 0 ? degrees + 360 : degrees;
        }

        static Vector3 WindAt(Vector3 position, float time)
        {
            var baseWind = Quaternion.Euler(0f, 350f, 0f) * Vector3.forward * 3f;
            var turbulence = new Vector3(Mathf.Sin(time * 0.73f + position.z * 0.001f),
                Mathf.Sin(time * 1.31f) * 0.25f,
                Mathf.Cos(time * 0.91f + position.x * 0.001f)) * 0.6f;
            return baseWind + turbulence;
        }

        void BuildEngineSound()
        {
            var source = new GameObject("Flight Engine Audio");
            source.transform.SetParent(m_Cockpit, false);
            m_Engine = source.AddComponent<AudioSource>();
            const int rate = 22050;
            var data = new float[rate];
            for (var i = 0; i < data.Length; i++)
            {
                var t = i / (float)rate;
                data[i] = (Mathf.Sin(t * 2f * Mathf.PI * 48f) * 0.55f +
                           Mathf.Sin(t * 2f * Mathf.PI * 96f) * 0.22f +
                           Mathf.Sin(t * 2f * Mathf.PI * 144f) * 0.10f) * 0.35f;
            }
            m_EngineClip = AudioClip.Create("Procedural Propeller", data.Length, 1, rate, false);
            m_EngineClip.SetData(data, 0);
            m_Engine.clip = m_EngineClip;
            m_Engine.loop = true;
            m_Engine.spatialBlend = 0.25f;
            m_Engine.Play();
        }
    }
}
