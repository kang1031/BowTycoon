using UnityEngine;

/// <summary>
/// 조작 설정 (마우스 감도). 음량과 같이 OPT_ 키로 저장해서 새 게임을 해도 유지됨.
/// </summary>
public static class Controls
{
    // 슬라이더 0~1 → 마우스 1칸당 회전 각도
    public const float MinDeg = 0.02f;
    public const float MaxDeg = 0.30f;
    public const float Default01 = 0.3f;     // 기본 감도 (= 1.0x)

    static float sens = -1f;

    /// <summary>감도 슬라이더 값 (0~1)</summary>
    public static float Sensitivity01
    {
        get { if (sens < 0f) sens = PlayerPrefs.GetFloat("OPT_Sens", Default01); return sens; }
        set { sens = Mathf.Clamp01(value); PlayerPrefs.SetFloat("OPT_Sens", sens); }
    }

    /// <summary>마우스 1칸 움직임당 회전 각도(도)</summary>
    public static float DegPerCount => Mathf.Lerp(MinDeg, MaxDeg, Sensitivity01);

    /// <summary>기본 대비 배율 (설정 창 표시용)</summary>
    public static float Multiplier(float v01) => Mathf.Lerp(MinDeg, MaxDeg, v01) / Mathf.Lerp(MinDeg, MaxDeg, Default01);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { sens = -1f; }
}
