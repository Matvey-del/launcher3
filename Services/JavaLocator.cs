using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DoomsLauncher.Services
{
    public static class JavaLocator
    {
        public static string FindJava()
        {
            string pathValue = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (string part in pathValue.Split(Path.PathSeparator))
            {
                try
                {
                    string candidate = Path.Combine(part.Trim('"'), "java.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch { }
            }

            List<string> roots = new List<string>();
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrWhiteSpace(programFiles)) roots.Add(programFiles);
            if (!string.IsNullOrWhiteSpace(programFilesX86) && programFilesX86 != programFiles) roots.Add(programFilesX86);

            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(local)) roots.Add(Path.Combine(local, "Programs"));

            string[] folders = { "Java", "Eclipse Adoptium", "Microsoft", "Zulu", "Amazon Corretto", "Temurin" };
            foreach (string root in roots)
            {
                foreach (string folder in folders)
                {
                    try
                    {
                        string candidateRoot = Path.Combine(root, folder);
                        if (!Directory.Exists(candidateRoot)) continue;
                        foreach (string candidate in Directory.GetFiles(candidateRoot, "java.exe", SearchOption.AllDirectories).Take(20))
                            return candidate;
                    }
                    catch { }
                }
            }
            return "java.exe";
        }
    }
}
