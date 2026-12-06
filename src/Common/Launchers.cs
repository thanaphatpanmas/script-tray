using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Reads and runs entries through scripts\windows\launchers.js, the entry point the Mac shortcuts use too, so menu.txt
// and commands.txt are parsed in one place only. Failures are thrown as InvalidOperationException with a readable message.
static class Launchers
{
    const string ScriptRunner = "script-runner";
    const string ProjectLauncher = "project-launcher";
    const string ProjectShellVariable = "SCRIPT_TRAY_PROJECT_SHELL";
    const int MaxListEntries = 200;
    const int MaxListCharacters = 64 * 1024;

    public static string ScriptPath(string scriptsFolder)
    {
        return Path.Combine(scriptsFolder, "scripts", "windows", "launchers.js");
    }

    // Returns the problem text, or null when the folder holds the launcher.
    public static string FolderProblem(string scriptsFolder)
    {
        if (string.IsNullOrEmpty(scriptsFolder) || !File.Exists(ScriptPath(scriptsFolder)))
            return string.Format(Loc.T("launcher.notFound"), scriptsFolder);
        return null;
    }

    public static string[] ListScripts(string scriptsFolder)
    {
        return List(scriptsFolder, ScriptRunner, "--list");
    }

    public static string[] ListProjects(string scriptsFolder)
    {
        return List(scriptsFolder, ProjectLauncher, "--list-projects");
    }

    // The launcher prints "project/key"; the keys are returned without the project.
    public static string[] ListCommands(string scriptsFolder, string project)
    {
        string prefix = project + "/";
        return List(scriptsFolder, ProjectLauncher, "--list-commands", project)
            .Where(line => line.StartsWith(prefix, StringComparison.Ordinal))
            .Select(line => line.Substring(prefix.Length))
            .ToArray();
    }

    // The launcher opens its own terminal window and returns, so the task ends once the window is open.
    public static Task RunScript(string scriptsFolder, string label, bool elevate = false, ProjectShell shell = ProjectShell.PowerShell)
    {
        return RunSelection(scriptsFolder, new[] { ScriptRunner, "--run", label }, elevate, shell);
    }

    static Task RunSelection(string scriptsFolder, string[] arguments, bool elevate, ProjectShell? shell = null)
    {
        return Task.Run(delegate
        {
            if (!elevate)
            {
                Run(scriptsFolder, arguments, null, shell);
                return;
            }

            try
            {
                using (Process process = Elevation.StartElevated(PrepareElevatedLauncher(scriptsFolder, arguments, shell)))
                {
                    if (process == null) return;
                    process.WaitForExit();
                    if (process.ExitCode != 0) throw new InvalidOperationException(Loc.T("launcher.failed"));
                }
            }
            catch (Win32Exception error)
            {
                throw new InvalidOperationException(error.Message, error);
            }
        });
    }

    internal static ProcessStartInfo PrepareElevatedLauncher(string scriptsFolder, string[] arguments, ProjectShell? shell = null)
    {
        CheckFolder(scriptsFolder);
        string path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (string item in path.Split(Path.PathSeparator))
        {
            string folder = item.Trim().Trim('"');
            if (folder.IndexOfAny(Path.GetInvalidPathChars()) >= 0) continue;
            bool hasDrive = folder.Length >= 3 && folder[1] == ':' && (folder[2] == '\\' || folder[2] == '/');
            if (!hasDrive && !folder.StartsWith(@"\\", StringComparison.Ordinal)) continue;
            string node = Path.Combine(folder, "node.exe");
            if (!File.Exists(node)) continue;
            var start = new ProcessStartInfo(node, CommandLine(scriptsFolder, arguments)) { WorkingDirectory = scriptsFolder };
            if (shell.HasValue)
            {
                SetProjectShell(start, shell.Value);
                start = LocalRun.PrepareElevation(start, ProjectShellVariable);
            }
            start.WindowStyle = ProcessWindowStyle.Hidden;
            return start;
        }
        throw new InvalidOperationException(Loc.T("launcher.noNode"));
    }

    public static Task RunCommand(string scriptsFolder, string project, string key)
    {
        return RunCommands(scriptsFolder, project, new[] { key });
    }

    // Several keys open together, as tabs of one Windows Terminal window (the launcher decides).
    public static Task RunCommands(string scriptsFolder, string project, string[] keys, bool elevate = false, ProjectShell shell = ProjectShell.PowerShell)
    {
        return RunSelection(scriptsFolder, ProjectSelection(project, keys), elevate, shell);
    }

    internal static string[] ProjectSelection(string project, string[] keys)
    {
        return new[] { ProjectLauncher, "--run-selection" }.Concat(keys.Select(key => project + "/" + key)).ToArray();
    }

    // Quotes one argument by the rules CommandLineToArgvW and Node use to split a command line.
    public static string QuoteArgument(string argument)
    {
        var quoted = new StringBuilder("\"");
        int backslashes = 0;
        foreach (char character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
                continue;
            }
            quoted.Append('\\', character == '"' ? backslashes * 2 + 1 : backslashes);
            backslashes = 0;
            quoted.Append(character);
        }
        return quoted.Append('\\', backslashes * 2).Append('"').ToString();
    }

    static string[] List(string scriptsFolder, params string[] arguments)
    {
        string output = Run(scriptsFolder, arguments, MaxListCharacters);
        var entries = new List<string>();
        using (var lines = new StringReader(output))
        {
            string line;
            while ((line = lines.ReadLine()) != null)
            {
                if (line.Length == 0) continue;
                if (entries.Count == MaxListEntries) throw ListTooLarge();
                entries.Add(line);
            }
        }
        return entries.ToArray();
    }

    static string Run(string scriptsFolder, string[] arguments, int? outputLimit, ProjectShell? shell = null)
    {
        CheckFolder(scriptsFolder);

        Process process;
        try
        {
            ProcessStartInfo start = StartInfo(scriptsFolder, arguments);
            if (shell.HasValue) SetProjectShell(start, shell.Value);
            process = Process.Start(start);
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException(Loc.T("launcher.noNode"));
        }
        using (process)
        {
            Task<string> error = process.StandardError.ReadToEndAsync();
            string output = outputLimit.HasValue ? ReadListOutput(process.StandardOutput, outputLimit.Value) : process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode == 0)
            {
                if (output == null) throw ListTooLarge();
                return output;
            }
            string message = error.Result.Trim();
            throw new InvalidOperationException(message.Length > 0 ? message : Loc.T("launcher.failed"));
        }
    }

    static void SetProjectShell(ProcessStartInfo start, ProjectShell shell)
    {
        start.EnvironmentVariables[ProjectShellVariable] = shell == ProjectShell.PowerShell ? "powershell" : "cmd";
    }

    static void CheckFolder(string scriptsFolder)
    {
        string problem = FolderProblem(scriptsFolder);
        if (problem != null) throw new InvalidOperationException(problem);
    }

    static string ReadListOutput(StreamReader reader, int limit)
    {
        var output = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = reader.Read(buffer, 0, buffer.Length)) != 0)
        {
            if (output == null) continue; // drain stdout so Node can finish and report its exit code
            if (output.Length + read > limit) output = null;
            else output.Append(buffer, 0, read);
        }
        return output == null ? null : output.ToString();
    }

    static InvalidOperationException ListTooLarge()
    {
        return new InvalidOperationException(string.Format(Loc.T("launcher.listTooLarge"), MaxListEntries, MaxListCharacters));
    }

    static ProcessStartInfo StartInfo(string scriptsFolder, string[] arguments)
    {
        return new ProcessStartInfo("node", CommandLine(scriptsFolder, arguments))
        {
            WorkingDirectory = scriptsFolder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
    }

    static string CommandLine(string scriptsFolder, string[] arguments)
    {
        var commandLine = new StringBuilder(QuoteArgument(ScriptPath(scriptsFolder)));
        foreach (string argument in arguments) commandLine.Append(' ').Append(QuoteArgument(argument));
        return commandLine.ToString();
    }
}
