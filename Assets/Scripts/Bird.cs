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
    Transform model, wingL, wingR;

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
    }

    void BuildModel()
    {
        var s = Spec;
        model = new GameObject("Model").transform;
        model.SetParent(transform, false);
        model.localScale = Vector3.one * baseScale;

        // 몸통
        Vector3 bodyScale = s.roundBody ? new Vector3(0.85f, 0.8f, 0.9f) : new Vector3(0.7f, 0.55f, 1.05f);
        Shapes.Prim(PrimitiveType.Sphere, model, Vector3.zero, bodyScale, s.body);
        Shapes.Prim(PrimitiveType.Sphere, model, new Vector3(0, -0.08f, 0.1f), Vector3.Scale(bodyScale, new Vector3(0.78f, 0.72f, 0.68f)), s.belly);

        // 머리 (두루미는 긴 목)
        Vector3 head = s.roundBody ? new Vector3(0, 0.35f, 0.35f) : new Vector3(0, 0.22f, 0.5f);
        if (s.longNeck)
        {
            Shapes.Prim(PrimitiveType.Cylinder, model, new Vector3(0, 0.38f, 0.6f), new Vector3(0.12f, 0.3f, 0.12f), s.body, new Vector3(40, 0, 0));
            head = new Vector3(0, 0.6f, 0.82f);
        }
        float headSize = s.roundBody ? 0.55f : 0.45f;
        Shapes.Prim(PrimitiveType.Sphere, model, head, Vector3.one * headSize, s.longNeck ? s.belly : s.body);
        if (s.longNeck) Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(0, 0.15f, 0), Vector3.one * 0.18f, s.accent); // 두루미 붉은 정수리

        // 부리
        if (s.hookBeak)
            Shapes.Prim(PrimitiveType.Cube, model, head + new Vector3(0, -0.06f, 0.27f), new Vector3(0.12f, 0.12f, 0.2f), new Color(0.95f, 0.8f, 0.2f), new Vector3(35, 0, 0));
        else if (s.longNeck)
            Shapes.Prim(PrimitiveType.Cube, model, head + new Vector3(0, -0.03f, 0.4f), new Vector3(0.07f, 0.07f, 0.5f), new Color(0.35f, 0.3f, 0.2f));
        else
            Shapes.Prim(PrimitiveType.Cube, model, head + new Vector3(0, -0.04f, 0.3f), new Vector3(0.12f, 0.1f, 0.25f), new Color(1f, 0.6f, 0.1f));

        // 눈
        float ex = headSize * 0.3f, ey = headSize * 0.18f, ez = headSize * 0.38f;
        if (s.bigEyes)
        {
            foreach (float sx in new[] { -1f, 1f })
            {
                Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(sx * ex, ey, ez), Vector3.one * 0.2f, s.accent);
                Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(sx * ex, ey, ez + 0.07f), Vector3.one * 0.1f, Color.black);
            }
        }
        else
        {
            foreach (float sx in new[] { -1f, 1f })
                Shapes.Prim(PrimitiveType.Sphere, model, head + new Vector3(sx * ex, ey, ez), Vector3.one * 0.08f, Color.black);
        }

        // 볏 (머리 깃)
        if (s.crest)
            Shapes.Cone(model, head + new Vector3(0, headSize * 0.35f, -0.05f), new Vector3(0.16f, 0.35f, 0.16f), s.accent);

        // 꼬리
        if (s.longTail)
        {
            Shapes.Prim(PrimitiveType.Cube, model, new Vector3(0, 0.05f, -0.95f), new Vector3(0.22f, 0.04f, 1.0f), s.wing);
            Shapes.Prim(PrimitiveType.Cube, model, new Vector3(0, 0.05f, -1.45f), new Vector3(0.3f, 0.04f, 0.25f), s.accent);
        }
        else
            Shapes.Prim(PrimitiveType.Cube, model, new Vector3(0, 0.05f, -0.62f), new Vector3(0.38f, 0.05f, 0.45f), s.wing);

        // 다리 (두루미)
        if (s.legs)
        {
            foreach (float sx in new[] { -0.1f, 0.1f })
                Shapes.Prim(PrimitiveType.Cylinder, model, new Vector3(sx, -0.25f, -0.8f), new Vector3(0.04f, 0.4f, 0.04f), new Color(0.2f, 0.2f, 0.2f), new Vector3(80, 0, 0));
        }

        // 날개
        float wl = s.bigWings ? 1.5f : 1.0f;
        float wx = s.roundBody ? 0.36f : 0.28f;
        wingL = new GameObject("WingL").transform;
        wingL.SetParent(model, false);
        wingL.localPosition = new Vector3(-wx, 0.1f, 0);
        Shapes.Prim(PrimitiveType.Cube, wingL, new Vector3(-wl * 0.5f, 0, 0), new Vector3(wl, 0.06f, 0.5f), s.wing);
        Shapes.Prim(PrimitiveType.Cube, wingL, new Vector3(-wl * 0.85f, 0, -0.05f), new Vector3(wl * 0.3f, 0.065f, 0.4f), s.accent);

        wingR = new GameObject("WingR").transform;
        wingR.SetParent(model, false);
        wingR.localPosition = new Vector3(wx, 0.1f, 0);
        Shapes.Prim(PrimitiveType.Cube, wingR, new Vector3(wl * 0.5f, 0, 0), new Vector3(wl, 0.06f, 0.5f), s.wing);
        Shapes.Prim(PrimitiveType.Cube, wingR, new Vector3(wl * 0.85f, 0, -0.05f), new Vector3(wl * 0.3f, 0.065f, 0.4f), s.accent);

        // 희귀새: 머리 위 빛나는 별
        if (Kind == BirdKind.Rare)
        {
            var star = Shapes.Prim(PrimitiveType.Cube, model, head + new Vector3(0, headSize + 0.25f, 0), Vector3.one * 0.18f, new Color(1f, 0.95f, 0.5f), new Vector3(45, 0, 45));
            star.name = "RareStar";
        }
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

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
        if (mgr != null) pos += mgr.Wind * 0.25f * dt;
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

        float a = Mathf.Sin(t * flapSpeed + phase) * 45f;
        wingL.localRotation = Quaternion.Euler(0, 0, a);
        wingR.localRotation = Quaternion.Euler(0, 0, -a);

        float s = baseScale * (1f + punch * 1.5f);
        if (Kind == BirdKind.Rare) s *= 1f + 0.06f * Mathf.Sin(t * 8f);
        model.localScale = Vector3.one * s;
        punch = Mathf.MoveTowards(punch, 0f, dt);

        if (pos.z < -3f || Mathf.Abs(pos.x) > 45f || pos.y > 30f || pos.y < 0.5f) Destroy(gameObject);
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
