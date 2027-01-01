using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;

namespace FlamingArrow.Tests.InGame;

[CollectionDefinition("InGame", DisableParallelization = true)]
public sealed class InGameCollection : ICollectionFixture<VsDebugSessionFixture>
{
}

public sealed class VsDebugSessionFixture : IAsyncLifetime
{
    public const string EnableEnvVar = InGameFactAttribute.EnableEnvVar;
    public const string CliPathEnvVar = "VSMOD_CLI_PATH";
    public const string VersionEnvVar = "VSMOD_TEST_VERSION";
    public const string ModeEnvVar = "VSMOD_TEST_MODE";

    public string? SessionId { get; private set; }
    public string Mode { get; private set; } = "server";
    public string Version { get; private set; } = "rc123";
    public string ModPath { get; private set; } = string.Empty;
    private string _cliPath = "vsmod";

    public bool IsEnabled =>
        string.Equals(Environment.GetEnvironmentVariable(EnableEnvVar), "1", StringComparison.Ordinal);

    public async Task InitializeAsync()
    {
        if (!IsEnabled)
        {
            return;
        }

        _cliPath = Environment.GetEnvironmentVariable(CliPathEnvVar) is { Length: > 0 } cli
            ? cli
            : "vsmod";

        Version = Environment.GetEnvironmentVariable(VersionEnvVar) is { Length: > 0 } v ? v : "rc123";
        Mode = Environment.GetEnvironmentVariable(ModeEnvVar) is { Length: > 0 } m ? m : "server";
        ModPath = FindModRoot();

        var startArgs = new Dictionary<string, object?>
        {
            ["action"] = "start",
            ["modPath"] = ModPath,
            ["version"] = Version,
            ["mode"] = Mode,
            ["buildCode"] = true,
            ["keepLogs"] = true,
            ["timeoutSeconds"] = 120,
            ["maxLifetimeSeconds"] = 600,
            ["worldName"] = "flamingarrow-xunit"
        };

        var output = await RunToolAsync("vs_debug_session", startArgs);
        using var doc = ExtractJsonData(output);
        SessionId = doc.RootElement.GetProperty("sessionId").GetString()
            ?? throw new InvalidOperationException($"Failed to read sessionId from vs_debug_session start output:\n{output}");
    }

    public async Task DisposeAsync()
    {
        if (string.IsNullOrEmpty(SessionId))
        {
            return;
        }

        var id = SessionId;
        SessionId = null;
        try
        {
            await RunToolAsync("vs_debug_session", new Dictionary<string, object?>
            {
                ["action"] = "stop",
                ["sessionId"] = id
            });
        }
        catch
        {
            // Best-effort cleanup so a failed test doesn't mask the original assertion failure.
        }
    }

    public async Task<JsonDocument> InspectAsync(string target, object? payload = null)
    {
        EnsureStarted();
        var args = new Dictionary<string, object?>
        {
            ["action"] = "inspect",
            ["sessionId"] = SessionId,
            ["target"] = target
        };
        if (payload != null)
        {
            args["payloadJson"] = JsonSerializer.Serialize(payload);
        }

        return ExtractJsonData(await RunToolAsync("vs_debug_session", args));
    }

    public async Task<JsonDocument> InteractAsync(string kind, object? payload = null)
    {
        EnsureStarted();
        var args = new Dictionary<string, object?>
        {
            ["action"] = "interact",
            ["sessionId"] = SessionId,
            ["target"] = kind
        };
        if (payload != null)
        {
            args["payloadJson"] = JsonSerializer.Serialize(payload);
        }

        return ExtractJsonData(await RunToolAsync("vs_debug_session", args));
    }

    public async Task<string> GetLogsAsync()
    {
        EnsureStarted();
        return await RunToolAsync("vs_debug_session", new Dictionary<string, object?>
        {
            ["action"] = "logs",
            ["sessionId"] = SessionId
        });
    }

    public async Task<string> RunToolAsync(string toolName, object args)
    {
        var jsonArgs = JsonSerializer.Serialize(args);
        var psi = new ProcessStartInfo
        {
            FileName = _cliPath,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add(toolName);
        psi.ArgumentList.Add("--args");
        psi.ArgumentList.Add(jsonArgs);

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException($"Failed to launch '{_cliPath}'. Set {CliPathEnvVar} or add vsmod to PATH.");

        var stdoutTask = proc.StandardOutput.ReadToEndAsync();
        var stderrTask = proc.StandardError.ReadToEndAsync();
        await proc.WaitForExitAsync();

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        if (proc.ExitCode != 0 || stdout.StartsWith("ERROR:", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{toolName} failed (exit {proc.ExitCode}):\n{stdout}\n{stderr}".Trim());
        }

        return stdout;
    }

    private void EnsureStarted()
    {
        if (string.IsNullOrEmpty(SessionId))
        {
            throw new InvalidOperationException("Debug session was not started.");
        }
    }

    private static string FindModRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "modinfo.json")))
            {
                return dir.FullName;
            }
            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate modinfo.json above test output directory.");
    }

    private static JsonDocument ExtractJsonData(string output)
    {
        const string marker = "```json";
        int start = output.IndexOf(marker, StringComparison.Ordinal);
        if (start >= 0)
        {
            start += marker.Length;
            int end = output.IndexOf("```", start, StringComparison.Ordinal);
            if (end > start)
            {
                return JsonDocument.Parse(output[start..end].Trim());
            }
        }

        return JsonDocument.Parse(output.Trim());
    }
}
