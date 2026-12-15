using CameraViewer.Configuration;
using CameraViewer.Implementation.Streaming;
using CameraViewer.Models;

namespace CameraViewer.Tests.Implementation.Streaming
{
    [TestFixture]
    public class StreamQualityPolicyTests
    {
        private StreamQualityPolicy CreatePolicy(StreamingSettings? settings = null)
        {
            return new StreamQualityPolicy(settings ?? new StreamingSettings());
        }

        [Test]
        public void Resolve_ManualOverride_AlwaysWins()
        {
            var policy = CreatePolicy();

            // Aunque haya 9 cámaras activas, el override manual gana.
            var result = policy.Resolve(activeCameraCount: 9, isPoppedOut: false, manualOverride: StreamQuality.Main);

            Assert.That(result, Is.EqualTo(StreamQuality.Main));
        }

        [Test]
        public void Resolve_SingleCamera_ReturnsMain()
        {
            var policy = CreatePolicy();

            var result = policy.Resolve(activeCameraCount: 1, isPoppedOut: false, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Main));
        }

        [Test]
        public void Resolve_MultipleCameras_ReturnsSub()
        {
            var policy = CreatePolicy();

            var result = policy.Resolve(activeCameraCount: 4, isPoppedOut: false, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Sub));
        }

        [Test]
        public void Resolve_PoppedOutWithMultipleCameras_ReturnsMain()
        {
            var policy = CreatePolicy();

            // Una cámara despegada a su propia ventana siempre debe verse en HD,
            // aunque haya varias cámaras activas en el grid principal.
            var result = policy.Resolve(activeCameraCount: 9, isPoppedOut: true, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Main));
        }

        [Test]
        public void Resolve_AutoByLayoutDisabled_AlwaysReturnsMain()
        {
            var settings = new StreamingSettings();
            settings.Quality.AutoByLayout = false;
            var policy = CreatePolicy(settings);

            var result = policy.Resolve(activeCameraCount: 9, isPoppedOut: false, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Main));
        }

        [Test]
        public void Resolve_PoppedOutButPopOutUsesMainStreamDisabled_RespectsLayoutThreshold()
        {
            var settings = new StreamingSettings();
            settings.Quality.PopOutUsesMainStream = false;
            var policy = CreatePolicy(settings);

            var result = policy.Resolve(activeCameraCount: 4, isPoppedOut: true, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Sub));
        }

        [Test]
        public void Resolve_ExactlyAtThreshold_ReturnsSub()
        {
            var settings = new StreamingSettings();
            settings.Quality.SubStreamWhenCamerasAtLeast = 2;
            var policy = CreatePolicy(settings);

            var result = policy.Resolve(activeCameraCount: 2, isPoppedOut: false, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Sub));
        }

        [Test]
        public void Resolve_BelowThreshold_ReturnsMain()
        {
            var settings = new StreamingSettings();
            settings.Quality.SubStreamWhenCamerasAtLeast = 2;
            var policy = CreatePolicy(settings);

            var result = policy.Resolve(activeCameraCount: 1, isPoppedOut: false, manualOverride: null);

            Assert.That(result, Is.EqualTo(StreamQuality.Main));
        }
    }
}
