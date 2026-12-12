using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
