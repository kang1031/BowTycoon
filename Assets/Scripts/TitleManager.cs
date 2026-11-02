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
        const int W = 1024, H = 256;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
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
                float a = Mathf.Clamp01((h - v) * H * 0.8f);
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
        var shadow = new Color(0.05f, 0.2f, 0.4f, 0.55f);
        titleGroup = UIKit.Rect(root, "TitleGroup", new Vector2(0.05f, 0.5f), new Vector2(0.62f, 0.92f), Vector2.zero, Vector2.zero);
        var sub = UIKit.Label(titleGroup, "활잡이의", 54, UITheme.Gold, new Vector2(0, 0.68f), new Vector2(1, 1), Vector2.zero, Vector2.zero, TextAnchor.LowerLeft, FontStyle.Bold);
        UIKit.AddOutline(sub, new Color(0.45f, 0.25f, 0.05f, 0.9f), 2.5f);
        var title = UIKit.Label(titleGroup, "내 집 마련 타이쿤", 116, Color.white, new Vector2(0, 0.28f), new Vector2(1.2f, 0.7f), Vector2.zero, Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.AddOutline(title, new Color(0.08f, 0.25f, 0.5f, 0.9f), 3.5f);
        var ts = title.gameObject.AddComponent<Shadow>();
        ts.effectColor = shadow; ts.effectDistance = new Vector2(6, -7);
        UIKit.AddRound(UIKit.Rect(titleGroup, "Divider", new Vector2(0, 0.22f), new Vector2(0, 0.22f), new Vector2(4, -3), new Vector2(240, 3)), UITheme.Gold, 3f);
        var tag = UIKit.Label(titleGroup, "새를 사냥하고, 골드를 모아, 5천억짜리 꿈의 대저택으로!", 30, Color.white, new Vector2(0, 0), new Vector2(1.2f, 0.18f), new Vector2(4, 0), Vector2.zero, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.AddOutline(tag, new Color(0.08f, 0.25f, 0.5f, 0.7f), 2f);
    }

    void BuildMenu()
    {
        bool hasSave = GameData.HasSave();
        menuRt = UIKit.Rect(root, "Menu", new Vector2(0.64f, 0.08f), new Vector2(0.95f, 0.5f), Vector2.zero, Vector2.zero);
        var pi = UIKit.Panel(menuRt, new Color(0.08f, 0.2f, 0.36f, 0.38f), 30f, 0.8f);
        UIKit.AddOutline(pi, new Color(1f, 1f, 1f, 0.35f), 1.5f);

        var contRt = UIKit.Rect(menuRt, "Continue", new Vector2(0, 0.66f), new Vector2(1, 1), new Vector2(30, 8), new Vector2(-30, -30));
        var cont = UIKit.MakeButton(contRt, "", 38, hasSave ? UITheme.BtnSuccess : UITheme.BtnDisabled, Color.white, OnContinue, out var contLabel);
        cont.interactable = hasSave;
        contLabel.text = hasSave
            ? $"이어하기\n<size=20>보유 골드 {GameData.FormatGold(GameData.Gold)} G · 사냥 {GameData.HuntCount}회</size>"
            : "이어하기\n<size=20>저장된 게임이 없습니다</size>";
        menuButtons.Add(contRt);

        var newRt = UIKit.Rect(menuRt, "NewGame", new Vector2(0, 0.36f), new Vector2(1, 0.66f), new Vector2(30, 8), new Vector2(-30, -8));
        UIKit.MakeButton(newRt, "새 게임", 42, UITheme.BtnPrimary, Color.white, () => OnNewGame(hasSave), out _);
        menuButtons.Add(newRt);

        var setRt = UIKit.Rect(menuRt, "Settings", new Vector2(0, 0), new Vector2(0.5f, 0.36f), new Vector2(30, 30), new Vector2(-8, -8));
        UIKit.MakeButton(setRt, "설정", 34, UITheme.BtnNeutral, UITheme.Text, () => SettingsPanel.Open(root), out _);
        menuButtons.Add(setRt);

        var quitRt = UIKit.Rect(menuRt, "Quit", new Vector2(0.5f, 0), new Vector2(1, 0.36f), new Vector2(8, 30), new Vector2(-30, -8));
        UIKit.MakeButton(quitRt, "게임 종료", 34, UITheme.BtnNeutral, UITheme.Text, OnQuit, out _);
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

        var ov = UIKit.Fill(root, "Confirm");
        UIKit.AddImage(ov, UITheme.Dim, true);
        var win = UIKit.Place(ov, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 440));
        var wi = UIKit.Panel(win, new Color(0.10f, 0.14f, 0.21f, 0.98f), 28f, 1.4f);
        UIKit.AddOutline(wi, new Color(1f, 1f, 1f, 0.06f), 1.5f);
        UIKit.Label(win, "새 게임을 시작할까요?", 48, UITheme.Gold, new Vector2(0, 0.66f), new Vector2(1, 1), Vector2.zero, new Vector2(0, -20), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(win, $"저장된 진행(보유 골드 {GameData.FormatGold(GameData.Gold)} G, 강화 기록)이\n모두 삭제되고 되돌릴 수 없어요.", 28, UITheme.Sub,
            new Vector2(0, 0.36f), new Vector2(1, 0.66f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter);
        UIKit.MakeButton(UIKit.Rect(win, "Yes", new Vector2(0.05f, 0.07f), new Vector2(0.48f, 0.32f), Vector2.zero, Vector2.zero),
            "새로 시작", 34, UITheme.BtnPrimary, Color.white, StartNew, out _);
        UIKit.MakeButton(UIKit.Rect(win, "No", new Vector2(0.52f, 0.07f), new Vector2(0.95f, 0.32f), Vector2.zero, Vector2.zero),
            "취소", 34, UITheme.BtnNeutral, UITheme.Text, () => Anim.CloseModal(ov, win), out _);
        Anim.OpenModal(ov, win);
    }

    void StartNew()
    {
        GameData.ResetAll();
        SceneFader.Load("Shop");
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
