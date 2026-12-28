using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("OstraCN 简体中文汉化安装器")]
[assembly: AssemblyProduct("OstraCN")]
[assembly: AssemblyCompany("月之神社同人社团")]

namespace OstraCNSetup {
    internal static class Package {
        internal static string GameFolder(string input) {
            if (String.IsNullOrWhiteSpace(input)) return null;
            try {
                string folder = input.Trim().Trim('"');
                if (!Regex.IsMatch(folder, @"^[a-zA-Z]:[\\/]")) return null;
                folder = Path.GetFullPath(folder);
                if (String.Equals(Path.GetFileName(folder), "Ostranauts.exe", StringComparison.OrdinalIgnoreCase))
                    folder = Path.GetDirectoryName(folder);
                return File.Exists(Path.Combine(folder, "Ostranauts.exe")) ? folder : null;
            } catch (Exception) { return null; }
        }

        internal static IEnumerable<string> SteamRoots() {
            foreach (string key in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam",
                     @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",
                     @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam" }) {
                foreach (string name in new[] {"SteamPath", "InstallPath"}) {
                    string path = null;
                    try { path = Registry.GetValue(key, name, null) as string; }
                    catch (System.Security.SecurityException) {}
                    catch (UnauthorizedAccessException) {}
                    if (!String.IsNullOrWhiteSpace(path)) yield return path;
                }
            }
        }

        internal static string FindGame(IEnumerable<string> steamRoots) {
            var roots = new HashSet<string>(steamRoots, StringComparer.OrdinalIgnoreCase);
            var libraries = new HashSet<string>(roots, StringComparer.OrdinalIgnoreCase);
            foreach (string root in roots) {
                try {
                    if (!Regex.IsMatch(root, @"^[a-zA-Z]:[\\/]")) continue;
                    var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                    if (!File.Exists(vdf)) continue;
                    foreach (string line in File.ReadLines(vdf)) {
                        var m = Regex.Match(line, "^\\s*\"path\"\\s+\"([a-zA-Z]:[\\\\/][^\"]+)\"", RegexOptions.IgnoreCase);
                        if (m.Success) libraries.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                    }
                } catch (IOException) {} catch (UnauthorizedAccessException) {} catch (ArgumentException) {}
            }
            var games = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string library in libraries) {
                if (!Regex.IsMatch(library, @"^[a-zA-Z]:[\\/]")) continue;
                try {
                    string apps = Path.Combine(library, "steamapps");
                    if (!File.Exists(Path.Combine(apps, "appmanifest_1022980.acf"))) continue;
                    string game = GameFolder(Path.Combine(apps, "common", "Ostranauts"));
                    if (game != null) games.Add(game);
                } catch (ArgumentException) {}
            }
            if (games.Count == 1) foreach (var s in games) return s;
            return null;
        }

        private static string Digest(Stream input) {
            using (var hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(input)).Replace("-", "");
        }

        // Extract only the specific bundle compiled into this build. Never load
        // a neighbouring ZIP, DLL or script from the user's download directory.
        private static void Extract(string folder) {
            using (var stream = typeof(Package).Assembly.GetManifestResourceStream("OstraCN.zip")) {
                if (stream == null || Digest(stream) != Bundle.SHA256)
                    throw new InvalidDataException("安装包校验失败。请重新下载完整安装器。");
                stream.Position = 0;
                string prefix = "OstraCN-" + Bundle.Version + "/";
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read)) {
                    foreach (var entry in zip.Entries) {
                        string name = entry.FullName;
                        if (!name.StartsWith(prefix, StringComparison.Ordinal) || name.Contains("\\") || name.Contains(":"))
                            throw new InvalidDataException("安装包内的目录结构不正确。");
                        if (entry.Name.Length == 0) continue;
                        string file = Path.GetFullPath(Path.Combine(folder, name.Substring(prefix.Length)));
                        if (!file.StartsWith(folder + "\\", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("安装包文件超出临时目录。");
                        Directory.CreateDirectory(Path.GetDirectoryName(file));
                        using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        using (var input = entry.Open()) input.CopyTo(output);
                    }
                }
            }
        }

        // Cleanup never follows a junction or a symlink. Only remove files
        // inside this process's fresh, private extraction directory.
        private static void Cleanup(string folder) {
            if (!Directory.Exists(folder) || (File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) return;
            foreach (var p in Directory.GetFileSystemEntries(folder)) {
                var a = File.GetAttributes(p);
                if ((a & FileAttributes.ReparsePoint) != 0) continue;
                if ((a & FileAttributes.Directory) != 0) Cleanup(p);
                else File.Delete(p);
            }
            Directory.Delete(folder, false);
        }

        internal static string Execute(string action, string target) {
            string game = GameFolder(target);
            if (game == null) throw new ArgumentException("请选择包含 Ostranauts.exe 的游戏目录。");
            if (action != "Install" && action != "Check" && action != "Uninstall")
                throw new ArgumentException("未知操作。");
            // Keep extracted paths short enough for Windows PowerShell 5.1.
            string leaf = "oc-" + Path.GetRandomFileName().Replace(".", "");
            string temp = Path.GetTempPath();
            if (temp.Length + leaf.Length + 1 + Bundle.LongestPath >= 248) {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!String.IsNullOrWhiteSpace(local)) temp = Path.Combine(local, "Temp");
            }
            string dir = Path.GetFullPath(Path.Combine(temp, leaf));
            if (dir.Length + 1 + Bundle.LongestPath >= 248)
                throw new PathTooLongException("临时目录路径过长。请改用 ZIP 包并解压到较短的本地路径。");
            if (Directory.Exists(dir)) throw new IOException("请重新运行安装器。");
            Directory.CreateDirectory(dir);
            try {
                Extract(dir);
                // User paths are passed as data, never interpolated into commands.
                var info = new ProcessStartInfo {
                    FileName = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
                    WorkingDirectory = dir,
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                    StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8,
                    Arguments = "-NoLogo -NoProfile -NonInteractive -ExecutionPolicy RemoteSigned -Command \"" +
                        "[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false); " +
                        "try { & .\\setup.ps1 -Action " + action + " -GamePath $env:OSTRACN_GAME_DIR; " +
                        "if (!$?) { exit 1 } } catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }\""
                };
                // Use Windows PowerShell's own modules even when started by PowerShell 7.
                info.EnvironmentVariables["PSModulePath"] = Path.Combine(Path.GetDirectoryName(info.FileName),"Modules");
                info.EnvironmentVariables["OSTRACN_GAME_DIR"] = game;
                using (var proc = Process.Start(info)) {
                    proc.StandardInput.Close();
                    var output = proc.StandardOutput.ReadToEndAsync();
                    var errors = proc.StandardError.ReadToEndAsync();
                    proc.WaitForExit();
                    string result = output.Result.Trim(), err = errors.Result.Trim();
                    if (proc.ExitCode != 0) throw new InvalidOperationException(
                        (err.Length == 0 ? "安装脚本未能完成。" : err) + "\r\n" + result);
                    return result;
                }
            } finally {
                try { Cleanup(dir); } catch (IOException) {} catch (UnauthorizedAccessException) {}
            }
        }
    }

    internal static class Program {
        static void Print(Stream stream,string message) {
            var bytes=Encoding.UTF8.GetBytes(message+Environment.NewLine);
            stream.Write(bytes,0,bytes.Length);
        }

        [STAThread]
        static int Main(string[] args) {
            bool cli = args.Length > 0 && args[0].StartsWith("--",StringComparison.Ordinal);
            bool created;
            using (var gate = new Mutex(true, @"Local\OstraCN.Setup", out created)) {
                if (!created) {
                    if (!cli) MessageBox.Show("已有一个安装器正在运行。", "OstraCN "+Bundle.DisplayVersion);
                    return 2;
                }
                if (cli) {
                    if (args.Length != 2) return 2;
                    string action;
                    switch(args[0]) {
                        case "--check": action="Check"; break;
                        case "--install": action="Install"; break;
                        case "--uninstall": action="Uninstall"; break;
                        default: return 2;
                    }
                    try { Print(Console.OpenStandardOutput(),Package.Execute(action, args[1])); return 0; }
                    catch (Exception e) { Print(Console.OpenStandardError(),e.Message); return 1; }
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Window(args.Length == 0 ? Package.FindGame(Package.SteamRoots()) : Package.GameFolder(args[0])));
                return 0;
            }
        }
    }
}
