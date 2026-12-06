using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace ECDA.VRTutorialKit.Tests
{
    public class KitLogUsageTests
    {
        private static readonly Regex DirectLog = new Regex(@"\bDebug\s*\.\s*Log\w*\s*\(");
        private static readonly string[] ScannedFolders = { "Runtime", "Editor" };

        [Test]
        public void KitCodeLogsOnlyThroughKitLog()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(KitLog).Assembly);
            Assert.IsNotNull(package, "Could not find the package that contains KitLog.");
            string root = package.resolvedPath;

            var offenders = ScannedFolders
                .Select(folder => Path.Combine(root, folder))
                .Where(Directory.Exists)
                .SelectMany(folder => Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories))
                .Where(path => !path.Replace('\\', '/').Contains("/ThirdParty/") && Path.GetFileName(path) != "KitLog.cs")
                .SelectMany(path => File.ReadLines(path).Select((line, index) => (path, number: index + 1, line)))
                .Where(entry => DirectLog.IsMatch(WithoutComment(entry.line)))
                .Select(entry => $"{Path.GetRelativePath(root, entry.path)}:{entry.number}")
                .ToList();

            Assert.IsEmpty(offenders, "Log through KitLog, not Debug.Log:\n  " + string.Join("\n  ", offenders));
        }

        private static string WithoutComment(string line)
        {
            int comment = line.IndexOf("//");
            return comment < 0 ? line : line.Substring(0, comment);
        }
    }
}
