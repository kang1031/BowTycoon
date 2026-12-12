using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 손맛 연출 모음 (사쿠라이 원칙 기반).
/// - 히트스톱: 새 단위 정지는 Bird.Freeze, 화면 전체 정지는 Stop (#003, #047)
/// - 히트마크: 불꽃 줄기 + 깃털, 밝은색/어두운색을 섞어 어떤 배경에서도 보이게 (#016, #130)
/// - 폭발: 섬광 → 화염 → 검은 연기 → 수렴 (#056)
/// - 화면 흔들림: 처음 강하게 점점 수렴, 작은 흔들림은 세로만 (#103)
/// 파티클은 미리 만들어 둔 프리미티브를 재사용하고, 히트스톱 중에도 계속 움직임.
/// </summary>
public class HitFx : MonoBehaviour
{
    // ================= 튜닝 값 =================
    public const float BirdFreezeNormal = 0.07f;      // 일반 처치: 그 새만 약 4F 정지
    public const float BirdFreezeCrit = 0.10f;        // 치명타 처치
    public const float BirdFreezeRare = 0.12f;        // 희귀새/불사조 처치
    public const float BirdFreezeHit = 0.05f;         // 체력이 남은 새(불사조) 명중
    public const float GlobalStopRare = 4f / 60f;     // 희귀새 처치: 화면 전체 4F 정지
    public const float GlobalStopSpecial = 7f / 60f;  // 불사조 처치: 화면 전체 7F 정지
    const float GlobalStopGap = 0.25f;                // 화면 정지가 너무 잦지 않도록 최소 간격(초)
    const int CubePool = 220, SpherePool = 60;

    static HitFx inst;

    class Item { public Transform t; public Renderer r; public bool sphere; }
    enum Curve { Shrink, LateShrink, Pop, Smoke }
    struct P
    {
        public Item it;
        public Vector3 vel, spin, scale0;
        public float life, max, drag, grav, delay;
        public bool stretch;
        public Curve curve;
    }

    readonly Stack<Item> freeCube = new Stack<Item>(), freeSphere = new Stack<Item>();
    readonly List<P> active = new List<P>();

    Camera cam;
    Quaternion camBaseRot;
    float shakeAmp, shakeTime, shakeDur;
    bool shakeVertical;
    int shakeFlip = 1;

    bool stopping;
    float stopUntil, lastStop = -10f;

    // ================= 초기화 =================
    /// <summary>카메라 기준 회전 갱신 (마우스 시점). 흔들림은 이 위에 더해짐.</summary>
    public static void SetBaseRotation(Quaternion q) { if (inst != null) inst.camBaseRot = q; }

    public static void Init(Camera c)
    {
        if (inst != null) Destroy(inst.gameObject);
        var go = new GameObject("HitFx");
        inst = go.AddComponent<HitFx>();
        inst.cam = c;
        inst.camBaseRot = c.transform.rotation;
        for (int i = 0; i < CubePool; i++) inst.freeCube.Push(inst.Make(false));
        for (int i = 0; i < SpherePool; i++) inst.freeSphere.Push(inst.Make(true));
    }

    Item Make(bool sphere)
    {
        var go = Shapes.Prim(sphere ? PrimitiveType.Sphere : PrimitiveType.Cube, transform, Vector3.zero, Vector3.one, Color.white);
        var r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        go.SetActive(false);
        return new Item { t = go.transform, r = r, sphere = sphere };
    }

    void OnDestroy()
    {
        if (inst == this)
        {
            if (stopping) Time.timeScale = 1f;
            inst = null;
        }
    }

    // 일시정지(timeScale 0) 중엔 멈추고, 히트스톱 중엔 계속 움직임
    float Dt => (Time.timeScale > 0f || stopping) ? Time.unscaledDeltaTime : 0f;

    // ================= 화면 전체 히트스톱 =================
    public static void Stop(float sec)
    {
        if (inst == null) return;
        if (Time.timeScale <= 0f && !inst.stopping) return;  // 일시정지 중
        float now = Time.unscaledTime;
        if (!inst.stopping && now - inst.lastStop < GlobalStopGap) return;
        inst.stopping = true;
        inst.stopUntil = Mathf.Max(inst.stopUntil, now + sec);
        inst.lastStop = now;
        Time.timeScale = 0f;
    }

    /// <summary>일시정지·씬 종료 전에 호출: 진행 중인 히트스톱을 해제.</summary>
    public static void CancelStop()
    {
        if (inst == null || !inst.stopping) return;
        inst.stopping = false;
        Time.timeScale = 1f;
    }

    // ================= 화면 흔들림 =================
    /// <summary>deg: 최대 회전 각도. 작은 흔들림은 verticalOnly로 세로만.</summary>
    public static void Shake(float deg, float dur, bool verticalOnly)
    {
        if (inst == null) return;
        float remain = inst.shakeDur > 0f ? inst.shakeAmp * Mathf.Max(0f, 1f - inst.shakeTime / inst.shakeDur) : 0f;
        if (deg < remain) return;   // 더 큰 흔들림이 진행 중이면 유지
        inst.shakeAmp = deg;
        inst.shakeDur = dur;
        inst.shakeTime = 0f;
        inst.shakeVertical = verticalOnly;
    }

    // ================= 이펙트 =================
    bool Spawn(bool sphere, Color c, Vector3 pos, out Item it)
    {
        var s = sphere ? freeSphere : freeCube;
        if (s.Count == 0) { it = null; return false; }   // 풀이 다 차면 생략 (부하 상한)
        it = s.Pop();
        it.r.sharedMaterial = Paint.Get(c);
        it.t.position = pos;
        it.t.rotation = Random.rotation;
        return true;
    }

    void Add(Item it, Vector3 vel, Vector3 scale0, float life, Curve curve, float drag = 0f, float grav = 0f, float delay = 0f, bool stretch = false, Vector3 spin = default)
    {
        it.t.localScale = delay > 0f ? Vector3.zero : scale0 * CurveAt(curve, 0f);
        it.t.gameObject.SetActive(delay <= 0f);
        if (stretch && vel.sqrMagnitude > 0.001f) it.t.rotation = Quaternion.LookRotation(vel);
        active.Add(new P { it = it, vel = vel, scale0 = scale0, max = life, curve = curve, drag = drag, grav = grav, delay = delay, stretch = stretch, spin = spin });
    }

    /// <summary>깃털: 새의 몸·날개·배 색 + 어두운 색을 섞어 흩날림.</summary>
    public static void Feathers(Vector3 p, Color[] cols, int n, float size)
    {
        if (inst == null || cols == null || cols.Length == 0) return;
        for (int i = 0; i < n; i++)
        {
            if (!inst.Spawn(false, cols[i % cols.Length], p + Random.insideUnitSphere * 0.25f * size, out var it)) return;
            Vector3 v = Random.onUnitSphere * Random.Range(3f, 7f) * size + Vector3.up * 1.5f;
            Vector3 sc = new Vector3(0.24f, 0.03f, 0.13f) * size * Random.Range(0.8f, 1.25f);
            Vector3 spin = new Vector3(Random.Range(-720f, 720f), Random.Range(-360f, 360f), Random.Range(-720f, 720f));
            inst.Add(it, v, sc, Random.Range(0.45f, 0.75f), Curve.LateShrink, 4.5f, 3f, 0f, false, spin);
        }
    }

    /// <summary>히트마크: 순간 섬광 + 사방으로 튀는 불꽃 줄기 (흰색·노랑 + 어두운 줄기 조금).</summary>
    public static void Sparks(Vector3 p, int n, float size)
    {
        if (inst == null) return;
        if (inst.Spawn(true, new Color(1f, 0.98f, 0.85f), p, out var core))
            inst.Add(core, Vector3.zero, Vector3.one * 0.9f * size, 0.09f, Curve.Pop);
        Color[] cols = { Color.white, new Color(1f, 0.85f, 0.25f), new Color(1f, 0.95f, 0.6f), new Color(0.12f, 0.1f, 0.1f) };
        for (int i = 0; i < n; i++)
        {
            if (!inst.Spawn(false, cols[i % cols.Length], p, out var it)) return;
            Vector3 v = Random.onUnitSphere * Random.Range(10f, 16f) * size;
            inst.Add(it, v, new Vector3(0.06f, 0.06f, 0.55f) * size, Random.Range(0.11f, 0.16f), Curve.Shrink, 9f, 0f, 0f, true);
        }
    }

    /// <summary>폭발: 섬광 → 화염 → 검은 연기 → 수렴. r = 폭발 반경.</summary>
    public static void Explosion(Vector3 p, float r)
    {
        if (inst == null) return;
        // 1) 섬광: 아주 짧고 밝게
        if (inst.Spawn(true, new Color(1f, 1f, 0.88f), p, out var flash))
            inst.Add(flash, Vector3.zero, Vector3.one * r * 1.5f, 0.07f, Curve.Pop);
        // 2) 화염: 중앙에서 힘차게 + 바깥으로 튀는 불덩이
        if (inst.Spawn(true, new Color(1f, 0.55f, 0.12f), p, out var ball))
            inst.Add(ball, Vector3.zero, Vector3.one * r * 2f, 0.24f, Curve.Pop, 0f, 0f, 0.03f);
        Color[] fire = { new Color(1f, 0.82f, 0.25f), new Color(1f, 0.35f, 0.08f) };
        for (int i = 0; i < 6; i++)
            if (inst.Spawn(true, fire[i % 2], p, out var f))
                inst.Add(f, Random.onUnitSphere * r * 6f, Vector3.one * r * Random.Range(0.6f, 0.9f), Random.Range(0.2f, 0.28f), Curve.Pop, 7f, 0f, 0.03f);
        // 3) 검은 연기: 화염과 교대하듯 조금 늦게 나와 위로 피어오르며 사라짐
        Color[] smoke = { new Color(0.16f, 0.14f, 0.14f), new Color(0.3f, 0.27f, 0.26f) };
        for (int i = 0; i < 5; i++)
            if (inst.Spawn(true, smoke[i % 2], p + Random.insideUnitSphere * r * 0.4f, out var s))
            {
                Vector3 v = new Vector3(Random.Range(-1f, 1f), Random.Range(1.2f, 2.2f), Random.Range(-1f, 1f)) * r;
                inst.Add(s, v, Vector3.one * r * Random.Range(0.8f, 1.1f), Random.Range(0.55f, 0.75f), Curve.Smoke, 2.5f, 0f, Random.Range(0.1f, 0.16f));
            }
        // 4) 불씨
        Sparks(p, 6, Mathf.Clamp(r * 0.6f, 0.7f, 1.6f));
    }

    static float CurveAt(Curve c, float u)
    {
        switch (c)
        {
            case Curve.Shrink: return 1f - u;
            case Curve.LateShrink: return u < 0.6f ? 1f : 1f - (u - 0.6f) / 0.4f;
            case Curve.Pop: return u < 0.25f ? Mathf.Lerp(0.35f, 1f, u / 0.25f) : 1f - (u - 0.25f) / 0.75f;
            case Curve.Smoke: return Mathf.Lerp(0.6f, 1.25f, u) * (u > 0.7f ? (1f - u) / 0.3f : 1f);
        }
        return 1f;
    }

    // ================= 갱신 =================
    void Update()
    {
        if (stopping && Time.unscaledTime >= stopUntil)
        {
            stopping = false;
            Time.timeScale = 1f;
        }

        float dt = Dt;
        if (dt <= 0f) return;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var p = active[i];
            if (p.delay > 0f)
            {
                p.delay -= dt;
                if (p.delay <= 0f) p.it.t.gameObject.SetActive(true);
                else { active[i] = p; continue; }
            }
            p.life += dt;
            float u = p.life / p.max;
            if (u >= 1f)
            {
                p.it.t.gameObject.SetActive(false);
                (p.it.sphere ? freeSphere : freeCube).Push(p.it);
                active[i] = active[active.Count - 1];
                active.RemoveAt(active.Count - 1);
                continue;
            }
            p.vel *= Mathf.Exp(-p.drag * dt);
            p.vel += Vector3.down * p.grav * dt;
            p.it.t.position += p.vel * dt;
            if (p.stretch) { if (p.vel.sqrMagnitude > 0.01f) p.it.t.rotation = Quaternion.LookRotation(p.vel); }
            else if (p.spin != Vector3.zero) p.it.t.Rotate(p.spin * dt, Space.Self);
            p.it.t.localScale = p.scale0 * CurveAt(p.curve, u);
            active[i] = p;
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;
        float dt = Dt;
        if (shakeTime < shakeDur)
        {
            shakeTime += dt;
            float k = Mathf.Clamp01(1f - shakeTime / shakeDur);
            float a = shakeAmp * k * k;            // 처음 강하게, 점점 수렴
            shakeFlip = -shakeFlip;                // 좌우/상하로 번갈아 흔들어 '떨림'으로 보이게
            float v = a * shakeFlip * Random.Range(0.6f, 1f);
            float h = shakeVertical ? 0f : a * Random.Range(-0.8f, 0.8f);
            cam.transform.rotation = camBaseRot * Quaternion.Euler(v, h, 0f);
        }
        else cam.transform.rotation = camBaseRot;
    }
}
