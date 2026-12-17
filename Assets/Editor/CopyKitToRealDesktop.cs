// Переносит (копирует) папки комплекта в настоящий рабочий стол пользователя
// (если рабочий стол перенаправлен в OneDrive).
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CopyKitToRealDesktop
{
    [MenuItem("Методичка/4. Скопировать комплект на видимый рабочий стол")]
    public static void Copy()
    {
        string real = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Desktop");
        int n = 0;
        foreach (var name in new[] { "Методичка_Unity_комплект", "Blender работы" })
        {
            string s = Path.Combine(old, name);
            if (Directory.Exists(s) && !string.Equals(Path.GetFullPath(s), Path.GetFullPath(Path.Combine(real, name)), StringComparison.OrdinalIgnoreCase))
                n += CopyDir(s, Path.Combine(real, name));
        }
        Debug.Log($"[Комплект] Скопировано файлов: {n} → {real}");
        EditorUtility.RevealInFinder(Path.Combine(real, "Методичка_Unity_комплект"));
    }

    static int CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        int n = 0;
        foreach (var f in Directory.GetFiles(src)) { File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true); n++; }
        foreach (var d in Directory.GetDirectories(src)) n += CopyDir(d, Path.Combine(dst, Path.GetFileName(d)));
        return n;
    }
}
