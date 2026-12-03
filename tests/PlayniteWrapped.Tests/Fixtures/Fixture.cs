using System;
using System.IO;

namespace PlayniteWrapped.Tests
{
    internal static class Fixture
    {
        private static readonly Lazy<string> root = new Lazy<string>(CopyToShortPath);

        /// <summary>Fixtures live under a short temp path: the repo path can exceed .NET Framework's 260-char limit.</summary>
        public static string Path(string name) => System.IO.Path.Combine(root.Value, name);

        private static string CopyToShortPath()
        {
            var source = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fixtures");
            var target = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pw-fixtures-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var dest = System.IO.Path.Combine(target, file.Substring(source.Length + 1));
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(dest));
                File.Copy(@"\\?\" + file, dest); // extended-length prefix reads past 260 chars
            }
            return target;
        }
    }
}
