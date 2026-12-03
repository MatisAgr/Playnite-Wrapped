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
    }
}
