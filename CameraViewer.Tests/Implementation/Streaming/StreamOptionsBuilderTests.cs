using CameraViewer.Configuration;
using CameraViewer.Implementation.Streaming;
using CameraViewer.Interfaces.Streaming;
using CameraViewer.Models;

namespace CameraViewer.Tests.Implementation.Streaming
{
    [TestFixture]
    public class StreamOptionsBuilderTests
    {
        private StreamOptionsBuilder CreateBuilder(StreamingSettings? settings = null)
        {
            return new StreamOptionsBuilder(settings ?? new StreamingSettings());
        }

        [Test]
        public void BuildInstanceOptions_UsesActivePresetCaching()
        {
            var settings = new StreamingSettings { ActivePreset = "LowLatency" };
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            Assert.That(options, Has.Some.EqualTo("--network-caching=50"));
            Assert.That(options, Has.Some.EqualTo("--live-caching=50"));
            Assert.That(options, Has.Some.EqualTo("--clock-jitter=0"));
        }

        [Test]
        public void BuildInstanceOptions_UnknownPreset_FallsBackToDefaultValues()
        {
            var settings = new StreamingSettings { ActivePreset = "DoesNotExist" };
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            // GetActivePreset() devuelve un StreamingCachingPreset nuevo (defaults) si el nombre no existe.
            Assert.That(options, Has.Some.Match(@"--network-caching=\d+"));
        }

        [Test]
        public void BuildInstanceOptions_UseTcpTrue_AddsRtspTcp()
        {
            var settings = new StreamingSettings();
            settings.Transport.UseTcp = true;
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            Assert.That(options, Has.Some.EqualTo("--rtsp-tcp"));
        }

        [Test]
        public void BuildInstanceOptions_UseTcpFalse_DoesNotAddRtspTcp()
        {
            var settings = new StreamingSettings();
            settings.Transport.UseTcp = false;
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            Assert.That(options, Has.None.EqualTo("--rtsp-tcp"));
        }

        [Test]
        public void BuildInstanceOptions_HardwareAccelerationAny_DoesNotForceAvcodecHw()
        {
            var settings = new StreamingSettings();
            settings.Decoder.HardwareAcceleration = "any";
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            Assert.That(options, Has.None.Matches<string>(o => o.StartsWith("--avcodec-hw=")));
        }

        [Test]
        public void BuildInstanceOptions_HardwareAccelerationD3d11va_AddsAvcodecHw()
        {
            var settings = new StreamingSettings();
            settings.Decoder.HardwareAcceleration = "d3d11va";
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            Assert.That(options, Has.Some.EqualTo("--avcodec-hw=d3d11va"));
        }

        [Test]
        public void BuildInstanceOptions_TimeStretchDisabled_AddsNoAudioTimeStretch()
        {
            var settings = new StreamingSettings();
            settings.Audio.TimeStretch = false;
            var builder = CreateBuilder(settings);

            var options = builder.BuildInstanceOptions();

            Assert.That(options, Has.Some.EqualTo("--no-audio-time-stretch"));
        }

        [Test]
        public void BuildMediaOptions_WithAudioFalse_AddsNoAudio()
        {
            var settings = new StreamingSettings();
            settings.Audio.DisableWhenMuted = true;
            var builder = CreateBuilder(settings);

            var options = builder.BuildMediaOptions(new StreamOptionsContext { Quality = StreamQuality.Main, WithAudio = false });

            Assert.That(options, Has.Some.EqualTo(":no-audio"));
        }

        [Test]
        public void BuildMediaOptions_WithAudioTrue_DoesNotAddNoAudio()
        {
            var settings = new StreamingSettings();
            settings.Audio.DisableWhenMuted = true;
            var builder = CreateBuilder(settings);

            var options = builder.BuildMediaOptions(new StreamOptionsContext { Quality = StreamQuality.Main, WithAudio = true });

            Assert.That(options, Has.None.EqualTo(":no-audio"));
        }

        [Test]
        public void BuildMediaOptions_DisableWhenMutedFalse_NeverAddsNoAudio()
        {
            var settings = new StreamingSettings();
            settings.Audio.DisableWhenMuted = false;
            var builder = CreateBuilder(settings);

            var options = builder.BuildMediaOptions(new StreamOptionsContext { Quality = StreamQuality.Main, WithAudio = false });

            Assert.That(options, Has.None.EqualTo(":no-audio"));
        }

        [Test]
        public void BuildMediaOptions_IncludesCachingAndJitterFromActivePreset()
        {
            var settings = new StreamingSettings { ActivePreset = "Balanced" };
            var builder = CreateBuilder(settings);

            var options = builder.BuildMediaOptions(new StreamOptionsContext { Quality = StreamQuality.Main, WithAudio = true });

            Assert.That(options, Has.Some.EqualTo(":network-caching=150"));
            Assert.That(options, Has.Some.EqualTo(":live-caching=150"));
            Assert.That(options, Has.Some.EqualTo(":clock-jitter=200"));
        }
    }
}
