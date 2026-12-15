using CameraViewer.Configuration;
using CameraViewer.Implementation.Streaming;
using CameraViewer.Models;

namespace CameraViewer.Tests.Implementation.Streaming
{
    [TestFixture]
    public class RtspUrlBuilderTests
    {
        private RtspUrlBuilder CreateBuilder(StreamingSettings? settings = null)
        {
            return new RtspUrlBuilder(settings ?? new StreamingSettings());
        }

        [Test]
        public void BuildDirectUrl_MainQuality_UsesMainChannel()
        {
            var builder = CreateBuilder();
            var camera = new CameraInfo { IpAddress = "192.168.1.81", RtspUsername = "admin", RtspPassword = "secret" };

            var url = builder.BuildDirectUrl(camera, StreamQuality.Main);

            Assert.That(url, Is.EqualTo("rtsp://admin:secret@192.168.1.81/live/ch00_0"));
        }

        [Test]
        public void BuildDirectUrl_SubQuality_UsesSubChannel()
        {
            var builder = CreateBuilder();
            var camera = new CameraInfo { IpAddress = "192.168.1.81", RtspUsername = "admin", RtspPassword = "secret" };

            var url = builder.BuildDirectUrl(camera, StreamQuality.Sub);

            Assert.That(url, Is.EqualTo("rtsp://admin:secret@192.168.1.81/live/ch00_1"));
        }

        [Test]
        public void BuildDirectUrl_EmptyPassword_OmitsPasswordButKeepsColon()
        {
            var builder = CreateBuilder();
            var camera = new CameraInfo { IpAddress = "192.168.1.81", RtspUsername = "admin", RtspPassword = "" };

            var url = builder.BuildDirectUrl(camera, StreamQuality.Main);

            Assert.That(url, Is.EqualTo("rtsp://admin:@192.168.1.81/live/ch00_0"));
        }

        [Test]
        public void BuildDirectUrl_CustomChannelNumbers_AreRespected()
        {
            var settings = new StreamingSettings();
            settings.Quality.MainChannel = 5;
            settings.Quality.SubChannel = 6;
            var builder = CreateBuilder(settings);
            var camera = new CameraInfo { IpAddress = "10.0.0.5", RtspUsername = "u", RtspPassword = "p" };

            var mainUrl = builder.BuildDirectUrl(camera, StreamQuality.Main);
            var subUrl = builder.BuildDirectUrl(camera, StreamQuality.Sub);

            Assert.That(mainUrl, Does.Contain("ch00_5"));
            Assert.That(subUrl, Does.Contain("ch00_6"));
        }
    }
}
