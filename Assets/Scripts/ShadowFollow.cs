using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
