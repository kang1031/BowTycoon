using System.Collections.Generic;
using UnityEngine;

/// <summary>한 번 발사한 화살 묶음 (다중 사격). 전부 빗나가면 콤보 초기화.</summary>
public class Volley
{
    public int alive;
    public bool hit;
}

/// <summary>
/// 화살 투사체: 매 프레임 SphereCastAll로 피격 판정.
/// 유도 / 관통 / 약한 중력 적용. (폭발은 HuntManager.OnArrowHit에서 처리)
/// </summary>
public class Arrow : MonoBehaviour
{
    const float Gravity = 0.6f;
    const float Radius = 0.2f;

    HuntManager mgr;
    Vector3 vel;
    float life;
    Bird target;
    Volley volley;
    int pierceLeft;
    bool finished;
    ArrowTrail.Trail trail;   // 화면에 그리는 궤적 선
    bool perfect;   // PERFECT 타이밍에 쏜 화살 (치명타 확률 보너스)
    readonly HashSet<Bird> hitBirds = new HashSet<Bird>();

    public static void Spawn(HuntManager m, Vector3 pos, Vector3 velocity, Volley v, bool perfect = false)
    {
        var go = new GameObject("Arrow");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(velocity);
        var a = go.AddComponent<Arrow>();
        a.mgr = m;
        a.vel = velocity;
        a.volley = v;
        a.perfect = perfect;
        a.pierceLeft = GameData.PierceCount;
        a.trail = ArrowTrail.Begin(perfect);
        ArrowTrail.Push(a.trail, pos);
        if (v != null) v.alive++;
        // 모형을 한 번만 만들고 복제 (부품이 많아 속사·다중 사격 때 매번 만들면 버벅임)
        if (template == null)
        {
            template = new GameObject("ArrowTemplate");
            template.SetActive(false);
            BuildModel(template.transform, 0f);
        }
        var model = Instantiate(template, go.transform, false);
        model.name = "Model";
        model.SetActive(true);
    }

    static GameObject template;

    /// <summary>화살 모델 (촉 끝이 frontZ, 길이 0.8): 넓적한 철촉 + 띠 무늬 + 깃 3장(한 장은 빨간 기준 깃) + 오늬.</summary>
    public static void BuildModel(Transform t, float frontZ)
    {
        var shaftC = new Color(0.72f, 0.55f, 0.32f);
        var steel = new Color(0.80f, 0.82f, 0.86f);
        var dark = new Color(0.18f, 0.12f, 0.08f);
        var toForward = Quaternion.Euler(90f, 0f, 0f);   // 원뿔/원기둥의 +y를 앞(+z)으로

        // 화살대
        Shapes.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0, frontZ - 0.42f), new Vector3(0.03f, 0.37f, 0.03f), shaftC, new Vector3(90, 0, 0));
        // 촉: 넓적한 철촉 (납작한 원뿔 두 개를 열십자로)
        foreach (var sc in new[] { new Vector3(0.08f, 0.16f, 0.022f), new Vector3(0.022f, 0.16f, 0.08f) })
        {
            var h = Shapes.Cone(t, new Vector3(0, 0, frontZ - 0.16f), sc, steel);
            h.transform.localRotation = toForward;
        }
        Shapes.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0, frontZ - 0.17f), new Vector3(0.042f, 0.02f, 0.042f), dark, new Vector3(90, 0, 0));
        // 띠 무늬
        Shapes.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0, frontZ - 0.55f), new Vector3(0.034f, 0.012f, 0.034f), new Color(0.85f, 0.2f, 0.18f), new Vector3(90, 0, 0));
        Shapes.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0, frontZ - 0.58f), new Vector3(0.034f, 0.008f, 0.034f), Color.white, new Vector3(90, 0, 0));
        // 깃 3장: 120도씩 돌려 달고 뾰족한 쪽이 앞을 향하게
        for (int k = 0; k < 3; k++)
        {
            var spin = Quaternion.Euler(0f, 0f, 90f + k * 120f);
            var vane = Shapes.Cone(t, new Vector3(0, 0, frontZ - 0.8f) + spin * new Vector3(0.045f, 0f, 0f), new Vector3(0.09f, 0.2f, 0.006f), k == 0 ? new Color(0.9f, 0.22f, 0.2f) : new Color(0.96f, 0.94f, 0.88f));
            vane.transform.localRotation = spin * toForward;
        }
        // 오늬 (시위에 거는 끝)
        Shapes.Prim(PrimitiveType.Cube, t, new Vector3(0, 0, frontZ - 0.81f), new Vector3(0.036f, 0.036f, 0.04f), dark);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        life += dt;
        if (life > 3.5f) { Finish(); return; }

        int hl = GameData.Level(UpgradeId.Homing);
        if (hl > 0)
        {
            if (target == null || !target.Alive || hitBirds.Contains(target)) target = FindTarget(GameData.HomingRangeAt(hl));
            if (target != null)
            {
                Vector3 want = (target.transform.position - transform.position).normalized * vel.magnitude;
                vel = Vector3.RotateTowards(vel, want, GameData.HomingTurnAt(hl) * Mathf.Deg2Rad * dt, 0f);
            }
        }

        vel += Vector3.down * Gravity * dt;
        Vector3 step = vel * dt;
        float dist = step.magnitude;
        if (dist > 0f)
        {
            var hits = Physics.SphereCastAll(transform.position, Radius, step / dist, dist, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
            foreach (var hit in hits)
            {
                var b = hit.collider.GetComponentInParent<Bird>();
                if (b == null || !b.Alive || hitBirds.Contains(b)) continue;
                hitBirds.Add(b);
                if (volley != null) volley.hit = true;
                Vector3 p = hit.distance > 0f ? hit.point : b.transform.position;
                if (mgr != null) mgr.OnArrowHit(b, p, perfect);
                if (pierceLeft <= 0) { Finish(); return; }
                pierceLeft--;
                target = null;
            }
        }
        transform.position += step;
        ArrowTrail.Push(trail, transform.position);
        if (vel.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(vel);
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        if (trail != null) trail.dead = true;
        if (volley != null)
        {
            volley.alive--;
            if (volley.alive <= 0 && !volley.hit && mgr != null) mgr.OnVolleyMissed();
        }
        Destroy(gameObject);
    }

    void OnDestroy() { if (trail != null) trail.dead = true; }

    Bird FindTarget(float range)
    {
        Bird best = null;
        float bestScore = float.MaxValue;
        Vector3 fwd = vel.normalized;
        foreach (var b in Bird.All)
        {
            if (b == null || !b.Alive || hitBirds.Contains(b)) continue;
            Vector3 to = b.transform.position - transform.position;
            float d = to.magnitude;
            if (d > range) continue;
            float ang = Vector3.Angle(fwd, to);
            if (ang > 50f) continue;
            float s = d + ang * 0.2f;
            if (s < bestScore) { bestScore = s; best = b; }
        }
        return best;
    }
}
