using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Editor
{
    public class RemoveXRPreInit : IPostprocessBuildWithReport
    {
        public int callbackOrder => 10000;

        public void OnPostprocessBuild(BuildReport report)
        {
            var outputPath = report.summary.outputPath;
            var configFiles = Directory.GetFiles(Path.GetDirectoryName(outputPath)!, "boot.config",
                SearchOption.AllDirectories);

            foreach (var configFile in configFiles)
            {
                var content = Regex.Replace(
                    File.ReadAllText(configFile),
                    @"(?m)^xrsdk-pre-init-library=.*(?:\r?\n|$)",
                    ""
                );

                File.WriteAllText(configFile, content);
            }
        }
    }
}