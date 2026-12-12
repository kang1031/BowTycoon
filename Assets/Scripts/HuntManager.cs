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
    public bool Running { get; private set; }
    public bool Fever { get; private set; }
    public int Stage { get; private set; }
    public bool Paused { get; private set; }
    public bool Ended => ended;
    bool ended;
    RectTransform pauseOv, pauseWin;

    readonly List<CatchRecord> caught = new List<CatchRecord>();
    float timeLeft;
    double runValue;
    int combo;
    BowController bow;
    Transform env;

    RectTransform hudRoot, crosshair;
    Image ringFill, ringTrack;   // 조준점 둘레 당기기 게이지
    Text timerText, caughtText, valueText, feverText, bigText, hintText;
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
        T(new Color(0.55f, 0.78f, 0.95f), new Color(0.68f, 0.84f, 0.95f), new Color(0.35f, 0.6f, 0.25f), new Color(0.55f, 0.6f, 0.65f), new Color(1f, 0.96f, 0.85f), 15f, 180f, 1.1f),
        T(new Color(0.62f, 0.7f, 0.68f), new Color(0.62f, 0.7f, 0.68f), new Color(0.22f, 0.38f, 0.2f), new Color(0.5f, 0.55f, 0.55f), new Color(0.85f, 0.9f, 0.9f), 6f, 80f, 0.7f),
        T(new Color(0.72f, 0.83f, 0.95f), new Color(0.84f, 0.9f, 0.97f), new Color(0.92f, 0.95f, 1f), new Color(0.65f, 0.7f, 0.8f), new Color(1f, 1f, 1f), 16f, 230f, 1.0f),
        T(new Color(0.35f, 0.1f, 0.06f), new Color(0.42f, 0.14f, 0.07f), new Color(0.18f, 0.14f, 0.13f), new Color(0.5f, 0.3f, 0.25f), new Color(1f, 0.55f, 0.3f), 15f, 190f, 1.0f),
    };

    void Awake()
    {
        GameData.EnsureLoaded();
        Stage = Mathf.Clamp(GameData.SelectedStage, 0, GameData.UnlockedStages - 1);
        BuildCamera();
        HitFx.Init(Cam);
        PixelView.Attach(Cam);   // 3D 화면도 도트로 (UI 픽셀 크기와 맞춤)
        BuildEnvironment();
        BuildHUD();
        BuildSkillButton();
        bow = gameObject.AddComponent<BowController>();
        bow.Init(this, Cam);
        Cursor.visible = false;
    }

    void OnDestroy() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; Time.timeScale = 1f; }

    // 모바일에서 앱이 내려가면 자동 일시정지
    void OnApplicationPause(bool p) { if (p) Pause(); }

    // ================= 일시정지 =================
    public void Pause()
    {
        if (Paused || ended) return;
        HitFx.CancelStop();
        Paused = true;
        Time.timeScale = 0f;
        Cursor.visible = true;

        pauseOv = WoodUI.Modal(hudRoot, "PauseMenu", new Vector2(760, 640), out pauseWin);
        WoodUI.Title(pauseWin, "일시정지", 56, -30, -116);

        // 가장 많이 누를 '계속하기'를 가장 크고 눈에 띄게, '끝내기'는 차분하게 (#145)
        WoodUI.Button(UIKit.Rect(pauseWin, "Resume", new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -340), new Vector2(-60, -196)),
            "계속하기", 50, WoodUI.Hunt, WoodUI.HuntLip, Color.white, Resume, out _, 18f);
        WoodUI.Button(UIKit.Rect(pauseWin, "Settings", new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -446), new Vector2(-60, -366)),
            "설정", 32, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => SettingsPanel.Open(hudRoot), out _);
        WoodUI.Button(UIKit.Rect(pauseWin, "Quit", new Vector2(0, 1), new Vector2(1, 1), new Vector2(60, -580), new Vector2(-60, -472)),
            "사냥 그만하기", 28, WoodUI.PlankPoor, WoodUI.PlankLip, WoodUI.Tan, QuitToShop, out _);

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
        HitFx.CancelStop();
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

    void Start() { GameData.ShowResult = true; Sfx.PlayBgm(StageBgm()); StartCoroutine(GameFlow()); }

    // 스테이지마다 다른 곡 (1스테이지 bgm_hunt, 2~4스테이지 bgm_hunt2~4). 파일이 없으면 기본 곡.
    string StageBgm()
    {
        string name = Stage > 0 ? "bgm_hunt" + (Stage + 1) : "bgm_hunt";
        return Resources.Load<AudioClip>("Sounds/" + name) != null ? name : "bgm_hunt";
    }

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
        var track = UIKit.AddCircle(UIKit.Fill(skillRt, "Track"), new Color(0.16f, 0.09f, 0.05f, 0.6f));
        skillRing = UIKit.AddCircle(UIKit.Fill(skillRt, "Ring"), UITheme.Gold);
        skillRing.type = Image.Type.Filled;
        skillRing.fillMethod = Image.FillMethod.Radial360;
        skillRing.fillOrigin = (int)Image.Origin360.Top;
        skillRing.fillClockwise = false;
        skillFace = UIKit.AddCircle(UIKit.Place(skillRt, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(126, 126)), WoodUI.HudFace, true);
        var icon = UIKit.Place(skillRt, "Icon", new Vector2(0.5f, 0.58f), Vector2.zero, new Vector2(58, 58));
        UIKit.AddImage(icon, Color.white).sprite = Icons.For(UpgradeId.RapidFire);
        skillText = UIKit.Label(skillRt, "", 22, Color.white, new Vector2(0, 0.12f), new Vector2(1, 0.38f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(skillRt, "속사 SPACE", 20, new Color(1f, 1f, 1f, 0.75f), new Vector2(0, 0), new Vector2(1, 0), new Vector2(-40, -34), new Vector2(40, -8), TextAnchor.MiddleCenter, FontStyle.Bold);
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
        HitFx.CancelStop();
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
    public void OnArrowHit(Bird b, Vector3 point, bool perfect = false)
    {
        OnBirdHit(b, point, perfect);
        float r = GameData.ExplosionRadius;
        if (r > 0f) Explode(point, r, b);
    }

    void Explode(Vector3 p, float r, Bird except)
    {
        HitFx.Explosion(p, r);
        Sfx.PlayVar("explode", 0.8f);
        foreach (var col in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Collide))
        {
            var bb = col.GetComponentInParent<Bird>();
            if (bb == null || bb == except || !bb.Alive) continue;
            OnBirdHit(bb, bb.transform.position);
        }
    }



    public void OnBirdHit(Bird b, Vector3 point, bool perfect = false)
    {
        if (!b.Hit())
        {
            Popup(point, "HIT", Color.white, 24);
            Sfx.PlayVar("hit", 0.7f);
            b.Freeze(HitFx.BirdFreezeHit, true);
            HitFx.Sparks(point, 5, 1f);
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
        bool crit = Random.value < GameData.CritChance + (perfect ? GameData.PerfectCritBonus : 0f);
        KillFx(b, point, crit);
        double bonus = (crit ? (double)GameData.CritMult : 1.0) * (1.0 + Mathf.Min(combo, 20) * GameData.ComboStep);
        var rec = new CatchRecord { stage = b.Stage, kind = b.Kind, species = b.Species, baseValue = b.BaseValue, bonus = bonus };
        caught.Add(rec);
        double v = GameData.SellValue(rec);
        runValue += v;

        // 잡은 자리에서 동전+짧은 금액이 점수판으로 날아가 들어감 (화면에 글자가 머물지 않게)
        Color c = Color.white;
        int size = 28;
        if (b.Kind == BirdKind.Rare) { c = new Color(1f, 0.85f, 0.2f); size = 32; }
        else if (b.Kind == BirdKind.Special) { c = new Color(1f, 0.45f, 0.15f); size = 34; }
        if (crit) { c = new Color(1f, 0.32f, 0.3f); size += 4; }
        if (b.Kind == BirdKind.Normal) Sfx.PlayVar("kill", 0.8f); else Sfx.Play("rare", 0.8f);
        if (crit) Sfx.Play("crit", 0.7f);
        FlyToScore(point, "+" + ShortGold(v) + (crit ? "!" : ""), c, size);
        ShowCombo();
    }

    /// <summary>'딱' 소리 직후에 놓아 PERFECT 사격: 조준점 위에 칭찬 표시</summary>
    public void OnPerfectRelease()
    {
        Sfx.Play("tick", 0.7f, 1.9f, 0f);
        Anim.FloatText(hudRoot, crosshair.anchoredPosition + new Vector2(0, 70), "PERFECT", 34, new Color(1f, 0.88f, 0.35f));
    }


    // ================= 손맛 연출 =================
    // 맞은 새만 정지 (화면 전체 정지·플래시는 눈이 피로해서 쓰지 않음)
    void KillFx(Bird b, Vector3 point, bool crit)
    {
        var sp = b.Spec;
        bool special = b.Kind == BirdKind.Special, rare = b.Kind == BirdKind.Rare;
        b.Freeze(special || rare ? HitFx.BirdFreezeRare : crit ? HitFx.BirdFreezeCrit : HitFx.BirdFreezeNormal, true);

        var dark = new Color(sp.body.r * 0.35f, sp.body.g * 0.35f, sp.body.b * 0.35f);
        int feathers = special ? 20 : rare ? 14 : 7;
        HitFx.Feathers(b.transform.position, new[] { sp.body, sp.wing, sp.belly, dark }, feathers, Mathf.Max(0.8f, sp.scale));
        HitFx.Sparks(point, crit || rare || special ? 10 : 6, crit ? 1.4f : 1f);
        // 화면 흔들림은 없앰 (잡을 때 진동이 거슬린다는 의견)
    }

    // 화면 플래시: 밝음만 거듭하면 눈에 익으므로 강한 것은 밝음→어둠→밝음 교대 (#221)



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


        if (bow != null)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot, bow.AimScreen, null, out Vector2 lp);
            crosshair.anchoredPosition = lp;
            float f;
            Color c;
            if (bow.IsDrawing) { f = bow.Draw01; c = f >= 1f ? (bow.InPerfect ? Color.white : Color.Lerp(new Color(0.35f, 1f, 0.45f), new Color(1f, 0.35f, 0.25f), bow.Sway01)) : Color.Lerp(new Color(1f, 0.9f, 0.3f), new Color(1f, 0.55f, 0.2f), f); }
            else if (bow.CooldownLeft01 > 0f) { f = 1f - bow.CooldownLeft01; c = new Color(0.6f, 0.6f, 0.6f); }
            else { f = 0f; c = Color.white; }
            bool showRing = bow.IsDrawing || bow.CooldownLeft01 > 0f;
            ringTrack.enabled = ringFill.enabled = showRing;
            ringFill.fillAmount = f;
            ringFill.color = c;
            // 당길수록 조여들고, PERFECT 구간엔 가장 작게, 흔들리기 시작하면 다시 벌어짐
            float chs = !bow.IsDrawing ? 1f : bow.InPerfect ? 0.68f : bow.Draw01 >= 1f ? 0.8f + 0.5f * bow.Sway01 : Mathf.Lerp(1.3f, 0.8f, bow.Draw01);
            crosshair.localScale = Vector3.one * chs;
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
        caughtText.text = $"새 {caught.Count}마리";
        valueText.text = $"+{GameData.FormatGold(runValue)} G";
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

    /// <summary>짧은 금액: 가장 큰 단위 하나만 (8,899 / 1,737만 / 2.4억 / 3.1조)</summary>
    static string ShortGold(double v)
    {
        v = System.Math.Floor(System.Math.Max(0, v));
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        if (v < 1e4) return v.ToString("N0", ci);
        if (v < 1e8) return System.Math.Floor(v / 1e4).ToString("N0", ci) + "만";
        if (v < 1e12) { double e = v / 1e8; return (e < 100 ? (System.Math.Floor(e * 10) / 10).ToString("0.#", ci) : System.Math.Floor(e).ToString("N0", ci)) + "억"; }
        double j = v / 1e12; return (j < 100 ? (System.Math.Floor(j * 10) / 10).ToString("0.#", ci) : System.Math.Floor(j).ToString("N0", ci)) + "조";
    }

    // ---- 점수판으로 날아가는 금액 ----
    const float FlyPop = 0.12f;     // 잡은 자리에서 톡 커지는 시간
    const float FlyHold = 0.1f;     // 잠깐 머무는 시간
    const float FlyTime = 0.42f;    // 점수판까지 날아가는 시간
    RectTransform scorePill;

    void FlyToScore(Vector3 world, string s, Color c, int size)
    {
        Vector3 sp = Cam.WorldToScreenPoint(world);
        if (sp.z < 0f || scorePill == null) { RefreshCounters(); if (scorePill != null) Anim.Pulse(scorePill, 0.08f, 0.18f); return; }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot, sp, null, out Vector2 lp);
        var rt = UIKit.Place(hudRoot, "Fly", new Vector2(0.5f, 0.5f), lp, new Vector2(320, 50));
        // 동전 + 금액
        var coin = UIKit.Place(rt, "Coin", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
        UIKit.AddCircle(UIKit.Place(coin, "Rim", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30)), new Color(0.55f, 0.3f, 0.05f));
        UIKit.AddCircle(UIKit.Place(coin, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22, 22)), new Color(1f, 0.8f, 0.3f));
        var t = UIKit.AddText(UIKit.Place(rt, "Txt", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300, 50)), s, size, c, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(t, new Color(0, 0, 0, 0.75f), 2f);
        float tw = t.preferredWidth;
        coin.anchoredPosition = new Vector2(-tw * 0.5f - 22f, 0f);
        StartCoroutine(FlyAnim(rt, t));
    }

    IEnumerator FlyAnim(RectTransform rt, Text t)
    {
        Vector2 start = rt.anchoredPosition;
        // 목표: 점수판의 금액 줄 근처 (hudRoot 기준 좌표)
        Vector3[] wc = new Vector3[4];
        scorePill.GetWorldCorners(wc);
        Vector2 target;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(hudRoot, RectTransformUtility.WorldToScreenPoint(null, wc[3] + (wc[2] - wc[3]) * 0.3f), null, out target);
        target.x -= 110f;   // 금액 글자(오른쪽 정렬) 쪽으로
        // 1) 톡 커짐 → 잠깐 머묾
        for (float k = 0f; k < FlyPop + FlyHold; k += Time.deltaTime)
        {
            if (rt == null) yield break;
            float p = Mathf.Clamp01(k / FlyPop);
            rt.localScale = Vector3.one * (p < 1f ? Mathf.Lerp(0.4f, 1.15f, p) : Mathf.Lerp(1.15f, 1f, (k - FlyPop) / FlyHold));
            rt.anchoredPosition = start + new Vector2(0f, p * 18f);
            yield return null;
        }
        // 2) 점수판으로 휘어 날아가며 작아짐 (처음엔 느리게, 끝에 빠르게)
        Vector2 from = rt.anchoredPosition;
        Vector2 ctrl = new Vector2(Mathf.Lerp(from.x, target.x, 0.3f), Mathf.Max(from.y, target.y) + 120f);
        for (float k = 0f; k < FlyTime; k += Time.deltaTime)
        {
            if (rt == null) yield break;
            float p = k / FlyTime; p = p * p;
            Vector2 a = Vector2.Lerp(from, ctrl, p), b = Vector2.Lerp(ctrl, target, p);
            rt.anchoredPosition = Vector2.Lerp(a, b, p);
            rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.45f, p);
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
        // 3) 도착: 숫자 갱신 + 점수판이 톡 튐
        RefreshCounters();
        Anim.Pulse(scorePill, 0.08f, 0.18f);
        Sfx.Play("coin", 0.35f, Random.Range(1.05f, 1.2f), 0.05f);
    }

    IEnumerator PopupAnim(RectTransform rt, Text t)
    {
        Vector2 start = rt.anchoredPosition;
        Color c = t.color;
        for (float k = 0f; k < 0.6f; k += Time.deltaTime)
        {
            rt.anchoredPosition = start + new Vector2(0f, k * 90f);
            c.a = 1f - Mathf.Clamp01((k - 0.35f) / 0.25f);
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
        var hudBg = WoodUI.HudBg;
        var stPill = UIKit.Place(hudRoot, "StagePill", new Vector2(0, 1), new Vector2(336, -62), new Vector2(420, 80));
        UIKit.Panel(stPill, hudBg, 40f, 0f);
        UIKit.AddRound(UIKit.Rect(stPill, "Dot", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, -9), new Vector2(44, 9)), UITheme.Gold, 9f);
        var st = UIKit.Label(stPill, $"<size=20><color=#FFCA52>STAGE {Stage + 1}</color></size>  {GameData.StageNames[Stage]}", 30, Color.white, Vector2.zero, Vector2.one, new Vector2(58, 0), new Vector2(-20, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.AddShadow(st);

        var timerRt = UIKit.Place(hudRoot, "Timer", new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(136, 136));
        var ring = UIKit.Place(timerRt, "Ring", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(136, 136));
        UIKit.AddCircle(ring, new Color(1f, 0.79f, 0.32f, 0.9f));
        var face = UIKit.Place(timerRt, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(122, 122));
        UIKit.AddCircle(face, WoodUI.HudFace);
        timerText = UIKit.Label(timerRt, "30", 60, Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(timerText, 2f);

        var scPill = UIKit.Place(hudRoot, "ScorePill", new Vector2(1, 1), new Vector2(-260, -66), new Vector2(460, 92));
        scorePill = scPill;
        UIKit.Panel(scPill, hudBg, 30f, 0f);
        caughtText = UIKit.Label(scPill, "", 28, Color.white, new Vector2(0, 0.5f), Vector2.one, new Vector2(24, 0), new Vector2(-26, -8), TextAnchor.MiddleRight, FontStyle.Bold);
        valueText = UIKit.Label(scPill, "", 24, UITheme.Gold, Vector2.zero, new Vector2(1, 0.5f), new Vector2(24, 8), new Vector2(-26, 0), TextAnchor.MiddleRight, FontStyle.Bold);


        feverText = UIKit.Label(hudRoot, "FEVER TIME!", 90, new Color(1f, 0.55f, 0.1f), new Vector2(0, 0.68f), new Vector2(1, 0.84f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(feverText, new Color(0.4f, 0.05f, 0f), 4f);
        feverText.gameObject.SetActive(false);

        bigText = UIKit.Label(hudRoot, "", 150, Color.white, new Vector2(0, 0.35f), new Vector2(1, 0.65f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddOutline(bigText, new Color(0, 0, 0, 0.8f), 5f);

        hintText = UIKit.Label(hudRoot, "꾹 눌러 당기고, '딱' 소리에 떼기", 34, Color.white, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 100), new Vector2(0, 150), TextAnchor.MiddleCenter, FontStyle.Bold);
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

        // 당기기 게이지: 조준점 둘레 원형 (시선을 조준점에서 떼지 않아도 PERFECT 타이밍이 보이게, #252)
        var ringSp = RingSprite();
        ringTrack = UIKit.AddImage(UIKit.Place(crosshair, "RingTrack", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112)), new Color(0f, 0f, 0f, 0.4f));
        ringTrack.sprite = ringSp;
        ringFill = UIKit.AddImage(UIKit.Place(crosshair, "RingFill", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112)), Color.white);
        ringFill.sprite = ringSp;
        ringFill.type = Image.Type.Filled;
        ringFill.fillMethod = Image.FillMethod.Radial360;
        ringFill.fillOrigin = (int)Image.Origin360.Top;
        ringFill.fillClockwise = true;
        ringFill.fillAmount = 0f;
        ringTrack.enabled = ringFill.enabled = false;

        // 일시정지 버튼 (스테이지 표시 아래, 모바일용) + ESC
        var pz = UIKit.Place(hudRoot, "PauseBtn", new Vector2(0, 1), new Vector2(70, -62), new Vector2(80, 80));
        UIKit.MakeButton(pz, "", 10, WoodUI.HudBg, Color.white, Pause, out _);
        UIKit.AddRound(UIKit.Place(pz, "L", new Vector2(0.5f, 0.5f), new Vector2(-10, 0), new Vector2(11, 34)), Color.white, 4f);
        UIKit.AddRound(UIKit.Place(pz, "R", new Vector2(0.5f, 0.5f), new Vector2(10, 0), new Vector2(11, 34)), Color.white, 4f);
        UIKit.Label(hudRoot, "ESC", 18, new Color(1f, 1f, 1f, 0.6f), new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -130), new Vector2(110, -106), TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    static Sprite ringSprite;

    /// <summary>가운데가 빈 고리 스프라이트 (원형 게이지용).</summary>
    static Sprite RingSprite()
    {
        if (ringSprite != null) return ringSprite;
        const int S = 28;   // 픽셀 고리
        const float outer = 13.6f, thick = 2.6f;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
        var px = new Color32[S * S];
        var c = new Vector2(S * 0.5f, S * 0.5f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a = d <= outer && d >= outer - thick ? 1f : 0f;
                px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f);
        return ringSprite;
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
    /// <summary>배경을 까는 각도 범위 (정면 기준 ±). 시점 회전 최대(±65°) + 화면 절반 폭(약 46°)을 덮음.</summary>
    const float FanAngle = 125f;

    /// <summary>카메라 둘레 부채꼴 안의 임의 지점 (면적에 고르게 퍼지게 거리는 제곱근 분포)</summary>
    static Vector3 Fan(System.Random r, float dMin, float dMax)
    {
        float a = Rf(r, -FanAngle, FanAngle);
        float d = Mathf.Sqrt(Rf(r, dMin * dMin, dMax * dMax));
        return Ring(a, d);
    }

    /// <summary>정면 기준 각도 a(도), 거리 d인 바닥 지점</summary>
    static Vector3 Ring(float a, float d) => new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * d, 0f, Mathf.Cos(a * Mathf.Deg2Rad) * d);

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
        Shapes.Prim(PrimitiveType.Plane, env, new Vector3(0, 0, 40), new Vector3(50, 1, 45), th.ground);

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
        // 뒷쪽 언덕 (단색 큰 덩어리)
        for (int i = 0; i < 16; i++)
        {
            float a = Mathf.Lerp(-FanAngle, FanAngle, (i + Rf(r, 0.1f, 0.9f)) / 16f);
            var hp = Ring(a, Rf(r, 120, 150));
            Shapes.Prim(PrimitiveType.Sphere, env, new Vector3(hp.x, -10, hp.z), new Vector3(Rf(r, 60, 100), Rf(r, 30, 45), 40), new Color(0.3f, 0.55f, 0.25f), new Vector3(0, a, 0));
        }

        palette = new Dictionary<string, Color[]>
        {
            { "leafsGreen", new[] { new Color(0.30f, 0.58f, 0.22f), new Color(0.38f, 0.64f, 0.24f), new Color(0.24f, 0.50f, 0.20f) } },
            { "leafsDark", new[] { new Color(0.16f, 0.40f, 0.20f), new Color(0.20f, 0.46f, 0.22f) } },
            { "grass", new[] { new Color(0.33f, 0.60f, 0.24f), new Color(0.28f, 0.54f, 0.22f) } },
            { "woodBark", new[] { new Color(0.42f, 0.27f, 0.15f) } },
            { "woodBarkDark", new[] { new Color(0.33f, 0.22f, 0.13f) } },
            { "woodInner", new[] { new Color(0.85f, 0.70f, 0.48f) } },
            { "dirt", new[] { new Color(0.45f, 0.33f, 0.22f) } },
            { "stone", new[] { new Color(0.56f, 0.56f, 0.54f) } },
            { "colorRed", new[] { new Color(0.90f, 0.25f, 0.22f) } },
            { "colorYellow", new[] { new Color(1f, 0.85f, 0.25f) } },
            { "colorPurple", new[] { new Color(0.62f, 0.38f, 0.85f) } },
        };

        string[] broad = { "tree_default", "tree_oak", "tree_detailed", "tree_fat", "tree_tall", "tree_simple", "tree_cone" };
        string[] pines = { "tree_pineDefaultA", "tree_pineRoundA", "tree_pineTallA_detailed", "tree_pineTallB_detailed" };
        for (int i = 0; i < 400; i++)
        {
            var q = Fan(r, 8, 130); float x = q.x, z = q.z;
            if (InFlightZone(x, z)) continue;
            float h = Rf(r, 5, 10);
            bool broadLeaf = r.NextDouble() < 0.65;
            var p = new Vector3(x, 0, z);
            if (broadLeaf) { if (Nature(broad[r.Next(broad.Length)], p, h * 1.1f, r) == null) RoundTree(p, h, new Color(0.3f, 0.58f, 0.22f)); }
            else if (Nature(pines[r.Next(pines.Length)], p, h * 1.4f, r) == null) Pine(p, h * 1.3f, new Color(0.15f, 0.42f, 0.2f), false);
        }
        // 가까운 바닥: 덤불·풀·꽃·버섯·그루터기
        string[] ground = { "plant_bush", "plant_bushLarge", "plant_bushDetailed", "grass_large", "grass", "flower_yellowA", "flower_redA", "flower_purpleA", "mushroom_redGroup", "stump_round", "log", "rock_smallA" };
        float[] groundH = { 1.2f, 1.4f, 1.3f, 0.8f, 0.6f, 0.9f, 0.9f, 0.9f, 0.7f, 0.8f, 0.7f, 0.6f };
        for (int i = 0; i < 120; i++)
        {
            var q = Fan(r, 7, 36); float x = q.x, z = q.z;
            if (Mathf.Abs(x) < 5f) continue;
            int k = r.Next(ground.Length);
            Nature(ground[k], new Vector3(x, 0, z), groundH[k] * Rf(r, 0.8f, 1.4f), r);
        }
    }

    void BuildMisty(System.Random r)
    {
        palette = new Dictionary<string, Color[]>
        {
            { "leafsGreen", new[] { new Color(0.14f, 0.30f, 0.19f), new Color(0.17f, 0.34f, 0.21f) } },
            { "leafsDark", new[] { new Color(0.10f, 0.24f, 0.16f), new Color(0.13f, 0.28f, 0.18f), new Color(0.09f, 0.21f, 0.15f) } },
            { "grass", new[] { new Color(0.17f, 0.33f, 0.20f) } },
            { "woodBark", new[] { new Color(0.27f, 0.20f, 0.15f) } },
            { "woodBarkDark", new[] { new Color(0.22f, 0.17f, 0.14f) } },
            { "woodInner", new[] { new Color(0.55f, 0.47f, 0.36f) } },
            { "dirt", new[] { new Color(0.28f, 0.24f, 0.20f) } },
            { "stone", new[] { new Color(0.40f, 0.42f, 0.42f) } },
        };

        string[] trees = { "tree_pineTallA_detailed", "tree_pineTallB_detailed", "tree_pineTallC_detailed", "tree_pineTallD_detailed", "tree_tall_dark", "tree_default_dark", "tree_cone_dark", "tree_oak_dark" };
        for (int i = 0; i < 520; i++)
        {
            var q = Fan(r, 8, 110); float x = q.x, z = q.z;
            if (InFlightZone(x, z)) continue;
            var p = new Vector3(x, 0, z);
            float h = Rf(r, 10, 20);
            if (Nature(trees[r.Next(trees.Length)], p, h, r) == null) Pine(p, h, new Color(0.12f, 0.28f, 0.16f), false);
        }
        // 죽은 나무·고목 (비행 구역 밖)
        string[] dead = { "tree_thin_dark", "tree_thin_dark", "stump_oldTall" };
        for (int i = 0; i < 50; i++)
        {
            var q = Fan(r, 8, 60); float x = q.x, z = q.z;
            if (InFlightZone(x, z)) continue;
            int k = r.Next(dead.Length);
            Nature(dead[k], new Vector3(x, 0, z), k < 2 ? Rf(r, 8, 14) : Rf(r, 2, 3.5f), r);
        }
        // 바닥: 버섯·쓰러진 통나무·그루터기·풀
        string[] ground = { "mushroom_tanGroup", "log_large", "stump_old", "grass_leafsLarge", "plant_bushSmall", "rock_smallC" };
        float[] groundH = { 0.8f, 1.0f, 1.0f, 0.9f, 1.0f, 0.7f };
        for (int i = 0; i < 80; i++)
        {
            var q = Fan(r, 7, 30); float x = q.x, z = q.z;
            if (Mathf.Abs(x) < 5f) continue;
            int k = r.Next(ground.Length);
            Nature(ground[k], new Vector3(x, 0, z), groundH[k] * Rf(r, 0.8f, 1.4f), r);
        }
    }

    void BuildSnow(System.Random r)
    {
        // 뒷쪽 설산 (눈 덮인 원뿔)
        for (int i = 0; i < 18; i++)
        {
            var p = Ring(Mathf.Lerp(-FanAngle, FanAngle, (i + Rf(r, 0.1f, 0.9f)) / 18f), Rf(r, 130, 170));
            float s = Rf(r, 60, 100), h = Rf(r, 45, 75);
            Shapes.Cone(env, p, new Vector3(s, h, s), new Color(0.55f, 0.6f, 0.7f));
            Shapes.Cone(env, p + Vector3.up * h * 0.6f, new Vector3(s * 0.41f, h * 0.41f, s * 0.41f), Color.white);
        }

        // 잎은 초록과 눈 덮인 흰색을 섞어 설산 느낌
        palette = new Dictionary<string, Color[]>
        {
            { "leafsGreen", new[] { new Color(0.15f, 0.33f, 0.27f), new Color(0.82f, 0.88f, 0.94f), new Color(0.12f, 0.30f, 0.25f) } },
            { "leafsDark", new[] { new Color(0.12f, 0.30f, 0.25f), new Color(0.86f, 0.91f, 0.97f), new Color(0.15f, 0.35f, 0.28f) } },
            { "grass", new[] { new Color(0.90f, 0.93f, 0.98f) } },
            { "woodBark", new[] { new Color(0.32f, 0.23f, 0.17f) } },
            { "woodBarkDark", new[] { new Color(0.27f, 0.20f, 0.16f) } },
            { "woodInner", new[] { new Color(0.80f, 0.70f, 0.55f) } },
            { "dirt", new[] { new Color(0.78f, 0.83f, 0.90f) } },
            { "stone", new[] { new Color(0.62f, 0.66f, 0.74f), new Color(0.70f, 0.74f, 0.82f) } },
        };

        string[] pines = { "tree_pineTallA", "tree_pineTallB", "tree_pineTallC", "tree_pineTallD", "tree_pineRoundA", "tree_pineRoundB", "tree_pineDefaultA", "tree_pineDefaultB" };
        for (int i = 0; i < 360; i++)
        {
            var q = Fan(r, 8, 120); float x = q.x, z = q.z;
            if (InFlightZone(x, z)) continue;
            var p = new Vector3(x, 0, z);
            float h = Rf(r, 8, 15);
            if (Nature(pines[r.Next(pines.Length)], p, h, r) == null) Pine(p, h, new Color(0.12f, 0.3f, 0.25f), true);
        }
        // 가까운 눈 쌓인 바위
        string[] rocks = { "stone_largeA", "stone_largeB", "stone_largeC", "stone_tallA", "stone_tallB", "stone_smallA", "stone_smallC" };
        for (int i = 0; i < 70; i++)
        {
            var q = Fan(r, 7, 40); float x = q.x, z = q.z;
            if (Mathf.Abs(x) < 6f) continue;
            Nature(rocks[r.Next(rocks.Length)], new Vector3(x, 0, z), Rf(r, 0.8f, 2.6f), r);
        }
    }

    void BuildLava(System.Random r)
    {
        var lava = new Color(1f, 0.42f, 0.05f);
        var lavaBright = new Color(1f, 0.7f, 0.2f);
        // 뒷쪽 화산 + 분화구
        for (int i = 0; i < 12; i++)
        {
            var p = Ring(Mathf.Lerp(-FanAngle, FanAngle, (i + Rf(r, 0.1f, 0.9f)) / 12f), Rf(r, 120, 160));
            float s = Rf(r, 70, 110), h = Rf(r, 40, 65);
            Shapes.Cone(env, p, new Vector3(s, h, s), new Color(0.16f, 0.12f, 0.11f));
            Shapes.Prim(PrimitiveType.Cylinder, env, p + Vector3.up * h * 0.82f, new Vector3(s * 0.19f, 0.5f, s * 0.19f), lava);
        }
        // 용암 웅덩이
        for (int i = 0; i < 45; i++)
        {
            var q = Fan(r, 8, 100); float x = q.x, z = q.z;
            if (Mathf.Abs(x) < 6f && z < 20f) continue;
            Shapes.Prim(PrimitiveType.Cylinder, env, new Vector3(x, 0.03f, z), new Vector3(Rf(r, 4, 12), 0.02f, Rf(r, 4, 12)), r.NextDouble() < 0.5 ? lava : lavaBright);
        }

        // 그을린 바위·재·탄 나무
        palette = new Dictionary<string, Color[]>
        {
            { "leafsGreen", new[] { new Color(0.11f, 0.09f, 0.09f) } },
            { "leafsDark", new[] { new Color(0.09f, 0.08f, 0.08f), new Color(0.14f, 0.10f, 0.09f) } },
            { "grass", new[] { new Color(0.22f, 0.17f, 0.15f), new Color(0.35f, 0.16f, 0.08f) } },
            { "woodBark", new[] { new Color(0.10f, 0.08f, 0.08f) } },
            { "woodBarkDark", new[] { new Color(0.08f, 0.06f, 0.06f) } },
            { "woodInner", new[] { new Color(0.55f, 0.20f, 0.06f) } },
            { "dirt", new[] { new Color(0.17f, 0.13f, 0.12f), new Color(0.21f, 0.15f, 0.13f) } },
            { "stone", new[] { new Color(0.19f, 0.15f, 0.14f) } },
        };

        string[] rocks = { "rock_tallA", "rock_tallB", "rock_tallC", "rock_tallD", "rock_tallE", "rock_tallF", "rock_tallG", "rock_largeA", "rock_largeB", "rock_largeC", "rock_largeD", "rock_largeE", "rock_largeF" };
        for (int i = 0; i < 300; i++)
        {
            var q = Fan(r, 6, 120); float x = q.x, z = q.z;
            if (InFlightZone(x, z)) continue;
            var p = new Vector3(x, 0, z);
            float s = Rf(r, 1, 5);
            if (Nature(rocks[r.Next(rocks.Length)], p, s, r) == null)
                Shapes.Prim(PrimitiveType.Cube, env, new Vector3(x, s * 0.3f, z), new Vector3(s, s, s), new Color(0.16f, 0.12f, 0.11f));
        }
        string[] dead = { "tree_thin_dark", "tree_thin", "stump_oldTall" };
        for (int i = 0; i < 80; i++)
        {
            var q = Fan(r, 8, 80); float x = q.x, z = q.z;
            if (InFlightZone(x, z)) continue;
            int k = r.Next(dead.Length);
            Nature(dead[k], new Vector3(x, 0, z), k < 2 ? Rf(r, 4, 9) : Rf(r, 2, 3.5f), r);
        }
    }

    // ================= 자연 모델 (Kenney Nature Kit, CC0) =================
    // Resources/Nature 의 FBX를 배치. 모델에 딸린 재질 색 대신, 재질 이름(나뭇잎·나무껍질·풀·돌·흙)에 따라
    // 사냥터 팔레트 색을 입힘 (같은 모델도 설산은 눈색, 용암은 그을린 색).
    static readonly Dictionary<string, GameObject> natureCache = new Dictionary<string, GameObject>();
    static readonly Dictionary<string, Vector2> natureSize = new Dictionary<string, Vector2>();   // x = 높이, y = 가로 최대 폭
    Dictionary<string, Color[]> palette = new Dictionary<string, Color[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetNatureCache() { natureCache.Clear(); natureSize.Clear(); }

    /// <summary>자연 모델 하나 배치 (높이 height에 맞춰 키움, 방향·색 변화는 r로). 모델이 없으면 null.</summary>
    GameObject Nature(string name, Vector3 pos, float height, System.Random r)
    {
        if (!natureCache.TryGetValue(name, out var prefab))
        {
            prefab = Resources.Load<GameObject>("Nature/" + name);
            natureCache[name] = prefab;
        }
        if (prefab == null) return null;
        var go = Instantiate(prefab, pos, Quaternion.Euler(0f, Rf(r, 0f, 360f), 0f), env);
        // 높이에 맞춰 키우되, 납작한 바위가 너무 넓게 퍼지지 않게 폭은 높이의 2.2배까지
        var size = ModelSize(name, prefab);
        float scale = height / Mathf.Max(0.05f, size.x);
        if (size.y * scale > height * 2.2f) scale = height * 2.2f / Mathf.Max(0.05f, size.y);
        go.transform.localScale = Vector3.one * scale;
        foreach (var rd in go.GetComponentsInChildren<Renderer>())
        {
            var ms = rd.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
                ms[i] = Paint.Get(PaletteColor(ms[i] != null ? ms[i].name : "", r));
            rd.sharedMaterials = ms;
        }
        return go;
    }

    Color PaletteColor(string matName, System.Random r)
    {
        int cut = matName.IndexOf(' ');
        if (cut > 0) matName = matName.Substring(0, cut);
        if (palette.TryGetValue(matName, out var cs) && cs.Length > 0) return cs[r.Next(cs.Length)];
        if (palette.TryGetValue("stone", out var st) && st.Length > 0) return st[0];   // _defaultMat 등
        return new Color(0.5f, 0.5f, 0.5f);
    }

    static Vector2 ModelSize(string name, GameObject prefab)
    {
        if (natureSize.TryGetValue(name, out var sz)) return sz;
        float top = 0f;
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var b = mf.sharedMesh.bounds;
            var m = mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                var w = m.MultiplyPoint3x4(c);
                top = Mathf.Max(top, w.y);
                min = Vector2.Min(min, new Vector2(w.x, w.z));
                max = Vector2.Max(max, new Vector2(w.x, w.z));
            }
        }
        var ext = max - min;
        sz = new Vector2(top, Mathf.Max(0f, Mathf.Max(ext.x, ext.y)));
        natureSize[name] = sz;
        return sz;
    }
}
