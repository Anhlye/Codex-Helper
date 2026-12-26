using System;
using System.Collections.Generic;
using System.IO;

internal static class Paths {
    internal static readonly string Local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static readonly string Folder = Path.Combine(Local, "CodexHelper");
    internal static readonly string Output = Path.Combine(Folder, "codex-usage.json");
    internal static readonly string CliFile = Path.Combine(Folder,"cli.txt");
    internal static readonly string IconFile = Path.Combine(Folder, "helper.png");

    // Never ask a shell to resolve a command or implicitly search the current directory.
    internal static bool LocalExe(string path) {
        return !String.IsNullOrWhiteSpace(path) && path.Length>3 && Char.IsLetter(path[0]) &&
               path[1]==':' && (path[2]=='\\' || path[2]=='/') &&
               path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) && File.Exists(path);
    }

    internal static string SelectedCli() {
        var selected=Environment.GetEnvironmentVariable("CODEX_HELPER_CLI");
        if(String.IsNullOrWhiteSpace(selected) && File.Exists(CliFile)) selected=File.ReadAllText(CliFile);
        return FindCli(selected,Local,Environment.GetEnvironmentVariable("PATH"));
    }

    internal static string FindCli(string explicitPath, string local, string path) {
        if(!String.IsNullOrWhiteSpace(explicitPath)) {
            var file=explicitPath.Trim().Trim('"');
            return LocalExe(file) ? file : null;
        }
        var dirs=new List<string> { Path.Combine(local,@"Programs\OpenAI\Codex\bin") };
        dirs.AddRange((path ?? "").Split(';'));
        foreach(var entry in dirs) {
            var dir=entry.Trim().Trim('"');
            if(dir.Length<3 || dir[1]!=':') continue;
            try {
                var candidate=Path.Combine(dir,"codex.exe");
                if(LocalExe(candidate)) return candidate;
            } catch(ArgumentException) {}
        }
        return null;
    }
}
