using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

static class LocalRun
{
    const string ScriptVariable = "SCRIPTTRAY_SCRIPT";
    static readonly string CommandPrompt = Path.Combine(Environment.SystemDirectory, "cmd.exe");
    static readonly string PowerShell = Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe");

    public static void Validate(LocalEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Name) || entry.Name.Any(char.IsControl))
            throw new InvalidOperationException(Loc.T("local.nameRequired"));
        if (entry.Kind == EntryKind.Command)
        {
            if (string.IsNullOrWhiteSpace(entry.Target) || entry.Target.Any(char.IsControl))
                throw new InvalidOperationException(Loc.T("local.commandRequired"));
            return;
        }
        if (entry.Kind == EntryKind.Script)
        {
            string extension = Path.GetExtension(entry.Target ?? "").ToLowerInvariant();
            if ((extension != ".ps1" && extension != ".cmd" && extension != ".bat") ||
                !IsAbsolutePath(entry.Target) || !File.Exists(entry.Target))
                throw new InvalidOperationException(Loc.T("local.scriptRequired"));
            if (!string.IsNullOrEmpty(entry.Arguments) && entry.Arguments.Any(char.IsControl))
                throw new InvalidOperationException(Loc.T("local.invalidArguments"));
        }
        string folder = entry.Kind == EntryKind.Script && string.IsNullOrEmpty(entry.Directory)
            ? Path.GetDirectoryName(entry.Target) : entry.Directory;
        if (!IsAbsolutePath(folder) || !Directory.Exists(folder) || folder.StartsWith(@"\\", StringComparison.Ordinal))
            throw new InvalidOperationException(Loc.T("local.folderRequired"));
    }

    public static ProcessStartInfo Prepare(LocalEntry entry, LocalEntry project, bool keepOpen)
    {
        Validate(entry);
        if (entry.Kind == EntryKind.Command)
        {
            if (project == null || project.Kind != EntryKind.Project || project.Id != entry.ParentId)
                throw new InvalidOperationException(Loc.T("local.entryMissing"));
            Validate(project);
            return Command(entry.Target, project.Directory, keepOpen);
        }
        if (entry.Kind != EntryKind.Script)
            throw new InvalidOperationException(Loc.T("local.entryMissing"));

        string folder = string.IsNullOrEmpty(entry.Directory) ? Path.GetDirectoryName(entry.Target) : entry.Directory;
        string arguments = string.IsNullOrWhiteSpace(entry.Arguments) ? "" : " " + entry.Arguments;
        if (Path.GetExtension(entry.Target).Equals(".ps1", StringComparison.OrdinalIgnoreCase))
            return ConsoleProcess(PowerShell, "-NoLogo -NoProfile " + (keepOpen ? "-NoExit " : "") +
                "-File " + Launchers.QuoteArgument(entry.Target) + arguments, folder);

        // The variable protects a literal path containing % from cmd's expansion pass.
        var script = Command("\"%" + ScriptVariable + "%\"" + arguments, folder, keepOpen);
        script.EnvironmentVariables[ScriptVariable] = entry.Target;
        return script;
    }

    public static void Demo()
    {
        Start(Command("ver", Environment.SystemDirectory, true));
    }

    public static void Start(ProcessStartInfo console)
    {
        string terminal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WindowsApps\wt.exe");
        if (File.Exists(terminal))
        {
            try
            {
                // Send only base64 through wt, which interprets semicolons in its own command line.
                string scriptVariable = console.EnvironmentVariables[ScriptVariable];
                string script = "$p = New-Object System.Diagnostics.ProcessStartInfo; " +
                    "$p.FileName = " + PowerShellLiteral(console.FileName) + "; " +
                    "$p.Arguments = " + PowerShellLiteral(console.Arguments) + "; " +
                    "$p.WorkingDirectory = " + PowerShellLiteral(console.WorkingDirectory) + "; " +
                    "$p.UseShellExecute = $false; " +
                    (scriptVariable == null ? "" : "$p.EnvironmentVariables['" + ScriptVariable + "'] = " + PowerShellLiteral(scriptVariable) + "; ") +
                    "$child = [Diagnostics.Process]::Start($p); $child.WaitForExit(); exit $child.ExitCode";
                string payload = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                string arguments = "-w 0 new-tab " + Launchers.QuoteArgument(PowerShell) + " -NoLogo -NoProfile -EncodedCommand " + payload;
                if (arguments.Length < 30000)
                {
                    using (Process.Start(ConsoleProcess(terminal, arguments, Environment.SystemDirectory))) { }
                    return;
                }
            }
            catch (Win32Exception) { }
        }
        try
        {
            using (Process.Start(console)) { }
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException(Loc.T("local.startError"));
        }
    }

    static ProcessStartInfo Command(string command, string folder, bool keepOpen)
    {
        return ConsoleProcess(CommandPrompt, "/d /v:off /s " + (keepOpen ? "/k \"" : "/c \"") + command + "\"", folder);
    }

    static bool IsAbsolutePath(string path)
    {
        return !string.IsNullOrEmpty(path) &&
            (path.StartsWith(@"\\", StringComparison.Ordinal) ||
             (path.Length >= 3 && path[1] == ':' && (path[2] == '\\' || path[2] == '/')));
    }

    static ProcessStartInfo ConsoleProcess(string file, string arguments, string folder)
    {
        return new ProcessStartInfo(file, arguments) { WorkingDirectory = folder, UseShellExecute = false };
    }

    static string PowerShellLiteral(string text)
    {
        return "'" + text.Replace("'", "''").Replace("\u2018", "\u2018\u2018").Replace("\u2019", "\u2019\u2019") + "'";
    }
}
