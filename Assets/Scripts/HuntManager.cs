using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

/// <summary>
/// 사냥 씬 전체 관리: 배경(4테마) 생성, 새 스폰, 60초 코루틴 타이머, 피버 타임, HUD, 정산 데이터 전송.
/// </summary>
public class HuntManager : MonoBehaviour
{
    public Camera Cam { get; private set; }
    public Vector3 Wind { get; private set; }
    public bool Running { get; private set; }
    public bool Fever { get; private set; }
    public int Stage { get; private set; }
    public bool Paused { get; private set; }
    bool ended;
    RectTransform pauseOv, pauseWin;

    readonly List<CatchRecord> caught = new List<CatchRecord>();
    float timeLeft;
    double runValue;
    int combo;
    BowController bow;
    Transform env;

    RectTransform hudRoot, crosshair, powerFill;
    Image powerFillImg;
    Text timerText, caughtText, valueText, windText, feverText, bigText, hintText;
    Text comboText;

    struct Theme
    {
        public Color sky, fog, ground, ambient, sun;
        public float fogStart, fogEnd, sunIntensity;
    }

    static Theme T(Color sky, Color fog, Color ground, Color ambient, Color sun, float fs, float fe, float si)
    {
        return new Theme { sky = sky, fog = fog, ground = ground, ambient = ambient, sun = sun, fogStart = fs, fogEnd = fe, sunIntensity = si };
    }

    static readonly Theme[] Themes =
    {
        T(new Color(0.55f, 0.78f, 0.95f), new Color(0.68f, 0.84f, 0.95f), new Color(0.35f, 0.6f, 0.25f), new Color(0.55f, 0.6f, 0.65f), new Color(1f, 0.96f, 0.85f), 40f, 180f, 1.1f),
        T(new Color(0.62f, 0.7f, 0.68f), new Color(0.62f, 0.7f, 0.68f), new Color(0.22f, 0.38f, 0.2f), new Color(0.5f, 0.55f, 0.55f), new Color(0.85f, 0.9f, 0.9f), 6f, 80f, 0.7f),
        T(new Color(0.72f, 0.83f, 0.95f), new Color(0.84f, 0.9f, 0.97f), new Color(0.92f, 0.95f, 1f), new Color(0.65f, 0.7f, 0.8f), new Color(1f, 1f, 1f), 50f, 230f, 1.0f),
        T(new Color(0.35f, 0.1f, 0.06f), new Color(0.42f, 0.14f, 0.07f), new Color(0.18f, 0.14f, 0.13f), new Color(0.5f, 0.3f, 0.25f), new Color(1f, 0.55f, 0.3f), 40f, 190f, 1.0f),
    };

    void Awake()
    {
        GameData.EnsureLoaded();
        Stage = Mathf.Clamp(GameData.SelectedStage, 0, GameData.UnlockedStages - 1);
        BuildCamera();
        BuildEnvironment();
        BuildHUD();
        BuildSkillButton();
        bow = gameObject.AddComponent<BowController>();
        bow.Init(this, Cam);
        Cursor.visible = false;
    }

    void OnDestroy() { Cursor.visible = true; Time.timeScale = 1f; }

    // 모바일에서 앱이 내려가면 자동 일시정지
    void OnApplicationPause(bool p) { if (p) Pause(); }

    // ================= 일시정지 =================
    public void Pause()
    {
        if (Paused || ended) return;
        Paused = true;
        Time.timeScale = 0f;
        Cursor.visible = true;

        pauseOv = UIKit.Fill(hudRoot, "PauseMenu");
        UIKit.AddImage(pauseOv, UITheme.Dim, true);
        pauseWin = UIKit.Place(pauseOv, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 600));
        var wi = UIKit.Panel(pauseWin, new Color(0.10f, 0.14f, 0.21f, 0.98f), 28f, 1.4f, true);
        UIKit.AddOutline(wi, new Color(1f, 1f, 1f, 0.06f), 1.5f);

        UIKit.Label(pauseWin, "일시정지", 56, UITheme.Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -120), new Vector2(0, -30), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(pauseWin, $"남은 시간 {Mathf.CeilToInt(timeLeft)}초 · 잡은 새 {caught.Count}마리 · 예상 수익 {GameData.FormatGold(runValue)} G", 24, UITheme.Sub,
            new Vector2(0, 1), new Vector2(1, 1), new Vector2(30, -165), new Vector2(-30, -118), TextAnchor.MiddleCenter, FontStyle.Bold);

        UIKit.MakeButton(UIKit.Rect(pauseWin, "Resume", new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -300), new Vector2(-60, -195)),
            "계속하기", 40, UITheme.BtnSuccess, Color.white, Resume, out _);
        UIKit.MakeButton(UIKit.Rect(pauseWin, "Settings", new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -405), new Vector2(-60, -315)),
            "설정", 34, UITheme.BtnNeutral, UITheme.Text, () => SettingsPanel.Open(hudRoot), out _);
        UIKit.MakeButton(UIKit.Rect(pauseWin, "Quit", new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -560), new Vector2(-60, -420)),
            "사냥 끝내고 강화 화면으로\n<size=22>지금까지 잡은 새는 그대로 정산돼요</size>", 34, UITheme.BtnPrimary, Color.white, QuitToShop, out _);

        Anim.OpenModal(pauseOv, pauseWin);
    }

    public void Resume()
    {
        if (!Paused) return;
        Paused = false;
        Time.timeScale = 1f;
        Cursor.visible = false;
        var s = hudRoot.Find("Settings");
        if (s != null) Destroy(s.gameObject);
        if (pauseOv != null) { var o = pauseOv; Anim.CloseModal(o, pauseWin); pauseOv = null; }
    }

    void QuitToShop()
    {
        if (ended) return;
        ended = true;
        Running = false;
        Fever = false;
        StopAllCoroutines();
        Time.timeScale = 1f;
        Paused = false;
        Sfx.StopBgm();
        GameData.PendingCatch.AddRange(caught);
        GameData.HuntCount++;
        GameData.TotalCaught += caught.Count;
        GameData.Save();
        Cursor.visible = true;
        SceneFader.Load("Shop");
    }

    void Start() { Sfx.PlayBgm("bgm_hunt"); StartCoroutine(GameFlow()); }

    // ================= 액티브 스킬: 속사 =================
    public bool RapidActive => rapidLeft > 0f;
    float rapidLeft, rapidCd, rapidMax, rapidExtra;
    RectTransform skillRt;
    Image skillRing, skillFace;
    Text skillText;

    void BuildSkillButton()
    {
        if (!GameData.HasRapid) return;
        skillRt = UIKit.Place(hudRoot, "SkillBtn", new Vector2(1, 0), new Vector2(-120, 130), new Vector2(150, 150));
        var track = UIKit.AddCircle(UIKit.Fill(skillRt, "Track"), new Color(0.04f, 0.07f, 0.12f, 0.55f));
        skillRing = UIKit.AddCircle(UIKit.Fill(skillRt, "Ring"), UITheme.Gold);
        skillRing.type = Image.Type.Filled;
        skillRing.fillMethod = Image.FillMethod.Radial360;
        skillRing.fillOrigin = (int)Image.Origin360.Top;
        skillRing.fillClockwise = false;
        skillFace = UIKit.AddCircle(UIKit.Place(skillRt, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(126, 126)), new Color(0.05f, 0.08f, 0.13f, 0.92f), true);
        var icon = UIKit.Place(skillRt, "Icon", new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(58, 58));
        UIKit.AddImage(icon, Color.white).sprite = Icons.For(UpgradeId.RapidFire);
        skillText = UIKit.Label(skillRt, "", 22, Color.white, new Vector2(0, 0.12f), new Vector2(1, 0.38f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(skillRt, "속사 · SPACE", 20, new Color(1f, 1f, 1f, 0.75f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(-40, -34), new Vector2(40, -8), TextAnchor.MiddleCenter, FontStyle.Bold);
        var btn = skillRt.gameObject.AddComponent<Button>();
        btn.targetGraphic = skillFace;
        btn.onClick.AddListener(TryRapid);
        UpdateSkillUI();
    }

    void TryRapid()
    {
        if (!GameData.HasRapid || !Running || Paused || ended || rapidLeft > 0f || rapidCd > 0f) return;
        rapidLeft = rapidMax = GameData.RapidDuration;
        rapidExtra = 0f;
        Sfx.Play("fever", 0.55f, 1.35f);
        Anim.Pulse(skillRt, 0.18f, 0.3f);
        Popup(Cam.transform.position + Cam.transform.forward * 8f + Vector3.up * 1.5f, "속사!", new Color(0.55f, 1f, 0.6f), 70);
    }

    void TickSkill(float dt)
    {
        if (skillRt == null) return;
        if (rapidLeft > 0f)
        {
            rapidLeft -= dt;
            if (rapidLeft <= 0f) { rapidLeft = 0f; rapidCd = GameData.RapidCooldown; }
        }
        else if (rapidCd > 0f)
        {
            rapidCd -= dt;
            if (rapidCd <= 0f) { rapidCd = 0f; Sfx.Play("ready", 0.4f, 1.4f); Anim.Pulse(skillRt, 0.12f, 0.25f); }
        }
        UpdateSkillUI();
    }

    void UpdateSkillUI()
    {
        if (skillRt == null) return;
        if (rapidLeft > 0f)
        {
            skillRing.fillAmount = Mathf.Clamp01(rapidLeft / Mathf.Max(0.01f, rapidMax));
            skillRing.color = new Color(0.45f, 1f, 0.55f);
            skillText.text = $"{rapidLeft:0.0}초";
            skillText.color = new Color(0.6f, 1f, 0.65f);
        }
        else if (rapidCd > 0f)
        {
            skillRing.fillAmount = 1f - rapidCd / GameData.RapidCooldown;
            skillRing.color = new Color(0.55f, 0.6f, 0.7f);
            skillText.text = $"{Mathf.CeilToInt(rapidCd)}";
            skillText.color = new Color(0.8f, 0.85f, 0.9f);
        }
        else
        {
            skillRing.fillAmount = 1f;
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
            skillRing.color = Color.Lerp(UITheme.Gold, Color.white, Running ? k * 0.5f : 0f);
            skillText.text = "준비";
            skillText.color = UITheme.Gold;
        }
    }

    // ================= 게임 흐름 =================
    IEnumerator GameFlow()
    {
        timeLeft = GameData.HuntTime;
        UpdateTimer();
        RefreshCounters();

        bigText.text = "READY";
        Anim.PopIn(bigText.transform, 0.4f);
        Sfx.Play("ready", 0.7f);
        yield return new WaitForSeconds(1.0f);
        bigText.text = "GO!";
        Anim.PopIn(bigText.transform, 0.3f);
        Sfx.Play("go", 0.8f);
        Running = true;
        StartCoroutine(SpawnLoop());
        StartCoroutine(FeverLoop());
        yield return new WaitForSeconds(0.6f);
        bigText.text = "";

        yield return StartCoroutine(Countdown());

        // TIME OVER
        ended = true;
        if (Paused) Resume();
        rapidLeft = 0f;
        Running = false;
        Fever = false;
        feverText.gameObject.SetActive(false);
        bigText.text = "TIME OVER";
        Anim.PopIn(bigText.transform, 0.45f);
        Sfx.StopBgm();
        Sfx.Play("timeover", 0.9f);
        bigText.color = new Color(1f, 0.85f, 0.3f);
        yield return new WaitForSeconds(2.5f);

        GameData.PendingCatch.AddRange(caught);
        GameData.HuntCount++;
        GameData.TotalCaught += caught.Count;
        GameData.Save();
        Cursor.visible = true;
        SceneFader.Load("Shop");
    }

    IEnumerator Countdown()
    {
        while (timeLeft > 0f)
        {
            yield return null;
            timeLeft -= Time.deltaTime;
            UpdateTimer();
        }
        timeLeft = 0f;
        UpdateTimer();
    }

    IEnumerator SpawnLoop()
    {
        float[] baseInterval = { 1.0f, 0.9f, 0.85f, 0.8f };
        while (Running)
        {
            int alive = 0;
            foreach (var b in Bird.All) if (b != null && b.Alive) alive++;
            int cap = (Fever ? 60 : 20) + 6 * GameData.Level(UpgradeId.SpawnRate);
            if (alive < cap)
            {
                if (Fever) SpawnFlock(Random.Range(3, 6));
                else if (Random.value < GameData.FlockChance) SpawnFlock(Random.Range(2, 4));   // 새 출현량 강화: 가끔 2~3마리 무리
                else SpawnBird();
            }
            float iv = baseInterval[Stage] * (Fever ? 0.55f : 1f) * Random.Range(0.7f, 1.3f) / GameData.SpawnMult;
            yield return new WaitForSeconds(iv);
        }
    }

    IEnumerator FeverLoop()
    {
        while (Running)
        {
            yield return new WaitForSeconds(8f);
            if (!Running) yield break;
            if (Random.value < GameData.FeverChance)
            {
                Fever = true;
                feverText.gameObject.SetActive(true);
                Sfx.Play("fever", 0.8f);
                SpawnFlock(8);
                float end = Time.time + GameData.FeverDuration;
                while (Running && Time.time < end)
                {
                    feverText.text = $"FEVER TIME!  {Mathf.CeilToInt(end - Time.time)}";
                    feverText.transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 12f));
                    yield return null;
                }
                Fever = false;
                feverText.gameObject.SetActive(false);
            }
        }
    }

    // ================= 스폰 =================
    void GetPath(out Vector3 from, out Vector3 to)
    {
        if (Random.value < 0.65f)
        {
            // 원거리 → 플레이어 쪽으로 다가오는 비행 (원근감)
            from = new Vector3(Random.Range(-24f, 24f), Random.Range(5f, 14f), Random.Range(40f, 55f));
            to = new Vector3(Random.Range(-14f, 14f), Random.Range(3f, 9f), -5f);
        }
        else
        {
            // 화면을 가로지르는 비행
            float side = Random.value < 0.5f ? -1f : 1f;
            float z = Random.Range(14f, 38f);
            from = new Vector3(side * 32f, Random.Range(4f, 13f), z);
            to = new Vector3(-side * 32f, Random.Range(4f, 13f), z + Random.Range(-8f, 4f));
        }
    }

    void SpawnBird()
    {
        GetPath(out var from, out var to);
        SpawnAt(from, to);
    }

    void SpawnFlock(int n)
    {
        GetPath(out var from, out var to);
        for (int i = 0; i < n; i++)
        {
            Vector3 off = Random.insideUnitSphere * 3f;
            SpawnAt(from + off, to + off);
        }
    }

    void SpawnAt(Vector3 from, Vector3 to)
    {
        var kind = BirdKind.Normal;
        if (Stage == 3 && Random.value < 0.15f) kind = BirdKind.Special;
        else if (Random.value < GameData.RareChance) kind = BirdKind.Rare;

        float speed = (5.5f + Stage * 0.9f) * Random.Range(0.85f, 1.15f);
        if (kind == BirdKind.Rare) speed *= 1.35f;
        if (kind == BirdKind.Special) speed *= 1.1f;
        if (Fever) speed *= 1.1f;

        int species = kind == BirdKind.Normal ? BirdSpecies.PickNormal(Stage) : 0;
        var spec = BirdSpecies.Get(Stage, kind, species);
        if (kind == BirdKind.Normal) speed *= spec.speedMul;
        double val = GameData.StageBirdPrice[Stage] * (kind == BirdKind.Normal ? spec.valueMul : kind == BirdKind.Special ? 4 : 1);
        Bird.Spawn(this, Stage, kind, species, from, to, speed, val);
    }

    // ================= 피격 =================
    public void OnArrowHit(Bird b, Vector3 point)
    {
        OnBirdHit(b, point);
        float r = GameData.ExplosionRadius;
        if (r > 0f) Explode(point, r, b);
    }

    void Explode(Vector3 p, float r, Bird except)
    {
        StartCoroutine(ExplosionFx(p, r));
        Sfx.PlayVar("explode", 0.8f);
        foreach (var col in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Collide))
        {
            var bb = col.GetComponentInParent<Bird>();
            if (bb == null || bb == except || !bb.Alive) continue;
            OnBirdHit(bb, bb.transform.position);
        }
    }

    IEnumerator ExplosionFx(Vector3 p, float r)
    {
        var fx = Shapes.Prim(PrimitiveType.Sphere, null, p, Vector3.one * 0.2f, new Color(1f, 0.6f, 0.15f));
        const float grow = 0.12f, shrink = 0.15f;
        for (float t = 0f; t < grow + shrink; t += Time.deltaTime)
        {
            float k = t < grow ? t / grow : 1f - (t - grow) / shrink;
            fx.transform.localScale = Vector3.one * Mathf.Max(0.05f, r * 2f * k);
            yield return null;
        }
        Destroy(fx);
    }

    public void OnBirdHit(Bird b, Vector3 point)
    {
        if (!b.Hit())
        {
            Popup(point, "HIT!", Color.white, 34);
            Sfx.PlayVar("hit", 0.7f);
            return;
        }
        combo++;
        // 속사 연장: 속사 중 처치하면 확률적으로 +0.3초 (제한 없음)
        if (RapidActive && Random.value < GameData.RapidExtendChance)
        {
            rapidLeft += GameData.RapidExtendSeconds;
            rapidExtra += GameData.RapidExtendSeconds;
            rapidMax = Mathf.Max(rapidMax, rapidLeft);
            Sfx.Play("ready", 0.35f, 1.6f, 0.08f);
            if (skillRt != null)
            {
                Anim.Pulse(skillRt, 0.1f, 0.2f);
                Anim.FloatText(skillRt, new Vector2(0, 95), "+0.3초", 30, new Color(0.6f, 1f, 0.65f));
            }
        }
        bool crit = Random.value < GameData.CritChance;
        double bonus = (crit ? (double)GameData.CritMult : 1.0) * (1.0 + Mathf.Min(combo, 20) * GameData.ComboStep);
        var rec = new CatchRecord { stage = b.Stage, kind = b.Kind, species = b.Species, baseValue = b.BaseValue, bonus = bonus };
        caught.Add(rec);
        double v = GameData.SellValue(rec);
        runValue += v;

        string label = $"{b.Spec.name} +";
        Color c = Color.white;
        int size = 36;
        if (b.Kind == BirdKind.Rare) { label = $"{b.Spec.name}! +"; c = new Color(1f, 0.85f, 0.2f); size = 46; }
        else if (b.Kind == BirdKind.Special) { label = $"{b.Spec.name}! +"; c = new Color(1f, 0.45f, 0.15f); size = 50; }
        if (crit) { label = "CRITICAL! " + label; c = new Color(1f, 0.32f, 0.3f); size += 8; }
        if (b.Kind == BirdKind.Normal) Sfx.PlayVar("kill", 0.8f); else Sfx.Play("rare", 0.8f);
        if (crit) Sfx.Play("crit", 0.7f);
        Popup(point, label + GameData.FormatGold(v) + " G", c, size);
        RefreshCounters();
        ShowCombo();
    }

    // ================= 콤보 =================
    float comboTimer;

    public void OnVolleyMissed()
    {
        if (combo == 0) return;
        Sfx.Play("miss", 0.6f);
        combo = 0;
        comboText.text = "MISS";
        comboText.color = new Color(0.85f, 0.85f, 0.85f, 1f);
        comboTimer = 0.8f;
    }

    void ShowCombo()
    {
        if (combo < 2) return;
        string bonus = GameData.ComboStep > 0f ? $"  (+{Mathf.Min(combo, 20) * GameData.ComboStep * 100f:0}%)" : "";
        comboText.text = $"{combo} COMBO{bonus}";
        Sfx.Play("combo", 0.5f, 1f + Mathf.Min(combo, 20) * 0.04f, 0.01f);
        comboText.color = new Color(1f, 0.85f, 0.3f, 1f);
        comboTimer = 2f;
        comboText.transform.localScale = Vector3.one * 1.25f;
    }

    void LateUpdate()
    {
        if (comboText == null) return;
        comboTimer -= Time.deltaTime;
        var c = comboText.color;
        c.a = Mathf.Clamp01(comboTimer / 0.4f);
        comboText.color = c;
        comboText.transform.localScale = Vector3.Lerp(comboText.transform.localScale, Vector3.one, Time.deltaTime * 10f);
    }

    // ================= 업데이트 / HUD =================
    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (!Paused) Pause();
            else if (hudRoot.Find("Settings") == null) Resume();
        }
        if (!Paused && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame)) TryRapid();
        TickSkill(Time.deltaTime);

        if (Stage == 2)
        {
            float t = Time.time;
            Wind = new Vector3(Mathf.Sin(t * 0.45f) * 4f + Mathf.Sin(t * 1.7f) * 1f, 0f, 0f);
            float w = Wind.x;
            string l = w < -0.3f ? "◀◀ " : "";
            string r = w > 0.3f ? " ▶▶" : "";
            windText.text = $"{l}바람 {Mathf.Abs(w):0.0}{r}";
        }

        if (bow != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot, bow.AimScreen, null, out Vector2 lp);
            crosshair.anchoredPosition = lp;
            float f;
            Color c;
            if (bow.IsDrawing) { f = bow.Draw01; c = f >= 1f ? new Color(0.35f, 1f, 0.45f) : Color.Lerp(new Color(1f, 0.9f, 0.3f), new Color(1f, 0.55f, 0.2f), f); }
            else if (bow.CooldownLeft01 > 0f) { f = 1f - bow.CooldownLeft01; c = new Color(0.6f, 0.6f, 0.6f); }
            else { f = 0f; c = Color.white; }
            powerFill.anchorMax = new Vector2(f, 1f);
            powerFillImg.color = c;
            crosshair.localScale = Vector3.one * (bow.IsDrawing ? Mathf.Lerp(1.3f, 0.8f, bow.Draw01) : 1f);
            if (hintText.enabled && bow.ShotsFired > 0) hintText.enabled = false;
        }
    }

    int lastSec = -1;

    void UpdateTimer()
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, timeLeft));
        if (s != lastSec)
        {
            if (Running && s > 0 && s <= 5) Sfx.Play("tick", 0.6f, 1f + (5 - s) * 0.05f);
            lastSec = s;
        }
        timerText.text = s.ToString();
        timerText.color = s <= 10 ? new Color(1f, 0.35f, 0.3f) : Color.white;
    }

    void RefreshCounters()
    {
        caughtText.text = $"잡은 새  {caught.Count}마리";
        valueText.text = $"예상 수익  {GameData.FormatGold(runValue)} G";
    }

    void Popup(Vector3 world, string s, Color c, int size)
    {
        Vector3 sp = Cam.WorldToScreenPoint(world);
        if (sp.z < 0f) return;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot, sp, null, out Vector2 lp);
        var rt = UIKit.Place(hudRoot, "Popup", new Vector2(0.5f, 0.5f), lp, new Vector2(600, 80));
        var t = UIKit.AddText(rt, s, size, c, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(t, new Color(0, 0, 0, 0.7f), 2f);
        StartCoroutine(PopupAnim(rt, t));
    }

    IEnumerator PopupAnim(RectTransform rt, Text t)
    {
        Vector2 start = rt.anchoredPosition;
        Color c = t.color;
        for (float k = 0f; k < 0.9f; k += Time.deltaTime)
        {
            rt.anchoredPosition = start + new Vector2(0f, k * 120f);
            c.a = 1f - Mathf.Clamp01((k - 0.5f) / 0.4f);
            t.color = c;
            yield return null;
        }
        Destroy(rt.gameObject);
    }

    void BuildHUD()
    {
        UIKit.EnsureEventSystem();
        var canvas = UIKit.CreateCanvas("HUD", 10);
        hudRoot = (RectTransform)canvas.transform;

        // 상단 HUD: 반투명 알약형 카드
        var hudBg = new Color(0.04f, 0.07f, 0.12f, 0.72f);
        var stPill = UIKit.Place(hudRoot, "StagePill", new Vector2(0, 1), new Vector2(336, -62), new Vector2(420, 80));
        UIKit.Panel(stPill, hudBg, 40f, 0f);
        UIKit.AddRound(UIKit.Rect(stPill, "Dot", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, -9), new Vector2(44, 9)), UITheme.Gold, 9f);
        var st = UIKit.Label(stPill, $"<size=20><color=#FFCA52>STAGE {Stage + 1}</color></size>  {GameData.StageNames[Stage]}", 30, Color.white, Vector2.zero, Vector2.one, new Vector2(58, 0), new Vector2(-20, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.AddShadow(st);

        var timerRt = UIKit.Place(hudRoot, "Timer", new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(136, 136));
        var ring = UIKit.Place(timerRt, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136, 136));
        UIKit.AddCircle(ring, new Color(1f, 0.79f, 0.32f, 0.9f));
        var face = UIKit.Place(timerRt, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(122, 122));
        UIKit.AddCircle(face, new Color(0.05f, 0.08f, 0.13f, 0.92f));
        timerText = UIKit.Label(timerRt, "30", 60, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(timerText, 2f);

        var scPill = UIKit.Place(hudRoot, "ScorePill", new Vector2(1, 1), new Vector2(-260, -66), new Vector2(460, 92));
        UIKit.Panel(scPill, hudBg, 30f, 0f);
        caughtText = UIKit.Label(scPill, "", 28, Color.white, new Vector2(0, 0.5f), Vector2.one, new Vector2(24, 0), new Vector2(-26, -8), TextAnchor.MiddleRight, FontStyle.Bold);
        valueText = UIKit.Label(scPill, "", 24, UITheme.Gold, Vector2.zero, new Vector2(1, 0.5f), new Vector2(24, 8), new Vector2(-26, 0), TextAnchor.MiddleRight, FontStyle.Bold);

        windText = UIKit.Label(hudRoot, "", 34, new Color(0.15f, 0.3f, 0.5f), new Vector2(0.3f, 1), new Vector2(0.7f, 1), new Vector2(0, -230), new Vector2(0, -175), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(windText, Color.white, 2f);

        feverText = UIKit.Label(hudRoot, "FEVER TIME!", 90, new Color(1f, 0.55f, 0.1f), new Vector2(0, 0.68f), new Vector2(1, 0.84f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(feverText, new Color(0.4f, 0.05f, 0f), 4f);
        feverText.gameObject.SetActive(false);

        bigText = UIKit.Label(hudRoot, "", 150, Color.white, new Vector2(0, 0.35f), new Vector2(1, 0.65f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(bigText, new Color(0, 0, 0, 0.8f), 5f);

        hintText = UIKit.Label(hudRoot, "꾹 눌러 시위를 끝까지 당긴 뒤, 손을 떼면 발사!", 34, Color.white, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 100), new Vector2(0, 150), TextAnchor.MiddleCenter, FontStyle.Bold);
        comboText = UIKit.Label(hudRoot, "", 52, new Color(1f, 0.85f, 0.3f, 0f), new Vector2(0.25f, 0), new Vector2(0.75f, 0), new Vector2(0, 165), new Vector2(0, 235), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(comboText, new Color(0.3f, 0.15f, 0f, 0.9f), 3f);
        UIKit.AddOutline(hintText, new Color(0, 0, 0, 0.7f), 2f);

        // 조준점
        crosshair = UIKit.Place(hudRoot, "Crosshair", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80, 80));
        var chc = new Color(1f, 1f, 1f, 0.95f);
        UIKit.AddImage(UIKit.Place(crosshair, "L", new Vector2(0.5f, 0.5f), new Vector2(-26, 0), new Vector2(24, 4)), chc);
        UIKit.AddImage(UIKit.Place(crosshair, "R", new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(24, 4)), chc);
        UIKit.AddImage(UIKit.Place(crosshair, "U", new Vector2(0.5f, 0.5f), new Vector2(0, 26), new Vector2(4, 24)), chc);
        UIKit.AddImage(UIKit.Place(crosshair, "D", new Vector2(0.5f, 0.5f), new Vector2(0, -26), new Vector2(4, 24)), chc);
        UIKit.AddImage(UIKit.Place(crosshair, "Dot", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6, 6)), new Color(1f, 0.3f, 0.2f));

        // 파워 바
        var pb = UIKit.Place(hudRoot, "PowerBar", new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(520, 22));
        powerFill = UIKit.Bar(pb, Color.white, 11f, out powerFillImg);

        // 일시정지 버튼 (스테이지 표시 아래, 모바일용) + ESC
        var pz = UIKit.Place(hudRoot, "PauseBtn", new Vector2(0, 1), new Vector2(70, -62), new Vector2(80, 80));
        UIKit.MakeButton(pz, "", 10, new Color(0.04f, 0.07f, 0.12f, 0.72f), Color.white, Pause, out _);
        UIKit.AddRound(UIKit.Place(pz, "L", new Vector2(0.5f, 0.5f), new Vector2(-10, 0), new Vector2(11, 34)), Color.white, 4f);
        UIKit.AddRound(UIKit.Place(pz, "R", new Vector2(0.5f, 0.5f), new Vector2(10, 0), new Vector2(11, 34)), Color.white, 4f);
        UIKit.Label(hudRoot, "ESC", 18, new Color(1f, 1f, 1f, 0.6f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -130), new Vector2(110, -106), TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    // ================= 환경 =================
    void BuildCamera()
    {
        var go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        Cam = go.AddComponent<Camera>();
        Cam.fieldOfView = 60f;
        Cam.nearClipPlane = 0.05f;
        Cam.farClipPlane = 400f;
        go.transform.position = new Vector3(0f, 1.7f, 0f);
        go.transform.rotation = Quaternion.Euler(-8f, 0f, 0f);
        // AudioListener는 Sfx가 씬에 상관없이 하나만 둠
    }

    static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    static bool InFlightZone(float x, float z) => Mathf.Abs(x) < 18f && z < 62f;

    void BuildEnvironment()
    {
        var th = Themes[Stage];
        Cam.clearFlags = CameraClearFlags.SolidColor;
        Cam.backgroundColor = th.sky;
        RenderSettings.skybox = null;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = th.fog;
        RenderSettings.fogStartDistance = th.fogStart;
        RenderSettings.fogEndDistance = th.fogEnd;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = th.ambient;

        var lg = new GameObject("Sun");
        var l = lg.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = th.sun;
        l.intensity = th.sunIntensity;
        l.shadows = LightShadows.Soft;
        lg.transform.rotation = Quaternion.Euler(40f, -35f, 0f);

        env = new GameObject("Environment").transform;
        Shapes.Prim(PrimitiveType.Plane, env, new Vector3(0, 0, 60), new Vector3(40, 1, 30), th.ground);

        var rnd = new System.Random(777 + Stage * 31);
        switch (Stage)
        {
            case 0: BuildForest(rnd); break;
            case 1: BuildMisty(rnd); break;
            case 2: BuildSnow(rnd); break;
            default: BuildLava(rnd); break;
        }
    }

    void RoundTree(Vector3 p, float h, Color leaf)
    {
        float th = h * 0.45f;
        Shapes.Prim(PrimitiveType.Cylinder, env, p + Vector3.up * th * 0.5f, new Vector3(h * 0.08f, th * 0.5f, h * 0.08f), new Color(0.4f, 0.26f, 0.14f));
        Shapes.Prim(PrimitiveType.Sphere, env, p + Vector3.up * (th + h * 0.25f), new Vector3(h * 0.6f, h * 0.55f, h * 0.6f), leaf);
    }

    void Pine(Vector3 p, float h, Color leaf, bool snow)
    {
        Shapes.Prim(PrimitiveType.Cylinder, env, p + Vector3.up * h * 0.1f, new Vector3(h * 0.06f, h * 0.1f, h * 0.06f), new Color(0.3f, 0.2f, 0.12f));
        Shapes.Cone(env, p + Vector3.up * h * 0.15f, new Vector3(h * 0.45f, h * 0.55f, h * 0.45f), leaf);
        Shapes.Cone(env, p + Vector3.up * h * 0.45f, new Vector3(h * 0.33f, h * 0.55f, h * 0.33f), leaf);
        if (snow) Shapes.Cone(env, p + Vector3.up * h * 0.78f, new Vector3(h * 0.15f, h * 0.23f, h * 0.15f), Color.white);
    }

    void BuildForest(System.Random r)
    {
        Color[] leaves = { new Color(0.25f, 0.55f, 0.2f), new Color(0.35f, 0.62f, 0.22f), new Color(0.45f, 0.7f, 0.25f) };
        for (int i = 0; i < 6; i++)
            Shapes.Prim(PrimitiveType.Sphere, env, new Vector3(Rf(r, -140, 140), -10, Rf(r, 115, 145)), new Vector3(Rf(r, 60, 100), Rf(r, 30, 45), 40), new Color(0.3f, 0.55f, 0.25f));
        for (int i = 0; i < 220; i++)
        {
            float x = Rf(r, -90, 90), z = Rf(r, 6, 130);
            if (InFlightZone(x, z)) continue;
            float h = Rf(r, 5, 10);
            if (r.NextDouble() < 0.65) RoundTree(new Vector3(x, 0, z), h, leaves[r.Next(leaves.Length)]);
            else Pine(new Vector3(x, 0, z), h * 1.3f, new Color(0.15f, 0.42f, 0.2f), false);
        }
        for (int i = 0; i < 40; i++)
        {
            float x = Rf(r, -25, 25), z = Rf(r, 4, 30);
            if (Mathf.Abs(x) < 5f) continue;
            Shapes.Prim(PrimitiveType.Sphere, env, new Vector3(x, 0.3f, z), Vector3.one * Rf(r, 0.8f, 1.8f), new Color(0.25f, 0.5f, 0.2f));
        }
    }

    void BuildMisty(System.Random r)
    {
        Color[] pal = { new Color(0.12f, 0.28f, 0.16f), new Color(0.16f, 0.33f, 0.2f), new Color(0.1f, 0.22f, 0.15f) };
        for (int i = 0; i < 300; i++)
        {
            float x = Rf(r, -90, 90), z = Rf(r, 6, 110);
            if (InFlightZone(x, z)) continue;
            Pine(new Vector3(x, 0, z), Rf(r, 10, 20), pal[r.Next(pal.Length)], false);
        }
        for (int i = 0; i < 30; i++)
        {
            float x = Rf(r, -40, 40), z = Rf(r, 8, 60);
            if (InFlightZone(x, z)) continue;
            float h = Rf(r, 8, 14);
            Shapes.Prim(PrimitiveType.Cylinder, env, new Vector3(x, h * 0.5f, z), new Vector3(0.4f, h * 0.5f, 0.4f), new Color(0.28f, 0.25f, 0.22f), new Vector3(Rf(r, -6, 6), 0, Rf(r, -6, 6)));
        }
    }

    void BuildSnow(System.Random r)
    {
        for (int i = 0; i < 8; i++)
        {
            var p = new Vector3(Rf(r, -170, 170), 0, Rf(r, 130, 170));
            float s = Rf(r, 60, 100), h = Rf(r, 45, 75);
            Shapes.Cone(env, p, new Vector3(s, h, s), new Color(0.55f, 0.6f, 0.7f));
            Shapes.Cone(env, p + Vector3.up * h * 0.6f, new Vector3(s * 0.41f, h * 0.41f, s * 0.41f), Color.white);
        }
        Color[] pal = { new Color(0.12f, 0.3f, 0.25f), new Color(0.15f, 0.35f, 0.28f) };
        for (int i = 0; i < 200; i++)
        {
            float x = Rf(r, -90, 90), z = Rf(r, 6, 120);
            if (InFlightZone(x, z)) continue;
            Pine(new Vector3(x, 0, z), Rf(r, 8, 15), pal[r.Next(pal.Length)], true);
        }
        for (int i = 0; i < 40; i++)
        {
            float x = Rf(r, -40, 40), z = Rf(r, 5, 40);
            if (Mathf.Abs(x) < 6f) continue;
            Shapes.Prim(PrimitiveType.Cube, env, new Vector3(x, 0.3f, z), new Vector3(Rf(r, 1, 3), Rf(r, 0.6f, 1.6f), Rf(r, 1, 3)), new Color(0.8f, 0.83f, 0.9f), new Vector3(Rf(r, 0, 30), Rf(r, 0, 90), Rf(r, 0, 30)));
        }
    }

    void BuildLava(System.Random r)
    {
        var rock = new Color(0.16f, 0.12f, 0.11f);
        var lava = new Color(1f, 0.42f, 0.05f);
        var lavaBright = new Color(1f, 0.7f, 0.2f);
        for (int i = 0; i < 5; i++)
        {
            var p = new Vector3(Rf(r, -160, 160), 0, Rf(r, 120, 160));
            float s = Rf(r, 70, 110), h = Rf(r, 40, 65);
            Shapes.Cone(env, p, new Vector3(s, h, s), rock);
            Shapes.Prim(PrimitiveType.Cylinder, env, p + Vector3.up * h * 0.82f, new Vector3(s * 0.19f, 0.5f, s * 0.19f), lava);
        }
        for (int i = 0; i < 25; i++)
        {
            float x = Rf(r, -60, 60), z = Rf(r, 8, 100);
            if (Mathf.Abs(x) < 6f && z < 20f) continue;
            Shapes.Prim(PrimitiveType.Cylinder, env, new Vector3(x, 0.03f, z), new Vector3(Rf(r, 4, 12), 0.02f, Rf(r, 4, 12)), r.NextDouble() < 0.5 ? lava : lavaBright);
        }
        for (int i = 0; i < 120; i++)
        {
            float x = Rf(r, -90, 90), z = Rf(r, 5, 120);
            if (InFlightZone(x, z)) continue;
            float s = Rf(r, 1, 5);
            Shapes.Prim(PrimitiveType.Cube, env, new Vector3(x, s * 0.3f, z), new Vector3(s, s * Rf(r, 0.6f, 1.4f), s), rock, new Vector3(Rf(r, 0, 40), Rf(r, 0, 90), Rf(r, 0, 40)));
        }
        for (int i = 0; i < 30; i++)
        {
            float x = Rf(r, -60, 60), z = Rf(r, 8, 80);
            if (InFlightZone(x, z)) continue;
            float h = Rf(r, 4, 9);
            Shapes.Prim(PrimitiveType.Cylinder, env, new Vector3(x, h * 0.5f, z), new Vector3(0.35f, h * 0.5f, 0.35f), new Color(0.08f, 0.06f, 0.06f), new Vector3(Rf(r, -10, 10), 0, Rf(r, -10, 10)));
        }
    }
}
