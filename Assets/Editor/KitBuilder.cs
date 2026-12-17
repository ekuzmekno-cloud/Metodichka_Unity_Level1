#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;

// Сборщик комплекта методички. Меню: «Методичка».
// Делает всё, что студент делает руками по методичке: настраивает импорт спрайтов,
// создаёт слои, анимации, Animator Controller'ы, три сцены и два билда для Windows.
public static class KitBuilder
{
    const string SPR = "Assets/Textures/Sprites";
    const string ANIM = "Assets/Animations";
    const string SCN = "Assets/Scenes";

    // ---------- положение частей персонажа (как в таблице методички) ----------
    static readonly Vector2 P_BODY = new Vector2(0f, 0.33f);
    static readonly Vector2 P_HEAD = new Vector2(0f, 0.44f);
    static readonly Vector2 P_CAP = new Vector2(0.09f, 0.44f);
    static readonly Vector2 P_EYES = new Vector2(0.15f, 0.00f);
    static readonly Vector2 P_MOUTH = new Vector2(0.15f, -0.10f);
    static readonly Vector2 P_ARM = new Vector2(-0.25f, -0.04f);
    static readonly Vector2 P_LEG = new Vector2(-0.11f, 0.11f);

    [MenuItem("Методичка/1. Собрать всё (импорт, слои, анимации, сцены)", priority = 1)]
    public static void BuildAll()
    {
        ImportSettings();
        Layers();
        var noFriction = PhysMat();
        MakeClips();
        MakeControllers();
        SceneTopDown(noFriction);
        SceneSideView(noFriction);
        ScenePlatformer(noFriction);   // последней — останется открытой
        EditorBuildSettings.scenes = new[] {
            new EditorBuildSettingsScene(SCN + "/Platformer.unity", true),
            new EditorBuildSettingsScene(SCN + "/TopDown.unity", true),
            new EditorBuildSettingsScene(SCN + "/SideView.unity", true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Методичка: всё собрано. Сцены лежат в Assets/Scenes.");
    }

    // ======================= ИМПОРТ СПРАЙТОВ =======================
    [MenuItem("Методичка/Шаги/Импорт спрайтов")]
    public static void ImportSettings()
    {
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { SPR }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(p) as TextureImporter;
            if (ti == null) continue;
            string name = Path.GetFileNameWithoutExtension(p);
            float ppu = 256; var pivot = SpriteAlignment.Center; bool full = false;
            if (p.Contains("/TopDown/")) { pivot = SpriteAlignment.BottomCenter; ppu = name.StartsWith("tree") ? 160 : 320; }
            if (p.Contains("/Platformer/") && name == "ground") { ppu = 349; full = true; }
            if (p.Contains("/SideView/")) { ppu = 288; full = true; }
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = ppu;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 4096;
            ti.mipmapEnabled = false;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.spriteAlignment = (int)pivot;
            s.spriteMeshType = full ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }
    }

    // ======================= СЛОИ =======================
    [MenuItem("Методичка/Шаги/Sorting Layers и слой Ground")]
    public static void Layers()
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tm.FindProperty("layers");
        layers.GetArrayElementAtIndex(6).stringValue = "Ground";
        var sl = tm.FindProperty("m_SortingLayers");
        string[] want = { "Background", "Ground", "Player", "Foreground" };
        foreach (var n in want)
        {
            bool has = false;
            for (int i = 0; i < sl.arraySize; i++)
                if (sl.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == n) has = true;
            if (has) continue;
            sl.InsertArrayElementAtIndex(sl.arraySize);
            var e = sl.GetArrayElementAtIndex(sl.arraySize - 1);
            e.FindPropertyRelative("name").stringValue = n;
            e.FindPropertyRelative("uniqueID").intValue = Mathf.Abs(n.GetHashCode()) % 100000 + 1000;
        }
        tm.ApplyModifiedProperties();
    }

    static PhysicsMaterial2D PhysMat()
    {
        Directory.CreateDirectory("Assets/Physics");
        string p = "Assets/Physics/NoFriction.physicsMaterial2D";
        var m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(p);
        if (m == null) { m = new PhysicsMaterial2D("NoFriction"); AssetDatabase.CreateAsset(m, p); }
        m.friction = 0; m.bounciness = 0; EditorUtility.SetDirty(m);
        return m;
    }

    static Sprite S(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>(SPR + "/" + rel + ".png");

    // ======================= АНИМАЦИИ =======================
    static void Curve(AnimationClip c, string path, Type t, string prop, params float[] fv)
    {
        var keys = new List<Keyframe>();
        for (int i = 0; i < fv.Length; i += 2) keys.Add(new Keyframe(fv[i] / 60f, fv[i + 1]));
        var curve = new AnimationCurve(keys.ToArray());
        if (prop == "m_IsActive")
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
            }
        AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, t, prop), curve);
    }
    static void PosX(AnimationClip c, string p, params float[] fv) => Curve(c, p, typeof(Transform), "m_LocalPosition.x", fv);
    static void PosY(AnimationClip c, string p, params float[] fv) => Curve(c, p, typeof(Transform), "m_LocalPosition.y", fv);
    static void RotZ(AnimationClip c, string p, params float[] fv) => Curve(c, p, typeof(Transform), "localEulerAnglesRaw.z", fv);
    static void ScX(AnimationClip c, string p, params float[] fv) => Curve(c, p, typeof(Transform), "m_LocalScale.x", fv);
    static void ScY(AnimationClip c, string p, params float[] fv) => Curve(c, p, typeof(Transform), "m_LocalScale.y", fv);
    static void Active(AnimationClip c, string p, params float[] fv) => Curve(c, p, typeof(GameObject), "m_IsActive", fv);

    const string BODY = "Body", HEAD = "Body/Head", CAP = "Body/Head/Cap", EYES = "Body/Head/Eyes",
        MOUTH = "Body/Head/Mouth", ARM = "Body/Arm", ARM2 = "Body/Arm_2", LEG = "Leg", LEG2 = "Leg_2";

    static AnimationClip NewClip(string folder, string name, bool loop)
    {
        Directory.CreateDirectory(folder);
        string p = folder + "/" + name + ".anim";
        AssetDatabase.DeleteAsset(p);
        var c = new AnimationClip { frameRate = 60 };
        AssetDatabase.CreateAsset(c, p);
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(c, st);
        return c;
    }

    // Лицо: dir = 0 — сбоку, 1 — вниз (лицом к нам), 2 — вверх (спиной)
    static void Face(AnimationClip c, int dir, float end)
    {
        float x = dir == 0 ? P_EYES.x : 0f;
        float act = dir == 2 ? 0f : 1f;
        PosX(c, EYES, 0, x, end, x); PosX(c, MOUTH, 0, x, end, x);
        Active(c, EYES, 0, act, end, act); Active(c, MOUTH, 0, act, end, act);
    }

    static void Breath(AnimationClip c)
    {
        float b = P_BODY.y, h = P_HEAD.y, cp = P_CAP.y;
        PosY(c, BODY, 0, b, 15, b - 0.02f, 30, b);
        ScX(c, BODY, 0, 1, 15, 1.05f, 30, 1); ScY(c, BODY, 0, 1, 15, 0.95f, 30, 1);
        PosY(c, HEAD, 0, h, 8, h - 0.03f, 22, h + 0.02f, 30, h);
        PosY(c, CAP, 0, cp, 8, cp + 0.02f, 22, cp - 0.01f, 30, cp);
        RotZ(c, ARM, 0, 0, 8, 8, 22, -5, 30, 0); RotZ(c, ARM2, 0, 0, 8, -8, 22, 5, 30, 0);
    }
    static void LegsStill(AnimationClip c, float end)
    {
        PosX(c, LEG, 0, P_LEG.x, end, P_LEG.x); PosX(c, LEG2, 0, -P_LEG.x, end, -P_LEG.x);
        PosY(c, LEG, 0, P_LEG.y, end, P_LEG.y); PosY(c, LEG2, 0, P_LEG.y, end, P_LEG.y);
    }
    static void RunSide(AnimationClip c, float stride)
    {
        float b = P_BODY.y;
        PosX(c, LEG, 0, -stride, 15, stride, 30, -stride); PosX(c, LEG2, 0, stride, 15, -stride, 30, stride);
        PosY(c, LEG, 0, P_LEG.y, 30, P_LEG.y); PosY(c, LEG2, 0, P_LEG.y, 30, P_LEG.y);
        PosY(c, BODY, 0, b, 5, b - 0.04f, 10, b, 15, b, 20, b - 0.04f, 25, b, 30, b);
        ScX(c, HEAD, 0, 1, 5, 1.03f, 10, 1, 15, 1, 20, 1.03f, 25, 1, 30, 1);
        ScY(c, HEAD, 0, 1, 5, 0.97f, 10, 1, 15, 1, 20, 0.97f, 25, 1, 30, 1);
        RotZ(c, ARM, 0, 20, 15, -20, 30, 20); RotZ(c, ARM2, 0, -20, 15, 20, 30, -20);
    }
    static void WalkVertical(AnimationClip c)
    {
        float b = P_BODY.y;
        PosX(c, LEG, 0, P_LEG.x, 30, P_LEG.x); PosX(c, LEG2, 0, -P_LEG.x, 30, -P_LEG.x);
        PosY(c, LEG, 0, 0.08f, 15, 0.17f, 30, 0.08f); PosY(c, LEG2, 0, 0.17f, 15, 0.08f, 30, 0.17f);
        PosY(c, BODY, 0, b, 7, b - 0.03f, 15, b, 22, b - 0.03f, 30, b);
        RotZ(c, ARM, 0, 12, 15, -12, 30, 12); RotZ(c, ARM2, 0, 12, 15, -12, 30, 12);
    }

    [MenuItem("Методичка/Шаги/Анимации")]
    public static void MakeClips()
    {
        // ----- Упражнение 1 -----
        string f = ANIM + "/Platformer";
        var idle = NewClip(f, "Idle", true); Breath(idle); LegsStill(idle, 30);
        var run = NewClip(f, "Run", true); RunSide(run, 0.22f);
        var jump = NewClip(f, "Jump", false);
        PosX(jump, LEG, 0, -0.20f, 30, -0.20f); PosY(jump, LEG, 0, 0.08f, 30, 0.14f);
        PosX(jump, LEG2, 0, 0.20f, 30, 0.20f); PosY(jump, LEG2, 0, 0.08f, 30, 0.14f);
        RotZ(jump, BODY, 0, 8, 30, 15);
        PosY(jump, ARM, 0, P_ARM.y + 0.02f, 30, P_ARM.y + 0.10f); PosY(jump, ARM2, 0, P_ARM.y + 0.02f, 30, P_ARM.y + 0.10f);
        var take = NewClip(f, "TakeOff", false);
        ScX(take, BODY, 0, 0.92f, 6, 0.92f); ScY(take, BODY, 0, 1.08f, 6, 1.08f); PosY(take, BODY, 0, P_BODY.y + 0.02f, 6, P_BODY.y + 0.02f);
        var land = NewClip(f, "Landing", false);
        ScX(land, BODY, 0, 1, 5, 1.12f, 10, 1); ScY(land, BODY, 0, 1, 5, 0.88f, 10, 1);
        PosY(land, BODY, 0, P_BODY.y, 5, P_BODY.y - 0.02f, 10, P_BODY.y);

        // ----- Упражнение 5A (вид сверху) -----
        f = ANIM + "/TopDown";
        var wD = NewClip(f, "Walk_Down", true); WalkVertical(wD); Face(wD, 1, 30);
        var wU = NewClip(f, "Walk_Up", true); WalkVertical(wU); Face(wU, 2, 30);
        var wS = NewClip(f, "Walk_Side", true); RunSide(wS, 0.16f); Face(wS, 0, 30);
        foreach (var (n, d) in new[] { ("Idle_Down", 1), ("Idle_Up", 2), ("Idle_Side", 0) })
        { var c = NewClip(f, n, true); Breath(c); LegsStill(c, 30); Face(c, d, 30); }

        // ----- Упражнение 5B (вид сбоку) -----
        f = ANIM + "/SideView";
        var iS = NewClip(f, "Idle_Side", true); Breath(iS); LegsStill(iS, 30);
        var wS2 = NewClip(f, "Walk_Side", true); RunSide(wS2, 0.16f);
        AssetDatabase.SaveAssets();
    }

    static AnimationClip Clip(string p) => AssetDatabase.LoadAssetAtPath<AnimationClip>(ANIM + "/" + p + ".anim");

    static AnimatorStateTransition T(AnimatorState a, AnimatorState b, string param, AnimatorConditionMode mode, float th, float dur, bool exit = false)
    {
        var t = a.AddTransition(b); t.hasExitTime = exit; t.exitTime = 1; t.duration = dur;
        if (param != null) t.AddCondition(mode, th, param);
        return t;
    }

    [MenuItem("Методичка/Шаги/Animator Controller'ы")]
    public static void MakeControllers()
    {
        // Платформер
        string p = ANIM + "/Platformer/PlatformerPlayer.controller"; AssetDatabase.DeleteAsset(p);
        var ac = AnimatorController.CreateAnimatorControllerAtPath(p);
        ac.AddParameter("isRunning", AnimatorControllerParameterType.Bool);
        ac.AddParameter("isJumping", AnimatorControllerParameterType.Bool);
        ac.AddParameter("takeoff", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle", new Vector3(300, 0)); sIdle.motion = Clip("Platformer/Idle");
        var sRun = sm.AddState("Run", new Vector3(600, 0)); sRun.motion = Clip("Platformer/Run");
        var sTake = sm.AddState("TakeOff", new Vector3(300, 160)); sTake.motion = Clip("Platformer/TakeOff");
        var sJump = sm.AddState("Jump", new Vector3(560, 160)); sJump.motion = Clip("Platformer/Jump");
        var sLand = sm.AddState("Landing", new Vector3(820, 160)); sLand.motion = Clip("Platformer/Landing");
        sm.defaultState = sIdle;
        T(sIdle, sRun, "isRunning", AnimatorConditionMode.If, 0, 0.1f);
        T(sRun, sIdle, "isRunning", AnimatorConditionMode.IfNot, 0, 0.1f);
        var any = sm.AddAnyStateTransition(sTake); any.duration = 0; any.hasExitTime = false; any.canTransitionToSelf = false;
        any.AddCondition(AnimatorConditionMode.If, 0, "takeoff");
        T(sTake, sJump, "isJumping", AnimatorConditionMode.If, 0, 0.1f);
        T(sJump, sLand, "isJumping", AnimatorConditionMode.IfNot, 0, 0.05f);
        T(sLand, sIdle, "isRunning", AnimatorConditionMode.IfNot, 0, 0.1f, true);
        T(sLand, sRun, "isRunning", AnimatorConditionMode.If, 0, 0.1f, true);

        // Вид сверху: два Blend Tree
        p = ANIM + "/TopDown/TopDownPlayer.controller"; AssetDatabase.DeleteAsset(p);
        ac = AnimatorController.CreateAnimatorControllerAtPath(p);
        ac.AddParameter("MoveX", AnimatorControllerParameterType.Float);
        ac.AddParameter("MoveY", AnimatorControllerParameterType.Float);
        ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var idleState = ac.CreateBlendTreeInController("Idle", out BlendTree idleTree, 0);
        var walkState = ac.CreateBlendTreeInController("Walk", out BlendTree walkTree, 0);
        foreach (var (tree, pre) in new[] { (idleTree, "Idle_"), (walkTree, "Walk_") })
        {
            tree.blendType = BlendTreeType.SimpleDirectional2D;
            tree.blendParameter = "MoveX"; tree.blendParameterY = "MoveY";
            tree.AddChild(Clip("TopDown/" + pre + "Down"), new Vector2(0, -1));
            tree.AddChild(Clip("TopDown/" + pre + "Up"), new Vector2(0, 1));
            tree.AddChild(Clip("TopDown/" + pre + "Side"), new Vector2(1, 0));
        }
        sm = ac.layers[0].stateMachine;
        var arr = sm.states;
        for (int i = 0; i < arr.Length; i++)
            arr[i].position = arr[i].state == idleState ? new Vector3(300, 0) : new Vector3(600, 0);
        sm.states = arr;
        sm.defaultState = idleState;
        T(idleState, walkState, "Speed", AnimatorConditionMode.Greater, 0.01f, 0.1f);
        T(walkState, idleState, "Speed", AnimatorConditionMode.Less, 0.01f, 0.1f);

        // Вид сбоку
        p = ANIM + "/SideView/SideViewPlayer.controller"; AssetDatabase.DeleteAsset(p);
        ac = AnimatorController.CreateAnimatorControllerAtPath(p);
        ac.AddParameter("isWalking", AnimatorControllerParameterType.Bool);
        sm = ac.layers[0].stateMachine;
        var a1 = sm.AddState("Idle_Side", new Vector3(300, 0)); a1.motion = Clip("SideView/Idle_Side");
        var a2 = sm.AddState("Walk_Side", new Vector3(600, 0)); a2.motion = Clip("SideView/Walk_Side");
        sm.defaultState = a1;
        T(a1, a2, "isWalking", AnimatorConditionMode.If, 0, 0.1f);
        T(a2, a1, "isWalking", AnimatorConditionMode.IfNot, 0, 0.1f);
        AssetDatabase.SaveAssets();
    }

    // ======================= ОБЩЕЕ ДЛЯ СЦЕН =======================
    static GameObject Spr(string name, Sprite s, Vector2 pos, string layer, int order, Transform parent = null)
    {
        var g = new GameObject(name);
        if (parent) g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingLayerName = layer; r.sortingOrder = order;
        return g;
    }

    static GameObject BuildCharacter(Vector2 at, string layer = "Player")
    {
        var p = new GameObject("Player"); p.transform.position = at;
        var body = Spr("Body", S("Character/body"), P_BODY, layer, -1, p.transform);
        var head = Spr("Head", S("Character/head"), P_HEAD, layer, 0, body.transform);
        Spr("Cap", S("Character/cap"), P_CAP, layer, 1, head.transform);
        Spr("Eyes", S("Character/eyes"), P_EYES, layer, 1, head.transform);
        Spr("Mouth", S("Character/mouth"), P_MOUTH, layer, 1, head.transform);
        Spr("Arm", S("Character/arm"), P_ARM, layer, -2, body.transform);
        var a2 = Spr("Arm_2", S("Character/arm"), new Vector2(-P_ARM.x, P_ARM.y), layer, -2, body.transform);
        a2.GetComponent<SpriteRenderer>().flipX = true;
        Spr("Leg", S("Character/leg"), P_LEG, layer, -2, p.transform);
        var l2 = Spr("Leg_2", S("Character/leg"), new Vector2(-P_LEG.x, P_LEG.y), layer, -2, p.transform);
        l2.GetComponent<SpriteRenderer>().flipX = true;
        return p;
    }

    static Rigidbody2D Body2D(GameObject g, float gravity)
    {
        var rb = g.AddComponent<Rigidbody2D>();
        rb.gravityScale = gravity; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        return rb;
    }

    static Camera Cam(Color bg, float size, Vector3 pos)
    {
        var g = new GameObject("Main Camera"); g.tag = "MainCamera"; g.transform.position = pos;
        var c = g.AddComponent<Camera>(); c.orthographic = true; c.orthographicSize = size;
        c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = bg;
        g.AddComponent<AudioListener>();
        return c;
    }

    static void GlobalLight()
    {
        var t = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
        if (t == null) return;   // проект без URP — свет не нужен
        var g = new GameObject("Global Light 2D");
        var l = g.AddComponent(t);
        var prop = t.GetProperty("lightType");
        if (prop != null) prop.SetValue(l, Enum.Parse(prop.PropertyType, "Global"));
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    static void SaveScene(UnityEngine.SceneManagement.Scene sc, string name)
    {
        Directory.CreateDirectory(SCN);
        EditorSceneManager.SaveScene(sc, SCN + "/" + name + ".unity");
    }

    // ======================= СЦЕНА 1: ПЛАТФОРМЕР =======================
    [MenuItem("Методичка/Шаги/Сцена Platformer")]
    public static void ScenePlatformer() => ScenePlatformer(PhysMat());
    static void ScenePlatformer(PhysicsMaterial2D nf)
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = Cam(Hex("78B4F0"), 3.5f, new Vector3(0, 0, -10));
        GlobalLight();
        var level = new GameObject("Level");
        var ground = Spr("Ground", S("Platformer/ground"), new Vector2(0, -3.12f), "Player", -10, level.transform);
        var gr = ground.GetComponent<SpriteRenderer>(); gr.drawMode = SpriteDrawMode.Tiled; gr.size = new Vector2(40, 0.76f);
        var gbc = ground.AddComponent<BoxCollider2D>(); gbc.autoTiling = true; gbc.size = new Vector2(40, 0.76f);
        ground.layer = 6;
        var blocks = new List<(string, Vector2)> {
            ("block_solid", new Vector2(3, -2.24f)),
            ("block_crate", new Vector2(6, -2.24f)), ("block_crate", new Vector2(7, -2.24f)), ("block_crate", new Vector2(7, -1.24f)),
            ("block_crate", new Vector2(8, -2.24f)), ("block_crate", new Vector2(8, -1.24f)), ("block_crate", new Vector2(8, -0.24f)),
            ("block_brick", new Vector2(12, -0.74f)), ("block_question", new Vector2(13, -0.74f)), ("block_coin", new Vector2(14, -0.74f)), ("block_brick", new Vector2(15, -0.74f)),
            ("pipe_green", new Vector2(18, -2.24f)) };
        int k = 0;
        foreach (var (s, pos) in blocks)
        {
            var b = Spr(k == 0 ? "Block" : "Block (" + k + ")", S("Platformer/" + s), pos, "Player", -10, level.transform);
            b.AddComponent<BoxCollider2D>(); b.layer = 6; k++;
        }
        var p = BuildCharacter(new Vector2(-1, -2.5f));
        var feet = new GameObject("FeetPos"); feet.transform.SetParent(p.transform, false);
        var cc = p.AddComponent<CapsuleCollider2D>(); cc.direction = CapsuleDirection2D.Vertical;
        cc.offset = new Vector2(0, 0.69f); cc.size = new Vector2(0.9f, 1.38f); cc.sharedMaterial = nf;
        Body2D(p, 3);
        var an = p.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ANIM + "/Platformer/PlatformerPlayer.controller");
        var pc = p.AddComponent<PlayerController>();
        pc.feetPos = feet.transform; pc.whatIsGround = 1 << 6;
        var cf = cam.gameObject.AddComponent<CameraFollow>(); cf.target = p.transform; cf.followY = false;
        SaveScene(sc, "Platformer");
    }

    // ======================= СЦЕНА 2: ВИД СВЕРХУ (5A) =======================
    [MenuItem("Методичка/Шаги/Сцена TopDown")]
    public static void SceneTopDown() => SceneTopDown(PhysMat());
    static void SceneTopDown(PhysicsMaterial2D nf)
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = Cam(Hex("9BD36B"), 5f, new Vector3(0, 0, -10));
        GlobalLight();
        var world = new GameObject("World");
        var trees = new[] { ("tree_01", -4f, 2f), ("tree_02", 3f, 3f), ("tree_03", 6f, -1f), ("tree_04", -6f, -2.5f),
                            ("tree_03", -1.5f, 5f), ("tree_01", 8.5f, 3.5f), ("tree_02", -8.5f, 1.5f), ("tree_04", 1.5f, -5.5f) };
        foreach (var (s, x, y) in trees)
        {
            var t = Spr(s, S("TopDown/" + s), new Vector2(x, y), "Player", 0, world.transform);
            var bc = t.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.4f, 0.25f); bc.offset = new Vector2(0, 0.12f);
            t.AddComponent<YSort>();
        }
        var rocks = new[] { ("rock_02", -2f, -1f), ("rock_01", 1.5f, -2f), ("rock_08", 4f, -3.5f), ("rock_06", -3f, 3.5f),
                            ("rock_03", 5.5f, 1.5f), ("rock_05", -6f, 0.5f), ("rock_04", -4.5f, -4f), ("rock_07", 7.5f, -3f) };
        foreach (var (s, x, y) in rocks)
        {
            var r = Spr(s, S("TopDown/" + s), new Vector2(x, y), "Background", 0, world.transform);
            var w = r.GetComponent<SpriteRenderer>().sprite.bounds.size.x;
            var bc = r.AddComponent<BoxCollider2D>(); bc.size = new Vector2(w * 0.8f, 0.3f); bc.offset = new Vector2(0, 0.15f);
        }
        var p = BuildCharacter(Vector2.zero);
        Body2D(p, 0);
        var box = p.AddComponent<BoxCollider2D>(); box.size = new Vector2(0.6f, 0.3f); box.offset = new Vector2(0, 0.15f); box.sharedMaterial = nf;
        var an = p.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ANIM + "/TopDown/TopDownPlayer.controller");
        p.AddComponent<TopDownController>();
        var sg = p.AddComponent<SortingGroup>(); sg.sortingLayerName = "Player";
        p.AddComponent<YSort>();
        var cf = cam.gameObject.AddComponent<CameraFollow>(); cf.target = p.transform; cf.followY = true;
        SaveScene(sc, "TopDown");
    }

    // ======================= СЦЕНА 3: ВИД СБОКУ (5B) =======================
    [MenuItem("Методичка/Шаги/Сцена SideView")]
    public static void SceneSideView() => SceneSideView(PhysMat());
    static void SceneSideView(PhysicsMaterial2D nf)
    {
        var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = Cam(Hex("9CDDFB"), 1.875f, new Vector3(-3.33f, 0, -10));
        GlobalLight();
        var bg = new GameObject("Background");
        var layers = new[] { ("Sky", "sky", "Background", -30, 1f), ("Clouds", "clouds", "Background", -20, 0.8f),
                             ("Trees_Far", "bg_trees", "Background", -10, 0.5f), ("Ground", "ground_long", "Ground", 0, 0f),
                             ("Foreground", "fg_tree_rocks", "Foreground", 0, -0.3f) };
        foreach (var (n, s, l, o, f) in layers)
        {
            var g = Spr(n, S("SideView/" + s), Vector2.zero, l, o, bg.transform);
            if (f != 0f) { var px = g.AddComponent<Parallax>(); px.cam = cam.transform; px.factor = f; }
        }
        // Невидимые коллайдеры: земля и стены по краям уровня
        var col = new GameObject("Colliders");
        var gc = new GameObject("GroundCollider"); gc.transform.SetParent(col.transform); gc.layer = 6;
        gc.transform.position = new Vector2(0, -1.6f);
        var gbc = gc.AddComponent<BoxCollider2D>(); gbc.size = new Vector2(13.4f, 0.7f);
        foreach (var x in new[] { -6.9f, 6.9f })
        {
            var w = new GameObject(x < 0 ? "WallLeft" : "WallRight"); w.transform.SetParent(col.transform);
            w.transform.position = new Vector2(x, 0); w.AddComponent<BoxCollider2D>().size = new Vector2(0.5f, 6f);
        }
        var p = BuildCharacter(new Vector2(-5f, -1.2f));
        var cc = p.AddComponent<CapsuleCollider2D>(); cc.direction = CapsuleDirection2D.Vertical;
        cc.offset = new Vector2(0, 0.69f); cc.size = new Vector2(0.9f, 1.38f); cc.sharedMaterial = nf;
        Body2D(p, 3);
        var an = p.AddComponent<Animator>();
        an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(ANIM + "/SideView/SideViewPlayer.controller");
        p.AddComponent<SideViewController>();
        var sg = p.AddComponent<SortingGroup>(); sg.sortingLayerName = "Player";
        var cf = cam.gameObject.AddComponent<CameraFollow>(); cf.target = p.transform; cf.followY = false;
        cf.useLimits = true; cf.minX = -3.33f; cf.maxX = 3.33f;
        SaveScene(sc, "SideView");
    }

    // ======================= БИЛДЫ =======================
    [MenuItem("Методичка/2. Собрать билды (Windows x64)", priority = 2)]
    public static void Builds()
    {
        string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));
        PlayerSettings.companyName = "Metodichka";
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.resizableWindow = true;
        Build("Platformer_TopDown", SCN + "/TopDown.unity", root);
        Build("Platformer_SideView", SCN + "/SideView.unity", root);
        EditorUtility.RevealInFinder(root);
    }

    static void Build(string name, string scene, string root)
    {
        PlayerSettings.productName = name;
        var opt = new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = Path.Combine(root, name, name + ".exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var rep = BuildPipeline.BuildPlayer(opt);
        Debug.Log("Билд " + name + ": " + rep.summary.result + ", " + rep.summary.totalSize / (1024 * 1024) + " МБ");
        File.WriteAllText(Path.Combine(root, name, "README.txt"), Readme(name), new System.Text.UTF8Encoding(true));
    }

    static string Readme(string name)
    {
        bool top = name.Contains("TopDown");
        return "Название: " + name + (top ? " (упражнение 5A, вид сверху)" : " (упражнение 5B, вид сбоку)") + "\r\n" +
               "Unity версия: " + Application.unityVersion + "\r\n" +
               "Платформа: Windows x64, окно 1280×720\r\n" +
               "Управление: " + (top ? "WASD или стрелки — ходьба в 8 направлениях" : "A/D или стрелки влево/вправо — ходьба") + "\r\n" +
               "Выход: Alt+F4 (или закрыть окно)\r\n" +
               "Как запустить: распаковать папку целиком, запустить " + name + ".exe\r\n" +
               "Важно: рядом с .exe должны лежать папка " + name + "_Data и UnityPlayer.dll — не удаляйте их.\r\n";
    }
}
#endif
