using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 1인칭 활 조작: 누르고(드래그) 있으면 시위를 당기고, 떼면 포인터 방향으로 발사.
/// 마우스/터치 모두 Pointer.current 로 처리.
/// </summary>
public class BowController : MonoBehaviour
{
    const float FullDrawTime = 0.35f;

    HuntManager mgr;
    Camera cam;
    Transform rig, nocked;
    LineRenderer str;
    Vector3 tipTop, tipBot;
    float draw, cooldown, cooldownMax = 0.01f;
    bool waitRelease;
    float rapidTimer;

    static bool OverUI()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        return es != null && es.IsPointerOverGameObject();
    }
    bool drawing, hasAim;

    public Vector2 AimScreen { get; private set; }
    public float Draw01 => draw;
    public bool IsDrawing => drawing;
    public float CooldownLeft01 => cooldown > 0f ? Mathf.Clamp01(cooldown / cooldownMax) : 0f;
    public int ShotsFired { get; private set; }

    public void Init(HuntManager m, Camera c)
    {
        mgr = m;
        cam = c;
        rig = new GameObject("BowRig").transform;
        rig.SetParent(cam.transform, false);
        rig.localPosition = new Vector3(-0.15f, -0.24f, 0.75f);
        rig.localScale = Vector3.one * 0.4f;

        var wood = new Color(0.45f, 0.27f, 0.12f);
        const float R = 0.5f;
        const int seg = 10;
        float maxA = 62f * Mathf.Deg2Rad;
        Vector3 prev = ArcPt(-maxA, R);
        for (int i = 1; i <= seg; i++)
        {
            float a = Mathf.Lerp(-maxA, maxA, i / (float)seg);
            Vector3 p = ArcPt(a, R);
            float len = (p - prev).magnitude;
            var g = Shapes.Prim(PrimitiveType.Cube, rig, (p + prev) * 0.5f, new Vector3(0.07f, len * 1.08f, 0.09f), wood);
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, p - prev);
            prev = p;
        }
        Shapes.Prim(PrimitiveType.Cube, rig, Vector3.zero, new Vector3(0.08f, 0.16f, 0.08f), new Color(0.2f, 0.12f, 0.08f));
        tipTop = ArcPt(maxA, R);
        tipBot = ArcPt(-maxA, R);

        str = new GameObject("String").AddComponent<LineRenderer>();
        str.transform.SetParent(rig, false);
        str.useWorldSpace = false;
        str.positionCount = 3;
        str.widthMultiplier = 0.004f;
        var sh = Shader.Find("Sprites/Default");
        str.sharedMaterial = sh != null ? new Material(sh) : Paint.Get(Color.white);
        str.startColor = str.endColor = new Color(0.95f, 0.93f, 0.85f);
        str.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        nocked = new GameObject("NockedArrow").transform;
        nocked.SetParent(rig, false);
        Arrow.BuildModel(nocked, 0.8f);

        AimScreen = new Vector2(Screen.width * 0.5f, Screen.height * 0.55f);
    }

    static Vector3 ArcPt(float a, float r) => new Vector3(0f, r * Mathf.Sin(a), r * (Mathf.Cos(a) - 1f));

    void Update()
    {
        if (cam == null) return;
        float dt = Time.deltaTime;

        var p = Pointer.current;
        if (p != null)
        {
            Vector2 pos = p.position.ReadValue();
            if (hasAim || pos != Vector2.zero) { AimScreen = pos; hasAim = true; }
        }
        if (cooldown > 0f) cooldown -= dt;
        bool pressed = p != null && p.press.isPressed;

        // 일시정지 중엔 조작 안 함. 풀린 뒤에는 버튼에서 손을 뗄 때까지 입력 무시
        if (mgr.Paused) { drawing = false; draw = 0f; waitRelease = true; return; }
        if (waitRelease) { if (pressed) pressed = false; else waitRelease = false; }

        if (mgr.Running && mgr.RapidActive)
        {
            // 속사 스킬: 당길 필요 없이 꾹 누르고 있으면 연사
            drawing = false;
            draw = 1f;
            rapidTimer -= dt;
            if (pressed && !OverUI() && rapidTimer <= 0f)
            {
                Fire();
                rapidTimer = 1f / GameData.RapidRate;
            }
        }
        else if (mgr.Running)
        {
            if (draw >= 1f && !drawing) draw = 0f;   // 속사가 끝난 직후 시위 원위치
            if (!drawing && pressed && cooldown <= 0f && !OverUI())
            {
                drawing = true;
                Sfx.PlayVar("draw", 0.45f, 0.04f);
            }
            if (drawing)
            {
                bool wasFull = draw >= 1f;
                draw = Mathf.MoveTowards(draw, 1f, dt / GameData.DrawTime);
                // 끝까지 당기면 '딱' 소리로 발사 가능을 알려줌
                if (!wasFull && draw >= 1f) Sfx.Play("tick", 0.5f, 1.35f);
                if (!pressed)
                {
                    if (draw >= 1f)
                    {
                        Fire();
                        cooldownMax = GameData.FireCooldown;
                        cooldown = cooldownMax;
                    }
                    else
                    {
                        // 덜 당기고 놓으면 발사하지 않고 시위만 풀림
                        Sfx.Play("miss", 0.35f, 1.3f);
                    }
                    drawing = false;
                    draw = 0f;
                }
            }
        }
        else
        {
            drawing = false;
            draw = Mathf.MoveTowards(draw, 0f, dt * 4f);
        }

        // 활 조준
        Ray ray = cam.ScreenPointToRay(AimScreen);
        Vector3 target = ray.GetPoint(40f);
        Quaternion want = Quaternion.LookRotation(target - rig.position, cam.transform.up) * Quaternion.Euler(0f, 12f, -25f);
        rig.rotation = Quaternion.Slerp(rig.rotation, want, 1f - Mathf.Exp(-20f * dt));

        // 시위/화살 비주얼
        float nockZ = tipTop.z - draw * 0.34f;
        str.SetPosition(0, tipTop);
        str.SetPosition(1, new Vector3(0f, 0f, nockZ));
        str.SetPosition(2, tipBot);
        nocked.gameObject.SetActive(cooldown <= 0f && mgr.Running);
        nocked.localPosition = new Vector3(0f, 0f, nockZ);
    }

    void Fire()
    {
        ShotsFired++;
        Sfx.Play("shoot", 0.55f + 0.35f * draw, 0.95f + 0.15f * draw);
        Ray ray = cam.ScreenPointToRay(AimScreen);
        Vector3 target = Physics.Raycast(ray, out RaycastHit hit, 200f) ? hit.point : ray.GetPoint(45f);
        Vector3 spawn = rig.position + rig.forward * 0.3f;
        Vector3 dir = (target - spawn).normalized;
        float speed = GameData.ArrowSpeed * Mathf.Lerp(0.6f, 1f, draw);
        int n = GameData.ArrowCount;
        var volley = new Volley();
        const float spread = 4.5f;
        for (int i = 0; i < n; i++)
        {
            float ang = (i - (n - 1) * 0.5f) * spread;
            Vector3 d = Quaternion.AngleAxis(ang, cam.transform.up) * dir;
            Arrow.Spawn(mgr, spawn, d * speed, volley);
        }
    }
}
