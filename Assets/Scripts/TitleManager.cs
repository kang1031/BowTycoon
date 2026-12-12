using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 메인 화면: 맑은 낮 하늘 + 흘러가는 구름 + 겹쳐진 초록 산맥(패럴랙스) + 새 떼. 이어하기 / 새 게임 / 설정 / 게임 종료.
/// </summary>
public class TitleManager : MonoBehaviour
{
    static readonly Color SkyTop = new Color(0.27f, 0.56f, 0.92f);
    static readonly Color SkyMid = new Color(0.52f, 0.76f, 0.98f);
    static readonly Color SkyLow = new Color(0.86f, 0.94f, 1.00f);

    RectTransform root, birdLayer, titleGroup, menuRt;
    readonly List<RectTransform> layers = new List<RectTransform>();
    readonly List<float> layerSpeed = new List<float>();
    readonly List<RectTransform> clouds = new List<RectTransform>();
    readonly List<float> cloudSpeed = new List<float>();
    readonly List<RectTransform> menuButtons = new List<RectTransform>();
    RectTransform sunRays;
    float t;

    void Awake()
    {
        GameData.EnsureLoaded();
        Cursor.visible = true;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = SkyTop;
        cam.cullingMask = 0;

        UIKit.EnsureEventSystem();
        root = (RectTransform)UIKit.CreateCanvas("TitleUI", 0).transform;
        BuildBackground();
        BuildTitle();
        BuildMenu();
    }

    void Start()
    {
        // 등장 연출
        for (int i = 0; i < layers.Count; i++) Anim.SlideIn(layers[i], new Vector2(0, -60 - i * 30), 0.9f, 0.05f * i);
        Anim.SlideIn(titleGroup, new Vector2(-80, 0), 0.7f, 0.25f, Anim.Group(titleGroup));
        Anim.Fade(Anim.Group(menuRt), 0f, 1f, 0.4f, 0.35f);
        for (int i = 0; i < menuButtons.Count; i++)
            Anim.SlideIn(menuButtons[i], new Vector2(120, 0), 0.5f, 0.45f + i * 0.08f, Anim.Group(menuButtons[i]));
        StartCoroutine(BirdLoop());
        Sfx.PlayBgm("bgm_title");
    }

    void Update()
    {
        float dt = Time.deltaTime;
        t += dt;
        // 레이어마다 다른 속도로 살랑이는 패럴랙스
        for (int i = 0; i < layers.Count; i++)
        {
            var l = layers[i];
            if (l == null) continue;
            var p = l.anchoredPosition;
            l.anchoredPosition = new Vector2(Mathf.Sin(t * 0.12f + i) * layerSpeed[i] * Mathf.Clamp01(t - 1.1f), p.y);
        }
        // 구름: 천천히 오른쪽으로 흘러가고 화면 밖으로 나가면 왼쪽에서 다시
        float w = root.rect.width;
        for (int i = 0; i < clouds.Count; i++)
        {
            var c = clouds[i];
            var p = c.anchoredPosition;
            p.x += cloudSpeed[i] * dt;
            if (p.x > w * 0.5f + c.sizeDelta.x) p.x = -w * 0.5f - c.sizeDelta.x;
            c.anchoredPosition = p;
        }
        // 햇살 천천히 회전
        if (sunRays != null) sunRays.localRotation = Quaternion.Euler(0, 0, -t * 4f);
    }

    // ================= 배경 =================
    void BuildBackground()
    {
        // 하늘: 위(진한 파랑) → 지평선(밝은 하늘색)
        UIKit.AddGradient(UIKit.Rect(root, "SkyTop", new Vector2(0, 0.45f), Vector2.one, Vector2.zero, Vector2.zero), SkyTop, SkyMid);
        UIKit.AddGradient(UIKit.Rect(root, "SkyLow", Vector2.zero, new Vector2(1, 0.45f), Vector2.zero, Vector2.zero), SkyMid, SkyLow);

        // 해 (오른쪽 위) + 빛 번짐 + 햇살
        var sunPos = new Vector2(0.8f, 0.8f);
        var glow = UIKit.Place(root, "SunGlow", sunPos, Vector2.zero, new Vector2(900, 900));
        UIKit.AddImage(glow, new Color(1f, 0.97f, 0.8f, 0.35f)).sprite = UIKit.RadialSprite;
        sunRays = UIKit.Place(root, "SunRays", sunPos, Vector2.zero, new Vector2(10, 10));
        for (int i = 0; i < 12; i++)
        {
            var ray = UIKit.Rect(sunRays, "Ray", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-9, 120), new Vector2(9, 190));
            ray.pivot = new Vector2(0.5f, 0f);
            ray.anchoredPosition = Vector2.zero;
            ray.sizeDelta = new Vector2(16, i % 2 == 0 ? 210 : 165);
            ray.localRotation = Quaternion.Euler(0, 0, i * 30f);
            var inner = UIKit.Rect(ray, "In", Vector2.zero, Vector2.one, new Vector2(0, 125), Vector2.zero);
            UIKit.AddRound(inner, new Color(1f, 0.93f, 0.55f, 0.8f), 8f);
        }
        var glow2 = UIKit.Place(root, "SunGlow2", sunPos, Vector2.zero, new Vector2(420, 420));
        UIKit.AddImage(glow2, new Color(1f, 0.95f, 0.7f, 0.6f)).sprite = UIKit.RadialSprite;
        var sun = UIKit.Place(root, "Sun", sunPos, Vector2.zero, new Vector2(180, 180));
        UIKit.AddCircle(sun, new Color(1f, 0.96f, 0.72f));

        // 구름
        var rnd = new System.Random(42);
        float[] ys = { 0.93f, 0.84f, 0.9f, 0.78f, 0.96f, 0.86f };
        for (int i = 0; i < ys.Length; i++)
        {
            float x = (float)rnd.NextDouble();
            float scale = 0.45f + (float)rnd.NextDouble() * 0.5f;
            AddCloud(new Vector2(x, ys[i]), scale, 0.6f + scale * 0.4f, rnd);
            cloudSpeed.Add(8f + scale * 14f);
        }

        birdLayer = UIKit.Fill(root, "Birds");

        // 산맥 레이어 (멀수록 파랗고 흐림 → 가까울수록 진한 초록)
        AddLayer("Far", Ridge(3, 0.55f, 0.18f, 1.3f, false), new Color(0.62f, 0.78f, 0.9f), 0.48f, 18f);
        AddLayer("Mid", Ridge(11, 0.5f, 0.22f, 1.8f, false), new Color(0.42f, 0.66f, 0.62f), 0.38f, 30f);
        AddLayer("Near", Ridge(23, 0.45f, 0.2f, 2.4f, true), new Color(0.24f, 0.5f, 0.32f), 0.28f, 46f);
        AddLayer("Front", Ridge(37, 0.42f, 0.12f, 3.1f, true), new Color(0.12f, 0.32f, 0.18f), 0.2f, 64f);
    }

    /// <summary>둥근 원 여러 개를 겹친 뭉게구름.</summary>
    void AddCloud(Vector2 anchor, float scale, float alpha, System.Random rnd)
    {
        var c = UIKit.Place(root, "Cloud", anchor, Vector2.zero, new Vector2(360, 140) * scale);
        // anchor를 화면 중앙 기준 위치로 바꿔 x만 이동시키기 쉽게
        c.anchorMin = c.anchorMax = new Vector2(0.5f, anchor.y);
        c.anchoredPosition = new Vector2((anchor.x - 0.5f) * 1920f, 0f);
        // 원끼리 겹친 부분이 진해지지 않도록 불투명하게 그리고 전체 투명도는 CanvasGroup으로
        c.gameObject.AddComponent<CanvasGroup>().alpha = alpha;
        var col = Color.white;
        var shade = new Color(0.88f, 0.93f, 1f);
        // 아랫부분 (살짝 푸른 그늘) + 위 볼록 원들
        UIKit.AddRound(UIKit.Rect(c, "Base", new Vector2(0.05f, 0f), new Vector2(0.95f, 0.42f), Vector2.zero, Vector2.zero), shade, 30f * scale);
        float[,] blobs = { { 0.24f, 0.42f, 0.36f }, { 0.46f, 0.58f, 0.52f }, { 0.7f, 0.46f, 0.4f }, { 0.86f, 0.32f, 0.26f }, { 0.12f, 0.28f, 0.24f } };
        for (int i = 0; i < blobs.GetLength(0); i++)
        {
            float d = blobs[i, 2] * 360f * scale * (0.9f + (float)rnd.NextDouble() * 0.2f);
            var b = UIKit.Rect(c, "Puff", new Vector2(blobs[i, 0], blobs[i, 1]), new Vector2(blobs[i, 0], blobs[i, 1]), new Vector2(-d / 2, -d / 2), new Vector2(d / 2, d / 2));
            UIKit.AddCircle(b, col);
        }
        UIKit.AddRound(UIKit.Rect(c, "Body", new Vector2(0.08f, 0.12f), new Vector2(0.92f, 0.45f), Vector2.zero, Vector2.zero), col, 26f * scale);
        clouds.Add(c);
    }

    void AddLayer(string name, Sprite s, Color c, float height, float drift)
    {
        var rt = UIKit.Rect(root, name, new Vector2(-0.06f, 0), new Vector2(1.06f, height), Vector2.zero, Vector2.zero);
        var img = UIKit.AddImage(rt, c);
        img.sprite = s;
        layers.Add(rt);
        layerSpeed.Add(drift);
    }

    /// <summary>산맥 실루엣 텍스처 (위쪽은 투명, 능선 아래는 불투명). trees=true면 나무 실루엣을 얹음.</summary>
    static Sprite Ridge(int seed, float baseH, float amp, float freq, bool trees)
    {
        const int W = 320, H = 80;   // 픽셀 산맥 (점 필터로 계단이 보이게)
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        var px = new Color32[W * H];
        for (int x = 0; x < W; x++)
        {
            float u = x / (float)W;
            float h = baseH + amp * (0.55f * Mathf.Sin(u * freq * 6.283f + seed)
                                   + 0.30f * Mathf.Sin(u * freq * 2.3f * 6.283f + seed * 1.7f)
                                   + 0.15f * Mathf.Sin(u * freq * 5.1f * 6.283f + seed * 2.9f));
            if (trees)
            {
                float tt = Mathf.Repeat(u * 110f + seed * 0.37f, 1f);
                float spike = 1f - Mathf.Abs(tt * 2f - 1f);
                h += spike * spike * 0.09f * (0.55f + 0.45f * Mathf.Sin(u * 41f + seed));
            }
            for (int y = 0; y < H; y++)
            {
                float v = y / (float)H;
                float a = v <= h ? 1f : 0f;
                px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0f), 100f);
    }

    // ================= 타이틀 =================
    void BuildTitle()
    {
        titleGroup = UIKit.Rect(root, "TitleGroup", new Vector2(0.05f, 0.5f), new Vector2(0.62f, 0.92f), Vector2.zero, Vector2.zero);
        var logo = Resources.Load<Sprite>("Logo/title_logo");
        if (logo != null)
        {
            // 픽셀 로고: 원본 1픽셀 = 화면 3단위 (정수배라 픽셀이 고르게 보임)
            const float Px = 3f;
            var size = logo.rect.size * Px;
            var rt = UIKit.Rect(titleGroup, "Logo", new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = logo; img.raycastTarget = false;
            return;
        }
        var title = UIKit.Label(titleGroup, "깃털 재테크", 116, Color.white, new Vector2(0, 0.28f), new Vector2(1.2f, 0.7f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.AddOutline(title, new Color(0.25f, 0.12f, 0.04f, 0.9f), 3.5f);
    }

    void BuildMenu()
    {
        bool hasSave = GameData.HasSave();
        menuRt = UIKit.Rect(root, "Menu", new Vector2(0.64f, 0.08f), new Vector2(0.95f, 0.5f), Vector2.zero, Vector2.zero);
        WoodUI.LeatherCard(menuRt, 30f);   // 상점과 같은 가죽 간판

        var contRt = UIKit.Rect(menuRt, "Continue", new Vector2(0, 0.66f), new Vector2(1, 1), new Vector2(30, 8), new Vector2(-30, -30));
        // 한 화면에 강조 버튼은 하나만: 저장이 있으면 '이어하기', 없으면 '새 게임'
        var cont = WoodUI.Button(contRt, "", 38, hasSave ? WoodUI.Hunt : WoodUI.Disabled, hasSave ? WoodUI.HuntLip : WoodUI.PlankLip, hasSave ? Color.white : WoodUI.Tan, OnContinue, out var contLabel);
        cont.interactable = hasSave;
        contLabel.text = hasSave
            ? $"이어하기\n<size=22>{GameData.FormatGold(GameData.Gold)} G</size>"
            : "이어하기";
        menuButtons.Add(contRt);

        var newRt = UIKit.Rect(menuRt, "NewGame", new Vector2(0, 0.36f), new Vector2(1, 0.66f), new Vector2(30, 8), new Vector2(-30, -8));
        WoodUI.Button(newRt, "새 게임", 42, hasSave ? WoodUI.Btn : WoodUI.Hunt, hasSave ? WoodUI.BtnLip : WoodUI.HuntLip, hasSave ? WoodUI.Cream : Color.white, () => OnNewGame(hasSave), out _);
        menuButtons.Add(newRt);

        var setRt = UIKit.Rect(menuRt, "Settings", new Vector2(0, 0), new Vector2(0.5f, 0.36f), new Vector2(30, 30), new Vector2(-8, -8));
        WoodUI.Button(setRt, "설정", 34, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => SettingsPanel.Open(root), out _);
        menuButtons.Add(setRt);

        var quitRt = UIKit.Rect(menuRt, "Quit", new Vector2(0.5f, 0), new Vector2(1, 0.36f), new Vector2(8, 30), new Vector2(-30, -8));
        WoodUI.Button(quitRt, "게임 종료", 34, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, OnQuit, out _);
        menuButtons.Add(quitRt);
    }

    // ================= 버튼 =================
    void OnContinue()
    {
        SceneFader.Load("Shop");
    }

    void OnNewGame(bool hasSave)
    {
        if (!hasSave) { StartNew(); return; }

        var ov = WoodUI.Modal(root, "Confirm", new Vector2(900, 440), out var win);
        WoodUI.Title(win, "처음부터 할까요?", 46, -26, -130);
        UIKit.Label(win, $"모은 {GameData.FormatGold(GameData.Gold)} G와 강화가\n전부 사라집니다.", 28, WoodUI.Tan,
            new Vector2(0, 0.36f), new Vector2(1, 0.66f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        WoodUI.Button(UIKit.Rect(win, "Yes", new Vector2(0.05f, 0.09f), new Vector2(0.48f, 0.32f), Vector2.zero, Vector2.zero),
            "새로 시작", 34, WoodUI.Hunt, WoodUI.HuntLip, Color.white, StartNew, out _);
        WoodUI.Button(UIKit.Rect(win, "No", new Vector2(0.52f, 0.09f), new Vector2(0.95f, 0.32f), Vector2.zero, Vector2.zero),
            "취소", 34, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => Anim.CloseModal(ov, win), out _);
        Anim.OpenModal(ov, win);
    }

    void StartNew()
    {
        GameData.ResetAll();
        // 처음 3분 안에 재미를: 새 게임은 빈 상점 대신 1스테이지 사냥으로 바로 출발
        GameData.SelectedStage = 0;
        GameData.Save();
        SceneFader.Load("Hunt");
    }

    void OnQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ================= 배경 새 떼 =================
    IEnumerator BirdLoop()
    {
        yield return new WaitForSeconds(0.8f);
        while (true)
        {
            int n = Random.value < 0.35f ? Random.Range(3, 6) : 1;
            float y = Random.Range(0.5f, 0.85f);
            bool ltr = Random.value < 0.5f;
            for (int i = 0; i < n; i++)
                StartCoroutine(FlyBird(y + Random.Range(-0.04f, 0.04f), ltr, i * Random.Range(0.12f, 0.3f)));
            yield return new WaitForSeconds(Random.Range(1.5f, 3.5f));
        }
    }

    IEnumerator FlyBird(float y, bool ltr, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        float speed = Random.Range(120f, 220f);
        float size = Random.Range(26f, 46f);
        bool rare = Random.value < 0.1f;
        var b = UIKit.Place(birdLayer, "Bird", new Vector2(ltr ? 0f : 1f, y), new Vector2(ltr ? -60 : 60, 0), new Vector2(size, size * 0.6f));
        var img = UIKit.AddImage(b, rare ? new Color(1f, 0.75f, 0.2f) : new Color(0.14f, 0.2f, 0.32f, 0.85f));
        img.sprite = Icons.BirdIcon;
        float k = 0f, phase = Random.value * 6f;
        float width = root.rect.width + 240f;
        while (k * speed < width)
        {
            k += Time.deltaTime;
            float flap = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(k * 7f + phase));
            b.localScale = new Vector3(ltr ? 1f : -1f, flap, 1f);
            b.anchoredPosition = new Vector2((ltr ? -60 : 60) + (ltr ? 1 : -1) * k * speed, Mathf.Sin(k * 1.4f + phase) * 14f);
            yield return null;
        }
        Destroy(b.gameObject);
    }
}
