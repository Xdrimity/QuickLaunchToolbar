using System.Diagnostics;
using System.IO;
using QuickLaunchToolbar.Models;

namespace QuickLaunchToolbar.Services;

public sealed class LaunchService
{
    public void Launch(LaunchItem item)
    {
        if (!item.IsConfigured)
        {
            throw new InvalidOperationException("Diese Schaltfläche ist noch nicht belegt.");
        }

        switch (item.Type)
        {
            case LaunchItemType.Url:
            case LaunchItemType.File:
            case LaunchItemType.Folder:
                StartWithShell(item.Target);
                break;
            case LaunchItemType.Script:
                StartScript(item.Target);
                break;
            default:
                throw new InvalidOperationException("Unbekannter Eintragstyp.");
        }
    }

    private static void StartWithShell(string target)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = target,
            UseShellExecute = true
        });
    }

    private static void StartScript(string scriptPath)
    {
        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException("Das hinterlegte Skript wurde nicht gefunden.",
                scriptPath);
        }

        var extension = Path.GetExtension(scriptPath).ToLowerInvariant();
        var startInfo = extension switch
        {
            ".vbs" => CreateScriptStartInfo("wscript.exe", scriptPath),
            ".ps1" => CreatePowerShellStartInfo(scriptPath),
            ".bat" or ".cmd" => CreateCommandStartInfo(scriptPath),
            _ => new ProcessStartInfo
            {
                FileName = scriptPath,
                UseShellExecute = true
            }
        };

        Process.Start(startInfo);
    }

    private static ProcessStartInfo CreateScriptStartInfo(string executable, string path)
    {
        var info = new ProcessStartInfo
        {
            FileName = executable,
            UseShellExecute = false
        };
        info.ArgumentList.Add(path);
        return info;
    }

    private static ProcessStartInfo CreatePowerShellStartInfo(string path)
    {
        var info = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            UseShellExecute = false
        };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-File");
        info.ArgumentList.Add(path);
        return info;
    }

    private static ProcessStartInfo CreateCommandStartInfo(string path)
    {
        var info = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            UseShellExecute = false
        };
        info.ArgumentList.Add("/c");
        info.ArgumentList.Add(path);
        return info;
    }
}
