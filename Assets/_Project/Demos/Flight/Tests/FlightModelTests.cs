using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Flight.Tests
{
    public class FlightModelTests
    {
        [Test]
        public void AirborneSimulationRemainsFiniteAndBurnsFuel()
        {
            var model = new FlightModel();
            model.PlaceInAir(new Vector3(0f, 900f, 0f), 0f, 85f);
            var fuel = model.FuelLitres;
            for (var i = 0; i < 1200; i++)
                model.Step(1f / 120f, Vector3.zero);

            Assert.IsFalse(float.IsNaN(model.Position.x));
            Assert.IsFalse(float.IsNaN(model.Rotation.w));
            Assert.Greater(model.Airspeed, 1f);
            Assert.Less(model.FuelLitres, fuel);
        }

        [Test]
        public void AutomaticFlightStartsWithTakeoffPower()
        {
            var model = new FlightModel();
            model.PlaceOnRunway(new Vector3(0f, 1.46f, -900f));
            var autopilot = new FlightAutopilot();
            autopilot.Engage(model);
            autopilot.Update(model, 1f / 60f);

            Assert.AreEqual(FlightAutopilot.Phase.Takeoff, autopilot.CurrentPhase);
            Assert.AreEqual(1f, model.Controls.Throttle, 0.001f);
            Assert.AreEqual(1f / 3f, model.Controls.FlapTarget, 0.001f);
        }

        [Test]
        public void ManualDisengageNeutralisesControlSurfaces()
        {
            var model = new FlightModel();
            model.PlaceInAir(new Vector3(0f, 500f, 0f), 0f, 80f);
            var autopilot = new FlightAutopilot();
            autopilot.Engage(model);
            autopilot.Update(model, 1f / 60f);
            autopilot.Disengage(model);

            Assert.IsFalse(autopilot.Engaged);
            Assert.AreEqual(0f, model.Controls.Pitch);
            Assert.AreEqual(0f, model.Controls.Roll);
            Assert.AreEqual(0f, model.Controls.Yaw);
        }

        [Test]
        public void AutomaticAirborneFlightStaysControlled()
        {
            var model = new FlightModel();
            model.PlaceInAir(new Vector3(0f, 420f, -500f), 0f, 85f);
            var autopilot = new FlightAutopilot();
            autopilot.Engage(model);
            var initialZ = model.Position.z;

            for (var i = 0; i < 120 * 90 && !model.Crashed; i++)
                autopilot.StepPassenger(model, 1f / 120f);

            Assert.IsFalse(model.Crashed,
                $"{model.CrashReason}; t={model.Elapsed:0.00}, p={model.Position}, v={model.Velocity}, ias={model.IndicatedAirspeedKnots:0.0}, phase={autopilot.CurrentPhase}");
            Assert.Greater(model.Altitude, 100f,
                $"p={model.Position}, v={model.Velocity}, ias={model.IndicatedAirspeedKnots:0.0}, pitch={model.PitchRadians * Mathf.Rad2Deg:0.0}, phase={autopilot.CurrentPhase}");
            Assert.Less(model.Altitude, 800f);
            Assert.Greater(model.Position.z, initialZ + 500f);
        }

        [Test]
        public void PassengerRouteReachesAirportBAndStops()
        {
            var model = new FlightModel();
            model.PlaceInAir(new Vector3(0f, 420f, -500f), 0f, 85f);
            var autopilot = new FlightAutopilot();
            autopilot.Engage(model);

            for (var i = 0; i < 120 * 600 && autopilot.CurrentPhase != FlightAutopilot.Phase.Complete; i++)
                autopilot.StepPassenger(model, 1f / 120f);

            Assert.AreEqual(FlightAutopilot.Phase.Complete, autopilot.CurrentPhase);
            Assert.AreEqual(1.45f, model.Altitude, 0.1f);
            Assert.Less(model.Velocity.magnitude, 0.5f);
            Assert.AreEqual("ARRIVED AT AIRPORT B", autopilot.Status);
        }
    }
}
