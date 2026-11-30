using NUnit.Framework;

namespace CardboardXR.Demos.LivingRoom.Tests
{
    public class YouTubeLinkTests
    {
        [TestCase("https://www.youtube.com/watch?v=M7lc1UVf-VE")]
        [TestCase("https://youtu.be/M7lc1UVf-VE")]
        [TestCase("https://www.youtube.com/shorts/M7lc1UVf-VE")]
        public void OfficialLinksBecomeEmbedUrls(string input)
        {
            Assert.IsTrue(YouTubeLink.TryEmbedUrl(input, out var result));
            Assert.That(result, Does.Contain("/embed/M7lc1UVf-VE"));
            Assert.That(result, Does.Contain("playsinline=1"));
        }

        [TestCase("https://example.com/video.mp4")]
        [TestCase("javascript:alert(1)")]
        [TestCase("")]
        public void NonYouTubeLinksAreRejected(string input) =>
            Assert.IsFalse(YouTubeLink.TryEmbedUrl(input, out _));
    }
}
