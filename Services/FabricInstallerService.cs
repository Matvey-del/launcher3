using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace DoomsLauncher.Services
{
    public sealed class FabricInstallResult
    {
        public int ExitCode { get; set; }
        public string Output { get; set; }
        public string VersionId { get; set; }
    }

    public sealed class FabricInstallerService
    {
        private readonly FabricMetaClient _meta;
        private readonly string _toolsDirectory;

        public FabricInstallerService(FabricMetaClient meta, string dataRoot)
        {
            _meta = meta;
            _toolsDirectory = Path.Combine(dataRoot, "tools");
            Directory.CreateDirectory(_toolsDirectory);
        }

        public async Task<FabricInstallResult> InstallAsync(string javaPath, string gameDirectory, string minecraftVersion, string loaderVersion)
        {
            if (string.IsNullOrWhiteSpace(javaPath)) javaPath = "java.exe";
            string installerPath = Path.Combine(_toolsDirectory, "fabric-installer.jar");
            await _meta.DownloadInstallerAsync(installerPath);

            Directory.CreateDirectory(gameDirectory);
            string args = "-jar " + Quote(installerPath) + " client -dir " + Quote(gameDirectory) +
                " -mcversion " + Quote(minecraftVersion) + " -loader " + Quote(loaderVersion);

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = javaPath,
                Arguments = args,
                WorkingDirectory = gameDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            using (Process process = new Process())
            {
                process.StartInfo = startInfo;
                StringBuilder output = new StringBuilder();
                process.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) lock (output) output.AppendLine(e.Data);
                };
                process.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e)
                {
                    if (e.Data != null) lock (output) output.AppendLine(e.Data);
                };
                if (!process.Start()) throw new InvalidOperationException("Не удалось запустить Java.");
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                await Task.Run(delegate
                {
                    process.WaitForExit();
                    process.WaitForExit();
                });

                string versionId = "fabric-loader-" + loaderVersion + "-" + minecraftVersion;
                string versionDir = Path.Combine(gameDirectory, "versions", versionId);
                if (process.ExitCode == 0 && !Directory.Exists(versionDir))
                {
                    string versionsDir = Path.Combine(gameDirectory, "versions");
                    if (Directory.Exists(versionsDir))
                    {
                        foreach (string dir in Directory.GetDirectories(versionsDir, "fabric-loader-*-" + minecraftVersion))
                        {
                            versionId = Path.GetFileName(dir);
                            break;
                        }
                    }
                }
                return new FabricInstallResult { ExitCode = process.ExitCode, Output = output.ToString(), VersionId = versionId };
            }
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\\\"") + "\"";
        }
    }
}
