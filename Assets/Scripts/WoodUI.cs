using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 강화 화면 '사냥꾼 오두막' 테마: 원목 배경 + 바느질 가죽 카드 + 황동 장식 + 밧줄 연결선.
/// </summary>
public static class WoodUI
{
    // ---------------- 팔레트 ----------------
    public static readonly Color BgTop = new Color(0.36f, 0.23f, 0.14f);
    public static readonly Color BgBottom = new Color(0.17f, 0.10f, 0.06f);
    public static readonly Color Leather = new Color(0.43f, 0.26f, 0.15f);
    public static readonly Color LeatherLip = new Color(0.17f, 0.09f, 0.05f);
    public static readonly Color Plank = new Color(0.60f, 0.41f, 0.24f);
    public static readonly Color PlankPoor = new Color(0.45f, 0.32f, 0.21f);
    public static readonly Color PlankLip = new Color(0.27f, 0.16f, 0.08f);
    public static readonly Color PlankMax = new Color(0.87f, 0.65f, 0.25f);
    public static readonly Color PlankMaxLip = new Color(0.43f, 0.27f, 0.06f);
    public static readonly Color Inset = new Color(0.10f, 0.06f, 0.03f, 0.55f);
    public static readonly Color Brass = new Color(0.95f, 0.74f, 0.33f);
    public static readonly Color BrassHi = new Color(1f, 0.92f, 0.66f);
    public static readonly Color BrassDark = new Color(0.55f, 0.35f, 0.10f);
    public static readonly Color Cream = new Color(1f, 0.95f, 0.86f);
    public static readonly Color Tan = new Color(0.82f, 0.66f, 0.50f);
    public static readonly Color GoldText = new Color(1f, 0.84f, 0.42f);
    public static readonly Color DarkText = new Color(0.30f, 0.17f, 0.05f);
    public static readonly Color Rope = new Color(0.80f, 0.64f, 0.42f);
    public static readonly Color RopeDark = new Color(0.15f, 0.08f, 0.04f);
    public static readonly Color Hunt = new Color(0.86f, 0.30f, 0.17f);
    public static readonly Color HuntLip = new Color(0.42f, 0.10f, 0.04f);
    public static readonly Color Btn = new Color(0.53f, 0.36f, 0.22f);
    public static readonly Color BtnLip = new Color(0.23f, 0.13f, 0.07f);
    public static readonly Color Parchment = new Color(0.95f, 0.89f, 0.76f);
    public static readonly Color Disabled = new Color(0.36f, 0.27f, 0.20f);         // 누를 수 없는 버튼
    public static readonly Color Dim = new Color(0.05f, 0.02f, 0.01f, 0.72f);       // 모달 뒤 어둡게
    public static readonly Color HudBg = new Color(0.16f, 0.09f, 0.05f, 0.78f);     // 사냥 HUD 바탕 (반투명 가죽)
    public static readonly Color HudFace = new Color(0.20f, 0.11f, 0.06f, 0.94f);   // 타이머·스킬 버튼 안쪽

    static Sprite stitch, dashH, dashV;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { stitch = dashH = dashV = null; }

    // ---------------- 스프라이트 ----------------
    /// <summary>안쪽 테두리 선: 매끄러운 바느질 점선 대신 픽셀 한 줄 (레트로 픽셀 UI).</summary>
    public static Sprite Stitch => UIKit.FrameSprite;

    static Sprite MakeDash(bool vertical)
    {
        int w = vertical ? 6 : 16, h = vertical ? 16 : 6;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int along = vertical ? y : x, across = vertical ? x : y;
                bool on = along >= 1 && along < 11 && across >= 1 && across < 5;
                px[y * w + x] = on ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
    }
    public static Sprite DashH => dashH != null ? dashH : (dashH = MakeDash(false));
    public static Sprite DashV => dashV != null ? dashV : (dashV = MakeDash(true));

    // ---------------- 부품 ----------------
    /// <summary>아래로 두께감(lip)이 있는 둥근 판. 반환값은 본체 이미지.</summary>
    public static Image Slab(RectTransform rt, Color body, Color lip, float radius = 16f, float lipH = 6f, float shadow = 0.8f, bool raycast = false)
    {
        if (shadow > 0f)
        {
            // 단단한 픽셀 그림자 (번지지 않음)
            float u = UIKit.PixelUnit;
            var sh = UIKit.Rect(rt, "Shadow", Vector2.zero, Vector2.one, new Vector2(u, -lipH - u * 2f), new Vector2(u, -u * 2f));
            var si = UIKit.AddImage(sh, new Color(0, 0, 0, 0.5f * shadow));
            si.sprite = UIKit.SoftSprite;
            si.type = Image.Type.Sliced;
            si.pixelsPerUnitMultiplier = 1f / u;
        }
        UIKit.AddRound(UIKit.Rect(rt, "Lip", Vector2.zero, Vector2.one, new Vector2(0, -lipH), new Vector2(0, -lipH)), lip, radius);
        var b = UIKit.AddRound(UIKit.Fill(rt, "Body"), body, radius, raycast);
        // 윗면 밝은 한 줄 (픽셀)
        UIKit.AddImage(UIKit.Rect(b.rectTransform, "Hi", new Vector2(0, 1), Vector2.one, new Vector2(UIKit.PixelUnit * 2f, -UIKit.PixelUnit * 2f), new Vector2(-UIKit.PixelUnit * 2f, -UIKit.PixelUnit)),
            new Color(1f, 0.92f, 0.78f, 0.28f));
        // 어두운 픽셀 외곽선
        UIKit.AddOutline(b, new Color(0.08f, 0.04f, 0.02f, 0.85f), UIKit.PixelUnit * 0.75f);
        return b;
    }

    /// <summary>바느질 가죽 카드.</summary>
    public static Image LeatherCard(RectTransform rt, float radius = 20f)
    {
        var b = Slab(rt, Leather, LeatherLip, radius, 8f, 1f);
        AddStitch(b.rectTransform, 8f, new Color(1f, 0.85f, 0.62f, 0.38f));
        return b;
    }

    public static Image AddStitch(RectTransform parent, float inset, Color c)
    {
        var st = UIKit.Rect(parent, "Stitch", Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
        var img = UIKit.AddImage(st, c);
        img.sprite = Stitch;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / (UIKit.PixelUnit * 0.75f);
        return img;
    }

    /// <summary>어두운 덮개 + 가죽 창. 덮개를 반환하고 win에 창을 돌려줌. 등장 연출(Anim.OpenModal)은 호출하는 쪽에서.</summary>
    public static RectTransform Modal(RectTransform root, string name, Vector2 size, out RectTransform win, float radius = 26f)
    {
        var ov = UIKit.Fill(root, name);
        UIKit.AddImage(ov, Dim, true);
        win = UIKit.Place(ov, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, size);
        LeatherCard(win, radius);
        return ov;
    }

    /// <summary>창 제목 (금색 + 아래 그림자). top/bottom은 창 위쪽 기준 오프셋(음수).</summary>
    public static Text Title(RectTransform win, string text, int size, float top, float bottom)
    {
        var t = UIKit.Label(win, text, size, GoldText, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, bottom), new Vector2(0, top), TextAnchor.MiddleCenter, FontStyle.Bold);
        var s = t.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0.2f, 0.08f, 0.02f, 0.9f);
        s.effectDistance = new Vector2(0, -3);
        return t;
    }

    /// <summary>나무/가죽 느낌 버튼 (lip 포함). UIKit.MakeButton과 같은 효과음/호버 연출.</summary>
    public static Button Button(RectTransform rt, string label, int size, Color body, Color lip, Color fg, Action onClick, out Text text, float radius = 16f)
    {
        var b = UIKit.MakeButton(rt, label, size, body, fg, onClick, out text);
        // MakeButton이 만든 Shadow/Body 사이에 두께(lip) 삽입
        var lipRt = UIKit.Rect(rt, "Lip", Vector2.zero, Vector2.one, new Vector2(0, -6), new Vector2(0, -6));
        UIKit.AddRound(lipRt, lip, radius);
        lipRt.SetSiblingIndex(1);
        return b;
    }

    /// <summary>황동 동전/메달 (지름 size).</summary>
    public static RectTransform Medal(RectTransform parent, string name, Vector2 anchor, Vector2 pos, float size)
    {
        var m = UIKit.Place(parent, name, anchor, pos, new Vector2(size, size));
        var sh = UIKit.Place(m, "Sh", new Vector2(0.5f, 0.5f), new Vector2(0, -3), new Vector2(size, size));
        UIKit.AddCircle(sh, new Color(0.18f, 0.09f, 0.03f, 0.7f));
        UIKit.AddCircle(UIKit.Fill(m, "Rim"), BrassDark);
        var face = UIKit.Place(m, "Face", new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(size - 5, size - 5));
        UIKit.AddCircle(face, Brass);
        var hi = UIKit.Place(face, "Hi", new Vector2(0.38f, 0.66f), Vector2.zero, new Vector2(size * 0.42f, size * 0.32f));
        UIKit.AddCircle(hi, new Color(1f, 0.97f, 0.82f, 0.45f));
        return m;
    }

    public static RectTransform Rivet(RectTransform parent, Vector2 anchor, Vector2 pos)
    {
        var r = UIKit.Place(parent, "Rivet", anchor, pos, new Vector2(16, 16));
        UIKit.AddCircle(r, BrassDark);
        var f = UIKit.Place(r, "F", new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(12, 12));
        UIKit.AddCircle(f, Brass);
        return r;
    }

    /// <summary>밧줄 선분 (가로 또는 세로). 진한 바탕 + 점선 꼬임.</summary>
    public static void RopeSeg(RectTransform parent, Vector2 a, Vector2 b)
    {
        bool horiz = Mathf.Abs(b.y - a.y) < 0.5f;
        float len = horiz ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.y - a.y);
        if (len < 0.5f) return;
        Vector2 c = (a + b) * 0.5f;
        var baseRt = UIKit.Place(parent, "Rope", new Vector2(0.5f, 0.5f), c, horiz ? new Vector2(len + 10, 10) : new Vector2(10, len + 10));
        UIKit.AddRound(baseRt, RopeDark, 5f);
        var dash = UIKit.Place(baseRt, "Twist", new Vector2(0.5f, 0.5f), Vector2.zero, horiz ? new Vector2(len, 6) : new Vector2(6, len));
        var img = UIKit.AddImage(dash, Rope);
        img.sprite = horiz ? DashH : DashV;
        img.type = Image.Type.Tiled;
    }

    /// <summary>a(부모 가장자리) → b(자식 가장자리)를 꺾은선(가로-세로-가로) 밧줄로 연결. 생성된 묶음을 반환.</summary>
    public static RectTransform Elbow(RectTransform parent, Vector2 a, Vector2 b, float midX = float.NaN)
    {
        var g = UIKit.Fill(parent, "Link");
        if (Mathf.Abs(a.y - b.y) < 0.5f) { RopeSeg(g, a, b); return g; }
        if (Mathf.Abs(a.x - b.x) < 0.5f) { RopeSeg(g, a, b); return g; }
        float mx = float.IsNaN(midX) ? (a.x + b.x) * 0.5f : midX;
        RopeSeg(g, a, new Vector2(mx, a.y));
        RopeSeg(g, new Vector2(mx, a.y), new Vector2(mx, b.y));
        RopeSeg(g, new Vector2(mx, b.y), b);
        return g;
    }
}
