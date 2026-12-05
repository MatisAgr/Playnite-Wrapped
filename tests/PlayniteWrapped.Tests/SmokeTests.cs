using System.IO;
using Xunit;

namespace PlayniteWrapped.Tests
{
    public class SmokeTests
    {
        [Fact]
        public void Plugin_id_matches_manifest()
        {
            var yaml = File.ReadAllText("extension.yaml");
            Assert.Contains(WrappedPlugin.PluginId.ToString(), yaml);
        }

        [Fact]
        public void Logo_geometry_parses_inside_its_24px_box()
        {
            var b = System.Windows.Media.Geometry.Parse(WrappedPlugin.LogoGeometry).Bounds;
            Assert.True(b.Left >= 0 && b.Top >= 0 && b.Right <= 24 && b.Bottom <= 24 && b.Width > 20, b.ToString());
        }
    }
}
