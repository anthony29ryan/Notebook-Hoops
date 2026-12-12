using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Tiny uGUI builders. All coordinates are design px (960x540, origin top-left, y down); the Stage is 1920x1080 canvas px.
public static class UIKit
{
    public static Font Body, Marker;
    public static readonly Color Ink = H("#23358A"), InkMuted = H("#5A6AA8"), InkFaint = H("#8A93B8"),
        Orange = H("#E0662A"), Red = H("#DD3333"), Sticky = H("#FFE680"), Paper = H("#FBF8EF");

    public static Color H(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    // Hierarchy label that shows which asset an object uses: "Button Outline 9slice [ui/button_outline_9slice]".
    public static string Label(string spr, string nice = null)
    {
        if (nice == null)
        {
            var stem = spr.Substring(spr.LastIndexOf('/') + 1).Replace('_', ' ');
            nice = char.ToUpper(stem[0]) + stem.Substring(1);
        }
        return nice + " [" + spr + "]";
    }
    public static Sprite S(string p) => Resources.Load<Sprite>("NotebookHoops/" + p);

    // Optional fonts: drop PatrickHand.ttf / PermanentMarker.ttf into Resources/NotebookHoops/Fonts.
    public static void LoadFonts()
    {
        var fb = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Body = Resources.Load<Font>("NotebookHoops/Fonts/PatrickHand") ?? fb;
        Marker = Resources.Load<Font>("NotebookHoops/Fonts/PermanentMarker") ?? fb;
    }

    public static RectTransform R(Transform parent, string name, float x, float y, float w, float h)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0, 1);
        r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w * 2, h * 2);
        r.anchoredPosition = new Vector2((x + w / 2) * 2, -(y + h / 2) * 2);
        return r;
    }

    public static Image Img(Transform p, string spr, float x, float y, float w, float h, bool sliced = false, bool tiled = false, string nice = null)
    {
        var im = R(p, Label(spr, nice), x, y, w, h).gameObject.AddComponent<Image>();
        im.sprite = S(spr);
        im.raycastTarget = false;
        if (sliced || tiled) { im.type = sliced ? Image.Type.Sliced : Image.Type.Tiled; im.pixelsPerUnitMultiplier = 0.5f; } // 0.5 makes 1 texture px = 1 canvas px (borders scale by refPPU/(spritePPU*m))
        return im;
    }

    public static Text T(Transform p, string s, float x, float y, float w, float h, float size, Color c,
        bool marker = false, TextAnchor a = TextAnchor.UpperLeft)
    {
        var t = R(p, "Text \"" + (s.Length > 24 ? s.Substring(0, 24) + "…" : s) + "\"", x, y, w, h).gameObject.AddComponent<Text>();
        t.font = marker ? Marker : Body;
        t.text = s; t.fontSize = Mathf.RoundToInt(size * 2); t.color = c; t.alignment = a;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // style: 0 outline, 1 ink-filled, 2 sticky
    public static Button Btn(Transform p, string label, float x, float y, float w, float h, float size, int style, float rot, Action act)
    {
        string spr = style == 1 ? "ui/button_ink_9slice" : style == 2 ? "ui/sticky_note_9slice" : "ui/button_outline_9slice";
        var im = Img(p, spr, x, y, w, h, true);
        im.raycastTarget = true; im.name = "Button: " + label + " [" + spr + "]";
        T(im.transform, label, 0, 0, w, h, size, style == 1 ? Paper : Ink, false, TextAnchor.MiddleCenter);
        return Wire(im, rot, act);
    }

    public static Button Wire(Image im, float rot, Action act)
    {
        im.raycastTarget = true; rot = -rot; // design rotations are CSS (clockwise-positive)
        im.transform.localRotation = Quaternion.Euler(0, 0, rot);
        im.gameObject.AddComponent<Hov>().rot = rot;
        var b = im.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() => { Game.I.Sfx("click"); act(); });
        return b;
    }

    // Sticky note with the design's soft drop shadow and tape. Shadow numbers are CSS box-shadow (offset x/y, blur) in design px.
    public static Image Sticky_(Transform p, float x, float y, float w, float h, float rot,
        float tapeX = -999, float tapeW = 60, float tapeH = 18, float tapeRot = -4, bool big = false, bool tape = true)
    {
        var im = Img(p, "ui/sticky_note_9slice", x, y, w, h, true);
        im.raycastTarget = true; // block clicks behind the note
        im.transform.localRotation = Quaternion.Euler(0, 0, -rot);
        if (big) SoftShadow(im.rectTransform, 3, 10, 22, 0.2f); else SoftShadow(im.rectTransform, 0, 6, 12, 0.133f);
        if (tape)
        {
            if (tapeX < -900) tapeX = w / 2 - tapeW / 2;
            var t = Img(im.transform, "ui/tape", tapeX, -tapeH / 2, tapeW, tapeH, false, false, "Tape");
            t.transform.localRotation = Quaternion.Euler(0, 0, -tapeRot);
        }
        return im;
    }

    static Sprite soft;
    static Sprite SoftSprite()
    {
        if (soft) return soft;
        const int N = 64, B = 24;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        for (int yy = 0; yy < N; yy++) for (int xx = 0; xx < N; xx++)
            {
                float dx = Mathf.Max(B - xx, xx - (N - 1 - B), 0), dy = Mathf.Max(B - yy, yy - (N - 1 - B), 0);
                t.SetPixel(xx, yy, new Color(0, 0, 0, 1 - Mathf.SmoothStep(0, 1, Mathf.Sqrt(dx * dx + dy * dy) / B)));
            }
        t.Apply();
        return soft = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(B, B, B, B));
    }

    public static Image SoftShadow(RectTransform target, float ox, float oy, float blur, float alpha)
    {
        var r = new GameObject("Soft Shadow (procedural)", typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(target.parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(.5f, .5f);
        var im = r.gameObject.AddComponent<Image>();
        im.sprite = SoftSprite(); im.type = Image.Type.Sliced; im.color = new Color(0, 0, 0, alpha); im.raycastTarget = false;
        im.pixelsPerUnitMultiplier = 24f / (blur * 2); // 24 texture px of falloff = the blur radius in canvas px
        var f = r.gameObject.AddComponent<ShadowFollow>(); f.t = target; f.off = new Vector2(ox * 2, -oy * 2); f.expand = blur;
        r.SetSiblingIndex(target.GetSiblingIndex());
        return im;
    }

    public static float EaseOutBack(float t) { const float c = 1.70158f; t -= 1; return 1 + (c + 1) * t * t * t + c * t * t; }
}

// Hover: rotate to 0 and scale 1.06 over ~0.2s.
public class Hov : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float rot; bool over;
    public void OnPointerEnter(PointerEventData e) { over = true; }
    public void OnPointerExit(PointerEventData e) { over = false; }
    void OnDisable() { over = false; transform.localScale = Vector3.one; transform.localRotation = Quaternion.Euler(0, 0, rot); }
    void Update()
    {
        float k = 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * (over ? 1.06f : 1f), k);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(0, 0, over ? 0 : rot), k);
    }
}

// Overlay entrance: fade in after `delay` over 0.3s while sliding up 40 design px.
public class Appear : MonoBehaviour
{
    public float delay = 0.35f; public Vector2 baseP; public float age; RectTransform rt; CanvasGroup cg;
    void Awake() { rt = (RectTransform)transform; cg = GetComponent<CanvasGroup>(); }
    void OnEnable() { age = 0; Apply(); }
    void Update() { age += Time.deltaTime; Apply(); }
    public void Apply()
    {
        if (rt == null) return;
        float k = Mathf.Clamp01((age - delay) / 0.3f);
        cg.alpha = k;
        rt.anchoredPosition = baseP + new Vector2(0, -80 * (1 - k));
    }
}

// Keeps a soft shadow glued behind its note (position, rotation, scale and visibility).
public class ShadowFollow : MonoBehaviour
{
    public RectTransform t; public Vector2 off; public float expand; RectTransform r; Image im;
    void LateUpdate()
    {
        if (t == null) { Destroy(gameObject); return; }
        if (r == null) { r = (RectTransform)transform; im = GetComponent<Image>(); }
        im.enabled = t.gameObject.activeInHierarchy;
        var q = t.localRotation;
        var c = t.anchoredPosition + (Vector2)(q * Vector2.Scale(Vector2.Scale(new Vector2(.5f - t.pivot.x, .5f - t.pivot.y), t.sizeDelta), t.localScale));
        r.localRotation = q; r.localScale = t.localScale;
        r.anchoredPosition = c + (Vector2)(q * off);
        r.sizeDelta = t.sizeDelta + Vector2.one * expand * 2;
    }
}

// Drag/click on a bar sets a 0..1 value from the pointer's x position.
public class SliderDrag : MonoBehaviour, UnityEngine.EventSystems.IPointerDownHandler, UnityEngine.EventSystems.IDragHandler
{
    public System.Action<float> onValue; int last = -1;
    public void OnPointerDown(UnityEngine.EventSystems.PointerEventData e) { Set(e); }
    public void OnDrag(UnityEngine.EventSystems.PointerEventData e) { Set(e); }
    void Set(UnityEngine.EventSystems.PointerEventData e)
    {
        var rt = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp)) return;
        float v = Mathf.Clamp01((lp.x + rt.rect.width / 2) / rt.rect.width);
        int q = Mathf.RoundToInt(v * 100); if (q == last) return; last = q; onValue(v);
    }
}

// Marks the objects baked into the saved scene so Game can replace them with the live ones at Play.
public class BakedPreview : MonoBehaviour { }
