using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 새: 원거리 스폰 지점에서 플레이어 쪽으로(또는 화면을 가로질러) 날아옴.
/// 사냥터별 일반 새 3종 + 전용 희귀새 + 특수새(불사조). 생김새는 BirdSpecies 도감을 따름.
/// </summary>
public class Bird : MonoBehaviour
{
    public static readonly List<Bird> All = new List<Bird>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { All.Clear(); }

    public BirdKind Kind { get; private set; }
    public int Stage { get; private set; }
    public int Species { get; private set; }
    public BirdSpec Spec { get; private set; }
    public double BaseValue { get; private set; }
    public bool Alive { get; private set; }

    HuntManager mgr;
    Vector3 dir, fallVel;
    float speed, t, phase, punch, deadTime, baseScale, flapSpeed;
    int hp;
    Transform model, wingL, wingR, elbowL, elbowR;

    // 히트스톱: 맞은 새만 잠깐 멈추고 모델을 떨게 함 (판정 위치는 그대로)
    float freeze, freezeMax;
    Renderer[] rends;
    Material[] mats;
    bool flashing;
    static readonly Color FlashColor = new Color(1f, 1f, 0.96f);

    public static Bird Spawn(HuntManager m, int stage, BirdKind kind, int species, Vector3 from, Vector3 to, float speed, double value)
    {
        var go = new GameObject(kind + "Bird");
        go.transform.position = from;
        var b = go.AddComponent<Bird>();
        b.Setup(m, stage, kind, species, from, to, speed, value);
        return b;
    }

    void Setup(HuntManager m, int stage, BirdKind kind, int species, Vector3 from, Vector3 to, float spd, double value)
    {
        mgr = m;
        Stage = stage;
        Kind = kind;
        Species = species;
        Spec = BirdSpecies.Get(stage, kind, species);
        BaseValue = value;
        speed = spd;
        Alive = true;
        dir = (to - from).normalized;
        phase = Random.value * 10f;
        hp = kind == BirdKind.Special ? 2 : 1;
        flapSpeed = Spec.bigWings ? 9f : kind == BirdKind.Rare ? 20f : 14f;
        transform.rotation = Quaternion.LookRotation(dir);

        baseScale = Spec.scale;
        var col = gameObject.AddComponent<SphereCollider>();
        col.radius = 1.0f * Mathf.Max(1f, baseScale);
        var rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        BuildModel();
        rends = model.GetComponentsInChildren<Renderer>();
        mats = new Material[rends.Length];
        for (int i = 0; i < rends.Length; i++) mats[i] = rends[i].sharedMaterial;
    }

    void BuildModel()
    {
        var s = Spec;
        model = new GameObject("Model").transform;
        model.SetParent(transform, false);
        model.localScale = Vector3.one * baseScale;

        // 몸통: 앞은 둥글고 뒤로 갈수록 가늘어지는 물방울 꼴 (구 2개) + 배
        Vector3 bodyScale = s.roundBody ? new Vector3(0.86f, 0.8f, 0.95f) : new Vector3(0.66f, 0.56f, 1.0f);
        Shapes.Prim(PrimitiveType.Sphere, model, new Vector3(0, 0, 0.05f), bodyScale, s.body);
        Shapes.Prim(PrimitiveType.Sphere, model, new Vector3(0, 0.02f, -0.42f), Vector3.Scale(bodyScale, new Vector3(0.62f, 0.6f, 0.7f)), s.body);
        Shapes.Prim(PrimitiveType.Sphere, model, new Vector3(0, -0.1f, 0.12f), Vector3.Scale(bodyScale, new Vector3(0.8f, 0.7f, 0.72f)), s.belly);

        // 머리 (두루미는 긴 목)
        Vector3 head = s.roundBody ? new Vector3(0, 0.34f, 0.36f) : new Vector3(0, 0.2f, 0.52f);
        if (s.longNeck)
        {
            Shapes.Prim(PrimitiveType.Cylinder, model, new Vector3(0, 0.38f, 0.6f), new Vector3(0.12f, 0.3f, 0.12f), s.body, new Vector3(40, 0, 0));
            head = new Vector3(0, 0.62f, 0.84f);
        }
        float headSize = s.roundBody ? 0.56f : 0.44f;
        Shapes.Prim(PrimitiveType.Sphere, model, head, Vector3.one * headSize, s.longNeck ? s.belly : s.body);
        if (s.longNeck) Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(0, 0.15f, 0), Vector3.one * 0.18f, s.accent); // 두루미 붉은 정수리

        // 부리: 앞으로 뾰족한 원뿔 (매·독수리는 아래로 굽고, 두루미는 길고 가늘게)
        Color beakC = s.hookBeak ? new Color(0.95f, 0.8f, 0.2f) : s.longNeck ? new Color(0.35f, 0.3f, 0.2f) : new Color(1f, 0.6f, 0.1f);
        float bl = s.longNeck ? 0.62f : s.hookBeak ? 0.26f : 0.3f;
        float bw = s.longNeck ? 0.08f : s.hookBeak ? 0.17f : 0.14f;
        var beak = Shapes.Cone(model, head + new Vector3(0, -0.04f, headSize * 0.4f), new Vector3(bw, bl, bw * 0.8f), beakC);
        beak.transform.localRotation = Quaternion.Euler(s.hookBeak ? 114f : 92f, 0, 0);

        // 눈
        float ex = headSize * 0.3f, ey = headSize * 0.18f, ez = headSize * 0.38f;
        foreach (float sx in new[] { -1f, 1f })
        {
            if (s.bigEyes)
            {
                Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(sx * ex, ey, ez), Vector3.one * 0.2f, s.accent);
                Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(sx * ex, ey, ez + 0.07f), Vector3.one * 0.1f, Color.black);
            }
            else Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(sx * ex, ey, ez), Vector3.one * 0.09f, Color.black);
        }

        // 볏: 뒤로 누운 원뿔
        if (s.crest)
        {
            var crest = Shapes.Cone(model, head + new Vector3(0, headSize * 0.32f, -0.04f), new Vector3(0.16f, 0.38f, 0.12f), s.accent);
            crest.transform.localRotation = Quaternion.Euler(-38f, 0, 0);
        }

        // 꼬리: 긴 꼬리는 길게 뻗은 두 갈래, 나머지는 부채꼴
        if (s.longTail)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                Shapes.Prim(PrimitiveType.Cube, model, new Vector3(sx * 0.06f, 0.05f, -1.05f), new Vector3(0.14f, 0.035f, 1.05f), s.wing, new Vector3(0, sx * 5f, 0));
                Shapes.Prim(PrimitiveType.Cube, model, new Vector3(sx * 0.1f, 0.05f, -1.62f), new Vector3(0.18f, 0.04f, 0.24f), s.accent, new Vector3(0, sx * 5f, 0));
            }
        }
        else
        {
            for (int i = -1; i <= 1; i++)
                Shapes.Prim(PrimitiveType.Cube, model, new Vector3(i * 0.1f, 0.06f, -0.8f), new Vector3(0.16f, 0.035f, 0.5f), i == 0 ? s.wing : Color.Lerp(s.wing, s.body, 0.4f), new Vector3(0, i * 16f, 0));
        }

        // 다리 (두루미: 뒤로 뻗음)
        if (s.legs)
        {
            foreach (float sx in new[] { -0.1f, 0.1f })
                Shapes.Prim(PrimitiveType.Cylinder, model, new Vector3(sx, -0.25f, -0.8f), new Vector3(0.04f, 0.4f, 0.04f), new Color(0.2f, 0.2f, 0.2f), new Vector3(80, 0, 0));
        }

        // 날개: 두 마디 (어깨 → 팔꿈치 → 끝). 날갯짓할 때 바깥 마디가 늦게 따라와 접혔다 펼쳐짐
        float span = s.bigWings ? 1.6f : 1.05f;
        float chord = s.bigWings ? 0.62f : 0.5f;
        float wx = s.roundBody ? 0.36f : 0.27f;
        wingL = MakeWing(-1f, wx, span, chord, s, out elbowL);
        wingR = MakeWing(1f, wx, span, chord, s, out elbowR);

        // 희귀새: 머리 위 빛나는 별
        if (Kind == BirdKind.Rare)
        {
            var star = Shapes.Prim(PrimitiveType.Cube, model, head + new Vector3(0, headSize + 0.25f, 0), Vector3.one * 0.18f, new Color(1f, 0.95f, 0.5f), new Vector3(45, 0, 45));
            star.name = "RareStar";
        }
    }

    /// <summary>한쪽 날개. side = -1(왼쪽) / 1(오른쪽). 반환값은 어깨, elbow는 바깥 마디의 회전축.</summary>
    Transform MakeWing(float side, float wx, float span, float chord, BirdSpec s, out Transform elbow)
    {
        var root = new GameObject(side < 0 ? "WingL" : "WingR").transform;
        root.SetParent(model, false);
        root.localPosition = new Vector3(side * wx, 0.12f, 0.08f);
        float inner = span * 0.45f, outer = span * 0.55f;

        // 안쪽: 몸에 붙은 넓은 부분 + 앞가장자리 덮깃(몸 색)
        Shapes.Prim(PrimitiveType.Cube, root, new Vector3(side * inner * 0.5f, 0, 0), new Vector3(inner, 0.07f, chord), s.wing);
        Shapes.Prim(PrimitiveType.Cube, root, new Vector3(side * inner * 0.5f, 0.012f, chord * 0.3f), new Vector3(inner, 0.075f, chord * 0.32f), s.body);

        elbow = new GameObject("Elbow").transform;
        elbow.SetParent(root, false);
        elbow.localPosition = new Vector3(side * inner, 0, 0);

        // 바깥: 끝으로 갈수록 좁아지고 뒤로 젖혀짐
        Shapes.Prim(PrimitiveType.Cube, elbow, new Vector3(side * outer * 0.3f, 0, -0.03f), new Vector3(outer * 0.6f, 0.06f, chord * 0.85f), s.wing);
        Shapes.Prim(PrimitiveType.Cube, elbow, new Vector3(side * outer * 0.74f, 0, -0.1f), new Vector3(outer * 0.5f, 0.055f, chord * 0.55f), s.accent);

        // 끝 깃: 큰 날개 새는 손가락처럼 갈라진 깃이 4개
        int fingers = s.bigWings ? 4 : 2;
        for (int i = 0; i < fingers; i++)
        {
            float zz = chord * 0.08f - i * chord * 0.15f - 0.08f;
            Shapes.Prim(PrimitiveType.Cube, elbow, new Vector3(side * (outer * 0.98f + (fingers - i) * 0.02f), 0, zz),
                new Vector3(outer * 0.3f, 0.045f, chord * 0.11f), s.accent, new Vector3(0, side * (-8f - i * 7f), 0));
        }
        return root;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (freeze > 0f)
        {
            freeze -= dt;
            float k = Mathf.Clamp01(freeze / Mathf.Max(0.0001f, freezeMax));
            // 맞은 쪽은 크게 떨기: 큰 진폭에서 작게 수렴
            model.localPosition = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.6f, 0.6f), 0f) * 0.22f * k;
            if (freeze <= 0f)
            {
                model.localPosition = Vector3.zero;
                if (flashing) SetFlash(false);
            }
            return;
        }

        if (!Alive)
        {
            fallVel += Vector3.down * 20f * dt;
            transform.position += fallVel * dt;
            transform.Rotate(400f * dt, 0f, 250f * dt, Space.Self);
            deadTime += dt;
            if (deadTime > 2f || transform.position.y < -2f) Destroy(gameObject);
            return;
        }

        t += dt;
        Vector3 pos = transform.position + dir * speed * dt;
        if (Kind == BirdKind.Special)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir).normalized;
            pos += side * Mathf.Cos(t * 3f) * 6f * dt + Vector3.up * Mathf.Sin(t * 4.5f) * 1.5f * dt;
        }
        else
        {
            pos += Vector3.up * Mathf.Sin(t * 2f + phase) * 0.6f * dt;
        }

        Vector3 vel = (pos - transform.position) / dt;
        transform.position = pos;
        if (vel.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vel), 10f * dt);

        // 날갯짓: 어깨가 먼저, 팔꿈치가 늦게 따라와 날개가 접혔다 펼쳐짐. 큰 날개 새는 가끔 활공
        float ph = t * flapSpeed + phase;
        float amp = 1f;
        if (Spec.bigWings)
        {
            float g = Mathf.Clamp01((Mathf.Sin(t * 0.9f + phase) - 0.1f) / 0.4f);
            amp = Mathf.Lerp(1f, 0.2f, g * g * (3f - 2f * g));
        }
        float a = Mathf.Sin(ph) * 42f * amp;
        float e = (Mathf.Sin(ph - 0.9f) * 28f + 6f) * amp;
        wingL.localRotation = Quaternion.Euler(0, 0, a);
        wingR.localRotation = Quaternion.Euler(0, 0, -a);
        elbowL.localRotation = Quaternion.Euler(0, 0, e);
        elbowR.localRotation = Quaternion.Euler(0, 0, -e);
        model.localPosition = new Vector3(0f, -Mathf.Cos(ph) * 0.05f * amp, 0f);   // 날갯짓에 맞춰 몸이 살짝 오르내림

        float s = baseScale * (1f + punch * 1.5f);
        if (Kind == BirdKind.Rare) s *= 1f + 0.06f * Mathf.Sin(t * 8f);
        model.localScale = Vector3.one * s;
        punch = Mathf.MoveTowards(punch, 0f, dt);

        if (pos.z < -3f || Mathf.Abs(pos.x) > 45f || pos.y > 30f || pos.y < 0.5f) Destroy(gameObject);
    }

    /// <summary>히트스톱: sec초 동안 이 새만 정지 (+ 하얗게 번쩍임).</summary>
    public void Freeze(float sec, bool flash)
    {
        freeze = Mathf.Max(freeze, sec);
        freezeMax = freeze;
        if (flash) SetFlash(true);
    }

    void SetFlash(bool on)
    {
        if (rends == null) return;
        flashing = on;
        var white = Paint.Get(FlashColor);
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].sharedMaterial = on ? white : mats[i];
    }

    /// <summary>피격 처리. 처치되면 true.</summary>
    public bool Hit()
    {
        if (!Alive) return false;
        hp--;
        if (hp > 0)
        {
            punch = 0.2f;
            speed *= 1.15f;
            return false;
        }
        Alive = false;
        fallVel = dir * speed * 0.3f + Vector3.up * 2f;
        var c = GetComponent<Collider>();
        if (c != null) c.enabled = false;
        return true;
    }
}
