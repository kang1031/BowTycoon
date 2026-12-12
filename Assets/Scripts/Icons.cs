using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 코드로 그리는 픽셀 아이콘 (SDF를 20x20 칸에 찍음). 흰색 스프라이트라 Image.color로 색을 입힘.
/// 좌표계: 아이콘 영역 [0,1]x[0,1], y 위쪽.
/// </summary>
public static class Icons
{
    const int S = 20;   // 픽셀 아이콘: 20x20 칸에 딱 떨어지게 그림
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { cache.Clear(); }

    delegate float SDF(Vector2 p);

    // ---------------- 기본 도형 (음수 = 내부) ----------------
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static readonly Vector2 C = new Vector2(0.5f, 0.5f);

    static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;
    static float Ring(Vector2 p, Vector2 c, float r, float w) => Mathf.Abs((p - c).magnitude - r) - w * 0.5f;

    static float Seg(Vector2 p, Vector2 a, Vector2 b, float w)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude - w * 0.5f;
    }

    static float Box(Vector2 p, Vector2 c, Vector2 half)
    {
        Vector2 d = new Vector2(Mathf.Abs(p.x - c.x) - half.x, Mathf.Abs(p.y - c.y) - half.y);
        return new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0);
    }

    static float Poly(Vector2 p, Vector2[] v)
    {
        float d = Vector2.Dot(p - v[0], p - v[0]);
        float s = 1f;
        for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
        {
            Vector2 e = v[j] - v[i], w = p - v[i];
            Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
            d = Mathf.Min(d, Vector2.Dot(b, b));
            bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
            if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
        }
        return s * Mathf.Sqrt(d);
    }

    static Vector2 Rot(Vector2 p, Vector2 c, float deg)
    {
        float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
        Vector2 d = p - c;
        return c + new Vector2(d.x * cs - d.y * sn, d.x * sn + d.y * cs);
    }

    static Vector2[] Star(Vector2 c, float r1, float r2, int n, float rot = 90f)
    {
        var v = new Vector2[n * 2];
        for (int i = 0; i < n * 2; i++)
        {
            float ang = (rot + i * 180f / n) * Mathf.Deg2Rad;
            float r = i % 2 == 0 ? r1 : r2;
            v[i] = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r;
        }
        return v;
    }

    static float Arrow(Vector2 p, Vector2 a, Vector2 b, float w, float head)
    {
        Vector2 dir = (b - a).normalized, n = new Vector2(-dir.y, dir.x);
        float shaft = Seg(p, a, b - dir * head * 0.7f, w);
        float tip = Poly(p, new[] { b, b - dir * head + n * head * 0.55f, b - dir * head - n * head * 0.55f });
        float f1 = Seg(p, a + dir * 0.02f, a - dir * 0.08f + n * 0.09f, w * 0.75f);
        float f2 = Seg(p, a + dir * 0.02f, a - dir * 0.08f - n * 0.09f, w * 0.75f);
        return Mathf.Min(Mathf.Min(shaft, tip), Mathf.Min(f1, f2));
    }

    static float Bird(Vector2 p, Vector2 c, float s, float w)
    {
        float l = Seg(p, c + V(-0.5f, 0.18f) * s, c + V(-0.15f, 0.22f) * s, w);
        float l2 = Seg(p, c + V(-0.15f, 0.22f) * s, c, w);
        float r = Seg(p, c, c + V(0.15f, 0.22f) * s, w);
        float r2 = Seg(p, c + V(0.15f, 0.22f) * s, c + V(0.5f, 0.18f) * s, w);
        return Mathf.Min(Mathf.Min(l, l2), Mathf.Min(r, r2));
    }

    static float Min(params float[] v)
    {
        float m = float.MaxValue;
        foreach (var x in v) if (x < m) m = x;
        return m;
    }

    static Sprite Make(string key, SDF f)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        var px = new Color32[S * S];
        float bias = 0.42f / S;   // 얇은 선이 사라지지 않게 살짝 두껍게
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = f(new Vector2((x + 0.5f) / S, (y + 0.5f) / S));
                float a = d <= bias ? 1f : 0f;   // 안티에일리어싱 없이 딱 끊김
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        cache[key] = s;
        return s;
    }

    // ---------------- 강화 아이콘 ----------------
    public static Sprite For(UpgradeId id)
    {
        switch (id)
        {
            case UpgradeId.ArrowSpeed:
                return Make("ArrowSpeed", p => Min(
                    Arrow(p, V(0.2f, 0.22f), V(0.88f, 0.72f), 0.075f, 0.24f),
                    Seg(p, V(0.06f, 0.5f), V(0.3f, 0.68f), 0.055f),
                    Seg(p, V(0.28f, 0.1f), V(0.48f, 0.25f), 0.055f)));
            case UpgradeId.FireRate:
                return Make("FireRate", p => Poly(p, new[] { V(0.6f, 0.95f), V(0.22f, 0.46f), V(0.47f, 0.46f), V(0.38f, 0.05f), V(0.8f, 0.56f), V(0.54f, 0.56f) }));
            case UpgradeId.Homing:
                return Make("Homing", p => Min(Ring(p, C, 0.38f, 0.085f), Ring(p, C, 0.2f, 0.085f), Circle(p, C, 0.065f)));
            case UpgradeId.MultiShot:
                return Make("MultiShot", p =>
                {
                    Vector2 a = V(0.16f, 0.16f);
                    float m = float.MaxValue;
                    foreach (float ang in new[] { 22f, 45f, 68f })
                    {
                        Vector2 b = a + new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * 0.76f;
                        m = Mathf.Min(m, Arrow(p, a + (b - a) * 0.08f, b, 0.06f, 0.19f));
                    }
                    return m;
                });
            case UpgradeId.Pierce:
                return Make("Pierce", p => Mathf.Min(Arrow(p, V(0.12f, 0.5f), V(0.94f, 0.5f), 0.07f, 0.22f),
                    Mathf.Max(Ring(p, V(0.46f, 0.5f), 0.24f, 0.08f), -Box(p, V(0.46f, 0.5f), V(0.5f, 0.07f)))));
            case UpgradeId.Crit:
                return Make("Crit", p => Poly(p, Star(C, 0.46f, 0.2f, 5)));
            case UpgradeId.Explosive:
                return Make("Explosive", p => Mathf.Max(Poly(p, Star(C, 0.47f, 0.27f, 8, 0f)), -Circle(p, C, 0.13f)));
            case UpgradeId.BirdValue:
                return Make("BirdValue", p => Mathf.Min(Ring(p, C, 0.38f, 0.08f), Arrow(p, V(0.5f, 0.26f), V(0.5f, 0.76f), 0.085f, 0.22f)));
            case UpgradeId.AutoSell:
                return Make("AutoSell", p =>
                {
                    float g = Ring(p, C, 0.22f, 0.13f);
                    for (int i = 0; i < 8; i++)
                    {
                        Vector2 q = Rot(p, C, -i * 45f);
                        g = Mathf.Min(g, Box(q, V(0.5f + 0.32f, 0.5f), V(0.08f, 0.065f)));
                    }
                    return g;
                });
            case UpgradeId.HuntTime:
                return Make("HuntTime", p => Min(Ring(p, C, 0.38f, 0.085f), Seg(p, C, V(0.5f, 0.76f), 0.075f), Seg(p, C, V(0.7f, 0.42f), 0.075f)));
            case UpgradeId.NextStage:
                return Make("NextStage", p => Mathf.Min(Seg(p, V(0.28f, 0.08f), V(0.28f, 0.92f), 0.08f),
                    Poly(p, new[] { V(0.3f, 0.9f), V(0.84f, 0.73f), V(0.3f, 0.55f) })));
            case UpgradeId.RareChance:
                return Make("RareChance", p => Min(
                    Mathf.Abs(Poly(p, new[] { V(0.46f, 0.88f), V(0.8f, 0.55f), V(0.46f, 0.1f), V(0.12f, 0.55f) })) - 0.04f,
                    Seg(p, V(0.14f, 0.55f), V(0.78f, 0.55f), 0.06f),
                    Poly(p, Star(V(0.82f, 0.84f), 0.13f, 0.04f, 4))));
            case UpgradeId.RarePrice:
                return Make("RarePrice", p => Mathf.Min(
                    Mathf.Max(Poly(p, new[] { V(0.4f, 0.9f), V(0.74f, 0.57f), V(0.4f, 0.12f), V(0.06f, 0.57f) }), -Seg(p, V(0.06f, 0.57f), V(0.74f, 0.57f), 0.05f)),
                    Mathf.Min(Seg(p, V(0.82f, 0.12f), V(0.82f, 0.42f), 0.08f), Seg(p, V(0.67f, 0.27f), V(0.97f, 0.27f), 0.08f))));
            case UpgradeId.FeverChance:
                return Make("FeverChance", p => Mathf.Max(
                    Mathf.Min(Circle(p, V(0.5f, 0.36f), 0.27f), Poly(p, new[] { V(0.23f, 0.42f), V(0.56f, 0.97f), V(0.77f, 0.42f) })),
                    -Mathf.Min(Circle(p, V(0.5f, 0.3f), 0.11f), Poly(p, new[] { V(0.39f, 0.33f), V(0.52f, 0.6f), V(0.61f, 0.33f) }))));
            case UpgradeId.Combo:
                return Make("Combo", p => Min(
                    Box(p, V(0.22f, 0.27f), V(0.09f, 0.15f)) - 0.02f,
                    Box(p, V(0.5f, 0.37f), V(0.09f, 0.25f)) - 0.02f,
                    Box(p, V(0.78f, 0.47f), V(0.09f, 0.35f)) - 0.02f));
            case UpgradeId.CritDamage:
                return Make("CritDamage", p => Min(Poly(p, Star(V(0.42f, 0.55f), 0.4f, 0.17f, 5)),
                    Seg(p, V(0.84f, 0.1f), V(0.84f, 0.38f), 0.07f), Seg(p, V(0.7f, 0.24f), V(0.98f, 0.24f), 0.07f)));
            case UpgradeId.RapidFire:
                return Make("RapidFire", p => Min(Arrow(p, V(0.08f, 0.78f), V(0.92f, 0.78f), 0.06f, 0.18f),
                    Arrow(p, V(0.08f, 0.5f), V(0.92f, 0.5f), 0.06f, 0.18f), Arrow(p, V(0.08f, 0.22f), V(0.92f, 0.22f), 0.06f, 0.18f)));
            case UpgradeId.RapidDuration:
                return Make("RapidDuration", p => Min(Poly(p, new[] { V(0.2f, 0.9f), V(0.8f, 0.9f), V(0.5f, 0.5f) }),
                    Poly(p, new[] { V(0.5f, 0.5f), V(0.8f, 0.1f), V(0.2f, 0.1f) }),
                    Seg(p, V(0.14f, 0.93f), V(0.86f, 0.93f), 0.05f)));
            case UpgradeId.RapidExtend:
                return Make("RapidExtend", p => Min(Poly(p, new[] { V(0.1f, 0.9f), V(0.62f, 0.9f), V(0.36f, 0.5f) }),
                    Poly(p, new[] { V(0.36f, 0.5f), V(0.62f, 0.1f), V(0.1f, 0.1f) }),
                    Mathf.Min(Seg(p, V(0.84f, 0.32f), V(0.84f, 0.68f), 0.07f), Seg(p, V(0.66f, 0.5f), V(1.0f, 0.5f), 0.07f))));
            case UpgradeId.RapidCooldown:
                return Make("RapidCooldown", p => Mathf.Min(Mathf.Max(Ring(p, C, 0.34f, 0.08f), -Box(p, V(0.82f, 0.72f), V(0.2f, 0.16f))),
                    Poly(p, new[] { V(0.66f, 0.92f), V(0.98f, 0.8f), V(0.74f, 0.58f) })));
            case UpgradeId.RapidRate:
                return Make("RapidRate", p => Mathf.Min(
                    Poly(p, new[] { V(0.42f, 0.95f), V(0.08f, 0.5f), V(0.3f, 0.5f), V(0.22f, 0.05f), V(0.58f, 0.58f), V(0.36f, 0.58f) }),
                    Poly(p, new[] { V(0.82f, 0.95f), V(0.48f, 0.5f), V(0.7f, 0.5f), V(0.62f, 0.05f), V(0.98f, 0.58f), V(0.76f, 0.58f) })));
            case UpgradeId.SpawnRate:
                return Make("SpawnRate", p => Min(Bird(p, V(0.32f, 0.62f), 0.5f, 0.065f), Bird(p, V(0.7f, 0.74f), 0.4f, 0.06f), Bird(p, V(0.6f, 0.3f), 0.55f, 0.065f)));
        }
        return Make("Dot", p => Circle(p, C, 0.3f));
    }

    // ---------------- 사냥터 아이콘 ----------------
    public static Sprite Stage(int stage)
    {
        switch (stage)
        {
            case 0:
                return Make("Stage0", p => Min(
                    Poly(p, new[] { V(0.5f, 0.95f), V(0.85f, 0.35f), V(0.15f, 0.35f) }),
                    Box(p, V(0.5f, 0.2f), V(0.07f, 0.15f))));
            case 1:
                return Make("Stage1", p => Min(Circle(p, V(0.35f, 0.5f), 0.2f), Circle(p, V(0.58f, 0.58f), 0.24f), Circle(p, V(0.78f, 0.46f), 0.16f),
                    Box(p, V(0.55f, 0.36f), V(0.36f, 0.1f)) - 0.04f, Seg(p, V(0.14f, 0.16f), V(0.86f, 0.16f), 0.06f)));
            case 2:
                return Make("Stage2", p => Mathf.Min(
                    Poly(p, new[] { V(0.38f, 0.85f), V(0.72f, 0.15f), V(0.04f, 0.15f) }),
                    Poly(p, new[] { V(0.7f, 0.65f), V(0.96f, 0.15f), V(0.44f, 0.15f) })));
            default:
                return Make("Stage3", p => Mathf.Min(
                    Poly(p, new[] { V(0.38f, 0.6f), V(0.62f, 0.6f), V(0.92f, 0.12f), V(0.08f, 0.12f) }),
                    Mathf.Min(Circle(p, V(0.5f, 0.78f), 0.1f), Circle(p, V(0.36f, 0.9f), 0.06f))));
        }
    }

    public static Sprite BirdIcon => Make("Bird", p => Bird(p, V(0.5f, 0.4f), 1.6f, 0.09f));
}
