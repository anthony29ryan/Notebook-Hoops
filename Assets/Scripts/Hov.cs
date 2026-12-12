using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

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
