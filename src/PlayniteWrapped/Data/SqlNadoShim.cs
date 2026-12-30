namespace SqlNado
{
    // lib/LegacySqlNado.cs asks which system it runs on through types .NET 4.6.2 lacks; Playnite only runs on Windows.
    internal enum OSPlatform { Windows }

    internal static class RuntimeInformation
    {
        public static bool IsOSPlatform(OSPlatform platform) => platform == OSPlatform.Windows;
    }
}
