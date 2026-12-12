using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 화살 궤적: 날아가는 화살 뒤로 짧게 남았다가 사라지는 선.
/// 도트 화면(세로 270줄)에 그리면 멀리 간 화살이 1픽셀보다 가늘어져 사라지므로,
/// 도트 화면 위·HUD 아래의 별도 캔버스에 '화면 기준 굵기'로 그림 (멀리 가도 굵기 유지).
/// 진한 테두리 + 밝은 속심이라 하늘·숲 어느 배경에서도 보임. PERFECT 화살은 속심이 금색.
/// </summary>
public class ArrowTrail : MaskableGraphic
{
    // ---- 조절값 ----
    public const float Life = 0.09f;        // 꼬리가 남는 시간(초). 길수록 선이 길어짐
    public const float OuterWidth = 18f;    // 테두리 포함 굵기 (캔버스 단위, 4 = 도트 1칸)
    public const float InnerWidth = 8f;     // 안쪽 밝은 선 굵기
    public const float NearDist = 4f;     // 이 거리까지는 원래 굵기·색
    public const float FarDist = 50f;     // 이 거리에서 가장 가늘고 흐릿함 (새가 나는 가장 먼 곳쯤)
    public const float FarWidth = 0.35f;  // 가장 멀 때 굵기 배율
    public const float FarFade = 0.75f;   // 가장 멀 때 안개색으로 섞이는 정도 (0~1)
    const int SortOrder = -50;              // 도트 화면(-100)보다 위, HUD(10)보다 아래

    static readonly Color OutlineC = new Color(0.22f, 0.12f, 0.05f, 0.8f);
    static readonly Color CoreC = new Color(1f, 0.97f, 0.86f, 1f);
    static readonly Color PerfectC = new Color(1f, 0.80f, 0.25f, 1f);

    public class Trail
    {
        public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<float> time = new List<float>();
        public bool perfect;
        public bool dead;   // 화살이 사라짐 (꼬리는 다 줄어들 때까지 남음)
    }

    static ArrowTrail inst;
    readonly List<Trail> trails = new List<Trail>();
    readonly List<Vector2> sp = new List<Vector2>();
    readonly List<float> sw = new List<float>();
    readonly List<float> sd = new List<float>();   // 0 가까움 → 1 멂

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    public static Trail Begin(bool perfect)
    {
        Ensure();
        var t = new Trail { perfect = perfect };
        inst.trails.Add(t);
        return t;
    }

    public static void Push(Trail t, Vector3 p)
    {
        if (t == null) return;
        t.pos.Add(p);
        t.time.Add(Time.time);
    }

    static void Ensure()
    {
        if (inst != null) return;
        var canvas = UIKit.CreateCanvas("ArrowTrail", SortOrder);
        var rt = UIKit.Fill(canvas.transform, "Trails");
        if (rt.GetComponent<CanvasRenderer>() == null) rt.gameObject.AddComponent<CanvasRenderer>();
        inst = rt.gameObject.AddComponent<ArrowTrail>();
        inst.raycastTarget = false;
    }

    void LateUpdate()
    {
        float now = Time.time;
        for (int i = trails.Count - 1; i >= 0; i--)
        {
            var t = trails[i];
            // 수명이 지난 점은 버리되, 꼬리 끝을 자연스럽게 하려고 지난 점 하나는 남김
            int k = 0;
            while (k < t.time.Count && now - t.time[k] > Life) k++;
            if (k > 1) { t.pos.RemoveRange(0, k - 1); t.time.RemoveRange(0, k - 1); }
            if (t.dead && (t.time.Count == 0 || now - t.time[t.time.Count - 1] > Life)) trails.RemoveAt(i);
        }
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var cam = Camera.main;
        if (cam == null) return;
        float now = Time.time;
        foreach (var t in trails)
        {
            sp.Clear(); sw.Clear(); sd.Clear();
            for (int i = 0; i < t.pos.Count; i++)
            {
                Vector3 s = cam.WorldToScreenPoint(t.pos[i]);
                if (s.z <= 0.05f) continue;   // 카메라 뒤
                RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, s, null, out var l);
                sp.Add(l);
                float k = 1f - Mathf.Clamp01((now - t.time[i]) / Life);
                float far = Mathf.InverseLerp(NearDist, FarDist, s.z);   // s.z = 카메라에서의 거리
                sd.Add(far);
                sw.Add((k > 0f ? Mathf.Lerp(0.35f, 1f, k) : 0f) * Mathf.Lerp(1f, FarWidth, far));   // 머리 1 → 꼬리 0.35, 멀수록 가늘게
            }
            if (sp.Count < 2) continue;
            Strip(vh, OuterWidth, OutlineC, !t.dead);
            Strip(vh, InnerWidth, t.perfect ? PerfectC : CoreC, !t.dead);
        }
    }

    /// <summary>멀수록 안개색으로 섞고 반투명하게 (공기 원근감).</summary>
    static Color Far(Color c, float far)
    {
        Color fog = RenderSettings.fog ? RenderSettings.fogColor : new Color(0.75f, 0.85f, 0.95f);
        float a = c.a;
        c = Color.Lerp(c, fog, far * FarFade);
        c.a = a * Mathf.Lerp(1f, 0.55f, far);
        return c;
    }

    /// <summary>점들을 이어 굵기가 머리→꼬리로 가늘어지는 띠를 그림.</summary>
    void Strip(VertexHelper vh, float width, Color c, bool head)
    {
        for (int i = 0; i < sp.Count - 1; i++)
        {
            Vector2 a = sp[i], b = sp[i + 1];
            Vector2 d = b - a;
            if (d.sqrMagnitude < 0.01f) continue;
            Vector2 n = new Vector2(-d.y, d.x).normalized;
            float wa = width * 0.5f * sw[i], wb = width * 0.5f * sw[i + 1];
            if (wa <= 0.01f && wb <= 0.01f) continue;
            Color ca = Far(c, sd[i]); ca.a *= Mathf.Lerp(0.4f, 1f, sw[i]);
            Color cb = Far(c, sd[i + 1]); cb.a *= Mathf.Lerp(0.4f, 1f, sw[i + 1]);
            int v = vh.currentVertCount;
            vh.AddVert(a + n * wa, ca, Vector4.zero);
            vh.AddVert(a - n * wa, ca, Vector4.zero);
            vh.AddVert(b - n * wb, cb, Vector4.zero);
            vh.AddVert(b + n * wb, cb, Vector4.zero);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v, v + 2, v + 3);
        }
        // 머리(화살 위치)는 네모 점으로 또렷하게 (화살이 사라진 뒤엔 생략)
        if (!head) return;
        Vector2 h = sp[sp.Count - 1];
        float r = width * 0.5f * Mathf.Lerp(1f, FarWidth, sd[sd.Count - 1]);
        c = Far(c, sd[sd.Count - 1]);
        int s0 = vh.currentVertCount;
        vh.AddVert(h + new Vector2(-r, -r), c, Vector4.zero);
        vh.AddVert(h + new Vector2(-r, r), c, Vector4.zero);
        vh.AddVert(h + new Vector2(r, r), c, Vector4.zero);
        vh.AddVert(h + new Vector2(r, -r), c, Vector4.zero);
        vh.AddTriangle(s0, s0 + 1, s0 + 2);
        vh.AddTriangle(s0, s0 + 2, s0 + 3);
    }
}
