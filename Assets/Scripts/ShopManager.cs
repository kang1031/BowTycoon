using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 상점 UI 씬: 정산(수동 클릭 / 자동), 강화 마인드맵, 사냥터 선택 창, 대저택 구매 & 엔딩.
/// </summary>
public class ShopManager : MonoBehaviour
{
    static Color Text => UITheme.Text;
    static Color Sub => UITheme.Sub;
    static Color GoldC => UITheme.Gold;

    static readonly Color BowLine = new Color(1f, 0.62f, 0.30f);
    static readonly Color ShopLine = new Color(0.30f, 0.85f, 0.62f);
    static readonly Color[] StageColors =
    {
        new Color(0.27f, 0.62f, 0.32f), new Color(0.30f, 0.52f, 0.55f), new Color(0.45f, 0.68f, 0.92f), new Color(0.88f, 0.34f, 0.16f)
    };

    class Row
    {
        public UpgradeId id;
        public RectTransform rt, lvFill;
        public Text title, desc, cost;
        public Shadow titleShadow;
        public Button btn;
        public Image body, lip, ring, glow, chip, icon;
    }

    class Card
    {
        public int idx;
        public Image body, band;
        public Text title, info;
    }

    RectTransform root;
    Text goldText, mansionPct, statsText, toastText, huntLabel, mansionBtnText;
    RectTransform mansionFill, toastRt;
    CanvasGroup toastGroup;
    Image mansionBtnImg, hubGlow;
    Text mansionSub;
    RectTransform hubRt;
    readonly List<Row> rows = new List<Row>();
    readonly List<Card> cards = new List<Card>();
    Coroutine toastCo;
    double shownGold;
    bool mapReady;
    RectTransform stageWinWindow;
    readonly HashSet<UpgradeId> shownNodes = new HashSet<UpgradeId>();
    readonly Dictionary<UpgradeId, Row> rowById = new Dictionary<UpgradeId, Row>();

    void Awake()
    {
        GameData.EnsureLoaded();
        Cursor.visible = true;

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = WoodUI.BgBottom;
        cam.cullingMask = 0;

        UIKit.EnsureEventSystem();
        root = (RectTransform)UIKit.CreateCanvas("ShopUI", 0).transform;
        BuildBackground();
        BuildTopBar();
        BuildUpgradePanel();
        BuildStagePanel();
        BuildToast();
        RefreshAll();
        shownGold = GameData.Gold;
        UpdateGoldText();
        mapReady = true;
    }

    void Start()
    {
        if (GameData.PendingCatch.Count > 0 || GameData.ShowResult) StartCoroutine(Settlement());
        GameData.ShowResult = false;
        // 등장 연출
        Sfx.PlayBgm("bgm_shop");
        foreach (var n in new[] { "GoldCard", "MansionCard", "SettingsBtn", "MenuBtn", "MansionBtn" }) Slide(n, new Vector2(0, 70), 0f);
        foreach (var n in new[] { "StatsCard", "DbgGold", "DbgReset", "HuntBtn" }) Slide(n, new Vector2(0, -70), 0.06f);
        var nodesT = root.Find("UpgradePanel/MindMap/Nodes");
        if (nodesT != null)
        {
            var hubT = nodesT.Find("Hub");
            if (hubT != null) Anim.PopIn(hubT, 0.45f, 0.1f);
            foreach (Transform ch in nodesT) if (ch.name == "Cat") Anim.PopIn(ch, 0.35f, 0.18f);
        }
        int k = 0;
        foreach (var r in rows) if (r.rt.gameObject.activeSelf) Anim.PopIn(r.rt, 0.34f, 0.24f + 0.025f * k++);
    }

    // ================= 빌드 =================
    void BuildBackground()
    {
        // 원목 벽: 세로 그라데이션 + 판자 이음새 + 가장자리 어둡게
        var bg = UIKit.Fill(root, "Bg");
        UIKit.AddGradient(bg, WoodUI.BgTop, WoodUI.BgBottom);
        for (int i = 1; i < 11; i++)
        {
            var seam = UIKit.Rect(bg, "Seam", new Vector2(i / 11f, 0), new Vector2(i / 11f, 1), new Vector2(-2, 0), new Vector2(2, 0));
            UIKit.AddImage(seam, new Color(0.08f, 0.04f, 0.02f, 0.35f));
            var hl = UIKit.Rect(bg, "SeamHi", new Vector2(i / 11f, 0), new Vector2(i / 11f, 1), new Vector2(2, 0), new Vector2(3, 0));
            UIKit.AddImage(hl, new Color(1f, 0.85f, 0.6f, 0.06f));
        }
        UIKit.AddGradient(UIKit.Rect(bg, "ShadeTop", new Vector2(0, 0.85f), Vector2.one, Vector2.zero, Vector2.zero), new Color(0, 0, 0, 0.25f), new Color(0, 0, 0, 0f));
        UIKit.AddGradient(UIKit.Rect(bg, "ShadeBot", Vector2.zero, new Vector2(1, 0.18f), Vector2.zero, Vector2.zero), new Color(0, 0, 0, 0f), new Color(0, 0, 0, 0.35f));
    }

    void BuildTopBar()
    {
        // 보유 골드 (가죽 카드 + 황동 동전)
        var goldCard = UIKit.Rect(root, "GoldCard", new Vector2(0, 1), new Vector2(0.3f, 1), new Vector2(30, -138), new Vector2(0, -24));
        WoodUI.LeatherCard(goldCard);
        var coin = WoodUI.Medal(goldCard, "Coin", new Vector2(0, 0.5f), new Vector2(64, 2), 70);
        UIKit.Label(coin, "G", 34, WoodUI.DarkText, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.Label(goldCard, "골드", 19, WoodUI.Tan, new Vector2(0, 0.55f), Vector2.one, new Vector2(116, 0), new Vector2(-20, -14), TextAnchor.MiddleLeft, FontStyle.Bold);
        goldText = UIKit.Label(goldCard, "", 42, WoodUI.GoldText, Vector2.zero, new Vector2(1, 0.62f), new Vector2(114, 12), new Vector2(-20, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
        var gs = goldText.gameObject.AddComponent<Shadow>();
        gs.effectColor = new Color(0.25f, 0.12f, 0.02f, 0.9f); gs.effectDistance = new Vector2(0, -3);

        // 대저택 목표
        var mCard = UIKit.Rect(root, "MansionCard", new Vector2(0.3f, 1), new Vector2(0.83f, 1), new Vector2(18, -138), new Vector2(-18, -24));
        WoodUI.LeatherCard(mCard);
        UIKit.Label(mCard, "대저택  <size=19><color=#CFA984>5천억 G</color></size>", 26, WoodUI.Cream, new Vector2(0, 0.5f), new Vector2(0.7f, 1), new Vector2(28, 0), new Vector2(0, -10), TextAnchor.MiddleLeft, FontStyle.Bold);
        mansionPct = UIKit.Label(mCard, "", 26, WoodUI.GoldText, new Vector2(0.7f, 0.5f), Vector2.one, Vector2.zero, new Vector2(-28, -10), TextAnchor.MiddleRight, FontStyle.Bold);
        var track = UIKit.Rect(mCard, "Bar", Vector2.zero, new Vector2(1, 0), new Vector2(28, 20), new Vector2(-28, 44));
        UIKit.AddRound(track, new Color(0.15f, 0.08f, 0.04f), 12f);
        var inner = UIKit.Rect(track, "Inner", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
        mansionFill = UIKit.Rect(inner, "Fill", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
        UIKit.AddRound(mansionFill, WoodUI.Brass, 9f);
        UIKit.AddRound(UIKit.Rect(mansionFill, "Hi", new Vector2(0, 0.55f), Vector2.one, new Vector2(4, 0), new Vector2(-4, -2)), new Color(1f, 1f, 1f, 0.3f), 4f);

        // 오른쪽 버튼 (나무 버튼)
        WoodUI.Button(UIKit.Rect(root, "SettingsBtn", new Vector2(0.83f, 1), new Vector2(0.915f, 1), new Vector2(0, -132), new Vector2(-6, -24)),
            "설정", 24, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => SettingsPanel.Open(root), out _);
        WoodUI.Button(UIKit.Rect(root, "MenuBtn", new Vector2(0.915f, 1), new Vector2(1, 1), new Vector2(6, -132), new Vector2(-30, -24)),
            "메인", 24, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => { GameData.Save(); SceneFader.Load("Title"); }, out _);
    }

    // ================= 강화 마인드맵 =================
    UpgradeId? hovered;
    RectTransform tooltip;
    Text detailTitle, detailDesc, detailEffect, detailCost;
    readonly Dictionary<UpgradeId, RectTransform> nodeLines = new Dictionary<UpgradeId, RectTransform>();

    static readonly Dictionary<UpgradeId, string> ShortName = new Dictionary<UpgradeId, string>
    {
        { UpgradeId.ArrowSpeed, "화살 속도" }, { UpgradeId.FireRate, "발사 속도" }, { UpgradeId.Homing, "유도 화살" }, { UpgradeId.MultiShot, "다중 사격" },
        { UpgradeId.BirdValue, "새 가치" }, { UpgradeId.AutoSell, "자동 판매" }, { UpgradeId.HuntTime, "사냥 시간" }, { UpgradeId.NextStage, "사냥터 해금" },
        { UpgradeId.RareChance, "희귀새 확률" }, { UpgradeId.RarePrice, "희귀새 가격" }, { UpgradeId.FeverChance, "피버 확률" },
        { UpgradeId.Pierce, "관통 화살" }, { UpgradeId.Crit, "치명타 확률" }, { UpgradeId.CritDamage, "치명타 배율" },
        { UpgradeId.RapidFire, "속사 스킬" }, { UpgradeId.RapidDuration, "속사 지속" }, { UpgradeId.RapidCooldown, "속사 쿨타임" }, { UpgradeId.RapidRate, "속사 연사력" }, { UpgradeId.RapidExtend, "속사 연장" }, { UpgradeId.Explosive, "폭발 화살" }, { UpgradeId.Combo, "연속 처치" }, { UpgradeId.SpawnRate, "새 출현량" },
    };

    /// <summary>노드용 짧은 금액 표기 (예: 5.1만, 1.2억)</summary>
    static string ShortGold(double v)
    {
        // 블록 안에 들어가도록 최대 4~5글자로 짧게
        if (v >= 1e12) { double x = v / 1e12; return x.ToString(x >= 100 ? "0" : "0.#") + "조"; }
        if (v >= 1e8) { double x = v / 1e8; return x.ToString(x >= 100 ? "0" : "0.#") + "억"; }
        if (v >= 1e4) { double x = v / 1e4; return x.ToString(x >= 100 ? "0" : "0.#") + "만"; }
        return v.ToString("N0");
    }

    const float NW = 220f, NH = 76f;   // 강화 블록 크기
    const float ColA = 470f, ColB = 760f, CatX = 232f;

    void BuildUpgradePanel()
    {
        var panel = UIKit.Rect(root, "UpgradePanel", Vector2.zero, Vector2.one, new Vector2(30, 176), new Vector2(-30, -160));
        // 움푹 들어간 작업대 (어두운 반투명 + 황동 리벳)
        UIKit.AddRound(panel, WoodUI.Inset, 26f);
        WoodUI.Rivet(panel, new Vector2(0, 1), new Vector2(22, -22));
        WoodUI.Rivet(panel, Vector2.one, new Vector2(-22, -22));
        WoodUI.Rivet(panel, Vector2.zero, new Vector2(22, 22));
        WoodUI.Rivet(panel, new Vector2(1, 0), new Vector2(-22, 22));
        // 위쪽 이름표
        var tag = UIKit.Place(panel, "Tag", new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(380, 40));
        UIKit.AddRound(tag, new Color(0.23f, 0.14f, 0.08f), 12f);
        UIKit.AddOutline(tag.GetComponent<Image>(), new Color(0.79f, 0.6f, 0.29f, 0.9f), 2f);
        UIKit.Label(tag, "강화", 19, WoodUI.GoldText, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);

        var map = UIKit.Rect(panel, "MindMap", Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -20));
        var lines = UIKit.Fill(map, "Lines");
        var nodes = UIKit.Fill(map, "Nodes");

        Vector2 bowHub = new Vector2(-CatX, 0), shopHub = new Vector2(CatX, 0);
        WoodUI.Elbow(lines, new Vector2(-100, 0), new Vector2(-CatX + 75, 0));
        WoodUI.Elbow(lines, new Vector2(100, 0), new Vector2(CatX - 75, 0));

        // 노드 좌표: 안쪽 열 = 1단계, 바깥 열 = 선행 강화가 필요한 2단계 (블록 사이 간격을 넉넉하게)
        var pos = new Dictionary<UpgradeId, Vector2>
        {
            { UpgradeId.ArrowSpeed, new Vector2(-ColA, 180) },  { UpgradeId.FireRate, new Vector2(-ColA, -170) },
            { UpgradeId.Homing, new Vector2(-ColB, 300) },      { UpgradeId.Pierce, new Vector2(-ColB, 180) },     { UpgradeId.Crit, new Vector2(-ColB, 60) },
            { UpgradeId.CritDamage, new Vector2(-ColB, -55) },
            // 속사 스킬: 발사 속도 오른쪽, 허브 아래 빈 공간에 2x2로 배치
            { UpgradeId.RapidFire, new Vector2(-206, -190) },    { UpgradeId.RapidCooldown, new Vector2(36, -190) },
            { UpgradeId.RapidDuration, new Vector2(-206, -300) }, { UpgradeId.RapidExtend, new Vector2(-ColA, -300) }, { UpgradeId.RapidRate, new Vector2(36, -300) },
            { UpgradeId.MultiShot, new Vector2(-ColB, -170) },  { UpgradeId.Explosive, new Vector2(-ColB, -295) },
            { UpgradeId.BirdValue, new Vector2(ColA, 290) },    { UpgradeId.AutoSell, new Vector2(ColB, 310) },    { UpgradeId.Combo, new Vector2(ColB, 195) },
            { UpgradeId.HuntTime, new Vector2(ColA, 145) },     { UpgradeId.FeverChance, new Vector2(ColB, 80) },
            { UpgradeId.SpawnRate, new Vector2(ColA, 0) },
            { UpgradeId.RareChance, new Vector2(ColA, -145) },  { UpgradeId.RarePrice, new Vector2(ColB, -145) },
            { UpgradeId.NextStage, new Vector2(ColA, -290) },
        };
        foreach (var d in GameData.Defs)
        {
            bool bowSide = d.category == UpgradeCategory.Bow;
            float s = bowSide ? -1f : 1f;
            Vector2 to = pos[d.id];
            RectTransform link;
            if (GameData.Requires.TryGetValue(d.id, out var req))
            {
                Vector2 from = pos[req.Key];
                if (Mathf.Abs(from.x - to.x) < 1f) // 같은 열 (다중 사격 → 폭발 화살): 세로 연결
                    link = WoodUI.Elbow(lines, from + new Vector2(0, -NH * 0.5f * Mathf.Sign(from.y - to.y)), to + new Vector2(0, NH * 0.5f * Mathf.Sign(from.y - to.y)));
                else
                {
                    float dir = Mathf.Sign(to.x - from.x);   // 자식이 있는 쪽 가장자리에서 출발
                    link = WoodUI.Elbow(lines, from + new Vector2(dir * NW * 0.5f, 0), to - new Vector2(dir * NW * 0.5f, 0));
                }
            }
            else
                link = WoodUI.Elbow(lines, (bowSide ? bowHub : shopHub) + new Vector2(s * 75, 0), to - new Vector2(s * NW * 0.5f, 0));
            nodeLines[d.id] = link;
            MakeNode(nodes, d.id, to);
        }

        // 가운데: 대저택 구매 버튼 (황동 테두리 원목 메달). 살 수 있으면 빛나며 깜빡임
        var h = UIKit.Place(nodes, "Hub", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(196, 196));
        hubRt = h;
        hubGlow = UIKit.AddImage(UIKit.Place(h, "Glow", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360, 360)), new Color(1f, 0.85f, 0.4f, 0.5f));
        hubGlow.sprite = UIKit.RadialSprite;
        var hs = UIKit.Place(h, "Sh", new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(230, 230));
        UIKit.AddImage(hs, new Color(0, 0, 0, 0.55f)).sprite = UIKit.RadialSprite;
        UIKit.AddCircle(UIKit.Place(h, "Ring0", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(212, 212)), new Color(0.24f, 0.13f, 0.05f));
        UIKit.AddCircle(UIKit.Place(h, "Ring1", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(202, 202)), WoodUI.Brass);
        mansionBtnImg = UIKit.AddCircle(UIKit.Place(h, "Face", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(184, 184)), new Color(0.55f, 0.33f, 0.16f), true);
        // 집 모양 (지붕 + 벽 + 문)
        var house = UIKit.Place(h, "House", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(64, 50));
        var roof = UIKit.Place(house, "Roof", new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(46, 46));
        roof.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddRound(roof, WoodUI.BrassHi, 4f);
        UIKit.AddRound(UIKit.Rect(house, "Wall", new Vector2(0.17f, 0), new Vector2(0.83f, 0.55f), Vector2.zero, Vector2.zero), WoodUI.BrassHi, 3f);
        UIKit.AddRound(UIKit.Rect(house, "Door", new Vector2(0.42f, 0), new Vector2(0.58f, 0.36f), Vector2.zero, Vector2.zero), new Color(0.45f, 0.25f, 0.1f), 2f);
        mansionBtnText = UIKit.Label(h, "", 30, WoodUI.Cream, new Vector2(0, 0.3f), new Vector2(1, 0.54f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        var hts = mansionBtnText.gameObject.AddComponent<Shadow>(); hts.effectColor = new Color(0.2f, 0.08f, 0.02f, 0.8f); hts.effectDistance = new Vector2(0, -3);
        mansionSub = UIKit.Label(h, "", 16, WoodUI.Tan, new Vector2(0, 0.12f), new Vector2(1, 0.3f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        var hbtn = h.gameObject.AddComponent<Button>();
        hbtn.targetGraphic = mansionBtnImg;
        var hcb = hbtn.colors; hcb.highlightedColor = new Color(1.1f, 1.1f, 1.1f); hcb.pressedColor = new Color(0.8f, 0.8f, 0.8f); hcb.selectedColor = Color.white; hbtn.colors = hcb;
        hbtn.onClick.AddListener(() => { Sfx.Play("click", 0.7f); OnMansion(); });
        h.gameObject.AddComponent<UIButtonFx>();
        CategoryNode(nodes, "활", bowHub);
        CategoryNode(nodes, "사냥", shopHub);

        // 마우스를 올리면 뜨는 설명 툴팁 (양피지 쪽지)
        tooltip = UIKit.Rect(root, "Tooltip", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        tooltip.pivot = new Vector2(0, 1);
        tooltip.sizeDelta = new Vector2(540, 190);
        var tb = WoodUI.Slab(tooltip, WoodUI.Parchment, new Color(0.55f, 0.36f, 0.18f), 16f, 5f, 1.2f);
        WoodUI.AddStitch(tb.rectTransform, 7f, new Color(0.55f, 0.36f, 0.18f, 0.5f));
        detailTitle = UIKit.Label(tooltip, "", 28, WoodUI.DarkText, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -56), new Vector2(-22, -12), TextAnchor.MiddleLeft, FontStyle.Bold);
        detailDesc = UIKit.Label(tooltip, "", 20, new Color(0.42f, 0.27f, 0.15f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -96), new Vector2(-22, -56), TextAnchor.MiddleLeft);
        detailEffect = UIKit.Label(tooltip, "", 23, new Color(0.62f, 0.3f, 0.08f), new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -134), new Vector2(-22, -96), TextAnchor.MiddleLeft, FontStyle.Bold);
        detailCost = UIKit.Label(tooltip, "", 22, WoodUI.DarkText, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -176), new Vector2(-22, -134), TextAnchor.MiddleLeft, FontStyle.Bold);
        tooltip.gameObject.SetActive(false);
    }

    void MakeNode(RectTransform parent, UpgradeId id, Vector2 pos)
    {
        var rt = UIKit.Place(parent, id.ToString(), new Vector2(0.5f, 0.5f), pos, new Vector2(NW, NH));
        var row = new Row { id = id, rt = rt };
        // 살 수 있을 때 켜지는 황동 테두리 + 빛 (본체 뒤)
        var glowRt = UIKit.Rect(rt, "Glow", Vector2.zero, Vector2.one, new Vector2(-16, -22), new Vector2(16, 14));
        row.glow = UIKit.AddImage(glowRt, new Color(1f, 0.75f, 0.3f, 0.16f));
        row.glow.sprite = UIKit.SoftSprite; row.glow.type = Image.Type.Sliced;
        row.ring = UIKit.AddRound(UIKit.Rect(rt, "Ring", Vector2.zero, Vector2.one, new Vector2(-5, -11), new Vector2(5, 5)), WoodUI.GoldText, 18f);
        row.btn = WoodUI.Button(rt, "", 10, WoodUI.Plank, WoodUI.PlankLip, WoodUI.Cream, () => OnBuy(id), out _, 14f);
        row.body = UIKit.BodyOf(row.btn);
        row.lip = rt.Find("Lip").GetComponent<Image>();
        glowRt.SetAsFirstSibling();
        row.ring.rectTransform.SetSiblingIndex(1);
        // 황동 메달 아이콘
        var medal = WoodUI.Medal(rt, "Medal", new Vector2(0, 0.5f), new Vector2(38, 1), 48);
        row.icon = UIKit.AddImage(UIKit.Place(medal, "Icon", new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(30, 30)), new Color(0.36f, 0.2f, 0.06f));
        row.icon.sprite = Icons.For(id);
        row.title = UIKit.Label(rt, ShortName[id], 21, WoodUI.Cream, new Vector2(0, 0.5f), Vector2.one, new Vector2(72, -2), new Vector2(-6, -6), TextAnchor.MiddleLeft, FontStyle.Bold);
        row.title.horizontalOverflow = HorizontalWrapMode.Overflow;
        row.titleShadow = row.title.gameObject.AddComponent<Shadow>();
        row.titleShadow.effectColor = new Color(0.22f, 0.1f, 0.03f, 0.7f); row.titleShadow.effectDistance = new Vector2(0, -2);
        row.desc = UIKit.Label(rt, "", 15, WoodUI.GoldText, new Vector2(0, 0), new Vector2(1, 0.5f), new Vector2(72, 6), new Vector2(-84, 2), TextAnchor.MiddleLeft, FontStyle.Bold);
        row.desc.horizontalOverflow = HorizontalWrapMode.Overflow;
        // 비용 꼬리표
        var chip = UIKit.Rect(rt, "Cost", new Vector2(1, 0), new Vector2(1, 0), new Vector2(-82, 8), new Vector2(-9, 31));
        row.chip = UIKit.AddRound(chip, new Color(0.16f, 0.08f, 0.03f, 0.6f), 8f);
        row.cost = UIKit.Label(chip, "", 15, WoodUI.GoldText, Vector2.zero, Vector2.one, new Vector2(4, 0), new Vector2(-4, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
        row.cost.horizontalOverflow = HorizontalWrapMode.Overflow;

        var hv = rt.gameObject.AddComponent<UIHover>();
        hv.onEnter = () => { hovered = id; RefreshMap(); };
        hv.onExit = () => { if (hovered == id) { hovered = null; RefreshMap(); } };
        rowById[id] = row;
        rows.Add(row);
    }

    void CategoryNode(RectTransform parent, string label, Vector2 pos)
    {
        var rt = UIKit.Place(parent, "Cat", new Vector2(0.5f, 0.5f), pos, new Vector2(150, 54));
        UIKit.AddRound(UIKit.Rect(rt, "Lip", Vector2.zero, Vector2.one, new Vector2(0, -5), new Vector2(0, -5)), new Color(0.11f, 0.05f, 0.02f), 27f);
        UIKit.AddRound(UIKit.Fill(rt, "Rim"), new Color(0.79f, 0.6f, 0.29f), 27f);
        UIKit.AddRound(UIKit.Rect(rt, "Body", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3)), new Color(0.23f, 0.14f, 0.08f), 24f);
        UIKit.Label(rt, label, 19, WoodUI.GoldText, Vector2.zero, Vector2.one, new Vector2(4, 0), new Vector2(-4, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    void RefreshMap()
    {
        double gold = GameData.Gold;
        foreach (var r in rows)
        {
            var d = GameData.Def(r.id);
            int l = GameData.Level(r.id);
            bool max = GameData.IsMax(r.id);
            double c = GameData.Cost(r.id);
            bool can = !max && gold >= c;
            bool locked = !GameData.IsUnlocked(r.id);
            // 선행 조건을 만족하기 전에는 노드와 연결선을 숨김
            r.rt.gameObject.SetActive(!locked);
            nodeLines[r.id].gameObject.SetActive(!locked);
            if (locked) continue;
            if (!shownNodes.Contains(r.id))
            {
                shownNodes.Add(r.id);
                if (mapReady)
                {
                    Anim.PopIn(r.rt, 0.42f, 0.15f);
                    StartCoroutine(UnlockToast(d.name));
                }
            }

            bool sel = hovered.HasValue && r.id == hovered.Value;
            if (max)
                r.desc.text = r.id == UpgradeId.AutoSell ? "보유" : "MAX";
            else
                r.desc.text = $"Lv.{l}<size=12><color=#E8C9A0>/{d.maxLevel}</color></size>";

            r.chip.gameObject.SetActive(!max);
            r.cost.text = $"{ShortGold(c)} G";
            r.cost.color = can ? WoodUI.GoldText : new Color(1f, 0.6f, 0.5f);

            Color body = max ? WoodUI.PlankMax : can ? WoodUI.Plank : WoodUI.PlankPoor;
            if (sel) body = Color.Lerp(body, Color.white, 0.12f);
            r.body.color = body;
            r.lip.color = max ? WoodUI.PlankMaxLip : WoodUI.PlankLip;
            r.title.color = max ? WoodUI.DarkText : can ? WoodUI.Cream : new Color(0.9f, 0.82f, 0.72f);
            r.titleShadow.enabled = !max;
            r.desc.color = max ? new Color(0.45f, 0.24f, 0.03f) : WoodUI.GoldText;
            r.ring.enabled = can || sel;
            r.ring.color = sel ? WoodUI.Cream : WoodUI.GoldText;
            r.glow.enabled = false;   // 픽셀 UI에선 빛 번짐이 블록 밖으로 튀어나온 네모가 되므로 끔. 살 수 있음은 금색 테두리(ring)로 표시
        }

        if (!hovered.HasValue) { tooltip.gameObject.SetActive(false); return; }
        var hid = hovered.Value;
        var sd = GameData.Def(hid);
        int sl = GameData.Level(hid);
        bool smax = GameData.IsMax(hid);
        double sc = GameData.Cost(hid);
        bool slock = !GameData.IsUnlocked(hid);
        detailTitle.text = $"{sd.name}  <size=21><color=#A8521C>Lv.{sl}/{sd.maxLevel}</color></size>";
        detailDesc.text = sd.desc;
        detailEffect.text = smax ? $"현재: {GameData.StatText(hid, sl)}" : $"{GameData.StatText(hid, sl)}  →  {GameData.StatText(hid, sl + 1)}";
        if (smax) detailCost.text = "<color=#A8521C>최대 레벨</color>";
        else if (slock) detailCost.text = $"<color=#B23A28>[잠김] {GameData.RequireText(hid)}</color>";
        else if (GameData.Gold >= sc) detailCost.text = $"<color=#3F7A2E>{GameData.FormatGold(sc)} G</color>";
        else detailCost.text = $"<color=#B23A28>골드 부족  {GameData.FormatGold(sc)} G</color>";
        tooltip.gameObject.SetActive(true);
        tooltip.SetAsLastSibling();
        PlaceTooltip();
    }

    void Update()
    {
        if (tooltip != null && tooltip.gameObject.activeSelf) PlaceTooltip();
        if (hubGlow != null && hubGlow.enabled)
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.5f);
            hubGlow.color = new Color(1f, 0.85f, 0.4f, 0.3f + 0.35f * k);
            hubGlow.rectTransform.localScale = Vector3.one * (0.95f + 0.1f * k);
        }
        double target = GameData.Gold;
        if (Math.Abs(shownGold - target) > 0.0001)
        {
            shownGold += (target - shownGold) * (1.0 - Math.Exp(-10.0 * Time.unscaledDeltaTime));
            if (Math.Abs(target - shownGold) < Math.Max(1.0, Math.Abs(target) * 0.0005)) shownGold = target;
            UpdateGoldText();
        }
    }
    void UpdateGoldText()
    {
        goldText.text = $"{GameData.FormatGold(shownGold)} <size=28><color=#FFCA52>G</color></size>";
    }

    IEnumerator UnlockToast(string name)
    {
        yield return new WaitForSeconds(0.55f);
        Sfx.Play("unlock", 0.8f);
        Toast($"{name} 해금");
    }

    void Slide(string n, Vector2 off, float delay)
    {
        var t = root.Find(n) as RectTransform;
        if (t != null) Anim.SlideIn(t, off, 0.5f, delay, Anim.Group(t));
    }


    // 툴팁을 마우스 오른쪽 아래에 배치 (화면 밖으로 나가면 반대쪽으로)
    void PlaceTooltip()
    {
        var p = UnityEngine.InputSystem.Pointer.current;
        if (p == null) return;
        Vector2 sp = p.position.ReadValue();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out Vector2 lp);
        Vector2 half = root.rect.size * 0.5f, size = tooltip.sizeDelta;
        float x = lp.x + 24f, y = lp.y - 24f;
        if (x + size.x > half.x) x = lp.x - 24f - size.x;
        if (y - size.y < -half.y) y = lp.y + 24f + size.y;
        tooltip.anchoredPosition = new Vector2(x, y);
    }

    // 하단 바: 통계 + (테스트 버튼) + 사냥 시작
    void BuildStagePanel()
    {
        bool dbg = Application.isEditor || Debug.isDebugBuild; // 정식 빌드에선 테스트 버튼 자리까지 통계 카드를 넓힘
        var stats = UIKit.Rect(root, "StatsCard", Vector2.zero, new Vector2(dbg ? 0.42f : 0.58f, 0), new Vector2(30, 24), new Vector2(-8, 136));
        WoodUI.LeatherCard(stats);
        statsText = UIKit.Label(stats, "", 21, WoodUI.Tan, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-20, 0), TextAnchor.MiddleLeft);

        if (dbg)
        {
            WoodUI.Button(UIKit.Rect(root, "DbgGold", new Vector2(0.42f, 0), new Vector2(0.58f, 0), new Vector2(8, 84), new Vector2(-8, 136)),
                "[테스트] +1억 G", 19, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => { GameData.Gold += 1e8; GameData.Save(); RefreshAll(); }, out _);
            WoodUI.Button(UIKit.Rect(root, "DbgReset", new Vector2(0.42f, 0), new Vector2(0.58f, 0), new Vector2(8, 24), new Vector2(-8, 74)),
                "[테스트] 데이터 초기화", 19, new Color(0.55f, 0.2f, 0.13f), new Color(0.25f, 0.07f, 0.04f), WoodUI.Cream, () => { GameData.ResetAll(); SceneFader.Load("Shop"); }, out _);
        }

        var hb = WoodUI.Button(UIKit.Rect(root, "HuntBtn", new Vector2(0.58f, 0), new Vector2(1, 0), new Vector2(8, 24), new Vector2(-30, 136)),
            "", 40, WoodUI.Hunt, WoodUI.HuntLip, Color.white, OpenStageSelect, out huntLabel, 18f);
        huntLabel.rectTransform.offsetMin = new Vector2(10, 10);
    }

    // ================= 공통 모달 =================
    RectTransform MakeModal(string name, Vector2 size, string title, string subtitle, out RectTransform win)
    {
        var ov = UIKit.Fill(root, name);
        UIKit.AddImage(ov, new Color(0.05f, 0.02f, 0.01f, 0.72f), true);
        win = UIKit.Place(ov, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, size);
        WoodUI.LeatherCard(win, 26f);
        var t = UIKit.Label(win, title, 46, WoodUI.GoldText, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -92), new Vector2(0, -22), TextAnchor.MiddleCenter, FontStyle.Bold);
        var ts = t.gameObject.AddComponent<Shadow>(); ts.effectColor = new Color(0.2f, 0.08f, 0.02f, 0.9f); ts.effectDistance = new Vector2(0, -3);
        if (!string.IsNullOrEmpty(subtitle))
            UIKit.Label(win, subtitle, 21, WoodUI.Tan, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -122), new Vector2(0, -90), TextAnchor.MiddleCenter);
        Anim.OpenModal(ov, win);
        return ov;
    }

    // ================= 사냥터 선택 창 =================
    RectTransform stageWin;

    void OpenStageSelect()
    {
        if (stageWin != null) return;
        stageWin = MakeModal("StageSelect", new Vector2(1340, 820), "사냥터 선택", null, out var win);
        stageWinWindow = win;

        cards.Clear();
        for (int i = 0; i < 4; i++)
        {
            int col = i % 2, row = i / 2;
            float top = -140f - row * 275f;
            var rt = UIKit.Rect(win, "Stage" + (i + 1), new Vector2(col * 0.5f, 1), new Vector2(col * 0.5f + 0.5f, 1),
                new Vector2(col == 0 ? 40 : 14, top - 255), new Vector2(col == 0 ? -14 : -40, top));
            int idx = i;
            var b = WoodUI.Button(rt, "", 10, WoodUI.Plank, WoodUI.PlankLip, WoodUI.Cream, () => OnStagePick(idx), out _);
            var card = new Card { idx = i, body = UIKit.BodyOf(b) };
            var band = UIKit.Rect(rt, "Band", new Vector2(0, 1), Vector2.one, new Vector2(0, -78), Vector2.zero);
            card.band = UIKit.AddRound(band, StageColors[i], 18f);
            card.title = UIKit.Label(band, "", 30, Color.white, Vector2.zero, Vector2.one, new Vector2(24, 0), new Vector2(-24, 0), TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.AddShadow(card.title);
            var sIcon = UIKit.Place(band, "Icon", new Vector2(1, 0.5f), new Vector2(-46, 0), new Vector2(50, 50));
            UIKit.AddImage(sIcon, new Color(1f, 1f, 1f, 0.85f)).sprite = Icons.Stage(i);
            card.info = UIKit.Label(rt, "", 23, WoodUI.Cream, Vector2.zero, Vector2.one, new Vector2(24, 14), new Vector2(-24, -84), TextAnchor.MiddleCenter);
            cards.Add(card);
            Anim.PopIn(rt, 0.34f, 0.06f + i * 0.05f);
        }

        WoodUI.Button(UIKit.Place(win, "Close", new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(300, 74)),
            "닫기", 30, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, CloseStageSelect, out _);
        RefreshAll();
    }

    void CloseStageSelect()
    {
        if (stageWin != null) Anim.CloseModal(stageWin, stageWinWindow);
        stageWin = null;
        cards.Clear();
    }

    void OnStagePick(int i)
    {
        if (i < GameData.UnlockedStages)
        {
            GameData.SelectedStage = i;
            GameData.Save();
            SceneFader.Load("Hunt");
        }
        else if (i == GameData.UnlockedStages) OnBuy(UpgradeId.NextStage);
        else Toast("앞 사냥터부터 해금");
    }

    void BuildToast()
    {
        toastRt = UIKit.Place(root, "Toast", new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(700, 84));
        toastGroup = toastRt.gameObject.AddComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastGroup.blocksRaycasts = false;
        var tb = WoodUI.Slab(toastRt, new Color(0.23f, 0.14f, 0.08f, 0.97f), new Color(0.1f, 0.05f, 0.02f), 40f, 5f, 1f);
        UIKit.AddOutline(tb, new Color(0.79f, 0.6f, 0.29f, 0.9f), 2f);
        toastText = UIKit.Label(toastRt, "", 30, WoodUI.Cream, Vector2.zero, Vector2.one, new Vector2(30, 0), new Vector2(-30, 0), TextAnchor.MiddleCenter, FontStyle.Bold);
    }

    // ================= 갱신 =================
    void RefreshAll()
    {
        double gold = GameData.Gold;
        if (!mapReady) { shownGold = gold; UpdateGoldText(); }
        double ratio = gold / GameData.MansionPrice;
        mansionFill.anchorMax = new Vector2((float)Math.Min(1.0, ratio), 1f);
        mansionPct.text = GameData.MansionOwned ? "구매 완료!" : $"{Math.Min(100.0, ratio * 100.0):0.00}%";
        if (GameData.MansionOwned)
        {
            mansionBtnText.text = "내 집";
            mansionSub.text = "엔딩 다시 보기";
            mansionBtnImg.color = new Color(0.45f, 0.38f, 0.75f);
            mansionBtnText.color = Color.white;
            hubGlow.enabled = false;
            mansionFill.anchorMax = Vector2.one;
        }
        else
        {
            bool canBuy = ratio >= 1.0;
            mansionBtnText.text = "대저택";
            mansionSub.text = canBuy ? "구매 가능" : $"{Math.Min(100.0, ratio * 100.0):0.0}%";
            mansionBtnImg.color = canBuy ? new Color(0.3f, 0.55f, 0.25f) : new Color(0.55f, 0.33f, 0.16f);
            mansionBtnText.color = WoodUI.Cream;
            mansionSub.color = canBuy ? new Color(1f, 0.95f, 0.6f) : WoodUI.Tan;
            hubGlow.enabled = canBuy;
        }

        RefreshMap();

        int unlocked = GameData.UnlockedStages;
        foreach (var c in cards)
        {
            int i = c.idx;
            bool open = i < unlocked;
            bool sel = i == GameData.SelectedStage;
            var sc = StageColors[i];
            c.body.color = open ? (sel ? new Color(0.68f, 0.47f, 0.28f) : WoodUI.Plank) : new Color(0.3f, 0.2f, 0.13f);
            c.band.color = open ? sc : new Color(sc.r * 0.35f, sc.g * 0.35f, sc.b * 0.35f);
            c.title.text = $"<size=20>STAGE {i + 1}</size>   {GameData.StageNames[i]}";
            c.title.color = open ? Color.white : WoodUI.Tan;
            if (open)
                c.info.text = $"마리당 <color=#FFCA52><b>{GameData.FormatGold(GameData.StageBirdPrice[i])} G</b></color>부터\n{GameData.StageGimmicks[i]}";
            else if (i == unlocked)
                c.info.text = $"해금  <color=#FFCA52><b>{GameData.FormatGold(GameData.StageUnlockCost[i])} G</b></color>";
            else
                c.info.text = "잠김";
        }

        huntLabel.text = $"사냥 나가기  <size=26>{GameData.HuntTime:0}초</size>";
        statsText.text = $"<color=#FFF2DC><size=25>사냥 {GameData.HuntCount}회</size></color>   새 {GameData.TotalCaught}마리   누적 {GameData.FormatGold(GameData.TotalEarned)} G\n" +
                         $"<size=19>화살 {GameData.ArrowCount}발   쿨타임 {GameData.FireCooldown:0.00}초   탄속 {GameData.ArrowSpeed:0}   판매가 x{GameData.ValueMult:0.00}</size>";
    }

    // ================= 이벤트 =================
    void OnBuy(UpgradeId id)
    {
        var d = GameData.Def(id);
        rowById.TryGetValue(id, out var row);
        if (GameData.IsMax(id)) { Toast("최대 레벨"); if (row != null) Anim.Shake(row.rt, 6f); return; }
        if (!GameData.IsUnlocked(id)) { Toast($"잠김: {GameData.RequireText(id)}"); return; }
        if (GameData.TryBuy(id))
        {
            if (id == UpgradeId.NextStage)
                Toast($"STAGE {GameData.UnlockedStages} {GameData.StageNames[GameData.UnlockedStages - 1]} 해금!");
            else
                Toast($"{d.name} Lv.{GameData.Level(id)}");
            if (row != null && row.rt.gameObject.activeInHierarchy)
            {
                Anim.Pulse(row.rt, 0.12f);
                Sfx.Play(id == UpgradeId.NextStage ? "unlock" : "upgrade", 0.8f, 1f + Mathf.Min(GameData.Level(id), 20) * 0.01f);
                Anim.Flash(row.body.rectTransform, new Color(1f, 1f, 1f, 0.35f));
                Anim.FloatText((RectTransform)row.rt.parent, row.rt.anchoredPosition + new Vector2(0, 58), $"Lv.{GameData.Level(id)}", 26, GoldC);
            }
        }
        else
        {
            Toast("골드 부족");
            if (row != null) Anim.Shake(row.rt);
            Sfx.Play("fail", 0.7f);
        }
        RefreshAll();
    }

    void OnMansion()
    {
        if (GameData.MansionOwned) { StartCoroutine(Ending()); return; }
        if (GameData.Gold < GameData.MansionPrice)
        {
            Toast($"{GameData.FormatGold(GameData.MansionPrice - GameData.Gold)} G 모자람");
            return;
        }
        GameData.Gold -= GameData.MansionPrice;
        GameData.MansionOwned = true;
        GameData.Save();
        RefreshAll();
        StartCoroutine(Ending());
    }

    void Toast(string s)
    {
        if (toastCo != null) StopCoroutine(toastCo);
        toastCo = StartCoroutine(ToastCo(s));
    }

    IEnumerator ToastCo(string s)
    {
        toastText.text = s;
        toastRt.sizeDelta = new Vector2(Mathf.Clamp(toastText.preferredWidth + 90f, 360f, 1400f), 84f);
        toastRt.SetAsLastSibling();
        Vector2 basePos = new Vector2(0, -60);
        for (float t = 0f; t < 1.8f; t += Time.deltaTime)
        {
            float a = t < 0.15f ? t / 0.15f : t < 1.4f ? 1f : 1f - (t - 1.4f) / 0.4f;
            toastGroup.alpha = a;
            toastRt.anchoredPosition = basePos + new Vector2(0, (1f - Mathf.Min(1f, t / 0.15f)) * -20f);
            yield return null;
        }
        toastGroup.alpha = 0f;
    }

    // ================= 정산 =================
    const float HeaderBottom = 138f;   // 윗줄 카드 아래 끝 (화면 위에서부터, GoldCard의 -138과 같음)

    IEnumerator Settlement()
    {
        var list = new List<CatchRecord>(GameData.PendingCatch);
        var ov = MakeModal("SettleOverlay", new Vector2(1120, 840), "정산", null, out var win);
        // 정산 중엔 금고 카드를 어두운 덮개 위로 올려 동전이 들어가 쌓이는 게 보이게
        var goldCard = root.Find("GoldCard");
        int goldCardIdx = goldCard != null ? goldCard.GetSiblingIndex() : -1;
        if (goldCard != null)
        {
            goldCard.SetAsLastSibling();
            // 정산 창을 윗줄(금고·대저택 카드) 바로 아래에 붙임.
            // 화면 위쪽 기준으로 고정해서, 해상도나 등장 애니메이션(카드가 위에서 미끄러져 내려옴) 중에도 겹치지 않음.
            win.anchorMin = win.anchorMax = new Vector2(0.5f, 1f);
            win.pivot = new Vector2(0.5f, 1f);
            win.anchoredPosition = new Vector2(0f, -(HeaderBottom + 18f));
        }

        var counts = new Dictionary<string, int>();
        var unit = new Dictionary<string, double>();
        var order = new List<string>();
        double total = 0;
        foreach (var r in list)
        {
            string key = $"{BirdSpecies.Name(r.stage, r.kind, r.species)}";
            double v = GameData.SellValue(r);
            if (!counts.ContainsKey(key)) { counts[key] = 0; unit[key] = v; order.Add(key); }
            counts[key]++;
            total += v;
        }
        var listCard = UIKit.Rect(win, "List", new Vector2(0, 1), new Vector2(1, 1), new Vector2(50, -370), new Vector2(-50, -140));
        UIKit.AddRound(listCard, new Color(0.16f, 0.08f, 0.04f, 0.6f), 18f);
        var sb = new StringBuilder();
        if (list.Count == 0) sb.AppendLine("\n이번엔 빈손");
        foreach (var k in order) sb.AppendLine($"{k}  <color=#FFF2DC><b>x{counts[k]}</b></color>    <color=#FFCA52>개당 {GameData.FormatGold(unit[k])} G</color>");
        UIKit.Label(listCard, sb.ToString(), 25, WoodUI.Tan, Vector2.zero, Vector2.one, new Vector2(24, 12), new Vector2(-24, -14), TextAnchor.UpperCenter);
        UIKit.Label(win, $"예상 수익  <color=#FFCA52>{GameData.FormatGold(total)} G</color>", 34, Text, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -440), new Vector2(0, -385), TextAnchor.MiddleCenter, FontStyle.Bold);
        var remainText = UIKit.Label(win, "", 24, WoodUI.Tan, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -482), new Vector2(0, -440), TextAnchor.MiddleCenter);
        var earnedText = UIKit.Label(win, "+0 G", 54, Text, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -560), new Vector2(0, -485), TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(earnedText, 2f);

        bool auto = GameData.Level(UpgradeId.AutoSell) > 0;
        var sellRt = UIKit.Place(win, "SellBtn", new Vector2(0.5f, 0), new Vector2(0, 165), new Vector2(560, 130));
        var sellBtn = WoodUI.Button(sellRt, auto ? "자동 판매 중" : "팔기\n<size=22>꾹 누르면 연속</size>", 44, auto ? WoodUI.Disabled : WoodUI.Hunt, auto ? WoodUI.PlankLip : WoodUI.HuntLip, auto ? WoodUI.Tan : Color.white, null, out var sellLabel);

        int idx = 0;
        double earned = 0;
        remainText.text = $"남은 새 {list.Count}마리";
        Action sellOne = () =>
        {
            if (idx >= list.Count) return;
            double v = GameData.SellValue(list[idx]);
            GameData.AddGold(v);
            earned += v;
            idx++;
            if (GameData.PendingCatch.Count > 0) GameData.PendingCatch.RemoveAt(0);
            remainText.text = $"남은 새 {list.Count - idx}마리";
            earnedText.text = $"+{GameData.FormatGold(earned)} G";
            earnedText.transform.localScale = Vector3.one * 1.12f;
            Sfx.Play("coin", 0.6f, 1f + Mathf.Min(idx, 40) * 0.012f, 0.04f);
            SpawnCoin(sellRt);
        };

        if (auto)
        {
            sellBtn.interactable = false;
            yield return new WaitForSeconds(0.4f);
            // 잡은 새 수와 상관없이 일정 시간(최대 2초) 안에 정산: 프레임마다 시간 비율만큼 몰아서 판매
            float settleTime = Mathf.Min(2f, list.Count * 0.08f);
            float t0 = Time.unscaledTime;
            while (idx < list.Count)
            {
                float k = settleTime <= 0f ? 1f : Mathf.Clamp01((Time.unscaledTime - t0) / settleTime);
                int target = Mathf.Min(list.Count, Mathf.Max(idx + 1, Mathf.CeilToInt(list.Count * k)));
                while (idx < target) sellOne();
                RefreshAll();
                yield return null;
                earnedText.transform.localScale = Vector3.Lerp(earnedText.transform.localScale, Vector3.one, 0.5f);
            }
        }
        else
        {
            // 누르는 순간 한 마리 판매(즉시 반응), 꾹 누르고 있으면 점점 빨라지며 연속 판매
            var hold = sellBtn.gameObject.AddComponent<UIHold>();
            float holdT = 0f, acc = 0f;
            hold.onDown = () => { sellOne(); RefreshAll(); holdT = 0f; acc = 0f; };
            while (idx < list.Count)
            {
                if (hold.Held)
                {
                    holdT += Time.unscaledDeltaTime;
                    if (holdT > HoldDelay)
                    {
                        float rate = Mathf.Lerp(HoldRateStart, HoldRateMax, Mathf.Clamp01((holdT - HoldDelay) / HoldRampTime));
                        acc += Time.unscaledDeltaTime * rate;
                        int n = 0;
                        while (acc >= 1f && idx < list.Count) { acc -= 1f; sellOne(); n++; }
                        if (n > 0) RefreshAll();
                    }
                }
                earnedText.transform.localScale = Vector3.Lerp(earnedText.transform.localScale, Vector3.one, Time.deltaTime * 12f);
                yield return null;
            }
            Destroy(hold);
        }

        earnedText.transform.localScale = Vector3.one;
        GameData.PendingCatch.Clear();
        GameData.Save();
        earnedText.text = $"+{GameData.FormatGold(earned)} G";
        Sfx.Play("cash", 0.9f);
        earnedText.color = GoldC;

        sellBtn.onClick.RemoveAllListeners();
        sellBtn.interactable = true;
        int affordable = 0;
        foreach (var d in GameData.Defs)
            if (GameData.IsUnlocked(d.id) && !GameData.IsMax(d.id) && GameData.Gold >= GameData.Cost(d.id)) affordable++;
        sellLabel.text = affordable > 0
            ? $"강화\n<size=22>{affordable}개 가능</size>"
            : "강화";
        sellLabel.fontSize = 36;
        // 정산이 끝나면 주인공은 '다시 사냥' → 이 버튼은 차분한 나무색으로
        UIKit.BodyOf(sellBtn).color = WoodUI.Btn;
        var sellLip = sellRt.Find("Lip");
        if (sellLip != null) sellLip.GetComponent<Image>().color = WoodUI.BtnLip;
        sellLabel.color = WoodUI.Cream;
        sellRt.anchoredPosition = new Vector2(-250, 165);
        sellRt.sizeDelta = new Vector2(460, 130);

        // 재시도는 빠르게: 같은 사냥터로 바로 다시 출발 (사냥 나가기 → 카드 선택 생략)
        int st = Mathf.Clamp(GameData.SelectedStage, 0, GameData.UnlockedStages - 1);
        bool done = false, again = false;
        var againRt = UIKit.Place(win, "AgainBtn", new Vector2(0.5f, 0), new Vector2(250, 165), new Vector2(460, 130));
        WoodUI.Button(againRt, $"다시 사냥\n<size=22>{GameData.StageNames[st]}</size>", 36, WoodUI.Hunt, WoodUI.HuntLip, Color.white,
            () => { again = true; done = true; }, out _);
        Anim.PopIn(againRt, 0.3f);
        if (!GameData.MansionOwned && GameData.Gold >= GameData.MansionPrice)
        {
            remainText.text = "대저택 구매 가능";
            remainText.color = GoldC;
        }
        sellBtn.onClick.AddListener(() => done = true);
        while (!done) yield return null;

        if (again)
        {
            Sfx.Play("click", 0.7f);
            GameData.SelectedStage = st;
            GameData.Save();
            SceneFader.Load("Hunt");
            yield break;
        }
        if (goldCard != null && goldCardIdx >= 0) goldCard.SetSiblingIndex(goldCardIdx);
        Anim.CloseModal(ov, win);
        RefreshAll();
        if (!GameData.MansionOwned && GameData.Gold >= GameData.MansionPrice) Toast("대저택 구매 가능");
    }

    // ================= 정산 동전 연출 =================
    const float HoldDelay = 0.3f;        // 꾹 누른 뒤 연속 판매가 시작되기까지(초)
    const float HoldRateStart = 8f;      // 연속 판매 시작 속도(마리/초)
    const float HoldRateMax = 40f;       // 최대 속도(마리/초)
    const float HoldRampTime = 1.5f;     // 최대 속도까지 걸리는 시간(초)
    const int MaxFlyingCoins = 24;       // 동시에 날아가는 동전 상한
    const float MaxCoinDt = 1f / 30f;    // 동전 애니메이션 한 프레임 최대 시간
    int coinsFlying;
    float lastCoinPulse;

    void SpawnCoin(RectTransform from)
    {
        if (coinsFlying >= MaxFlyingCoins || from == null) return;
        var target = root.Find("GoldCard/Coin") as RectTransform;
        if (target == null) target = root.Find("GoldCard") as RectTransform;
        if (target == null) return;
        coinsFlying++;
        Vector3 start = root.InverseTransformPoint(from.position) + new Vector3(UnityEngine.Random.Range(-120f, 120f), UnityEngine.Random.Range(0f, 30f), 0f);
        StartCoroutine(CoinFly(start, target));
    }

    /// <summary>동전: 버튼에서 튀어 올랐다가(빙글빙글) 금고 카드의 동전 아이콘으로 빨려 들어감</summary>
    IEnumerator CoinFly(Vector3 start, RectTransform target)
    {
        var rt = UIKit.Place(root, "FlyCoin", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40, 40));
        rt.localPosition = start;
        // 어두운 테두리 + 금색 몸통 + 하이라이트 (밝은/어두운 배경 모두에서 보이게)
        UIKit.AddCircle(rt, new Color(0.45f, 0.25f, 0.04f)).raycastTarget = false;
        UIKit.AddCircle(UIKit.Place(rt, "In", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32, 32)), new Color(1f, 0.8f, 0.25f)).raycastTarget = false;
        UIKit.AddCircle(UIKit.Place(rt, "Hi", new Vector2(0.5f, 0.5f), new Vector2(-6, 7), new Vector2(11, 11)), new Color(1f, 0.97f, 0.78f)).raycastTarget = false;

        // 1) 튀어 오르기
        Vector2 v = new Vector2(UnityEngine.Random.Range(-280f, 280f), UnityEngine.Random.Range(420f, 640f));
        Vector3 p = start;
        float spin = UnityEngine.Random.Range(14f, 22f);
        for (float t = 0f; t < 0.22f; )
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, MaxCoinDt);   // 프레임이 크게 끊겨도 동전이 튀어나가지 않게
            t += dt;
            v.y -= 2400f * dt;
            p += (Vector3)(v * dt);
            if (rt == null) yield break;
            rt.localPosition = p;
            rt.localScale = new Vector3(0.25f + 0.75f * Mathf.Abs(Mathf.Cos(t * spin)), 1f, 1f);
            yield return null;
        }

        // 2) 금고로 빨려 들어가기 (처음엔 천천히, 끝에서 빠르게)
        Vector3 from = p;
        for (float k = 0f; k < 1f; k += Mathf.Min(Time.unscaledDeltaTime, MaxCoinDt) / 0.36f)
        {
            if (rt == null || target == null) yield break;
            Vector3 to = root.InverseTransformPoint(target.position);
            float e = k * k;
            rt.localPosition = Vector3.Lerp(from, to, e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 70f;
            rt.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, e);
            yield return null;
        }
        if (rt != null) Destroy(rt.gameObject);
        coinsFlying--;
        if (target != null && Time.unscaledTime - lastCoinPulse > 0.09f)
        {
            lastCoinPulse = Time.unscaledTime;
            Anim.Pulse(target, 0.14f, 0.16f);
        }
    }


    // ================= 엔딩 =================
    static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    IEnumerator Ending()
    {
        var ov = UIKit.Fill(root, "Ending");
        var cg = ov.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        UIKit.AddGradient(ov, new Color(0.38f, 0.62f, 0.95f), new Color(1f, 0.82f, 0.6f), true);
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            cg.alpha = t;
            yield return null;
        }
        cg.alpha = 1f;

        var sun = UIKit.Place(ov, "Sun", new Vector2(0.84f, 0.78f), Vector2.zero, new Vector2(180, 180));
        UIKit.AddCircle(sun, new Color(1f, 0.93f, 0.6f));
        UIKit.AddGradient(UIKit.Rect(ov, "Ground", Vector2.zero, new Vector2(1, 0.25f), Vector2.zero, Vector2.zero), new Color(0.4f, 0.68f, 0.35f), new Color(0.25f, 0.5f, 0.25f));

        var house = UIKit.Place(ov, "Mansion", new Vector2(0.5f, 0.25f), new Vector2(0, 200), new Vector2(800, 400));
        house.localScale = Vector3.zero;
        BuildMansion(house);
        Sfx.Play("fanfare", 0.9f);

        var title = UIKit.Label(ov, "축하합니다!", 90, Color.white, new Vector2(0, 0.87f), new Vector2(1, 0.99f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(title, 4f);
        var sub = UIKit.Label(ov, "드디어 내 집 마련.\n활잡이는 이제 활을 내려놓는다.", 32, Color.white,
            new Vector2(0, 0.75f), new Vector2(1, 0.87f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(sub, 2f);
        var stats = UIKit.Label(ov, $"사냥 {GameData.HuntCount}회   새 {GameData.TotalCaught}마리   누적 {GameData.FormatGold(GameData.TotalEarned)} G", 28, Color.white,
            new Vector2(0, 0.15f), new Vector2(1, 0.23f), Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(stats, 2f);
        title.enabled = sub.enabled = stats.enabled = false;

        for (float t = 0f; t < 1.2f; t += Time.deltaTime)
        {
            house.localScale = Vector3.one * EaseOutBack(Mathf.Clamp01(t / 1.2f));
            yield return null;
        }
        house.localScale = Vector3.one;
        title.enabled = sub.enabled = stats.enabled = true;

        WoodUI.Button(UIKit.Place(ov, "Continue", new Vector2(0.5f, 0f), new Vector2(-210, 70), new Vector2(370, 86)),
            "계속 플레이", 32, WoodUI.Hunt, WoodUI.HuntLip, Color.white, () => { Destroy(ov.gameObject); RefreshAll(); }, out _);
        WoodUI.Button(UIKit.Place(ov, "Restart", new Vector2(0.5f, 0f), new Vector2(210, 70), new Vector2(370, 86)),
            "처음부터 다시", 32, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () => { GameData.ResetAll(); SceneFader.Load("Title"); }, out _);

        while (ov != null)
        {
            StartCoroutine(Sparkle(ov));
            yield return new WaitForSeconds(0.08f);
        }
    }

    IEnumerator Sparkle(RectTransform parent)
    {
        var sp = UIKit.Place(parent, "Spark", new Vector2(UnityEngine.Random.value, 0.25f), Vector2.zero, Vector2.one * UnityEngine.Random.Range(8f, 18f));
        sp.SetSiblingIndex(3);
        sp.localRotation = Quaternion.Euler(0, 0, 45);
        var img = UIKit.AddImage(sp, new Color(1f, 0.9f, 0.4f));
        float life = UnityEngine.Random.Range(1.2f, 2.2f);
        float drift = UnityEngine.Random.Range(-40f, 40f);
        for (float t = 0f; t < life; t += Time.deltaTime)
        {
            if (sp == null) yield break;
            sp.anchoredPosition = new Vector2(drift * t, t * 380f);
            img.color = new Color(1f, 0.9f, 0.4f, 1f - t / life);
            yield return null;
        }
        if (sp != null) Destroy(sp.gameObject);
    }

    void BuildMansion(RectTransform h)
    {
        var wall = new Color(0.98f, 0.94f, 0.84f);
        var tower = new Color(0.93f, 0.88f, 0.78f);
        var roof = new Color(0.62f, 0.2f, 0.2f);
        var glass = new Color(0.55f, 0.8f, 0.95f);
        var door = new Color(0.45f, 0.28f, 0.15f);

        // 탑 지붕 → 탑 (지붕 아래쪽을 탑이 가림)
        foreach (float x in new[] { 0.08f, 0.92f })
        {
            var r = UIKit.Place(h, "TowerRoof", new Vector2(x, 0.78f), Vector2.zero, new Vector2(100, 100));
            r.localRotation = Quaternion.Euler(0, 0, 45);
            UIKit.AddImage(r, roof);
        }
        UIKit.AddImage(UIKit.Rect(h, "TowerL", Vector2.zero, new Vector2(0.16f, 0.78f), Vector2.zero, Vector2.zero), tower);
        UIKit.AddImage(UIKit.Rect(h, "TowerR", new Vector2(0.84f, 0), new Vector2(1f, 0.78f), Vector2.zero, Vector2.zero), tower);

        // 본관 지붕 → 본관
        var mainRoof = UIKit.Place(h, "Roof", new Vector2(0.5f, 0.6f), Vector2.zero, new Vector2(380, 380));
        mainRoof.localRotation = Quaternion.Euler(0, 0, 45);
        UIKit.AddImage(mainRoof, roof);
        var body = UIKit.Rect(h, "Body", new Vector2(0.14f, 0), new Vector2(0.86f, 0.6f), Vector2.zero, Vector2.zero);
        UIKit.AddImage(body, wall);

        float[] cols = { 0.12f, 0.31f, 0.69f, 0.88f };
        float[] rowsY = { 0.3f, 0.72f };
        foreach (float cx in cols)
            foreach (float cy in rowsY)
                UIKit.AddRound(UIKit.Place(body, "Window", new Vector2(cx, cy), Vector2.zero, new Vector2(56, 64)), glass, 8f);
        UIKit.AddRound(UIKit.Rect(body, "Door", new Vector2(0.43f, 0), new Vector2(0.57f, 0.45f), Vector2.zero, Vector2.zero), door, 10f);
        UIKit.AddRound(UIKit.Place(h, "TWinL", new Vector2(0.08f, 0.5f), Vector2.zero, new Vector2(40, 60)), glass, 8f);
        UIKit.AddRound(UIKit.Place(h, "TWinR", new Vector2(0.92f, 0.5f), Vector2.zero, new Vector2(40, 60)), glass, 8f);
    }
}
