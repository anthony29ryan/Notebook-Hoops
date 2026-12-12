using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
