using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Demos.Basketball.Tests
{
    public class BasketballRulesTests
    {
        static readonly Vector3 Rim = new(0f, BasketballRules.RimHeight, 3f);

        [Test]
        public void DownwardCenterCrossingScores()
        {
            Assert.That(BasketballRules.TryScore(new Vector3(0.05f, 2.6f, 3.04f),
                new Vector3(0.04f, 2.3f, 3.02f), new Vector3(0f, -4f, 0f), Rim,
                BasketballRules.RimRadius - BasketballRules.BallRadius * 0.25f, out var crossing), Is.True);
            Assert.That(crossing.y, Is.EqualTo(Rim.y).Within(0.0001f));
        }

        [Test]
        public void UpwardCrossingDoesNotScore() =>
            Assert.That(BasketballRules.TryScore(new Vector3(0f, 2.3f, 3f), new Vector3(0f, 2.6f, 3f),
                new Vector3(0f, 4f, 0f), Rim, BasketballRules.RimRadius, out _), Is.False);

        [Test]
        public void OutsideRimDoesNotScore() =>
            Assert.That(BasketballRules.TryScore(new Vector3(0.4f, 2.6f, 3f), new Vector3(0.4f, 2.3f, 3f),
                new Vector3(0f, -4f, 0f), Rim, BasketballRules.RimRadius, out _), Is.False);

        [Test]
        public void FastSegmentCannotTunnelPastScorePlane() =>
            Assert.That(BasketballRules.TryScore(new Vector3(0f, 4f, 3f), new Vector3(0f, 1f, 3f),
                new Vector3(0f, -20f, 0f), Rim, BasketballRules.RimRadius, out _), Is.True);

        [Test]
        public void ThrowSpeedIsCappedWithoutChangingDirection()
        {
            var value = BasketballRules.ClampThrow(new Vector3(10f, 5f, 0f));
            Assert.That(value.magnitude, Is.EqualTo(BasketballRules.MaxThrowSpeed).Within(0.0001f));
            Assert.That(Vector3.Angle(value, new Vector3(10f, 5f, 0f)), Is.LessThan(0.001f));
        }
    }
}
