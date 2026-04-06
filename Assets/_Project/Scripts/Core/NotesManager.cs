using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Persists per-IP hack notes to text files in Application.persistentDataPath/notes/.
/// After a player makes a correct choice, the command + output is appended automatically.
/// Players can review notes from the Map Console.
/// </summary>
public static class NotesManager
{
    private static string NotesDir => Path.Combine(Application.persistentDataPath, "notes");

    // ── Write ─────────────────────────────────────────────────────────────────

    /// <summary>Appends a successful command+output pair to this IP's notes file.</summary>
    public static void AppendEntry(string ip, string phase, string command, string output)
    {
        EnsureDir();
        string path = FilePath(ip);

        var sb = new StringBuilder();

        // Write header on first entry
        if (!File.Exists(path))
            sb.AppendLine($"# Notes: {ip}\n");

        sb.AppendLine($"[{phase.ToUpper()}]");
        if (!string.IsNullOrEmpty(command))
            sb.AppendLine($"$ {command}");
        if (!string.IsNullOrEmpty(output))
            sb.AppendLine(output.TrimEnd());
        sb.AppendLine();

        File.AppendAllText(path, sb.ToString());
    }

    // ── Read ──────────────────────────────────────────────────────────────────

    /// <summary>Returns the full notes text for this IP, or an empty-notes message.</summary>
    public static string GetNotes(string ip)
    {
        string path = FilePath(ip);
        if (!File.Exists(path))
            return $"No notes recorded for {ip} yet.\nSolve correct choices to auto-log commands here.";
        return File.ReadAllText(path);
    }

    /// <summary>Returns true if any notes exist for this IP.</summary>
    public static bool HasNotes(string ip) => File.Exists(FilePath(ip));

    /// <summary>Returns IPs for which notes files exist.</summary>
    public static List<string> GetAllIPs()
    {
        EnsureDir();
        var ips = new List<string>();
        foreach (var file in Directory.GetFiles(NotesDir, "*.txt"))
        {
            string name = Path.GetFileNameWithoutExtension(file);
            ips.Add(name.Replace('_', '.'));
        }
        return ips;
    }

    /// <summary>Deletes notes for this IP.</summary>
    public static void ClearNotes(string ip)
    {
        string path = FilePath(ip);
        if (File.Exists(path)) File.Delete(path);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string FilePath(string ip)
    {
        // Replace dots with underscores for valid filename (e.g. 10.10.10.5 → 10_10_10_5.txt)
        string safeIP = ip.Replace('.', '_');
        return Path.Combine(NotesDir, $"{safeIP}.txt");
    }

    private static void EnsureDir()
    {
        if (!Directory.Exists(NotesDir))
            Directory.CreateDirectory(NotesDir);
    }
}
