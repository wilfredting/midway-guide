using System.Reflection;

[assembly: AssemblyTitle("Midway Guide")]
[assembly: AssemblyProduct("Midway Guide")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Wilfred Ting. Original code under the MIT License.")]
[assembly: AssemblyVersion(Midway.GuideVersion.Number + ".0")]
[assembly: AssemblyFileVersion(Midway.GuideVersion.Number + ".0")]
[assembly: AssemblyInformationalVersion(Midway.GuideVersion.Number)]

namespace Midway {
 internal static class GuideVersion {
    public const string Number = "4.11.0";
    public const string Label = "Midway Guide " + Number;
 }
}
