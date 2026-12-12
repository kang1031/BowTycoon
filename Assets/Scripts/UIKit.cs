using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>게임 전체 UI 컬러 팔레트 (다크 네이비 + 골드 포인트).</summary>
public static class UITheme
{
    public static readonly Color BgTop = new Color(0.06f, 0.09f, 0.14f);
    public static readonly Color BgBottom = new Color(0.10f, 0.16f, 0.24f);
    public static readonly Color Panel = new Color(0.11f, 0.15f, 0.22f, 0.94f);
    public static readonly Color Card = new Color(0.16f, 0.21f, 0.30f, 1f);
    public static readonly Color CardHi = new Color(0.21f, 0.27f, 0.38f, 1f);
    public static readonly Color Locked = new Color(0.10f, 0.13f, 0.19f, 1f);
    public static readonly Color Track = new Color(0.04f, 0.06f, 0.10f, 0.85f);
    public static readonly Color Text = new Color(0.95f, 0.96f, 0.98f);
    public static readonly Color Sub = new Color(0.62f, 0.68f, 0.78f);
    public static readonly Color Gold = new Color(1f, 0.79f, 0.32f);
    public static readonly Color Mint = new Color(0.30f, 0.85f, 0.62f);
    public static readonly Color Coral = new Color(1f, 0.45f, 0.40f);
    public static readonly Color Sky = new Color(0.38f, 0.68f, 1f);
    public static readonly Color BtnPrimary = new Color(1f, 0.56f, 0.24f);
    public static readonly Color BtnSuccess = new Color(0.20f, 0.66f, 0.46f);
    public static readonly Color BtnNeutral = new Color(0.24f, 0.30f, 0.41f);
    public static readonly Color BtnDisabled = new Color(0.22f, 0.25f, 0.31f);
    public static readonly Color BtnDanger = new Color(0.72f, 0.28f, 0.28f);
    public static readonly Color Dim = new Color(0.02f, 0.03f, 0.06f, 0.72f);
}

/// <summary>
/// 코드로 uGUI를 만들기 위한 헬퍼. 둥근 모서리/그림자/그라데이션 스프라이트를 런타임에 생성.
/// </summary>
public static class UIKit
{
    static UnityEngine.Font font;
    static UnityEngine.Font boldFont;

    /// <summary>굵은 글씨용 폰트 (갈무리11 Bold, 픽셀). 없으면 기본 폰트.</summary>
    public static UnityEngine.Font BoldFont
    {
        get
        {
            if (boldFont == null) { boldFont = Resources.Load<UnityEngine.Font>("Fonts/Galmuri11-Bold"); Crisp(boldFont); }
            return boldFont != null ? boldFont : MainFont;
        }
    }
    static Sprite roundSprite, softSprite, circleSprite, frameSprite;
    static bool fontHooked;

    /// <summary>픽셀 폰트가 뭉개지지 않게 글자 텍스처를 점(Point) 필터로. 글자 텍스처가 다시 만들어질 때마다 다시 적용.</summary>
    static void Crisp(UnityEngine.Font f)
    {
        if (f == null) return;
        PointFilter(f);
        if (!fontHooked) { UnityEngine.Font.textureRebuilt += PointFilter; fontHooked = true; }
    }

    static void PointFilter(UnityEngine.Font f)
    {
        if (f == null || f.material == null || f.material.mainTexture == null) return;
        f.material.mainTexture.filterMode = FilterMode.Point;
    }
    static readonly Dictionary<long, Sprite> gradCache = new Dictionary<long, Sprite>();
    const float RoundRadiusPx = 48f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        roundSprite = softSprite = circleSprite = frameSprite = radialSprite = null;
        fontHooked = false;
        gradCache.Clear();
        circleCache.Clear();
    }

    public static UnityEngine.Font MainFont
    {
        get
        {
            if (font == null)
            {
                try
                {
                    font = Resources.Load<UnityEngine.Font>("Fonts/Galmuri11");
                    Crisp(font);
                    if (font == null)
                        font = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleGothic", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Arial" }, 32);
                }
                catch (Exception) { font = null; }
                if (font == null) font = Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    // ================= 스프라이트 생성 (레트로 픽셀) =================
    // 모든 판·버튼·원은 안티에일리어싱 없는 픽셀 스프라이트 + 점 필터.
    // 화면에서 픽셀 한 칸 = PixelUnit (캔버스 단위, 1920x1080 기준).
    public const float PixelUnit = 4f;

    static Texture2D NewTex(int w, int h)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point };
    }

    static readonly Color32 On = new Color32(255, 255, 255, 255), Off = new Color32(255, 255, 255, 0);

    /// <summary>9-슬라이스 픽셀 판 (16x16, 모서리는 2단 계단으로 깎음, 테두리 4px).</summary>
    public static Sprite RoundSprite
    {
        get
        {
            if (roundSprite == null) roundSprite = MakePixelPanel(false);
            return roundSprite;
        }
    }

    /// <summary>그림자용. 부드럽게 번지지 않는 단단한 픽셀 판 (판과 같은 모양).</summary>
    public static Sprite SoftSprite
    {
        get
        {
            if (softSprite == null) softSprite = MakePixelPanel(false);
            return softSprite;
        }
    }

    /// <summary>테두리만 있는 픽셀 틀 (안쪽 선 장식용).</summary>
    public static Sprite FrameSprite
    {
        get
        {
            if (frameSprite == null) frameSprite = MakePixelPanel(true);
            return frameSprite;
        }
    }

    static Sprite MakePixelPanel(bool hollow)
    {
        const int S = 16, B = 4;
        var tex = NewTex(S, S);
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                int dx = Mathf.Min(x, S - 1 - x), dy = Mathf.Min(y, S - 1 - y);
                bool cut = (dx == 0 && dy <= 1) || (dx == 1 && dy == 0);   // 계단 모서리
                bool on = !cut;
                if (hollow) on = on && (dx == 0 || dy == 0 || (dx == 1 && dy == 1));
                px[y * S + x] = on ? On : Off;
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(B, B, B, B));
    }

    static Sprite radialSprite;

    /// <summary>빛 번짐: 부드러운 그라데이션 대신 4단계 띠 (픽셀 게임식).</summary>
    public static Sprite RadialSprite
    {
        get
        {
            if (radialSprite != null) return radialSprite;
            const int s = 32;
            var tex = NewTex(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float r = new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f).magnitude / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - r);
                    a = Mathf.Ceil(a * a * 4f) / 4f;
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            radialSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return radialSprite;
        }
    }

    static readonly Dictionary<int, Sprite> circleCache = new Dictionary<int, Sprite>();

    /// <summary>픽셀 원 (기본 24x24, 계단 가장자리).</summary>
    public static Sprite CircleSprite => CircleOf(24);

    /// <summary>res x res 픽셀 원. 크기별로 따로 만들어 화면에서 픽셀 한 칸 크기를 맞춤.</summary>
    public static Sprite CircleOf(int res)
    {
        if (circleCache.TryGetValue(res, out var cs) && cs != null) return cs;
        var tex = NewTex(res, res);
        var px = new Color32[res * res];
        for (int y = 0; y < res; y++)
            for (int x = 0; x < res; x++)
            {
                float d = new Vector2(x + 0.5f - res * 0.5f, y + 0.5f - res * 0.5f).magnitude;
                px[y * res + x] = d <= res * 0.5f - 0.35f ? On : Off;
            }
        tex.SetPixels32(px);
        tex.Apply();
        cs = Sprite.Create(tex, new Rect(0, 0, res, res), new Vector2(0.5f, 0.5f), 100f);
        circleCache[res] = cs;
        return cs;
    }

    /// <summary>세로 그라데이션 (위 → 아래). 매끄럽게 이어지지 않고 8단계 띠로 끊김.</summary>
    public static Sprite VGradient(Color top, Color bottom)
    {
        long key = ((long)ColorUtility.ToHtmlStringRGBA(top).GetHashCode() << 32) ^ (uint)ColorUtility.ToHtmlStringRGBA(bottom).GetHashCode();
        if (gradCache.TryGetValue(key, out var s) && s != null) return s;
        const int H = 64, Bands = 8;
        var tex = NewTex(2, H);
        for (int y = 0; y < H; y++)
        {
            float t = Mathf.Floor(y / (float)H * Bands) / (Bands - 1);
            Color c = Color.Lerp(bottom, top, t);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, 2, H), new Vector2(0.5f, 0.5f), 100f);
        gradCache[key] = s;
        return s;
    }

    // ================= 기본 =================
    public static Canvas CreateCanvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var s = go.GetComponent<CanvasScaler>();
        s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        s.referenceResolution = new Vector2(1920, 1080);
        s.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        s.matchWidthOrHeight = 0.5f;
        c.pixelPerfect = true;   // 픽셀 UI가 화면 픽셀에 맞춰 또렷하게
        return c;
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.offsetMin = oMin;
        rt.offsetMax = oMax;
        return rt;
    }

    public static RectTransform Fill(Transform parent, string name)
    {
        return Rect(parent, name, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
    }

    public static RectTransform Place(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rt = Rect(parent, name, anchor, anchor, Vector2.zero, Vector2.zero);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
        return rt;
    }

    public static Image AddImage(RectTransform rt, Color c, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    /// <summary>이미지를 픽셀 판으로. radius는 크기 기준: 크면 픽셀 한 칸이 크고, 아주 작으면(선 등) 거의 네모.</summary>
    public static Image Round(Image img, float radius)
    {
        img.sprite = RoundSprite;
        img.type = Image.Type.Sliced;
        float unit = radius >= 10f ? PixelUnit : radius >= 4f ? PixelUnit * 0.5f : 0.5f;
        img.pixelsPerUnitMultiplier = 1f / unit;
        return img;
    }

    public static Image AddRound(RectTransform rt, Color c, float radius, bool raycast = false)
    {
        return Round(AddImage(rt, c, raycast), radius);
    }

    public static Image AddCircle(RectTransform rt, Color c, bool raycast = false)
    {
        var img = AddImage(rt, c, raycast);
        // 원 크기에 맞는 해상도를 골라, 큰 원도 작은 원도 픽셀 한 칸이 PixelUnit이 되게
        float size = Mathf.Min(rt.rect.width, rt.rect.height);
        int res = size > 1f ? Mathf.Clamp(Mathf.RoundToInt(size / PixelUnit), 8, 96) : 24;
        img.sprite = CircleOf(res);
        img.preserveAspect = true;
        return img;
    }

    public static Image AddGradient(RectTransform rt, Color top, Color bottom, bool raycast = false)
    {
        var img = AddImage(rt, Color.white, raycast);
        img.sprite = VGradient(top, bottom);
        return img;
    }

    /// <summary>
    /// 그림자 + 둥근 본체를 rt의 맨 뒤 자식으로 추가. 이후 rt에 넣는 내용은 본체 위에 그려짐.
    /// 반환값은 본체 Image (색 변경/아웃라인용).
    /// </summary>
    public static Image Panel(RectTransform rt, Color c, float radius = 22f, float shadow = 1f, bool raycast = false)
    {
        if (shadow > 0f)
        {
            // 픽셀 게임식 단단한 그림자: 번지지 않고 오른쪽 아래로 한 칸 밀림
            var sh = Rect(rt, "Shadow", Vector2.zero, Vector2.one, new Vector2(PixelUnit, -PixelUnit * 2f), new Vector2(PixelUnit, -PixelUnit * 2f));
            var si = AddImage(sh, new Color(0, 0, 0, 0.5f * shadow));
            si.sprite = SoftSprite;
            si.type = Image.Type.Sliced;
            si.pixelsPerUnitMultiplier = 1f / PixelUnit;
            sh.SetAsFirstSibling();
        }
        var body = Fill(rt, "Body");
        body.SetSiblingIndex(shadow > 0f ? 1 : 0);
        return AddRound(body, c, radius, raycast);
    }

    public static Text AddText(RectTransform rt, string s, int size, Color c, TextAnchor a = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Normal)
    {
        var t = rt.gameObject.AddComponent<Text>();
        t.font = MainFont;
        t.text = s;
        t.fontSize = size;
        t.lineSpacing = 0.85f;   // 갈무리는 줄 간격이 넓어서 살짝 좁힘
        t.color = c;
        t.alignment = a;
        // 굵게 쓸 때는 진짜 Bold 폰트 파일을 사용 (가짜 굵기 방지)
        if (st == FontStyle.Bold && BoldFont != MainFont) { t.font = BoldFont; t.fontStyle = FontStyle.Normal; }
        else t.fontStyle = st;
        t.raycastTarget = false;
        t.supportRichText = true;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    public static Text Label(Transform parent, string s, int size, Color c, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
        TextAnchor a = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Normal)
    {
        return AddText(Rect(parent, "Text", aMin, aMax, oMin, oMax), s, size, c, a, st);
    }

    /// <summary>둥근 버튼 (그림자 + 위쪽 하이라이트 + 호버/누름 애니메이션).</summary>
    public static Button MakeButton(RectTransform rt, string label, int size, Color bg, Color fg, Action onClick, out Text text)
    {
        var body = Panel(rt, bg, 18f, 0.6f, true);
        // 픽셀 버튼: 윗면 밝은 한 줄 + 어두운 외곽선
        var gloss = Rect(body.rectTransform, "Gloss", new Vector2(0, 1), Vector2.one, new Vector2(PixelUnit * 2f, -PixelUnit * 2f), new Vector2(-PixelUnit * 2f, -PixelUnit));
        AddImage(gloss, new Color(1, 1, 1, 0.22f));
        AddOutline(body, new Color(0.08f, 0.04f, 0.02f, 0.9f), PixelUnit * 0.75f);
        var b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = body;
        var cb = b.colors;
        cb.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.9f);
        cb.fadeDuration = 0.08f;
        b.colors = cb;
        text = Label(rt, label, size, fg, Vector2.zero, Vector2.one, new Vector2(10, 4), new Vector2(-10, -4), TextAnchor.MiddleCenter, FontStyle.Bold);
        AddShadow(text, 1.5f);
        b.onClick.AddListener(() => Sfx.Play("click", 0.7f));
        if (onClick != null) b.onClick.AddListener(() => onClick());
        rt.gameObject.AddComponent<UIButtonFx>();
        return b;
    }

    /// <summary>버튼의 본체(배경) 이미지.</summary>
    public static Image BodyOf(Button b) => (Image)b.targetGraphic;

    /// <summary>둥근 진행 바. 반환값 fill의 anchorMax.x로 값(0~1) 설정.</summary>
    public static RectTransform Bar(RectTransform rt, Color fillColor, float radius, out Image fillImg)
    {
        AddRound(rt, UITheme.Track, radius);
        var inner = Rect(rt, "Inner", Vector2.zero, Vector2.one, new Vector2(3, 3), new Vector2(-3, -3));
        var fill = Rect(inner, "Fill", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
        fillImg = AddRound(fill, fillColor, Mathf.Max(2f, radius - 3f));
        return fill;
    }

    public static void AddShadow(Graphic g, float d = 2f)
    {
        var s = g.gameObject.AddComponent<UnityEngine.UI.Shadow>();
        s.effectColor = new Color(0, 0, 0, 0.55f);
        s.effectDistance = new Vector2(d, -d);
    }

    public static void AddOutline(Graphic g, Color c, float d = 2f)
    {
        var o = g.gameObject.AddComponent<UnityEngine.UI.Outline>();
        o.effectColor = c;
        o.effectDistance = new Vector2(d, -d);
    }
}

/// <summary>마우스를 올리거나 벗어날 때 콜백을 호출 (툴팁용).</summary>
public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Action onEnter, onExit;
    public void OnPointerEnter(PointerEventData e) { if (onEnter != null) onEnter(); }
    public void OnPointerExit(PointerEventData e) { if (onExit != null) onExit(); }
}

/// <summary>버튼 호버 시 살짝 커지고, 누르면 작아지는 효과.</summary>
public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    bool hover, down;
    float cur = 1f;
    /// <summary>트윈(팝인/펄스)이 곱해주는 배율.</summary>
    public float anim = 1f;
    Selectable sel;

    void Awake() { sel = GetComponent<Selectable>(); }
    public void OnPointerEnter(PointerEventData e)
    {
        hover = true;
        if (sel == null || sel.interactable) Sfx.Play("hover", 0.45f, 1f, 0.05f);
    }
    public void OnPointerExit(PointerEventData e) { hover = false; down = false; }
    public void OnPointerDown(PointerEventData e) { down = true; }
    public void OnPointerUp(PointerEventData e) { down = false; }

    void Update()
    {
        bool active = sel == null || sel.interactable;
        float target = !active ? 1f : down ? 0.96f : hover ? 1.035f : 1f;
        cur = Mathf.Lerp(cur, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        float s = cur * anim;
        transform.localScale = new Vector3(s, s, 1f);
    }
}
