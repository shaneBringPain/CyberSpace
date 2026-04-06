using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

/// <summary>
/// Persists per-target notes to disk.
/// Correct choices (command + output) are appended automatically by HackStageRunner.
/// Players can view notes from the Map Console.
/// Notes are saved at: Application.persistentDataPath/notes/{ip_with_underscores}.txt
/// </summary>
public static class NotesManager
{
    private static string NotesDir => Path.Combine(Application.persistentDataPath, "notes");

    public static void AppendEntry(string ip, string phase, string command, string output)
    {
        EnsureDir();
        string sep   = new string('═', 30);
        string entry = $"\n{sep}\n[{phase.ToUpper()}]\n{sep}\n$ {command}\n\n{output}\n";
        File.AppendAllText(FilePath(ip), entry);
    }

    public static string GetNotes(string ip)
    {
        string path = FilePath(ip);
        if (!File.Exists(path))
            return $"No notes for {ip} yet.\n\nSolve bay challenges to build your notes.\nCorrect commands and outputs are saved automatically.";
        string content = File.ReadAllText(path);
        string header  = $"══ NOTES: {ip} ══\n";
        return header + content;
    }

    public static bool HasNotes(string ip)
        => File.Exists(FilePath(ip));

    public static List<string> GetAllIPs()
    {
        EnsureDir();
        return Directory.GetFiles(NotesDir, "*.txt")
            .Select(f => Path.GetFileNameWithoutExtension(f).Replace('_', '.'))
            .ToList();
    }

    public static void ClearNotes(string ip)
    {
        string path = FilePath(ip);
        if (File.Exists(path)) File.Delete(path);
    }

    private static string FilePath(string ip)
        => Path.Combine(NotesDir, $"{ip.Replace('.', '_')}.txt");

    private static void EnsureDir()
    {
        if (!Directory.Exists(NotesDir))
            Directory.CreateDirectory(NotesDir);
    }
}
