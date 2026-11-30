using NUnit.Framework;
using UnityEngine;

namespace CardboardXR.Stereo.Tests
{
    public class ScreenMetricsTests
    {
        [Test]
        public void IPhone17Pro_UsesApplePixelDensity()
        {
            Assert.IsTrue(ScreenMetrics.TryKnownIPhoneSize("iPhone 17 Pro", 1206, 2622, out var size));
            Assert.That(size.x, Is.EqualTo(2622f / 460f * 0.0254f).Within(1e-6f));
            Assert.That(size.y, Is.EqualTo(1206f / 460f * 0.0254f).Within(1e-6f));
        }

        [Test]
        public void IPhone17ProMax_DoesNotUseProCalibration()
        {
            Assert.IsFalse(ScreenMetrics.TryKnownIPhoneSize("iPhone 17 Pro Max", 1320, 2868, out _));
        }

        [Test]
        public void ExactNativeResolution_RecognizesIPhone17Pro()
        {
            Assert.IsTrue(ScreenMetrics.TryKnownIPhoneSize("iPhone", 2622, 1206, out _));
        }
    }
}
