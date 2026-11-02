using System.Collections.Generic;
using UnityEngine;

/// <summary>색상별 머티리얼 캐시 (URP 기본 Lit 머티리얼 복제).</summary>
public static class Paint
{
    static Material baseMat;
    static readonly Dictionary<Color, Material> cache = new Dictionary<Color, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        cache.Clear();
        baseMat = null;
    }

    public static Material Get(Color c)
    {
        if (cache.TryGetValue(c, out var m) && m != null) return m;
        if (baseMat == null)
        {
            // 빌드에서 셰이더가 빠지지 않도록 Resources의 머티리얼 에셋을 기반으로 사용
            baseMat = Resources.Load<Material>("Materials/PaintBase");
        }
        if (baseMat == null)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMat = tmp.GetComponent<Renderer>().sharedMaterial;
            Object.DestroyImmediate(tmp);
        }
        m = new Material(baseMat);
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        cache[c] = m;
        return m;
    }
}

/// <summary>도형(프리미티브/원뿔) 생성 헬퍼. 충돌체는 제거됨.</summary>
public static class Shapes
{
    static Mesh cone;

    public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 lpos, Vector3 lscale, Color c, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(t);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = lpos;
        go.transform.localEulerAngles = euler;
        go.transform.localScale = lscale;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.DestroyImmediate(col);
        go.GetComponent<Renderer>().sharedMaterial = Paint.Get(c);
        return go;
    }

    /// <summary>밑면 지름 1, 높이 1인 원뿔 (밑면 중심이 피벗).</summary>
    public static GameObject Cone(Transform parent, Vector3 lpos, Vector3 lscale, Color c)
    {
        if (cone == null) cone = BuildCone(14);
        var go = new GameObject("Cone");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = lpos;
        go.transform.localScale = lscale;
        go.AddComponent<MeshFilter>().sharedMesh = cone;
        go.AddComponent<MeshRenderer>().sharedMaterial = Paint.Get(c);
        return go;
    }

    static Mesh BuildCone(int seg)
    {
        var v = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < seg; i++)
        {
            float a0 = i * Mathf.PI * 2f / seg;
            float a1 = (i + 1) * Mathf.PI * 2f / seg;
            var p0 = new Vector3(Mathf.Cos(a0) * 0.5f, 0, Mathf.Sin(a0) * 0.5f);
            var p1 = new Vector3(Mathf.Cos(a1) * 0.5f, 0, Mathf.Sin(a1) * 0.5f);
            int b = v.Count;
            v.Add(p0); v.Add(Vector3.up); v.Add(p1);
            tris.Add(b); tris.Add(b + 1); tris.Add(b + 2);
        }
        var m = new Mesh { name = "Cone" };
        m.SetVertices(v);
        m.SetTriangles(tris, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
