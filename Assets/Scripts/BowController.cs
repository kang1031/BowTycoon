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
        if (Cursor.lockState == CursorLockMode.Locked) return false;   // 커서 잠금 중엔 가운데 조준점 UI를 버튼으로 오인하지 않게
        var es = UnityEngine.EventSystems.EventSystem.current;
        return es != null && es.IsPointerOverGameObject();
    }
    bool drawing, hasAim;
    Vector2 rawAim;           // 실제 포인터 위치 (흔들림 적용 전)
    float fullHold, swayT;    // 끝까지 당긴 뒤 버틴 시간

    // FPS식 시점: 마우스를 움직인 만큼 카메라가 돌고, 조준점은 화면 가운데 고정
    public const float YawLimit = 65f;      // 좌우 최대 회전 (새가 나오는 범위를 덮을 만큼)
    public const float PitchUp = 50f;       // 위로 최대
    public const float PitchDown = 10f;     // 아래로 최대
    float yaw, pitch;                       // pitch: +가 아래 (Unity x축 회전)

    public Vector2 AimScreen { get; private set; }
    public float Draw01 => draw;
    public bool IsDrawing => drawing;
    public float CooldownLeft01 => cooldown > 0f ? Mathf.Clamp01(cooldown / cooldownMax) : 0f;
    public int ShotsFired { get; private set; }
    /// <summary>지금 놓으면 PERFECT (끝까지 당긴 직후 짧은 구간)</summary>
    public bool InPerfect => drawing && draw >= 1f && fullHold <= GameData.PerfectWindow;
    /// <summary>오래 버텨서 생긴 조준 흔들림 정도 (0~1)</summary>
    public float Sway01 { get; private set; }

    public void Init(HuntManager m, Camera c)
    {
        mgr = m;
        cam = c;
        rig = new GameObject("BowRig").transform;
        rig.SetParent(cam.transform, false);
        rig.localPosition = new Vector3(-0.34f, -0.3f, 0.75f);   // 화면 아래 왼쪽: 안내 문구와 화면 중앙을 가리지 않게
        rig.localScale = Vector3.one * 0.4f;

        // 활: 손잡이 쪽은 두껍고 끝으로 갈수록 가늘어지는 리커브 활 (끝이 앞으로 살짝 휘어짐)
        var wood = new Color(0.52f, 0.31f, 0.14f);
        var woodDark = new Color(0.33f, 0.18f, 0.08f);
        var leather = new Color(0.20f, 0.11f, 0.06f);
        var brass = new Color(0.86f, 0.66f, 0.28f);
        var horn = new Color(0.93f, 0.86f, 0.70f);
        const int seg = 16;
        Vector3 prev = BowPt(-1f);
        for (int i = 1; i <= seg; i++)
        {
            float u0 = -1f + 2f * (i - 1) / seg, u1 = -1f + 2f * i / seg;
            Vector3 p = BowPt(u1);
            Vector3 d = p - prev;
            float len = d.magnitude;
            float k = Mathf.Abs((u0 + u1) * 0.5f);
            float w = Mathf.Lerp(0.09f, 0.04f, k), dep = Mathf.Lerp(0.11f, 0.05f, k);
            Vector3 mid = (p + prev) * 0.5f;
            var rot = Quaternion.FromToRotation(Vector3.up, d);
            var limb = Shapes.Prim(PrimitiveType.Cube, rig, mid, new Vector3(w, len * 1.1f, dep), wood);
            limb.transform.localRotation = rot;
            // 등면(과녁 쪽)은 진한 나무색 한 줄
            Vector3 n = new Vector3(0f, -d.z, d.y).normalized;
            var back = Shapes.Prim(PrimitiveType.Cube, rig, mid + n * dep * 0.45f, new Vector3(w * 0.75f, len * 1.1f, dep * 0.25f), woodDark);
            back.transform.localRotation = rot;
            prev = p;
        }
        // 손잡이: 가죽 감기 + 금속 띠
        Shapes.Prim(PrimitiveType.Cube, rig, Vector3.zero, new Vector3(0.11f, 0.22f, 0.12f), leather);
        foreach (float y in new[] { -0.1f, 0.1f })
            Shapes.Prim(PrimitiveType.Cube, rig, new Vector3(0f, y, 0f), new Vector3(0.115f, 0.018f, 0.125f), brass);
        // 끝: 뿔 장식 (시위를 거는 곳)
        tipTop = BowPt(1f);
        tipBot = BowPt(-1f);
        foreach (var tip in new[] { tipTop, tipBot })
            Shapes.Prim(PrimitiveType.Cube, rig, tip, new Vector3(0.05f, 0.06f, 0.06f), horn);

        str = new GameObject("String").AddComponent<LineRenderer>();
        str.transform.SetParent(rig, false);
        str.useWorldSpace = false;
        str.positionCount = 3;
        str.widthMultiplier = 0.006f;   // 도트 화면에서도 시위가 보이게
        var sh = Shader.Find("Sprites/Default");
        str.sharedMaterial = sh != null ? new Material(sh) : Paint.Get(Color.white);
        str.startColor = str.endColor = new Color(0.95f, 0.93f, 0.85f);
        str.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        nocked = new GameObject("NockedArrow").transform;
        nocked.SetParent(rig, false);
        Arrow.BuildModel(nocked, 0.8f);

        var e = cam.transform.rotation.eulerAngles;
        yaw = Mathf.DeltaAngle(0f, e.y);
        pitch = Mathf.DeltaAngle(0f, e.x);
        AimScreen = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        rawAim = AimScreen;
    }

    static Vector3 ArcPt(float a, float r) => new Vector3(0f, r * Mathf.Sin(a), r * (Mathf.Cos(a) - 1f));

    /// <summary>활 모양 (u: -1 아래 끝 ~ 0 손잡이 ~ 1 위 끝). 끝 20%는 앞으로 휘어 리커브.</summary>
    static Vector3 BowPt(float u)
    {
        const float R = 0.5f, MaxA = 62f * Mathf.Deg2Rad;
        Vector3 p = ArcPt(u * MaxA, R);
        float c = Mathf.Clamp01((Mathf.Abs(u) - 0.8f) / 0.2f);
        p.z += c * c * 0.12f;
        return p;
    }

    void Update()
    {
        if (cam == null) return;
        float dt = Time.deltaTime;

        var p = Pointer.current;
        // 마우스 잠금: 플레이 중엔 커서를 숨기고 가운데 고정, 일시정지·종료 때는 풀어줌
        bool look = !mgr.Paused && !mgr.Ended && Application.isFocused;
        if (look && Cursor.lockState != CursorLockMode.Locked) Cursor.lockState = CursorLockMode.Locked;
        else if (!look && Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
        if (look && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
        {
            Vector2 md = Mouse.current.delta.ReadValue() * Controls.DegPerCount;
            yaw = Mathf.Clamp(yaw + md.x, -YawLimit, YawLimit);
            pitch = Mathf.Clamp(pitch - md.y, -PitchUp, PitchDown);
        }
        var baseRot = Quaternion.Euler(pitch, yaw, 0f);
        HitFx.SetBaseRotation(baseRot);   // 흔들림은 HitFx가 이 위에 더함
        cam.transform.rotation = baseRot; // 이번 프레임 조준·발사가 바로 새 방향을 쓰게
        rawAim = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        hasAim = true;
        if (cooldown > 0f) cooldown -= dt;
        bool pressed = p != null && p.press.isPressed;

        // 꽉 당긴 채 오래 버티면 조준이 흔들림 (버티기에도 대가를)
        Sway01 = drawing && draw >= 1f ? Mathf.Clamp01((fullHold - GameData.SwayDelay) / GameData.SwayRamp) : 0f;
        swayT += dt * 1.3f;
        Vector2 sway = new Vector2(Mathf.PerlinNoise(swayT, 0.37f) - 0.5f, Mathf.PerlinNoise(0.71f, swayT) - 0.5f) * 2f * Sway01 * GameData.SwayMax * Screen.height;
        AimScreen = rawAim + sway;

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
                Fire(false);
                rapidTimer = 1f / GameData.RapidRate;
            }
        }
        else if (mgr.Running)
        {
            if (draw >= 1f && !drawing) draw = 0f;   // 속사가 끝난 직후 시위 원위치
            if (!drawing && pressed && cooldown <= 0f && !OverUI())
            {
                drawing = true;
                fullHold = 0f;
                Sfx.PlayVar("draw", 0.45f, 0.04f);
            }
            if (drawing)
            {
                bool wasFull = draw >= 1f;
                draw = Mathf.MoveTowards(draw, 1f, dt / GameData.DrawTime);
                // 끝까지 당기면 '딱' 소리로 발사 가능을 알려줌
                if (!wasFull && draw >= 1f) { Sfx.Play("tick", 0.5f, 1.35f); fullHold = 0f; }
                else if (wasFull) fullHold += dt;
                if (!pressed)
                {
                    if (draw >= 1f)
                    {
                        // '딱' 소리 직후에 놓으면 PERFECT
                        bool perfect = fullHold <= GameData.PerfectWindow;
                        Fire(perfect);
                        if (perfect) mgr.OnPerfectRelease();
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

    void Fire(bool perfect)
    {
        ShotsFired++;
        Sfx.Play("shoot", 0.55f + 0.35f * draw, 0.95f + 0.15f * draw);
        Ray ray = cam.ScreenPointToRay(AimScreen);
        Vector3 target = Physics.Raycast(ray, out RaycastHit hit, 200f) ? hit.point : ray.GetPoint(45f);
        Vector3 spawn = rig.position + rig.forward * 0.3f;
        Vector3 dir = (target - spawn).normalized;
        float speed = GameData.ArrowSpeed * Mathf.Lerp(0.6f, 1f, draw);
        if (perfect) speed *= GameData.PerfectSpeedMul;
        int n = GameData.ArrowCount;
        var volley = new Volley();
        const float spread = 4.5f;
        for (int i = 0; i < n; i++)
        {
            float ang = (i - (n - 1) * 0.5f) * spread;
            Vector3 d = Quaternion.AngleAxis(ang, cam.transform.up) * dir;
            Arrow.Spawn(mgr, spawn, d * speed, volley, perfect);
        }
    }
}
