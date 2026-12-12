using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 꾹 누르기 감지: 누르는 순간 onDown을 한 번 부르고, 손을 떼거나 밖으로 나갈 때까지 Held = true.
/// (연속 동작은 사용하는 쪽에서 Held를 보고 처리)
/// </summary>
public class UIHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public Action onDown;
    public bool Held { get; private set; }

    public void OnPointerDown(PointerEventData e)
    {
        if (e.button != PointerEventData.InputButton.Left) return;
        Held = true;
        onDown?.Invoke();
    }

    public void OnPointerUp(PointerEventData e) { Held = false; }
    public void OnPointerExit(PointerEventData e) { Held = false; }
    void OnDisable() { Held = false; }
}
