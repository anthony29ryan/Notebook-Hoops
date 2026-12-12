using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static UIKit;

public enum Mode { Title, Levels, Settings, ExitConfirm, Play, Paused, Done, Over }
enum B { None, Spawn, Ready, Fly, In }

// Notebook Hoops. Ball/hoop physics are custom kinematics in design px (960x540, y down) to match the HTML prototype exactly.
public class Game : MonoBehaviour
{
    public static Game I;
    const float G = 1800, REST_Y = 430, BR = 22, BALL_SCALE = 0.344f;
    struct Lv { public string name, tip; public float speed; public bool pause, eraser, wind, tiny; }
    static readonly Lv[] Lvls = {
        new Lv{name="Warm-up", tip="Drag the ball back and let go.", speed=0},
        new Lv{name="On the move", tip="Time your shot. The hoop is moving!", speed=130},
        new Lv{name="Speed up", tip="Faster now, and it likes to stop and turn.", speed=210, pause=true},
        new Lv{name="Eraser block", tip="Watch out for the eraser!", speed=170, eraser=true},
        new Lv{name="Windy page", tip="The wind pushes your ball. Aim upwind.", speed=170, wind=true},
        new Lv{name="Tiny hoop", tip="Smaller rim. Steady hands.", speed=170, tiny=true},
    };

    [Serializable] class Save { public int unlocked = 1, best, vol = 80, music = 75, fx = 100, resW, resH; public int[] stars = new int[7]; public bool muted, full = true; }
    const string KEY = "notebookHoops.v1";
    Save sv;

    // run state
    Mode mode; int level; bool endless;
    int baskets, shotsLeft, shotsFired, score, streak, tier, page; bool cleanRun, newBestShown;
    // ball
    B bs; float bx, by, vx, vy, bt, vy0, spin, spawnT, spawnDelay, landT, ballA, endDelay; int pending; bool rimHit, blocked, scoredShot, dragging;
    Vector2 dragStart, pull; float firstX;
    // hoop / obstacles
    float hx = 480, hdir = 1, pauseT, shake, netK, hs = 1, ex = 180, edir = 1, wind, windT, t;
    bool reverseAfter;

    // world
    Camera cam; Transform hoop, netPivot; SpriteRenderer ball, shadow, eraser, track, band, ring;
    SpriteRenderer[] dots = new SpriteRenderer[11]; Transform worldPlay;
    // ui
    Canvas canvas; RectTransform stage;
    RectTransform pTitle, pLevels, pSettings, pExit, pHud, pPause, pDone, pOver, hudLevel, hudEndless;
    Text powerTxt, dragHint, windTxt, tipTitle, tipBody;
    RectTransform note, windBox; Image[] boxes = new Image[5], checks = new Image[5], shotIcons = new Image[3];
    float[] checkT = new float[5];
    Text eScore, eBest, eSpeed, ePage, badgeTxt, badgeSub; Image badge;
    Image muteIcon, paper; float wipeT = -1, noteT;
    Text doneTitle, doneInfo, doneHint, overInfo; Button doneNext; Text doneNextTxt; Image[] doneStars = new Image[3];
    Image[] overBoxes = new Image[5], overChecks = new Image[5]; float panelAge, doneAge;
    class VolRow { public Image fill; public Text val; public float w, h; public Func<int> get; public bool master; }
    List<VolRow> vols = new List<VolRow>(); List<Image> ticks = new List<Image>(); List<Image> lockables = new List<Image>();
    Text[] cardStars = new Text[6]; Text bestTxt;
    class PopItem { public Text tx; public float age, x, y; }
    List<PopItem> pops = new List<PopItem>(); List<Image> confetti = new List<Image>(); List<Vector3> cvel = new List<Vector3>(); List<float> cspin = new List<float>();
    Dictionary<string, AudioSource> sfxSrc = new Dictionary<string, AudioSource>(); AudioSource bgm, windSrc; Transform audioRoot, worldRoot; Text fsTxt, resTxt; List<Vector2Int> resList = new List<Vector2Int>(); int resIdx; 
    Vector2 clickPos;

    static Vector3 W(float x, float y) => new Vector3((x - 480) / 100f, (270 - y) / 100f, 0);

    // ---------- setup ----------
    void Awake()
    {
        // Objects baked into the saved scene (see Tools > Notebook Hoops > Bake Hierarchy Preview) are replaced by the live ones.
        ClearBaked();
        Setup(false);
    }

    // Removes the preview objects (root objects named like the ones Setup creates, other than this GameManager).
    void ClearBaked()
    {
        foreach (var r in gameObject.scene.GetRootGameObjects())
            if (r.name == "Audio" || r.name == "World" || r.name == "UI Canvas") DestroyImmediate(r);
    }

    // Editor-only: build everything once so the Hierarchy window shows the full structure without pressing Play.
    public void BakePreview()
    {
        ClearBaked();
        Setup(true);
        foreach (var go in new[] { audioRoot.gameObject, worldRoot.gameObject, canvas.gameObject }) go.AddComponent<BakedPreview>();
    }

    void Setup(bool preview)
    {
        I = this;
        sv = preview ? new Save() : JsonUtility.FromJson<Save>(PlayerPrefs.GetString(KEY, "")) ?? new Save();
        if (sv.stars == null || sv.stars.Length < 7) sv.stars = new int[7];
        LoadFonts();
        cam = Camera.main; cam.orthographic = true; cam.transform.position = new Vector3(0, 0, -10);
        cam.backgroundColor = H("#E9E8E4"); cam.clearFlags = CameraClearFlags.SolidColor;
        BuildAudio(preview);
        if (!preview)
        {
            InitDisplay();
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
        BuildWorld(); BuildUI();
        if (preview) { Go(Mode.Title); return; }
        ApplyVolume(); RefreshDisplay();
        var cur = Resources.Load<Texture2D>("NotebookHoops/cursor/cursor"); if (cur) Cursor.SetCursor(cur, new Vector2(5, 4), CursorMode.Auto);
        Go(Mode.Title);
        gameObject.AddComponent<DevShots>();
    }

    // One child object per sound, each with its clip assigned, so the Hierarchy shows which audio is used where.
    AudioSource Src(string name, string clip, bool loop = false)
    {
        var go = new GameObject(name); go.transform.SetParent(audioRoot, false);
        var a = go.AddComponent<AudioSource>(); a.playOnAwake = false; a.loop = loop;
        a.clip = Resources.Load<AudioClip>("NotebookHoops/audio/" + clip); return a;
    }

    void BuildAudio(bool preview)
    {
        audioRoot = new GameObject("Audio").transform;
        bgm = Src("Music (bgm)", "bgm", true); windSrc = Src("Wind Loop (sfx_wind)", "sfx_wind", true);
        foreach (var n in new[] { "click", "shoot", "land", "block", "rim", "miss", "win", "lose" })
            sfxSrc[n] = Src("SFX " + n + " (sfx_" + n + ")", "sfx_" + n);
        if (!preview && bgm.clip) bgm.Play();
    }

    // Dev hook for DevShots: jump to a screen.
    public void Dev(int k)
    {
        if (k == 1) Go(Mode.Levels); else if (k == 2) Go(Mode.Settings); else if (k == 3) SetPaused(true);
        else if (k == 4) { Begin(2); baskets = 5; shotsLeft = 2; Finish(); }
        else if (k == 5) { Begin(2); baskets = 3; Lose(); }
        else if (k == 6) Go(Mode.ExitConfirm);
    }

    // The handoff's 12px aim dot goes soft when scaled up; draw a crisp anti-aliased one at the same world size (0.06 units).
    static Sprite dotSpr;
    static Sprite CrispDot()
    {
        if (dotSpr) return dotSpr;
        const int N = 128; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
        var c = new Color32[N * N];
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2f, N / 2f));
                c[y * N + x] = new Color(0.137f, 0.208f, 0.541f, Mathf.Clamp01(N / 2f - d));
            }
        t.SetPixels32(c); t.Apply();
        return dotSpr = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), N / 0.06f, 0, SpriteMeshType.FullRect);
    }

    SpriteRenderer SR(string spr, Transform parent, int order, float x = 0, float y = 0, string nice = null)
    {
        var go = new GameObject(Label(spr, nice)); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(x, y, 0);
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = spr == "fx/aim_dot" ? CrispDot() : S(spr); r.sortingOrder = order; return r;
    }

    Transform Group(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

    void BuildWorld()
    {
        var root = worldRoot = new GameObject("World").transform;
        var back = Group("Notebook Page", root);
        var bg = SR("ui/paper_tile_64", back, -100, 0, 0, "Paper"); bg.drawMode = SpriteDrawMode.Tiled; bg.size = new Vector2(40, 24);
        var m = SR("ui/margin_line", back, -99, -4.1f, 0, "Margin Line"); m.drawMode = SpriteDrawMode.Tiled; m.size = new Vector2(0.02f, 24);
        foreach (float py in new[] { 150f, 300f, 450f }) SR("ui/punch_hole", back, -99, 0, 0, "Punch Hole").transform.position = W(35, py + 11);
        SR("ui/coffee_ring", back, -98, 0, 0, "Coffee Ring").transform.position = W(900, 500);

        hoop = Group("Hoop", root);
        SR("sprites/hoop_backboard", hoop, 0, 0, -0.5f, "Backboard");
        SR("sprites/hoop_rim_back", hoop, 1, 0, -0.94f, "Rim (back)");
        netPivot = Group("Net Pivot", hoop); netPivot.localPosition = new Vector3(0, -0.96f, 0);
        SR("sprites/hoop_net", netPivot, 4, 0, -0.23f, "Net");
        SR("sprites/hoop_rim_front", hoop, 5, 0, -0.94f, "Rim (front)");

        ball = SR("sprites/ball_256", root, 3, 0, 0, "Ball"); shadow = SR("sprites/ball_shadow", root, -50, 0, 0, "Ball Shadow");
        worldPlay = Group("Gameplay Only", root);
        eraser = SR("sprites/eraser", worldPlay, 2, 0, 0, "Eraser"); eraser.transform.rotation = Quaternion.Euler(0, 0, 4);
        track = SR("fx/dash_segment", worldPlay, -10, 0, 0, "Hoop Track"); track.drawMode = SpriteDrawMode.Tiled; track.size = new Vector2(6.8f, 0.04f);
        track.transform.position = new Vector3(0.2f, 1.24f, 0);
        band = SR("fx/dash_segment", worldPlay, 7, 0, 0, "Drag Band"); band.drawMode = SpriteDrawMode.Tiled; band.size = new Vector2(1, 0.04f);
        ring = SR("fx/aim_dot", worldPlay, 7, 0, 0, "Aim Ring"); ring.transform.localScale = Vector3.one * 2.5f;
        for (int i = 0; i < dots.Length; i++) { dots[i] = SR("fx/aim_dot", worldPlay, 7, 0, 0, "Aim Dot " + (i + 1)); }
    }

    RectTransform Panel(string name, float delay = -1)
    {
        var r = R(stage, name, 0, 0, 960, 540);
        if (delay >= 0) { var bp = r.anchoredPosition; r.gameObject.AddComponent<CanvasGroup>(); var a = r.gameObject.AddComponent<Appear>(); a.delay = delay; a.baseP = bp; a.Apply(); }
        return r;
    }

    Image Tint(Transform p, float a = 0.12f) { var im = Img(p, "ui/score_box", 0, 0, 960, 540); im.sprite = null; im.color = new Color(0.137f, 0.208f, 0.541f, a); im.raycastTarget = true; return im; }

    Button Circle(Transform p, float x, float y, float d, Action a, string icon = null, string label = null, float lsize = 30)
    {
        var im = Img(p, "ui/button_circle", x, y, d, d);
        if (icon != null) Img(im.transform, icon, 0, 0, d, d);
        if (label != null) T(im.transform, label, 0, 0, d, d, lsize, Ink, false, TextAnchor.MiddleCenter);
        return Wire(im, 0, a);
    }

    // Volume row from the design: [label] (-) [hatched bar, draggable] (+) value. Sizes in design px.
    void VolumeRow(Transform p, float x, float y, float d, float barW, float barH, float bd, float gap, float font, float valW, string label, float labelW, Func<int> get, Action<int> set, bool master = false)
    {
        var vr = new VolRow { w = barW - 2 * bd, get = get, master = master };
        if (label != null) { T(p, label, x, y, labelW, d, font, Ink, false, TextAnchor.MiddleLeft); x += labelW + gap; }
        Circle(p, x, y, d, () => set(Mathf.Max(0, get() - 10) / 10 * 10), null, "−", font * 1.1f); x += d + gap;
        float by = y + (d - barH) / 2;
        var back = Img(p, "ui/score_box", x + bd, by + bd, barW - 2 * bd, barH - 2 * bd); back.sprite = null; back.color = Color.white;
        var ol = back.gameObject.AddComponent<Outline>(); ol.effectColor = Ink; ol.effectDistance = new Vector2(bd * 2, bd * 2);
        var f = Img(p, "ui/hatch_orange_tile", x + bd, by + bd, barW - 2 * bd, barH - 2 * bd, false, true);
        f.rectTransform.pivot = new Vector2(0, 0.5f); f.rectTransform.anchoredPosition = new Vector2((x + bd) * 2, -(by + barH / 2) * 2);
        vr.fill = f; vr.h = (barH - 2 * bd) * 2;
        var hit = Img(p, "ui/score_box", x, y, barW, d); hit.sprite = null; hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true;
        hit.gameObject.AddComponent<SliderDrag>().onValue = v => { set(Mathf.RoundToInt(v * 100)); };
        x += barW + gap;
        Circle(p, x, y, d, () => set(Mathf.Min(100, get() / 10 * 10 + 10)), null, "+", font * 1.1f); x += d + gap;
        vr.val = T(p, "", x, y, valW, d, font, Ink, false, TextAnchor.MiddleLeft);
        vols.Add(vr);
    }

    Image CheckBox(Transform p, float x, float y, float size, float gap, string label, float font)
    {
        var box = Img(p, "ui/score_box", x, y, size, size); box.raycastTarget = true;
        var tick = Img(box.transform, "ui/check", 0, 0, size, size);
        T(p, label, x + size + gap, y, 300, size, font, Ink, false, TextAnchor.MiddleLeft);
        var b = box.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => { Sfx("click"); ToggleMute(); });
        ticks.Add(tick); return tick;
    }

    void BuildUI()
    {
        var cgo = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var cs = cgo.GetComponent<CanvasScaler>(); cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080); cs.matchWidthOrHeight = 0.5f;
        stage = new GameObject("UI Stage (960x540 design space)", typeof(RectTransform)).GetComponent<RectTransform>();
        stage.SetParent(cgo.transform, false); stage.sizeDelta = new Vector2(1920, 1080);

        // ---- Title ----
        pTitle = Panel("Title");
        var tt = R(pTitle, "titleText", 110, 44, 560, 230); tt.localRotation = Quaternion.Euler(0, 0, 3);
        T(tt, "Notebook", 0, 0, 560, 100, 80, Ink, true); T(tt, "Hoops", 0, 82, 560, 130, 104, Orange, true);
        Img(tt, "ui/title_underline", 6, 206, 290, 14);
        var play = Sticky_(pTitle, 116, 300, 190, 64, 0);
        T(play.transform, "Play", 0, 0, 190, 64, 38, Ink, false, TextAnchor.MiddleCenter);
        Wire(play, -2, () => Go(Mode.Levels));
        Btn(pTitle, "Settings", 116, 380, 140, 46, 26, 0, 1, () => Go(Mode.Settings));
        Btn(pTitle, "Exit", 116, 438, 140, 46, 26, 0, -1, () => Go(Mode.ExitConfirm));
        T(pTitle, "drag + release to shoot · P pause · M mute", 520, 506, 420, 28, 20, InkMuted, false, TextAnchor.MiddleRight);

        // ---- Level select ----
        pLevels = Panel("Levels");
        var lh = R(pLevels, "h", 110, 26, 500, 60); lh.localRotation = Quaternion.Euler(0, 0, 1.5f);
        T(lh, "Pick a level", 0, 0, 500, 60, 44, Ink, true);
        Btn(pLevels, "← back", 808, 34, 112, 36, 24, 0, 0, () => Go(Mode.Title));
        float[] rots = { -1.5f, 1, -0.5f, 1.5f, -1, 0.5f };
        for (int i = 0; i < 6; i++)
        {
            int n = i + 1;
            var card = Img(pLevels, "ui/index_card_9slice", 110 + (i % 3) * 256, 104 + (i / 3) * 138, 230, 118, true);
            card.gameObject.AddComponent<CanvasGroup>(); lockables.Add(card);
            var cs2 = card.gameObject.AddComponent<Shadow>(); cs2.effectColor = new Color(0.137f, 0.208f, 0.541f, 0.133f); cs2.effectDistance = new Vector2(4, -8);
            T(card.transform, n.ToString(), 14, 8, 60, 34, 28, Ink, true);
            T(card.transform, Lvls[i].name, 14, 46, 210, 26, 22, Ink);
            cardStars[i] = T(card.transform, "", 14, 73, 200, 24, 20, Orange);
            Wire(card, rots[i], () => { if (n <= sv.unlocked) Begin(n); });
        }
        var end = Img(pLevels, "ui/sticky_note_9slice", 110, 384, 742, 90, true);
        SoftShadow(end.rectTransform, 2, 6, 12, 0.133f);
        T(end.transform, "Endless ∞", 22, 15, 400, 36, 34, Ink, true);
        T(end.transform, "Chain baskets for a multiplier. A miss resets your score.", 22, 51, 620, 24, 20, Ink);
        bestTxt = T(end.transform, "", 560, 30, 160, 30, 24, Ink, false, TextAnchor.MiddleRight);
        Wire(end, -0.6f, () => Begin(0));

        // ---- Settings ----
        pSettings = Panel("Settings");
        var sh = R(pSettings, "h", 110, 26, 500, 60); sh.localRotation = Quaternion.Euler(0, 0, 1.5f);
        T(sh, "Settings", 0, 0, 500, 60, 44, Ink, true);
        Btn(pSettings, "← back", 808, 34, 112, 36, 24, 0, 0, () => Go(Mode.Title));
        Func<int> mg = () => sv.muted ? 0 : sv.vol;
        VolumeRow(pSettings, 110, 108, 42, 260, 14, 2, 14, 28, 100, "Master", 120, mg, SetVol, true);
        VolumeRow(pSettings, 110, 162, 42, 260, 14, 2, 14, 28, 100, "Music", 120, () => sv.music, v => { sv.music = Mathf.Clamp(v, 0, 100); ApplyVolume(); });
        VolumeRow(pSettings, 110, 216, 42, 260, 14, 2, 14, 28, 100, "Effects", 120, () => sv.fx, v => { sv.fx = Mathf.Clamp(v, 0, 100); ApplyVolume(); });
        CheckBox(pSettings, 110, 276, 36, 14, "Mute everything", 28);
        T(pSettings, "(or press M)", 345, 280, 200, 30, 22, InkMuted);
        T(pSettings, "Display", 110, 340, 120, 46, 28, Ink, false, TextAnchor.MiddleLeft);
        var fsB = Btn(pSettings, "", 244, 340, 200, 46, 26, 0, 0, () => { sv.full = !sv.full; ApplyDisplay(); });
        fsTxt = fsB.GetComponentInChildren<Text>();
        T(pSettings, "Resolution", 110, 398, 130, 46, 28, Ink, false, TextAnchor.MiddleLeft);
        Btn(pSettings, "◀", 244, 398, 46, 46, 22, 0, 0, () => StepRes(-1));
        resTxt = T(pSettings, "", 296, 398, 180, 46, 26, Ink, false, TextAnchor.MiddleCenter);
        Btn(pSettings, "▶", 482, 398, 46, 46, 22, 0, 0, () => StepRes(1));

        // ---- Exit confirm ----
        pExit = Panel("Exit", 0f); Tint(pExit);
        var en = Sticky_(pExit, 310, 150, 340, 190, 0);
        T(en.transform, "Leave the game?", 0, 30, 340, 50, 34, Ink, true, TextAnchor.MiddleCenter);
        Btn(en.transform, "Stay", 36, 110, 120, 50, 28, 0, 0, () => Go(Mode.Title));
        Btn(en.transform, "Exit", 184, 110, 120, 50, 28, 1, 0, QuitGame);

        // ---- HUD ----
        pHud = Panel("HUD");
        Circle(pHud, 14, 22, 42, () => SetPaused(true), "ui/icon_pause");
        muteIcon = Circle(pHud, 14, 74, 42, ToggleMute, "ui/icon_sound").transform.GetChild(0).GetComponent<Image>();
        hudLevel = Panel("lvl"); hudLevel.SetParent(pHud, false);
        T(hudLevel, "Score:", 92, 24, 100, 36, 30, Ink);
        for (int i = 0; i < 5; i++)
        {
            boxes[i] = Img(hudLevel, "ui/score_box", 172 + i * 32, 24, 26, 26);
            checks[i] = Img(boxes[i].transform, "ui/check", 0, 0, 26, 26);
        }
        T(hudLevel, "Shots:", 700, 24, 100, 34, 26, Ink);
        for (int i = 0; i < 3; i++) shotIcons[i] = Img(hudLevel, "sprites/ball_256", 784 + i * 28, 28, 22, 22);
        var tag = Img(hudLevel, "ui/button_outline_9slice", 92, 64, 250, 32, true);
        T(tag.transform, "drag back, let go to shoot", 0, 0, 250, 32, 18, Ink, false, TextAnchor.MiddleCenter);
        var nt = Sticky_(hudLevel, 320, 52, 320, 72, 0, 90, 60, 18, -4); note = nt.rectTransform; note.pivot = new Vector2(.5f, 1);
        nt.raycastTarget = false;
        tipTitle = T(nt.transform, "", 0, 10, 320, 28, 28, Ink, false, TextAnchor.MiddleCenter);
        tipBody = T(nt.transform, "", 0, 40, 320, 21, 19, Ink, false, TextAnchor.MiddleCenter);

        hudEndless = Panel("end"); hudEndless.SetParent(pHud, false);
        T(hudEndless, "score", 92, 10, 100, 28, 22, Ink);
        eScore = T(hudEndless, "0", 92, 28, 130, 70, 60, Orange, true);
        eBest = T(hudEndless, "best: 0", 92, 98, 140, 26, 20, InkMuted);
        badge = Img(hudEndless, "ui/multiplier_badge", 226, 22, 74, 74);
        badgeTxt = T(badge.transform, "×2", 0, 0, 74, 74, 32, Red, true, TextAnchor.MiddleCenter);
        badgeSub = T(badge.transform, "", -10, 76, 94, 22, 18, Red, false, TextAnchor.MiddleCenter);
        eSpeed = T(hudEndless, "speed 1", 660, 18, 280, 34, 26, Ink, false, TextAnchor.MiddleRight);
        T(hudEndless, "a miss resets your score", 640, 52, 300, 26, 18, InkMuted, false, TextAnchor.MiddleRight);
        ePage = T(hudEndless, "page 1", 800, 504, 140, 28, 20, InkMuted, false, TextAnchor.MiddleRight);

        windBox = R(pHud, "wind", 760, 466, 180, 36);
        windTxt = T(windBox, "wind →→", 0, 0, 100, 36, 24, InkMuted, false, TextAnchor.MiddleLeft);
        for (int i = 0; i < 3; i++) Img(windBox, "sprites/wind_squiggle", 100, 4 + i * 10, 42, 10).name = "sq";

        dragHint = T(pHud, "drag me back ↓", 0, 0, 160, 30, 22, Red, false, TextAnchor.MiddleCenter);
        powerTxt = T(pHud, "", 0, 0, 120, 28, 20, Ink);

        // ---- Pause ----
        pPause = Panel("Pause", 0f); Tint(pPause);
        var ps = Sticky_(pPause, 300, 100, 360, 341, -1.5f, 150, 70, 22, 3, true);
        T(ps.transform, "Paused", 0, 24, 360, 50, 50, Ink, true, TextAnchor.MiddleCenter);
        Btn(ps.transform, "Resume", 70, 86, 220, 41, 28, 1, 0, () => SetPaused(false));
        Btn(ps.transform, "Restart level", 70, 139, 220, 39, 26, 0, 0, () => Begin(endless ? 0 : level));
        Btn(ps.transform, "Exit to menu", 70, 190, 220, 39, 26, 0, 0, () => Go(Mode.Levels));
        VolumeRow(ps.transform, 36, 245, 34, 90, 10, 1.5f, 10, 22, 40, "sound", 48, mg, SetVol, true);
        CheckBox(ps.transform, 127, 291, 26, 10, "mute (M)", 22);

        // ---- Level complete ----
        pDone = Panel("Done", 0.35f); Tint(pDone, 0.078f);
        var dn = Sticky_(pDone, 270, 122, 420, 296, 0, 175, 70, 22, -3, true);
        doneTitle = T(dn.transform, "", 0, 26, 420, 42, 42, Ink, true, TextAnchor.MiddleCenter);
        for (int i = 0; i < 3; i++) doneStars[i] = Img(dn.transform, "ui/star_filled", 110 + i * 70, 82, 60, 60);
        doneInfo = T(dn.transform, "", 0, 156, 420, 28, 24, Ink, false, TextAnchor.MiddleCenter);
        doneHint = T(dn.transform, "press space to continue", 0, 196, 420, 22, 19, InkMuted, false, TextAnchor.MiddleCenter);
        Btn(dn.transform, "Menu", 33, 234, 86, 36, 24, 0, 0, () => Go(Mode.Levels));
        Btn(dn.transform, "Retry", 133, 234, 90, 36, 24, 0, 0, () => Begin(level));
        doneNext = Btn(dn.transform, "Next level →", 237, 234, 150, 36, 24, 1, 0, NextLevel);
        doneNextTxt = doneNext.GetComponentInChildren<Text>();

        // ---- Out of shots ----
        pOver = Panel("Over", 0.35f); Tint(pOver, 0.078f);
        var oc = Img(pOver, "ui/score_box", 272, 121, 416, 298); oc.sprite = null; oc.color = Color.white; oc.raycastTarget = true;
        var osh = oc.gameObject.AddComponent<Shadow>(); osh.effectColor = new Color(0.137f, 0.208f, 0.541f, 0.133f); osh.effectDistance = new Vector2(6, -16);
        var oo = oc.gameObject.AddComponent<Outline>(); oo.effectColor = Ink; oo.effectDistance = new Vector2(4, 4);
        T(oc.transform, "Out of shots!", -2, 24, 420, 46, 46, Ink, true, TextAnchor.MiddleCenter);
        for (int i = 0; i < 5; i++) { overBoxes[i] = Img(oc.transform, "ui/score_box", 121 + i * 36, 84, 30, 30); overChecks[i] = Img(overBoxes[i].transform, "ui/check", 0, 0, 30, 30); }
        overInfo = T(oc.transform, "", -2, 128, 420, 30, 26, Ink, false, TextAnchor.MiddleCenter);
        var tip = T(oc.transform, "Tip: pull further back for a higher shot, and lead the moving hoop.", 32, 172, 352, 46, 20, InkMuted, false, TextAnchor.UpperCenter);
        tip.horizontalOverflow = HorizontalWrapMode.Wrap;
        Btn(oc.transform, "Menu", 76, 236, 100, 38, 26, 0, 0, () => Go(Mode.Levels));
        Btn(oc.transform, "Try again", 192, 236, 148, 38, 26, 1, 0, () => Begin(level));

        // page-turn sheet (endless)
        paper = Img(stage, "ui/score_box", 0, 0, 960, 540); paper.sprite = null; paper.color = Paper; paper.gameObject.SetActive(false);
        var pol = paper.gameObject.AddComponent<Shadow>(); pol.effectColor = new Color(0, 0, 0, .25f); pol.effectDistance = new Vector2(-16, 0);

        // confetti pool
        string[] cf = { "star", "sparkle", "dot", "check", "squiggle" };
        Color[] pal = { H("#E0662A"), H("#DD3333"), H("#23358A"), H("#5B7FD6"), H("#E0A31A") };
        for (int i = 0; i < 60; i++)
        {
            var c = Img(stage, "fx/confetti_" + cf[i % 5], 0, 0, 24, 24); c.color = pal[i % 5]; c.gameObject.SetActive(false);
            confetti.Add(c); cvel.Add(Vector3.zero); cspin.Add(0);
        }
    }

    // ---------- flow ----------
    public void Sfx(string n)
    {
        if (sfxSrc.TryGetValue(n, out var a) && a.clip) a.PlayOneShot(a.clip);
    }

    void Go(Mode m)
    {
        mode = m; panelAge = 0;
        bool inGame = m == Mode.Play || m == Mode.Paused || m == Mode.Done || m == Mode.Over;
        pTitle.gameObject.SetActive(m == Mode.Title || m == Mode.ExitConfirm);
        pLevels.gameObject.SetActive(m == Mode.Levels); pSettings.gameObject.SetActive(m == Mode.Settings);
        pExit.gameObject.SetActive(m == Mode.ExitConfirm); pHud.gameObject.SetActive(inGame);
        pPause.gameObject.SetActive(m == Mode.Paused); pDone.gameObject.SetActive(m == Mode.Done); pOver.gameObject.SetActive(m == Mode.Over);
        bool world = inGame || m == Mode.Title || m == Mode.ExitConfirm;
        ball.enabled = shadow.enabled = world; hoop.gameObject.SetActive(world); worldPlay.gameObject.SetActive(inGame);
        if (!inGame) { bs = B.None; paper.gameObject.SetActive(false); wipeT = -1; }
        if (m != Mode.Done) foreach (var c in confetti) c.gameObject.SetActive(false);
        if (m == Mode.Levels) RefreshCards();
        if (m != Mode.Play && windSrc) windSrc.Stop();
        RefreshVol();
    }

    public void Begin(int lvl)
    {
        level = lvl; endless = lvl == 0;
        baskets = score = streak = tier = shotsFired = 0; shotsLeft = 3; page = 1; cleanRun = true; newBestShown = false;
        hx = 480; hdir = 1; pauseT = shake = netK = 0; wind = 0; windT = 0; ex = endless ? 180 : 480; edir = 1; pending = 0;
        foreach (var p in pops) if (p.tx) Destroy(p.tx.gameObject); pops.Clear();
        hudLevel.gameObject.SetActive(!endless); hudEndless.gameObject.SetActive(endless);
        if (!endless) { tipTitle.text = $"Level {lvl} · {Lvls[lvl - 1].name}"; tipBody.text = Lvls[lvl - 1].tip; noteT = 0; }
        firstX = 480; SpawnBall(true);
        Go(Mode.Play); RefreshHud();
    }

    void NextLevel() { if (level >= 6) Begin(0); else Begin(level + 1); }
    void SetPaused(bool p) { if (mode == Mode.Play && p) Go(Mode.Paused); else if (mode == Mode.Paused && !p) Go(Mode.Play); }
    void ToggleMute() { sv.muted = !sv.muted; ApplyVolume(); }
    void SetVol(int v) { sv.vol = Mathf.Clamp(v, 0, 100); sv.muted = false; ApplyVolume(); }
    void QuitGame() { Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    void InitDisplay()
    {
        var seen = new HashSet<Vector2Int>();
        foreach (var r in Screen.resolutions) { var v = new Vector2Int(r.width, r.height); if (v.x >= 800 && seen.Add(v)) resList.Add(v); }
        if (resList.Count == 0) resList.Add(new Vector2Int(1920, 1080));
        resList.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        var cur = sv.resW > 0 ? new Vector2Int(sv.resW, sv.resH) : new Vector2Int(Screen.width, Screen.height);
        resIdx = 0; float best = float.MaxValue;
        for (int i = 0; i < resList.Count; i++) { float d = (resList[i] - cur).sqrMagnitude; if (d < best) { best = d; resIdx = i; } }
        if (sv.resW > 0 && !Application.isEditor) Screen.SetResolution(resList[resIdx].x, resList[resIdx].y, sv.full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        RefreshDisplay();
    }
    void StepRes(int d) { resIdx = (resIdx + d + resList.Count) % resList.Count; ApplyDisplay(); }
    void ApplyDisplay()
    {
        var r = resList[resIdx]; sv.resW = r.x; sv.resH = r.y; SaveNow();
        Screen.SetResolution(r.x, r.y, sv.full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        RefreshDisplay();
    }
    void RefreshDisplay() { if (fsTxt) fsTxt.text = sv.full ? "Fullscreen" : "Windowed"; if (resTxt) resTxt.text = resList[resIdx].x + " × " + resList[resIdx].y; }

    void SaveNow() { PlayerPrefs.SetString(KEY, JsonUtility.ToJson(sv)); PlayerPrefs.Save(); }

    void ApplyVolume()
    {
        AudioListener.volume = sv.muted ? 0 : sv.vol / 100f; // amplitude v/100 == 20*log10(v/100) dB
        foreach (var a in sfxSrc.Values) a.volume = sv.fx / 100f; bgm.volume = 0.4f * sv.music / 100f; windSrc.volume = 0.5f * sv.fx / 100f;
        SaveNow(); RefreshVol();
    }

    void RefreshVol()
    {
        foreach (var v in vols)
        {
            v.fill.rectTransform.sizeDelta = new Vector2(v.w * 2 * v.get() / 100f, v.h);
            v.val.text = v.master && sv.muted ? "muted" : v.get() + "%";
        }
        foreach (var t in ticks) t.enabled = sv.muted;
        if (muteIcon) muteIcon.sprite = S(sv.muted ? "ui/icon_muted" : "ui/icon_sound");
    }

    void RefreshCards()
    {
        for (int i = 0; i < 6; i++)
        {
            bool open = i + 1 <= sv.unlocked;
            lockables[i].GetComponent<CanvasGroup>().alpha = open ? 1 : 0.45f;
            int st = sv.stars[i + 1];
            cardStars[i].text = open ? new string('★', st) + new string('☆', 3 - st) : "locked";
        }
        bestTxt.text = "best " + sv.best;
    }

    void RefreshHud()
    {
        if (endless)
        {
            eScore.text = score.ToString(); eBest.text = "best: " + sv.best; eSpeed.text = "speed " + (tier + 1); ePage.text = "page " + page;
            badge.gameObject.SetActive(streak >= 2); badgeTxt.text = "×" + Mathf.Min(5, streak); badgeSub.text = streak + " in a row";
        }
        else
        {
            for (int i = 0; i < 5; i++) checks[i].gameObject.SetActive(i < baskets);
            for (int i = 0; i < 3; i++) shotIcons[i].color = new Color(1, 1, 1, i < 3 - shotsLeft ? 0.18f : 1);
        }
    }

    // ---------- ball ----------
    float evel; float restX = 480; // where the ball spawns; the level-4 eraser parks above it
    void SpawnBall(bool first)
    {
        bx = first ? 480 : UnityEngine.Random.Range(170f, 790f); restX = bx; by = 560; bs = B.Spawn; spawnT = 0; ballA = 1; dragging = false;
        rimHit = blocked = scoredShot = false; spin = 0;
    }

    bool Tiny => endless ? streak >= 30 : Lvls[level - 1].tiny;
    float WF => endless ? 90 : 280; // wind push; harder in levels (and no wind in the aim line there)
    float HSpeed => endless ? 110 + 28 * tier : Lvls[level - 1].speed;
    bool HPause => endless ? tier >= 2 : Lvls[level - 1].pause;
    bool HEraser => endless ? tier >= 3 : Lvls[level - 1].eraser;
    bool HWind => endless ? tier >= 4 : Lvls[level - 1].wind;
    float RimY => 150 + 94 * hs;

    Vector2 Pointer2Design(Vector2 sp)
    {
        var w = cam.ScreenToWorldPoint(new Vector3(sp.x, sp.y, 10));
        return new Vector2(w.x * 100 + 480, 270 - w.y * 100);
    }

    static Vector2 LaunchVel(Vector2 d) => new Vector2(-d.x * 8.2f * 0.6f, -d.y * 8.2f);

    bool Launch(Vector2 d)
    {
        var v = LaunchVel(d);
        if (d.magnitude <= 25 || v.y >= -300) return false;
        vx = v.x; vy = v.y; vy0 = vy; bt = 0; bs = B.Fly; shotsFired++; RefreshHud();
        return true;
    }

    // Dev hooks (DevShots): scripted drag/release and state peeks.
    bool devHold;
    public bool DevReady => mode == Mode.Play && bs == B.Ready;
    public float DevBallX => bx;
    public float DevHoopX => hx;
    public string DevState => $"mode={mode} lvl={level} baskets={baskets} shots={shotsLeft} score={score} streak={streak} tier={tier} bs={bs}";
    public void DevDrag(Vector2 d) { devHold = true; dragging = true; dragStart = Vector2.zero; pull = Vector2.ClampMagnitude(d, 150); }
    public void DevRelease() { devHold = false; dragging = false; Launch(pull); }
    public void DevEndless(int st, int sc, int ti) { Begin(0); streak = st; score = sc; tier = ti; RefreshHud(); }


    void UpdateBall(float dt)
    {
        var ptr = Pointer.current;
        if (bs == B.Spawn)
        {
            spawnT += dt / 0.35f; by = Mathf.LerpUnclamped(560, REST_Y, EaseOutBack(Mathf.Clamp01(spawnT)));
            if (spawnT >= 1) { by = REST_Y; bs = B.Ready; landT = 0.2f; Sfx("land"); }
        }
        if (landT > 0) landT -= dt;
        float s = 1, rx = bx, ry = by;
        if (bs == B.Ready && ptr != null && !devHold)
        {
            var p = Pointer2Design(ptr.position.ReadValue());
            if (ptr.press.wasPressedThisFrame && Vector2.Distance(p, new Vector2(bx, by)) < 90) { dragging = true; dragStart = p; }
            if (dragging)
            {
                // the cursor can't leave a fullscreen screen, so boost the drag when there isn't 150px of room below the grab point
                float room = Mathf.Max(50f, 536f - dragStart.y);
                pull = Vector2.ClampMagnitude((p - dragStart) * Mathf.Clamp(150f / room, 1f, 3f), 150);
                if (ptr.press.wasReleasedThisFrame || !ptr.press.isPressed)
                {
                    dragging = false; Launch(pull);
                }
            }
        }
        if (bs == B.Fly || bs == B.In)
        {
            bt += dt; vy += G * dt; if (bs == B.Fly) vx += wind * WF * dt;
            float py = by;
            if (bs == B.In) { bx = Mathf.Lerp(bx, hx, Mathf.Min(1, 10 * dt)); } else bx += vx * dt;
            by += vy * dt; spin += 600 * Mathf.Sign(vx == 0 ? 1 : vx) * dt;
            float pr = Mathf.Min(1, bt / (-vy0 / G));
            s = 1 - 0.4f * (1 - (1 - pr) * (1 - pr));
            if (bs == B.Fly)
            {
                if (HEraser && vy < 0 && Mathf.Abs(by - 330) <= 36 && Mathf.Abs(bx - ex) <= 70)
                { vy = Mathf.Abs(vy) * 0.3f; blocked = true; Sfx("block"); Pop("blocked!", Red, 34, true, bx, 300); }
                if (vy > 0 && py < RimY && by >= RimY)
                {
                    float dx = bx - hx, r = BR * s;
                    if (Mathf.Abs(dx) <= 40 * hs - 0.25f * r) Basket();
                    else if (Mathf.Abs(dx) <= 52 * hs + 0.5f * r)
                    { vy = -Mathf.Abs(vy) * 0.42f; vx = Mathf.Sign(dx == 0 ? 1 : dx) * 170; shake = 1; rimHit = true; Sfx("rim"); Debug.Log($"[NH] rim dx={dx:F1}"); }
                }
                if (by > 620 || bx < -60 || bx > 1020) Miss();
            }
            else
            {
                ballA = 1 - Mathf.Clamp01((by - RimY - 50) / 70f);
                if (by > RimY + 120) { bs = B.None; EndShot(); }
            }
        }
        // render
        float sx = 1, sy = 1;
        if (landT > 0) { float k = landT / 0.2f; sx = 1 + 0.14f * k; sy = 1 - 0.14f * k; }
        if (dragging && bs == B.Ready) { rx = bx + pull.x * 0.45f; ry = by + pull.y * 0.45f; }
        ball.transform.position = W(rx, ry);
        ball.transform.localScale = new Vector3(BALL_SCALE * s * sx, BALL_SCALE * s * sy, 1);
        ball.transform.rotation = Quaternion.Euler(0, 0, -spin);
        ball.color = new Color(1, 1, 1, ballA);
        ball.sortingOrder = (bs == B.Fly && vy < 0) ? 6 : 3;
        float h = Mathf.Clamp01((REST_Y - ry) / 400f);
        shadow.transform.position = W(rx, 448); shadow.transform.localScale = Vector3.one * (1 - 0.6f * h);
        shadow.color = new Color(1, 1, 1, bs == B.None ? 0 : 1 - 0.7f * h);
        UpdateAim(rx, ry);
    }

    void UpdateAim(float rx, float ry)
    {
        bool on = dragging && bs == B.Ready;
        band.enabled = ring.enabled = on; foreach (var d in dots) d.enabled = false;
        powerTxt.gameObject.SetActive(on);
        dragHint.gameObject.SetActive(bs == B.Ready && shotsFired == 0 && !dragging);
        if (dragHint.gameObject.activeSelf)
            dragHint.rectTransform.anchoredPosition = new Vector2(bx * 2, -(by - 60 + Mathf.Sin(t * 5) * 6) * 2);
        if (!on) return;
        var a = W(bx, by); var b = W(rx, ry);
        band.transform.position = (a + b) / 2; band.size = new Vector2(Vector3.Distance(a, b), 0.04f);
        band.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
        ring.transform.position = a;
        powerTxt.text = "power " + Mathf.RoundToInt(pull.magnitude / 150f * 100) + "%";
        powerTxt.rectTransform.anchoredPosition = new Vector2((rx + 34 + 60) * 2, -(ry - 14 + 14) * 2);
        var v = LaunchVel(pull); int n = endless ? 4 : Mathf.Max(4, 11 - level);
        for (int i = 1; i <= n && i <= dots.Length; i++)
        {
            float tt = 0.06f * i;
            dots[i - 1].enabled = true;
            dots[i - 1].transform.position = W(rx + v.x * tt + 0.5f * (endless ? wind : 0) * WF * tt * tt, ry + v.y * tt + 0.5f * G * tt * tt);
            dots[i - 1].color = new Color(1, 1, 1, 1 - (float)i / (n + 2));
        }
    }

    void Basket()
    {
        bs = B.In; vx = 0; scoredShot = true; netK = 1; Sfx("shoot"); Debug.Log($"[NH] basket dx={bx - hx:F1}");
        bool clean = !rimHit && !blocked;
        Pop(clean ? "Swish!" : "Nice!", clean ? Red : Orange, 44, true, hx, RimY - 60);
        if (endless)
        {
            streak++; int pts = Mathf.Min(5, streak); score += pts; Pop("+" + pts, Orange, 34, true, hx, RimY - 10);
            int nt = streak / 5; if (nt > tier) { tier = nt; Pop("speed up!", Ink, 36, true, 480, 200); }
            if (score > sv.best) { sv.best = score; SaveNow(); if (!newBestShown && sv.best > 0) { newBestShown = true; if (score > 1) Pop("new best!", Orange, 34, true, 480, 250); } }
            if (streak % 10 == 0) { page++; wipeT = 0; paper.gameObject.SetActive(true); }
        }
        else { checkT[baskets] = 0.3f; baskets++; }
        RefreshHud();
    }

    void Miss()
    {
        bs = B.None; Sfx("miss"); Debug.Log($"[NH] miss x={bx:F0}");
        Pop("miss…", InkFaint, 30, false, Mathf.Clamp(bx, 100, 860), Mathf.Min(by, 460) - 20);
        if (endless)
        {
            if (score > 0 || streak > 0) Pop("score reset!", Red, 34, true, 480, 220);
            score = streak = tier = 0; RefreshHud();
        }
        else { cleanRun = false; shotsLeft--; RefreshHud(); }
        EndShot();
    }

    void EndShot()
    {
        if (!endless)
        {
            if (baskets >= 5) { pending = 1; endDelay = 0.4f; return; }
            if (shotsLeft == 0) { pending = 2; endDelay = 0.6f; return; }
        }
        spawnDelay = 0.3f; pending = 3;
    }

    // ---------- hoop & obstacles ----------
    void UpdateHoop(float dt)
    {
        hs = Tiny ? 0.72f : 1f;
        float spd = HSpeed;
        if (pauseT > 0) { pauseT -= dt; if (pauseT <= 0 && UnityEngine.Random.value < 0.4f) hdir = -hdir; }
        else
        {
            if (spd > 0 && HPause && UnityEngine.Random.value < dt * 0.5f) pauseT = UnityEngine.Random.Range(0.35f, 0.75f);
            hx += hdir * spd * dt;
            if (hx < 220) { hx = 220; hdir = 1; } else if (hx > 760) { hx = 760; hdir = -1; }
        }
        SetHoop(hx, 150);
        bool er = HEraser; eraser.enabled = er; track.enabled = spd > 0;
        if (er) { if (endless) { ex += edir * 150 * dt; if (ex < 180) { ex = 180; edir = 1; } else if (ex > 780) { ex = 780; edir = -1; } } else ex = Mathf.SmoothDamp(ex, Mathf.Clamp(hx + (restX >= hx ? 1 : -1) * Mathf.Clamp(Mathf.Abs(restX - hx) * 0.5f, 45f, 130f), 100, 860), ref evel, 0.45f, 320f, dt); eraser.transform.position = W(ex, 330); } // levels: glides after the hoop, halfway between hoop and ball, never over the ball
        bool wn = HWind; windBox.gameObject.SetActive(wn);
        if (wn)
        {
            windT -= dt; if (windT <= 0 || wind == 0) { windT = endless ? 4 : 2.5f; wind = new[] { -2, -1, 1, 2 }[UnityEngine.Random.Range(0, 4)]; }
            string ar = wind < 0 ? "←" : "→"; windTxt.text = "wind " + (Mathf.Abs(wind) > 1 ? ar + ar : ar);
            int i = 0;
            foreach (Transform c in windBox) if (c.name == "sq") { var rt = (RectTransform)c; rt.anchoredPosition = new Vector2((112 + 21 + ((t * 25 * wind + i * 14) % 40 + 40) % 40) * 2, -(4 + i * 10 + 5) * 2); i++; }
        }
        else wind = 0;
        if (wn && mode == Mode.Play) { if (!windSrc.isPlaying && windSrc.clip) windSrc.Play(); } else if (windSrc.isPlaying) windSrc.Stop();
    }

    void SetHoop(float x, float top)
    {
        hoop.position = W(x, top); hoop.localScale = Vector3.one * hs;
        shake = Mathf.Max(0, shake - dt0 / 0.35f);
        hoop.rotation = Quaternion.Euler(0, 0, Mathf.Sin(70 * t) * shake * 10);
        netK = Mathf.Max(0, netK - 2.5f * dt0);
        netPivot.localScale = new Vector3(Mathf.Lerp(1, 0.88f, netK), Mathf.Lerp(1, 1.4f, netK), 1);
    }
    float dt0;

    // ---------- popups / confetti / ui anim ----------
    void Pop(string s, Color c, float size, bool marker, float x, float y)
    {
        var tx = T(stage, s, 0, 0, 300, 80, size, c, marker, TextAnchor.MiddleCenter);
        tx.transform.localRotation = Quaternion.Euler(0, 0, 6);
        pops.Add(new PopItem { tx = tx, x = Mathf.Clamp(x, 120, 840), y = y });
    }

    void UpdateFx(float dt)
    {
        for (int i = pops.Count - 1; i >= 0; i--)
        {
            var p = pops[i]; p.age += dt;
            if (p.age > 1.4f) { Destroy(p.tx.gameObject); pops.RemoveAt(i); continue; }
            float sc = p.age < 0.12f ? Mathf.Lerp(0.4f, 1.15f, p.age / 0.12f) : p.age < 0.25f ? Mathf.Lerp(1.15f, 1f, (p.age - 0.12f) / 0.13f) : 1f;
            p.tx.transform.localScale = Vector3.one * sc;
            ((RectTransform)p.tx.transform).anchoredPosition = new Vector2(p.x * 2, -(p.y - 28 * p.age) * 2);
            var c = p.tx.color; c.a = 1 - Mathf.Clamp01((p.age - 1f) / 0.4f); p.tx.color = c;
        }
        for (int i = 0; i < 5; i++) if (checkT[i] > 0)
            {
                checkT[i] -= dt; float k = Mathf.Clamp01(checkT[i] / 0.3f);
                checks[i].transform.localScale = Vector3.one * (1 + 0.4f * k);
            }
        if (wipeT >= 0)
        {
            wipeT += dt / 0.7f; float k = Mathf.Clamp01(wipeT); k = k * k * (3 - 2 * k);
            paper.rectTransform.anchoredPosition = new Vector2(960 + Mathf.Lerp(1920, -1920, k), -540);
            if (wipeT >= 1) { wipeT = -1; paper.gameObject.SetActive(false); }
        }
        if (endless && badge.gameObject.activeSelf) badge.transform.localScale = Vector3.one * (1 + 0.06f * Mathf.Sin(8 * t));
        if (!endless && mode != Mode.Title)
        {   // level note: drop in, then shrink out of the ball's way
            noteT += dt; float y = 0, sc = 1, rot = 1.5f;
            if (noteT < 0.55f) y = Mathf.LerpUnclamped(-150, 0, EaseOutBack(noteT / 0.55f));
            else if (noteT > 2.8f) { float k = Mathf.Clamp01((noteT - 2.8f) / 0.45f); k = k * k * (3 - 2 * k); y = -38 * k; sc = Mathf.Lerp(1, 0.7f, k); rot = Mathf.Lerp(1.5f, 0, k); }
            note.anchoredPosition = new Vector2((320 + 160) * 2, -(52 + y) * 2);
            note.localScale = Vector3.one * sc; note.localRotation = Quaternion.Euler(0, 0, rot);
        }
        if (mode == Mode.Done)
        {
            doneAge += dt;
            for (int i = 0; i < 3; i++)
            {
                float k = Mathf.Clamp01((doneAge - 0.7f - 0.25f * i) / 0.3f);
                doneStars[i].transform.localScale = Vector3.one * (k < 0.5f ? Mathf.Lerp(0, 1.3f, k / 0.5f) : Mathf.Lerp(1.3f, 1, (k - 0.5f) / 0.5f));
            }
            for (int i = 0; i < confetti.Count; i++)
            {
                var c = confetti[i]; if (!c.gameObject.activeSelf) continue;
                var v = cvel[i]; v.y += 520 * dt; cvel[i] = v;
                var rt = c.rectTransform; rt.anchoredPosition += new Vector2(v.x, -v.y) * dt * 2;
                rt.Rotate(0, 0, cspin[i] * dt);
            }
        }
    }

    void Confetti()
    {
        for (int i = 0; i < confetti.Count; i++)
        {
            var c = confetti[i]; c.gameObject.SetActive(true);
            c.rectTransform.anchoredPosition = new Vector2(480 * 2, -280 * 2);
            cvel[i] = new Vector3(UnityEngine.Random.Range(-380f, 380f), UnityEngine.Random.Range(-780f, -300f), 0);
            cspin[i] = UnityEngine.Random.Range(-300f, 300f);
        }
    }

    void Finish()
    {
        int lost = 3 - shotsLeft, st = lost == 0 ? 3 : lost == 1 ? 2 : 1;
        sv.stars[level] = Mathf.Max(sv.stars[level], st); sv.unlocked = Mathf.Max(sv.unlocked, Mathf.Min(6, level + 1));
        SaveNow(); Go(Mode.Done); doneAge = 0; Sfx("win"); Confetti();
        doneTitle.text = $"Level {level} cleared!"; doneInfo.text = $"{baskets} baskets · {lost} {(lost == 1 ? "miss" : "misses")}";
        doneNextTxt.text = level >= 6 ? "Endless →" : "Next level →";
        for (int i = 0; i < 3; i++) doneStars[i].color = new Color(1, 1, 1, i < st ? 1 : 0.2f);
    }

    void Lose()
    {
        Go(Mode.Over); Sfx("lose"); overInfo.text = $"{baskets} of 5 baskets";
        for (int i = 0; i < 5; i++) overChecks[i].gameObject.SetActive(i < baskets);
    }

    // ---------- main loop ----------
    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f); dt0 = dt;
        float aspect = cam.aspect; cam.orthographicSize = 2.7f * Mathf.Max(1, (16f / 9f) / aspect);
        var cr = (RectTransform)canvas.transform; stage.localScale = Vector3.one * Mathf.Min(cr.rect.width / 1920f, cr.rect.height / 1080f);
        stage.anchoredPosition = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.mKey.wasPressedThisFrame) ToggleMute();
            bool pk = kb.pKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;
            if (pk)
            {
                if (mode == Mode.Play) SetPaused(true); else if (mode == Mode.Paused) SetPaused(false);
                else if (mode == Mode.Levels || mode == Mode.Settings || mode == Mode.ExitConfirm) Go(Mode.Title);
            }
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)
            {
                if (mode == Mode.Title) Go(Mode.Levels);
                else if (mode == Mode.Paused) SetPaused(false);
                else if (mode == Mode.ExitConfirm) QuitGame();
                else if (mode == Mode.Done && panelAge > 0.6f) NextLevel();
                else if (mode == Mode.Over && panelAge > 0.6f) Begin(level);
            }
        }
        panelAge += Time.deltaTime;
        if (mode == Mode.Title || mode == Mode.ExitConfirm) { TitleAnim(); }
        if (mode == Mode.Play)
        {
            t += dt;
            UpdateHoop(dt); UpdateBall(dt);
            if (pending == 3) { spawnDelay -= dt; if (spawnDelay <= 0) { pending = 0; SpawnBall(false); } }
            else if (pending > 0 && pending < 3) { endDelay -= dt; if (endDelay <= 0) { int p = pending; pending = 0; if (p == 1) Finish(); else Lose(); } }
        }
        else if (mode == Mode.Paused) { /* frozen */ }
        if (mode != Mode.Title && mode != Mode.ExitConfirm) { }
        UpdateFx(dt);
    }

    void TitleAnim()
    {
        t += Time.deltaTime; hs = 1; shake = 0; netK = 0;
        dt0 = Time.deltaTime;
        SetHoop(815 + Mathf.Sin(1.3f * t) * 16, 60);
        float ph = (t % 1.1f) / 1.1f, hgt = 4 * ph * (1 - ph);      // parabola: 0 at contact, 1 at apex
        float y = 440 - 160 * hgt, k = 1 - Mathf.Clamp01(hgt * 6);   // squash near contact
        ball.transform.position = W(600, y); ball.color = Color.white; ball.sortingOrder = 3;
        ball.transform.localScale = new Vector3(BALL_SCALE * 2.5f * (1 + 0.14f * k), BALL_SCALE * 2.5f * (1 - 0.14f * k), 1);
        ball.transform.rotation = Quaternion.Euler(0, 0, -t * 220);
        shadow.transform.position = W(600, 490); shadow.transform.localScale = Vector3.one * 2.2f * (1 - 0.5f * hgt); shadow.color = new Color(1, 1, 1, 1 - 0.6f * hgt);
        dragHint.gameObject.SetActive(false);
    }
}
