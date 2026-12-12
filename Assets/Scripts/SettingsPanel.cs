using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 창 (전체 음량 / 효과음 / 배경음악 / 마우스 감도). 어느 화면에서든 SettingsPanel.Open(root)로 띄움.
/// 값은 Sfx 에 바로 반영되고 닫을 때 저장.
/// </summary>
public static class SettingsPanel
{
    public static void Open(RectTransform root, Action onClosed = null)
    {
        // 상점과 같은 원목·가죽 스타일 (어느 화면에서 열어도 같은 모습)
        var ov = WoodUI.Modal(root, "Settings", new Vector2(980, 722), out var win);
        WoodUI.Title(win, "설정", 50, -26, -100);

        Row(win, 0, "전체 음량", WoodUI.Brass, Sfx.Master, v => { Sfx.Master = v; Sfx.Play("coin", 0.8f, 1f, 0.12f); });
        Row(win, 1, "효과음", WoodUI.Brass, Sfx.SfxVolume, v => { Sfx.SfxVolume = v; Sfx.Play("coin", 0.8f, 1f, 0.12f); });
        Row(win, 2, "배경음악", WoodUI.Brass, Sfx.BgmVolume, v => { Sfx.BgmVolume = v; });
        Row(win, 3, "마우스 감도", WoodUI.Brass, Controls.Sensitivity01, v => { Controls.Sensitivity01 = v; },
            v => Controls.Multiplier(v).ToString("0.0") + "x");

        WoodUI.Button(UIKit.Place(win, "Close", new Vector2(0.5f, 0f), new Vector2(0, 72), new Vector2(320, 80)),
            "닫기", 34, WoodUI.Btn, WoodUI.BtnLip, WoodUI.Cream, () =>
            {
                Sfx.SaveSettings();
                Anim.CloseModal(ov, win, onClosed);
            }, out _);

        Anim.OpenModal(ov, win);
    }

    static void Row(RectTransform win, int i, string label, Color accent, float value, Action<float> onChange, Func<float, string> format = null)
    {
        float top = -150 - i * 112;
        var row = UIKit.Rect(win, "Row" + i, new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, top - 96), new Vector2(-56, top));
        UIKit.AddRound(row, WoodUI.Inset, 18f);
        UIKit.AddRound(UIKit.Rect(row, "Accent", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 18), new Vector2(6, -18)), accent, 3f);

        UIKit.Label(row, label, 32, WoodUI.Cream, new Vector2(0, 0), new Vector2(0, 1), new Vector2(30, 0), new Vector2(230, 0),
            TextAnchor.MiddleLeft, FontStyle.Bold);
        var pct = UIKit.Label(row, "", 30, WoodUI.GoldText, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-130, 0), new Vector2(-26, 0),
            TextAnchor.MiddleRight, FontStyle.Bold);

        var area = UIKit.Rect(row, "Slider", new Vector2(0, 0), new Vector2(1, 1), new Vector2(240, 0), new Vector2(-150, 0));
        var slider = MakeSlider(area, accent, value);
        Action<float> refresh = v =>
        {
            if (format != null) { pct.text = format(v); return; }
            int p = Mathf.RoundToInt(v * 100f);
            pct.text = p == 0 ? "음소거" : p + "%";
        };
        refresh(value);
        slider.onValueChanged.AddListener(v => { refresh(v); onChange(v); });
    }

    /// <summary>둥근 트랙 + 채움 + 원형 손잡이 슬라이더.</summary>
    static Slider MakeSlider(RectTransform rt, Color accent, float value)
    {
        // 클릭 영역 (투명)
        UIKit.AddImage(rt, new Color(0, 0, 0, 0), true);

        var track = UIKit.Rect(rt, "Track", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -8), new Vector2(0, 8));
        UIKit.AddRound(track, new Color(0.12f, 0.06f, 0.03f), 8f);

        var fillArea = UIKit.Rect(rt, "FillArea", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -8), new Vector2(0, 8));
        var fill = UIKit.Rect(fillArea, "Fill", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
        UIKit.AddRound(fill, accent, 8f);

        var handleArea = UIKit.Rect(rt, "HandleArea", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -22), new Vector2(0, 22));
        var handle = UIKit.Rect(handleArea, "Handle", Vector2.zero, new Vector2(0, 1), new Vector2(-22, 0), new Vector2(22, 0));
        var hs = UIKit.Rect(handle, "Shadow", Vector2.zero, Vector2.one, new Vector2(-4, -7), new Vector2(4, 1));
        UIKit.AddCircle(hs, new Color(0, 0, 0, 0.35f));
        var hb = UIKit.Fill(handle, "Body");
        var himg = UIKit.AddCircle(hb, WoodUI.Cream, true);
        var dot = UIKit.Rect(hb, "Dot", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-8, -8), new Vector2(8, 8));
        UIKit.AddCircle(dot, accent);

        var s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill;
        s.handleRect = handle;
        s.targetGraphic = himg;
        s.direction = Slider.Direction.LeftToRight;
        s.minValue = 0f; s.maxValue = 1f;
        s.wholeNumbers = false;
        var cb = s.colors;
        cb.highlightedColor = new Color(0.92f, 0.95f, 1f);
        cb.pressedColor = new Color(0.8f, 0.85f, 0.9f);
        cb.selectedColor = Color.white;
        s.colors = cb;
        var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
        s.SetValueWithoutNotify(value);
        return s;
    }
}
