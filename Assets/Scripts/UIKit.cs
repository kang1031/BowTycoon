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

    /// <summary>굵은 글씨용 폰트 (Pretendard Bold). 없으면 기본 폰트.</summary>
    public static UnityEngine.Font BoldFont
    {
        get
        {
            if (boldFont == null) boldFont = Resources.Load<UnityEngine.Font>("Fonts/Pretendard-Bold");
            return boldFont != null ? boldFont : MainFont;
        }
    }
    static Sprite roundSprite, softSprite, circleSprite;
    static readonly Dictionary<long, Sprite> gradCache = new Dictionary<long, Sprite>();
    const float RoundRadiusPx = 48f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        roundSprite = softSprite = circleSprite = null;
        gradCache.Clear();
    }

    public static UnityEngine.Font MainFont
    {
        get
        {
            if (font == null)
            {
                try
                {
                    font = Resources.Load<UnityEngine.Font>("Fonts/Pretendard-Medium");
                    if (font == null)
                        font = UnityEngine.Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "AppleGothic", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic", "Arial" }, 32);
                }
                catch (Exception) { font = null; }
                if (font == null) font = Resources.GetBuiltinResource<UnityEngine.Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    // ================= 스프라이트 생성 =================
    /// <summary>9-슬라이스용 둥근 사각형 (반지름 48px, 안티에일리어싱).</summary>
    public static Sprite RoundSprite
    {
        get
        {
            if (roundSprite == null) roundSprite = MakeRounded(128, RoundRadiusPx, 1.2f, 48);
            return roundSprite;
        }
    }

    /// <summary>부드러운 그림자용 (가장자리가 크게 흐려짐).</summary>
    public static Sprite SoftSprite
    {
        get
        {
            if (softSprite == null) softSprite = MakeRounded(128, 40f, 26f, 60);
            return softSprite;
        }
    }

    static Sprite radialSprite;

    /// <summary>가운데에서 바깥으로 부드럽게 사라지는 빛 번짐 스프라이트.</summary>
    public static Sprite RadialSprite
    {
        get
        {
            if (radialSprite != null) return radialSprite;
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float r = new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f).magnitude / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - r);
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            radialSprite = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return radialSprite;
        }
    }

    public static Sprite CircleSprite
    {
        get
        {
            if (circleSprite == null) circleSprite = MakeRounded(128, 64f, 1.2f, 0);
            return circleSprite;
        }
    }

    static Sprite MakeRounded(int size, float radius, float feather, int border)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float half = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // 둥근 사각형 SDF
                float qx = Mathf.Abs(x + 0.5f - half) - (half - radius);
                float qy = Mathf.Abs(y + 0.5f - half) - (half - radius);
                float outside = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius;
                float a = Mathf.Clamp01(0.5f - outside / feather);
                if (feather > 2f) a = a * a * (3f - 2f * a);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(border, border, border, border));
    }

    /// <summary>세로 그라데이션 스프라이트 (위 → 아래).</summary>
    public static Sprite VGradient(Color top, Color bottom)
    {
        long key = ((long)ColorUtility.ToHtmlStringRGBA(top).GetHashCode() << 32) ^ (uint)ColorUtility.ToHtmlStringRGBA(bottom).GetHashCode();
        if (gradCache.TryGetValue(key, out var s) && s != null) return s;
        var tex = new Texture2D(2, 128, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 128; y++)
        {
            Color c = Color.Lerp(bottom, top, y / 127f);
            tex.SetPixel(0, y, c);
            tex.SetPixel(1, y, c);
        }
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0, 0, 2, 128), new Vector2(0.5f, 0.5f), 100f);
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

    /// <summary>이미지를 둥근 모서리로 (radius = 캔버스 단위 반지름).</summary>
    public static Image Round(Image img, float radius)
    {
        img.sprite = RoundSprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = RoundRadiusPx / Mathf.Max(1f, radius);
        return img;
    }

    public static Image AddRound(RectTransform rt, Color c, float radius, bool raycast = false)
    {
        return Round(AddImage(rt, c, raycast), radius);
    }

    public static Image AddCircle(RectTransform rt, Color c, bool raycast = false)
    {
        var img = AddImage(rt, c, raycast);
        img.sprite = CircleSprite;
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
            var sh = Rect(rt, "Shadow", Vector2.zero, Vector2.one, new Vector2(-16, -22), new Vector2(16, 10));
            var si = AddImage(sh, new Color(0, 0, 0, 0.45f * shadow));
            si.sprite = SoftSprite;
            si.type = Image.Type.Sliced;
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
        var gloss = Rect(body.rectTransform, "Gloss", new Vector2(0, 1), Vector2.one, new Vector2(14, -3), new Vector2(-14, -1));
        AddRound(gloss, new Color(1, 1, 1, 0.18f), 1f); // 윗면 얇은 하이라이트 선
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
