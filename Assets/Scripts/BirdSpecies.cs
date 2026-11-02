using UnityEngine;

/// <summary>새 한 종의 생김새/능력치.</summary>
public class BirdSpec
{
    public string name;
    public Color body, wing, belly, accent;
    public float scale = 1f, speedMul = 1f, valueMul = 1f, weight = 1f;
    public bool longTail, crest, bigEyes, longNeck, bigWings, hookBeak, roundBody, legs;
}

/// <summary>
/// 사냥터별 새 도감: 일반 새 3종 + 전용 희귀새 1종 (+ 용암 지대 특수새 불사조).
/// </summary>
public static class BirdSpecies
{
    static Color C(float r, float g, float b) => new Color(r, g, b);

    public static readonly BirdSpec[][] Normal =
    {
        // Stage 1 입구 숲
        new[]
        {
            new BirdSpec { name = "참새",   body = C(0.55f, 0.35f, 0.2f),  wing = C(0.38f, 0.24f, 0.14f), belly = C(0.85f, 0.75f, 0.6f), accent = C(0.3f, 0.2f, 0.12f), scale = 0.85f, weight = 5 },
            new BirdSpec { name = "비둘기", body = C(0.55f, 0.57f, 0.62f), wing = C(0.42f, 0.44f, 0.5f),  belly = C(0.7f, 0.65f, 0.72f), accent = C(0.3f, 0.55f, 0.45f), scale = 1.1f, speedMul = 0.85f, valueMul = 1.2f, weight = 3, roundBody = true },
            new BirdSpec { name = "까치",   body = C(0.08f, 0.08f, 0.12f), wing = C(0.1f, 0.12f, 0.25f),  belly = C(0.95f, 0.95f, 0.95f), accent = C(0.12f, 0.15f, 0.35f), scale = 1f, speedMul = 1.25f, valueMul = 1.5f, weight = 2, longTail = true },
        },
        // Stage 2 안개 숲
        new[]
        {
            new BirdSpec { name = "부엉이",   body = C(0.45f, 0.33f, 0.22f), wing = C(0.35f, 0.25f, 0.16f), belly = C(0.75f, 0.65f, 0.5f), accent = C(1f, 0.75f, 0.1f), scale = 1.1f, speedMul = 0.8f, weight = 5, roundBody = true, bigEyes = true },
            new BirdSpec { name = "어치",     body = C(0.3f, 0.5f, 0.85f),   wing = C(0.15f, 0.3f, 0.7f),   belly = C(0.85f, 0.9f, 0.95f), accent = C(0.1f, 0.1f, 0.2f), scale = 0.95f, speedMul = 1.1f, valueMul = 1.2f, weight = 3, crest = true },
            new BirdSpec { name = "딱따구리", body = C(0.15f, 0.15f, 0.15f), wing = C(0.95f, 0.95f, 0.95f), belly = C(0.9f, 0.88f, 0.85f), accent = C(0.9f, 0.1f, 0.1f), scale = 0.95f, speedMul = 1.3f, valueMul = 1.5f, weight = 2, crest = true },
        },
        // Stage 3 설산
        new[]
        {
            new BirdSpec { name = "눈멧새", body = C(0.95f, 0.96f, 1f),  wing = C(0.35f, 0.35f, 0.4f),   belly = C(1f, 1f, 1f),          accent = C(0.6f, 0.5f, 0.4f), scale = 0.85f, weight = 5 },
            new BirdSpec { name = "흰매",   body = C(0.75f, 0.78f, 0.82f), wing = C(0.5f, 0.55f, 0.62f), belly = C(0.95f, 0.95f, 0.97f), accent = C(1f, 0.8f, 0.2f), scale = 1.2f, speedMul = 1.4f, valueMul = 1.4f, weight = 3, bigWings = true, hookBeak = true },
            new BirdSpec { name = "두루미", body = C(0.97f, 0.97f, 0.97f), wing = C(0.1f, 0.1f, 0.1f),    belly = C(1f, 1f, 1f),          accent = C(0.9f, 0.1f, 0.15f), scale = 1.25f, speedMul = 0.8f, valueMul = 1.6f, weight = 2, longNeck = true, legs = true, bigWings = true },
        },
        // Stage 4 용암 지대
        new[]
        {
            new BirdSpec { name = "잿빛 까마귀", body = C(0.12f, 0.11f, 0.12f), wing = C(0.2f, 0.18f, 0.2f),  belly = C(0.25f, 0.22f, 0.22f), accent = C(0.9f, 0.3f, 0.1f), scale = 1f, weight = 5, hookBeak = true },
            new BirdSpec { name = "화염 참새",   body = C(0.95f, 0.35f, 0.08f), wing = C(0.75f, 0.15f, 0.05f), belly = C(1f, 0.75f, 0.3f), accent = C(1f, 0.9f, 0.3f), scale = 0.85f, speedMul = 1.35f, valueMul = 1.2f, weight = 3, crest = true },
            new BirdSpec { name = "용암 독수리", body = C(0.3f, 0.18f, 0.12f), wing = C(0.2f, 0.1f, 0.08f),  belly = C(0.9f, 0.4f, 0.1f), accent = C(1f, 0.6f, 0.1f), scale = 1.35f, speedMul = 1.1f, valueMul = 1.6f, weight = 2, bigWings = true, hookBeak = true },
        },
    };

    public static readonly BirdSpec[] Rare =
    {
        new BirdSpec { name = "황금 꾀꼬리", body = C(1f, 0.82f, 0.1f),  wing = C(0.12f, 0.1f, 0.08f), belly = C(1f, 0.92f, 0.5f), accent = C(1f, 0.5f, 0.1f), scale = 1.1f, speedMul = 1.35f, crest = true, longTail = true },
        new BirdSpec { name = "유령 올빼미", body = C(0.85f, 0.95f, 1f),  wing = C(0.6f, 0.85f, 0.95f), belly = C(1f, 1f, 1f),      accent = C(0.3f, 1f, 0.9f), scale = 1.2f, speedMul = 1.3f, roundBody = true, bigEyes = true },
        new BirdSpec { name = "수정 파랑새", body = C(0.35f, 0.85f, 1f),  wing = C(0.75f, 0.95f, 1f),  belly = C(0.9f, 1f, 1f),     accent = C(0.6f, 0.4f, 1f), scale = 1.1f, speedMul = 1.4f, crest = true, longTail = true, bigWings = true },
        new BirdSpec { name = "흑요석 용새", body = C(0.2f, 0.05f, 0.3f),  wing = C(0.55f, 0.1f, 0.6f),  belly = C(0.9f, 0.3f, 0.8f), accent = C(1f, 0.85f, 0.2f), scale = 1.3f, speedMul = 1.35f, crest = true, longTail = true, bigWings = true, hookBeak = true },
    };

    public static readonly BirdSpec Phoenix = new BirdSpec
    {
        name = "불사조", body = C(1f, 0.32f, 0.05f), wing = C(1f, 0.75f, 0.1f), belly = C(1f, 0.85f, 0.4f), accent = C(1f, 0.9f, 0.2f),
        scale = 1.6f, speedMul = 1.1f, valueMul = 4f, crest = true, longTail = true, bigWings = true,
    };

    /// <summary>가중치에 따라 일반 새 종류를 고름.</summary>
    public static int PickNormal(int stage)
    {
        var list = Normal[stage];
        float total = 0f;
        foreach (var s in list) total += s.weight;
        float r = Random.value * total;
        for (int i = 0; i < list.Length; i++)
        {
            r -= list[i].weight;
            if (r <= 0f) return i;
        }
        return 0;
    }

    public static BirdSpec Get(int stage, BirdKind kind, int species)
    {
        stage = Mathf.Clamp(stage, 0, Normal.Length - 1);
        if (kind == BirdKind.Special) return Phoenix;
        if (kind == BirdKind.Rare) return Rare[stage];
        var list = Normal[stage];
        return list[Mathf.Clamp(species, 0, list.Length - 1)];
    }

    public static string Name(int stage, BirdKind kind, int species) => Get(stage, kind, species).name;
}
