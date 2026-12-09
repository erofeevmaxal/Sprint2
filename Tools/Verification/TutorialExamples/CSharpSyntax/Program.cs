using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        string directory = args.Length == 0 ? Directory.GetCurrentDirectory() : Path.GetFullPath(args[0]);
        string root = (await Git(directory, "rev-parse", "--show-toplevel")).Trim();
        string tracked = await Git(root, "diff", "HEAD", "--name-only", "--diff-filter=ACMR", "-z");
        string untracked = await Git(root, "ls-files", "--others", "--exclude-standard", "-z");
        string[] paths = (tracked + untracked).Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToArray();
        var editor = new CSharpParseOptions(LanguageVersion.CSharp9, preprocessorSymbols: new[] { "UNITY_EDITOR" });
        var player = new CSharpParseOptions(LanguageVersion.CSharp9);
        var errors = new HashSet<string>(StringComparer.Ordinal);
        int checkedFiles = 0;

        Console.WriteLine("C# 9 syntax only: changed tracked files versus HEAD plus untracked files.");
        Console.WriteLine("Parses with and without UNITY_EDITOR; no Unity compilation or semantic validation.");
        foreach (string path in paths)
        {
            string fullPath = Path.Combine(root, path);
            if (!File.Exists(fullPath)) continue;

            var source = SourceText.From(await File.ReadAllTextAsync(fullPath));
            foreach (var options in new[] { editor, player })
            {
                var tree = CSharpSyntaxTree.ParseText(source, options, path);
                foreach (var diagnostic in tree.GetDiagnostics())
                {
                    if (diagnostic.Severity != DiagnosticSeverity.Error) continue;
                    var span = diagnostic.Location.GetLineSpan();
                    errors.Add($"{path}:{span.StartLinePosition.Line + 1}:{span.StartLinePosition.Character + 1}: "
                        + $"{diagnostic.Id}: {diagnostic.GetMessage()}");
                }
            }
            checkedFiles++;
            Console.WriteLine("Parsed " + path);
        }

        foreach (string error in errors.OrderBy(value => value, StringComparer.Ordinal)) Console.Error.WriteLine(error);
        Console.WriteLine($"{(errors.Count == 0 ? "PASS" : "FAIL")}: {checkedFiles} C# files; {errors.Count} syntax errors.");
        return errors.Count == 0 ? 0 : 1;
    }

    private static async Task<string> Git(string directory, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (string argument in arguments) start.ArgumentList.Add(argument);
        using var process = Process.Start(start);
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException(await error);
        return await output;
    }
}
