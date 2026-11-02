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
/// 유도 / 관통 / 바람 / 약한 중력 적용. (폭발은 HuntManager.OnArrowHit에서 처리)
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
    readonly HashSet<Bird> hitBirds = new HashSet<Bird>();

    public static void Spawn(HuntManager m, Vector3 pos, Vector3 velocity, Volley v)
    {
        var go = new GameObject("Arrow");
        go.transform.position = pos;
        go.transform.rotation = Quaternion.LookRotation(velocity);
        var a = go.AddComponent<Arrow>();
        a.mgr = m;
        a.vel = velocity;
        a.volley = v;
        a.pierceLeft = GameData.PierceCount;
        if (v != null) v.alive++;
        BuildModel(go.transform, 0f);
    }

    /// <summary>화살 모델 (촉 끝이 frontZ, 길이 0.8).</summary>
    public static void BuildModel(Transform t, float frontZ)
    {
        Shapes.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0, frontZ - 0.4f), new Vector3(0.035f, 0.4f, 0.035f), new Color(0.55f, 0.38f, 0.2f), new Vector3(90, 0, 0));
        Shapes.Prim(PrimitiveType.Cube, t, new Vector3(0, 0, frontZ + 0.02f), new Vector3(0.07f, 0.07f, 0.14f), new Color(0.7f, 0.72f, 0.75f), new Vector3(0, 0, 45));
        Shapes.Prim(PrimitiveType.Cube, t, new Vector3(0, 0, frontZ - 0.72f), new Vector3(0.16f, 0.01f, 0.16f), new Color(0.9f, 0.2f, 0.2f));
        Shapes.Prim(PrimitiveType.Cube, t, new Vector3(0, 0, frontZ - 0.72f), new Vector3(0.01f, 0.16f, 0.16f), Color.white);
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

        vel += (Vector3.down * Gravity + (mgr != null ? mgr.Wind : Vector3.zero)) * dt;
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
                if (mgr != null) mgr.OnArrowHit(b, p);
                if (pierceLeft <= 0) { Finish(); return; }
                pierceLeft--;
                target = null;
            }
        }
        transform.position += step;
        if (vel.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(vel);
    }

    void Finish()
    {
        if (finished) return;
        finished = true;
        if (volley != null)
        {
            volley.alive--;
            if (volley.alive <= 0 && !volley.hit && mgr != null) mgr.OnVolleyMissed();
        }
        Destroy(gameObject);
    }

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
