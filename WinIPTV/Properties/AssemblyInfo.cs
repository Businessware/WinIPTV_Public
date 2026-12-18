// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Reflection;

namespace WinIPTV.Properties
{
    public static class AssemblyInfo
    {
        private static Assembly Assembly => typeof(AssemblyInfo).Assembly;

        public static string? Product => typeof(AssemblyInfo)
                        .Assembly
                        .GetCustomAttribute<AssemblyProductAttribute>()
                        ?.Product;
        public static string? Description => typeof(AssemblyInfo)
                        .Assembly
                        .GetCustomAttribute<AssemblyDescriptionAttribute>()
                        ?.Description;
        public static string? Copyright => Assembly
                        .GetCustomAttribute<AssemblyCopyrightAttribute>()
                        ?.Copyright;
        public static string AssemblyVersion => global::ThisAssembly.AssemblyVersion;
        public static string FileVersion => global::ThisAssembly.AssemblyFileVersion;
        public static string InformationalVersion => global::ThisAssembly.AssemblyInformationalVersion;

        public static string? ProductVersion
        {
            get
            {
                var version = InformationalVersion;
                if (string.IsNullOrWhiteSpace(version))
                {
                    return null;
                }

                var metadataIndex = version.IndexOf('+', StringComparison.Ordinal);
                return metadataIndex > 0 ? version[..metadataIndex] : version;
            }
        }

        public static string SourceRevisionId => global::ThisAssembly.GitCommitId;
    }
}
