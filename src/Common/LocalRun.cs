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

    public static ProcessStartInfo Prepare(LocalEntry entry, LocalEntry project, bool keepOpen, ProjectShell shell = ProjectShell.PowerShell)
    {
        Validate(entry);
        if (entry.Kind == EntryKind.Command)
        {
            if (project == null || project.Kind != EntryKind.Project || project.Id != entry.ParentId)
                throw new InvalidOperationException(Loc.T("local.entryMissing"));
            Validate(project);
            if (shell == ProjectShell.PowerShell)
                return ConsoleProcess(PowerShell, EncodedPowerShellArguments(entry.Target, keepOpen), project.Directory);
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
        bool usePowerShell = shell == ProjectShell.PowerShell;
        var script = Command("\"%" + ScriptVariable + "%\"" + arguments, folder, keepOpen && !usePowerShell);
        script.EnvironmentVariables[ScriptVariable] = entry.Target;
        return usePowerShell
            ? ConsoleProcess(PowerShell, WrapperArguments(script, ScriptVariable, keepOpen), folder)
            : script;
    }

    public static void Demo()
    {
        Start(Command("ver", Environment.SystemDirectory, true));
    }

    public static bool Start(ProcessStartInfo console, bool requestAdministrator = false)
    {
        bool isElevated = Elevation.IsElevated;
        if (requestAdministrator && !isElevated)
        {
            try
            {
                return Elevation.TryStartElevated(PrepareElevation(console));
            }
            catch (Win32Exception)
            {
                throw new InvalidOperationException(Loc.T("local.startError"));
            }
        }

        string terminal = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\WindowsApps\wt.exe");
        // Keep inherited administrator rights by starting the console directly.
        if (!isElevated && File.Exists(terminal))
        {
            try
            {
                // Send only base64 through wt, which interprets semicolons in its own command line.
                string tabOptions = console.FileName == PowerShell
                    ? "--title " + Launchers.QuoteArgument(Loc.T("settings.shellPowerShell")) + " --suppressApplicationTitle "
                    : "";
                string arguments = "-w 0 new-tab " + tabOptions + Launchers.QuoteArgument(PowerShell) + " " + WrapperArguments(console);
                if (arguments.Length < 30000)
                {
                    using (Process.Start(ConsoleProcess(terminal, arguments, Environment.SystemDirectory))) { }
                    return true;
                }
            }
            catch (Win32Exception) { }
        }
        try
        {
            using (Process.Start(console)) { }
            return true;
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException(Loc.T("local.startError"));
        }
    }

    internal static ProcessStartInfo PrepareElevation(ProcessStartInfo console, string environmentVariable = ScriptVariable)
    {
        // Shell elevation cannot pass a custom environment to cmd. The wrapper restores it after consent.
        return new ProcessStartInfo(PowerShell, WrapperArguments(console, environmentVariable)) { WorkingDirectory = console.WorkingDirectory };
    }

    static string WrapperArguments(ProcessStartInfo console, string environmentVariable = ScriptVariable, bool keepOpen = false)
    {
        string value = console.EnvironmentVariables[environmentVariable];
        string script = "$p = New-Object System.Diagnostics.ProcessStartInfo; " +
            "$p.FileName = " + PowerShellLiteral(console.FileName) + "; " +
            "$p.Arguments = " + PowerShellLiteral(console.Arguments) + "; " +
            "$p.WorkingDirectory = " + PowerShellLiteral(console.WorkingDirectory) + "; " +
            "$p.UseShellExecute = $false; " +
            (value == null ? "" : "$p.EnvironmentVariables[" + PowerShellLiteral(environmentVariable) + "] = " + PowerShellLiteral(value) + "; ") +
            "$child = [Diagnostics.Process]::Start($p); $child.WaitForExit(); " +
            (keepOpen ? "$global:LASTEXITCODE = $child.ExitCode" : "exit $child.ExitCode");
        return EncodedPowerShellArguments(script, keepOpen);
    }

    static string EncodedPowerShellArguments(string command, bool keepOpen)
    {
        return "-NoLogo -NoProfile " + (keepOpen ? "-NoExit " : "") +
            "-EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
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
