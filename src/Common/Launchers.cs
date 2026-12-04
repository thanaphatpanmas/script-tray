using System;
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
    public static Task RunScript(string scriptsFolder, string label)
    {
        return Task.Factory.StartNew(() => { Run(scriptsFolder, ScriptRunner, "--run", label); });
    }

    public static Task RunCommand(string scriptsFolder, string project, string key)
    {
        return RunCommands(scriptsFolder, project, new[] { key });
    }

    // Several keys open together, as tabs of one Windows Terminal window (the launcher decides).
    public static Task RunCommands(string scriptsFolder, string project, string[] keys)
    {
        string[] arguments = new[] { ProjectLauncher, "--run-selection" }.Concat(keys.Select(key => project + "/" + key)).ToArray();
        return Task.Factory.StartNew(() => { Run(scriptsFolder, arguments); });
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
        return Run(scriptsFolder, arguments).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    }

    static string Run(string scriptsFolder, params string[] arguments)
    {
        string problem = FolderProblem(scriptsFolder);
        if (problem != null) throw new InvalidOperationException(problem);

        Process process;
        try
        {
            process = Process.Start(StartInfo(scriptsFolder, arguments));
        }
        catch (Win32Exception)
        {
            throw new InvalidOperationException(Loc.T("launcher.noNode"));
        }
        using (process)
        {
            Task<string> error = process.StandardError.ReadToEndAsync();
            string output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode == 0) return output;
            string message = error.Result.Trim();
            throw new InvalidOperationException(message.Length > 0 ? message : Loc.T("launcher.failed"));
        }
    }

    static ProcessStartInfo StartInfo(string scriptsFolder, string[] arguments)
    {
        var commandLine = new StringBuilder(QuoteArgument(ScriptPath(scriptsFolder)));
        foreach (string argument in arguments) commandLine.Append(' ').Append(QuoteArgument(argument));
        return new ProcessStartInfo("node", commandLine.ToString())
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
}
