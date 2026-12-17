// Копирует готовые билды из папки проекта в папку комплекта на рабочем столе.
// Служебные папки *_BackUpThisFolder_ButDontShipItWithYourGame не копируются.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class CopyBuildsToKit
{
    [MenuItem("Методичка/3. Скопировать билды в комплект на рабочем столе")]
    public static void Copy()
    {
        string src = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
        string dst = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
                                  "Методичка_Unity_комплект", "Builds");
        if (!Directory.Exists(src)) { Debug.LogError("Нет папки билдов: " + src); return; }
        int n = CopyDir(src, dst);
        Debug.Log($"[Комплект] Скопировано файлов: {n} → {dst}");
        EditorUtility.RevealInFinder(dst);
    }

    static int CopyDir(string src, string dst)
    {
        Directory.CreateDirectory(dst);
        int n = 0;
        foreach (var f in Directory.GetFiles(src))
        {
            File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), true);
            n++;
        }
        foreach (var d in Directory.GetDirectories(src))
        {
            string name = Path.GetFileName(d);
            if (name.Contains("BackUpThisFolder_ButDontShipItWithYourGame")) continue;
            n += CopyDir(d, Path.Combine(dst, name));
        }
        return n;
    }
}
