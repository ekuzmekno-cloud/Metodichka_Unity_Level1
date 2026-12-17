#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditorInternal;

// Служебный инструмент: делает настоящие скриншоты окон редактора Unity
// для методички и сохраняет их в папку Screenshots рядом с Assets.
public class Shots : EditorWindow
{
    static string Dir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));

    string shotName = "shot";
    int kind = 0;
    float delay = 2f;
    static readonly string[] Kinds = { "Главное окно целиком", "Scene", "Game", "Hierarchy", "Inspector", "Project", "Console", "Animator", "Animation", "Окно в фокусе" };

    [MenuItem("Методичка/Скриншоты (окно)")]
    static void Open() => GetWindow<Shots>("Скриншоты");

    void OnGUI()
    {
        shotName = EditorGUILayout.TextField("Имя файла", shotName);
        kind = EditorGUILayout.Popup("Что снимать", kind, Kinds);
        delay = EditorGUILayout.FloatField("Задержка, с", delay);
        if (GUILayout.Button("Снять")) { string n = shotName; int k = kind; Later(delay, () => CaptureKind(k, n)); }
        if (GUILayout.Button("Серия для методички")) RunSeries();
        EditorGUILayout.LabelField("Папка: " + Dir);
    }

    // ---------------- захват ----------------
    public static Type WinType(string n)
    {
        switch (n)
        {
            case "Scene": return typeof(SceneView);
            case "Game": return typeof(Editor).Assembly.GetType("UnityEditor.GameView");
            case "Hierarchy": return typeof(Editor).Assembly.GetType("UnityEditor.SceneHierarchyWindow");
            case "Inspector": return typeof(Editor).Assembly.GetType("UnityEditor.InspectorWindow");
            case "Project": return typeof(Editor).Assembly.GetType("UnityEditor.ProjectBrowser");
            case "Console": return typeof(Editor).Assembly.GetType("UnityEditor.ConsoleWindow");
            case "Animator": return AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.Graphs.AnimatorControllerTool")).FirstOrDefault(t => t != null);
            case "Animation": return typeof(AnimationWindow);
        }
        return null;
    }

    static void CaptureKind(int k, string name)
    {
        if (k == 0) { CaptureRect(EditorGUIUtility.GetMainWindowPosition(), name); return; }
        if (k == 9) { var f = focusedWindow; if (f) CaptureRect(f.position, name); return; }
        var w = GetWindow(WinType(Kinds[k]), false, null, false);
        CaptureRect(w.position, name);
    }

    public static void CaptureRect(Rect r, string name, int trimTop = 0)
    {
        float s = EditorGUIUtility.pixelsPerPoint;
        int x = Mathf.RoundToInt(r.x * s), y = Mathf.RoundToInt(r.y * s);
        int w = Mathf.RoundToInt(r.width * s), h = Mathf.RoundToInt(r.height * s) - trimTop;
        var px = InternalEditorUtility.ReadScreenPixel(new Vector2(x, y + trimTop), w, h);
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.SetPixels(px); tex.Apply();
        Directory.CreateDirectory(Dir);
        File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
        DestroyImmediate(tex);
        Debug.Log("Скриншот: " + name);
    }

    // ---------------- отложенное выполнение ----------------
    static readonly List<(double t, Action a)> queue = new List<(double, Action)>();
    static void Later(float sec, Action a)
    {
        if (queue.Count == 0) EditorApplication.update += Tick;
        double last = queue.Count > 0 ? queue[queue.Count - 1].t : EditorApplication.timeSinceStartup;
        queue.Add((Math.Max(last, EditorApplication.timeSinceStartup) + sec, a));
    }
    static void Tick()
    {
        if (queue.Count == 0) { EditorApplication.update -= Tick; return; }
        if (EditorApplication.timeSinceStartup < queue[0].t) return;
        var a = queue[0].a; queue.RemoveAt(0);
        try { a(); } catch (Exception e) { Debug.LogException(e); }
        if (queue.Count == 0) EditorApplication.update -= Tick;
    }

    // ---------------- вспомогательное ----------------
    static EditorWindow Existing(string n)
    {
        var arr = Resources.FindObjectsOfTypeAll(WinType(n));
        return arr.Length > 0 ? (EditorWindow)arr[0] : null;
    }
    static EditorWindow Win(string n) { var w = Existing(n) ?? GetWindow(WinType(n), false, null, true); w.Focus(); w.Repaint(); return w; }
    // временное плавающее окно в заданном месте экрана (не зависит от раскладки)
    static EditorWindow floating;
    static Rect RectFor(string n)
    {
        switch (n)
        {
            case "Inspector": return new Rect(40, 40, 540, 960);
            case "Hierarchy": return new Rect(40, 60, 420, 560);
            case "Project": return new Rect(40, 60, 760, 600);
            case "Scene": return new Rect(40, 60, 1240, 700);
            case "Console": return new Rect(40, 60, 1100, 420);
            case "Animator": return new Rect(40, 60, 1150, 600);
            case "Animation": return new Rect(40, 60, 1250, 520);
        }
        return new Rect(40, 60, 1000, 600);
    }
    static void OpenFloat(string n)
    {
        if (floating) floating.Close();
        floating = (EditorWindow)ScriptableObject.CreateInstance(WinType(n));
        floating.Show(); floating.position = RectFor(n); floating.Focus(); floating.Repaint();
    }
    static void ShotFloat(string name, float wait = 2f)
    {
        Later(wait, () => { if (floating) { floating.Repaint(); CaptureRect(floating.position, name); floating.Close(); floating = null; } });
    }
    static void Shot(string win, string name, float wait = 1.5f)
    {
        Later(0.1f, () => OpenFloat(win));
        if (win == "Scene") Later(0.5f, () => FrameAllIn((SceneView)floating));
        ShotFloat(name, wait);
    }
    static void Do(Action a, float wait = 0.3f) => Later(wait, a);
    static GameObject Go(string path) => GameObject.Find(path);
    static void Sel(UnityEngine.Object o) { Selection.activeObject = o; }
    static void Expand(GameObject go)
    {
        var t = WinType("Hierarchy"); var w = (floating != null && floating.GetType() == t) ? floating : (Existing("Hierarchy") ?? GetWindow(t, false, null, false));
        var m = t.GetMethod("SetExpandedRecursive", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (m == null) return;
        var pt = m.GetParameters()[0].ParameterType;
        var idm = typeof(UnityEngine.Object).GetMethod(pt == typeof(int) ? "GetInstanceID" : "GetEntityId", BindingFlags.Instance | BindingFlags.Public);
        if (idm == null) return;
        m.Invoke(w, new object[] { idm.Invoke(go, null), true });
    }
    static void Open(string scene) { EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity"); }
    static void FrameAll()
    {
        var sv = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
        sv.in2DMode = true;
        var rs = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        sv.Frame(b, true); sv.Repaint();
    }
    static void FrameAllIn(SceneView sv)
    {
        if (sv == null) return;
        sv.in2DMode = true;
        var rs = FindObjectsByType<Renderer>(FindObjectsSortMode.None);
        if (rs.Length == 0) return;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        if (focusObj != null) b = new Bounds(focusObj.transform.position + Vector3.up * 0.7f, Vector3.one * focusSize);
        else if (sceneBounds.HasValue) b = sceneBounds.Value;
        // подгоняем масштаб так, чтобы объекты заняли почти весь кадр
        float aspect = sv.position.width / Mathf.Max(1f, sv.position.height);
        float half = Mathf.Max(b.extents.y, b.extents.x / aspect) * 1.08f;
        sv.LookAtDirect(new Vector3(b.center.x, b.center.y, 0), Quaternion.identity, half);
        sv.Repaint();
    }
    static GameObject focusObj; static float focusSize; static Bounds? sceneBounds;
    static void FrameObj(GameObject g, float size)
    {
        var sv = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
        sv.in2DMode = true; sv.Frame(new Bounds(g.transform.position + Vector3.up * 0.7f, Vector3.one * size), true); sv.Repaint();
    }
    static T Asset<T>(string p) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(p);

    [MenuItem("Методичка/Окно редактора 1366x1000 (для скриншотов)")]
    public static void MainWindowSize()
    {
        var m = typeof(EditorGUIUtility).GetMethod("SetMainWindowPosition", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (m != null) m.Invoke(null, new object[] { new Rect(0, 0, 1366, 1000) });
        else Debug.LogWarning("SetMainWindowPosition не найден");
    }

    static void HierShot(string name, params string[] expand)
    {
        Later(0.1f, () => OpenFloat("Hierarchy"));
        Later(0.6f, () => { foreach (var e in expand) { var g = Go(e); if (g) Expand(g); } floating.Repaint(); });
        ShotFloat(name, 1.5f);
    }
    static void SceneShot(string name, string focusPath = null, float size = 3f, Bounds? area = null)
    {
        Later(0.1f, () => { focusObj = focusPath == null ? null : Go(focusPath); focusSize = size; sceneBounds = area; OpenFloat("Scene"); });
        Later(1.0f, () => FrameAllIn((SceneView)floating));
        Later(0.6f, () => FrameAllIn((SceneView)floating));
        ShotFloat(name, 1.5f);
        Later(0.1f, () => focusObj = null);
    }
    static void AnimShot(string name, string clip)
    {
        Do(() => { Sel(Go("Player")); OpenFloat("Animation"); });
        Do(() => { var aw = (AnimationWindow)floating; aw.animationClip = Asset<AnimationClip>(clip); aw.Repaint(); }, 1f);
        ShotFloat(name, 2f);
    }
    static void AnimatorShot(string name)
    {
        Do(() => { Sel(Go("Player")); OpenFloat("Animator"); });
        ShotFloat(name, 2.5f);
    }

    [MenuItem("Методичка/Открыть сцену/Platformer")] static void OpenPL() => Open("Platformer");
    [MenuItem("Методичка/Открыть сцену/TopDown")] static void OpenTD() => Open("TopDown");
    [MenuItem("Методичка/Открыть сцену/SideView")] static void OpenSV() => Open("SideView");

    [MenuItem("Методичка/Снять окно Game: td_game")]
    static void GameTD() => Later(0.5f, () => CaptureKind(2, "td_game"));
    [MenuItem("Методичка/Снять окно Game: sv_game")]
    static void GameSV() => Later(0.5f, () => CaptureKind(2, "sv_game"));
    [MenuItem("Методичка/Снять окно Game: pl_game")]
    static void GamePL() => Later(0.5f, () => CaptureKind(2, "pl_game"));

    [MenuItem("Методичка/Скриншоты: только сцены")]
    public static void RunScenes()
    {
        Do(() => Open("Platformer"), 0.3f);
        SceneShot("pl_scene", null, 3f, new Bounds(new Vector3(8.5f, -1.2f), new Vector3(22f, 5f)));
        SceneShot("pl_player_closeup", "Player", 2.6f);
        Do(() => Open("TopDown"), 0.3f);
        SceneShot("td_scene", null, 3f, new Bounds(new Vector3(0, 0.5f), new Vector3(20f, 13f)));
        Do(() => Open("SideView"), 0.3f);
        SceneShot("sv_scene", null, 3f, new Bounds(Vector3.zero, new Vector3(13.4f, 3.8f)));
        Do(() => { Open("Platformer"); Debug.Log("Сцены сняты"); });
    }

    [MenuItem("Методичка/Скриншоты: серия для методички")]
    public static void RunSeries()
    {
        // --- Платформер ---
        Do(() => { Open("Platformer"); Sel(Go("Player")); FrameAll(); }, 0.5f);
        Later(2f, () => CaptureRect(EditorGUIUtility.GetMainWindowPosition(), "ui_layout_2by3"));
        HierShot("pl_hierarchy_player", "Player", "Player/Body", "Player/Body/Head");
        Do(() => Sel(Go("Player")));
        Shot("Inspector", "pl_player_components");
        SceneShot("pl_scene");
        Do(() => Sel(Go("Main Camera")));
        Shot("Inspector", "pl_camera");
        Do(() => Sel(Go("Level/Ground")));
        Shot("Inspector", "pl_ground");
        Do(() => Sel(Go("Player/Body/Head")));
        Shot("Inspector", "pl_head_sorting");
        Do(() => Sel(Go("Player")));
        SceneShot("pl_player_closeup", "Player", 2.6f);
        AnimatorShot("pl_animator");
        Do(() => {
            var ac = Asset<UnityEditor.Animations.AnimatorController>("Assets/Animations/Platformer/PlatformerPlayer.controller");
            var idle = ac.layers[0].stateMachine.states.First(s => s.state.name == "Idle").state;
            Sel(idle.transitions[0]);
        });
        Shot("Inspector", "pl_transition_idle_run");
        AnimShot("pl_anim_idle", "Assets/Animations/Platformer/Idle.anim");
        AnimShot("pl_anim_run", "Assets/Animations/Platformer/Run.anim");
        // --- импорт спрайтов, слои, проект ---
        Do(() => Sel(Asset<Texture2D>("Assets/Textures/Sprites/Character/head.png")));
        Shot("Inspector", "imp_head");
        Do(() => Sel(Asset<Texture2D>("Assets/Textures/Sprites/Platformer/ground.png")));
        Shot("Inspector", "imp_ground");
        Do(() => Sel(Asset<Texture2D>("Assets/Textures/Sprites/TopDown/tree_01.png")));
        Shot("Inspector", "imp_tree");
        Do(() => Sel(Asset<Texture2D>("Assets/Textures/Sprites/SideView/bg_trees.png")));
        Shot("Inspector", "imp_sideview");
        Do(() => Sel(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]));
        Shot("Inspector", "tags_layers");
        Do(() => Sel(Asset<UnityEngine.Object>("Assets/Textures/Sprites/Character")));
        Shot("Project", "project_folders", 2f);
        // --- Console с настоящей ошибкой: PlayerController без FeetPos ---
        Do(() => {
            var pc = Go("Player").GetComponent<PlayerController>();
            var feet = pc.feetPos; pc.feetPos = null;
            try { typeof(PlayerController).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pc, null); }
            catch (TargetInvocationException e) { Debug.LogException(e.InnerException); }
            pc.feetPos = feet;
        });
        Shot("Console", "console_error", 2f);
        // --- Вид сверху ---
        Do(() => { Open("TopDown"); Sel(Go("Player")); }, 0.5f);
        SceneShot("td_scene");
        Do(() => Sel(Go("Player")));
        Shot("Inspector", "td_player_components");
        Do(() => Sel(Go("Main Camera")));
        Shot("Inspector", "td_camera");
        Do(() => Sel(Go("World/tree_01")));
        Shot("Inspector", "td_tree");
        AnimatorShot("td_animator");
        Do(() => {
            var ac = Asset<UnityEditor.Animations.AnimatorController>("Assets/Animations/TopDown/TopDownPlayer.controller");
            var walk = ac.layers[0].stateMachine.states.First(s => s.state.name == "Walk").state;
            Sel(walk.motion);
        });
        Shot("Inspector", "td_blendtree");
        AnimShot("td_anim_walkdown", "Assets/Animations/TopDown/Walk_Down.anim");
        // --- Вид сбоку ---
        Do(() => { Open("SideView"); Sel(Go("Player")); }, 0.5f);
        SceneShot("sv_scene");
        Do(() => Sel(Go("Player")));
        Shot("Inspector", "sv_player_components");
        Do(() => Sel(Go("Background/Trees_Far")));
        Shot("Inspector", "sv_parallax_layer");
        Do(() => Sel(Go("Background/Foreground")));
        Shot("Inspector", "sv_foreground");
        Do(() => Sel(Go("Colliders/GroundCollider")));
        Shot("Inspector", "sv_ground_collider");
        Do(() => Sel(Go("Main Camera")));
        Shot("Inspector", "sv_camera");
        AnimatorShot("sv_animator");
        HierShot("sv_hierarchy", "Background", "Colliders", "Player");
        Do(() => { Open("Platformer"); Debug.Log("Серия скриншотов готова: " + Dir); });
    }
}
#endif
