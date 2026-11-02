using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 창 (전체 음량 / 효과음 / 배경음악). 어느 화면에서든 SettingsPanel.Open(root)로 띄움.
/// 값은 Sfx 에 바로 반영되고 닫을 때 저장.
/// </summary>
public static class SettingsPanel
{
    public static void Open(RectTransform root, Action onClosed = null)
    {
        var ov = UIKit.Fill(root, "Settings");
        UIKit.AddImage(ov, UITheme.Dim, true);
        var win = UIKit.Place(ov, "Window", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 600));
        var wi = UIKit.Panel(win, new Color(0.10f, 0.14f, 0.21f, 0.98f), 28f, 1.4f, true);
        UIKit.AddOutline(wi, new Color(1f, 1f, 1f, 0.06f), 1.5f);

        UIKit.Label(win, "설정", 50, UITheme.Gold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -110), new Vector2(-56, -26),
            TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.Label(win, "음량", 26, UITheme.Sub, new Vector2(0, 1), new Vector2(1, 1), new Vector2(170, -110), new Vector2(-56, -26),
            TextAnchor.MiddleLeft, FontStyle.Bold);
        UIKit.AddRound(UIKit.Rect(win, "Line", new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, -122), new Vector2(-56, -120)),
            new Color(1f, 1f, 1f, 0.08f), 1f);

        Row(win, 0, "전체 음량", UITheme.Gold, Sfx.Master, v => { Sfx.Master = v; Sfx.Play("coin", 0.8f, 1f, 0.12f); });
        Row(win, 1, "효과음", UITheme.Mint, Sfx.SfxVolume, v => { Sfx.SfxVolume = v; Sfx.Play("coin", 0.8f, 1f, 0.12f); });
        Row(win, 2, "배경음악", UITheme.Sky, Sfx.BgmVolume, v => { Sfx.BgmVolume = v; });

        UIKit.MakeButton(UIKit.Place(win, "Close", new Vector2(0.5f, 0f), new Vector2(0, 66), new Vector2(320, 80)),
            "닫기", 34, UITheme.BtnNeutral, UITheme.Text, () =>
            {
                Sfx.SaveSettings();
                Anim.CloseModal(ov, win, onClosed);
            }, out _);

        Anim.OpenModal(ov, win);
    }

    static void Row(RectTransform win, int i, string label, Color accent, float value, Action<float> onChange)
    {
        float top = -150 - i * 110;
        var row = UIKit.Rect(win, "Row" + i, new Vector2(0, 1), new Vector2(1, 1), new Vector2(56, top - 96), new Vector2(-56, top));
        UIKit.AddRound(row, new Color(1f, 1f, 1f, 0.035f), 18f);
        UIKit.AddRound(UIKit.Rect(row, "Accent", new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 18), new Vector2(6, -18)), accent, 3f);

        UIKit.Label(row, label, 32, UITheme.Text, new Vector2(0, 0), new Vector2(0, 1), new Vector2(30, 0), new Vector2(230, 0),
            TextAnchor.MiddleLeft, FontStyle.Bold);
        var pct = UIKit.Label(row, "", 30, accent, new Vector2(1, 0), new Vector2(1, 1), new Vector2(-130, 0), new Vector2(-26, 0),
            TextAnchor.MiddleRight, FontStyle.Bold);

        var area = UIKit.Rect(row, "Slider", new Vector2(0, 0), new Vector2(1, 1), new Vector2(240, 0), new Vector2(-150, 0));
        var slider = MakeSlider(area, accent, value);
        Action<float> refresh = v =>
        {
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
        UIKit.AddRound(track, UITheme.Track, 8f);

        var fillArea = UIKit.Rect(rt, "FillArea", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -8), new Vector2(0, 8));
        var fill = UIKit.Rect(fillArea, "Fill", Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
        UIKit.AddRound(fill, accent, 8f);

        var handleArea = UIKit.Rect(rt, "HandleArea", new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, -22), new Vector2(0, 22));
        var handle = UIKit.Rect(handleArea, "Handle", Vector2.zero, new Vector2(0, 1), new Vector2(-22, 0), new Vector2(22, 0));
        var hs = UIKit.Rect(handle, "Shadow", Vector2.zero, Vector2.one, new Vector2(-4, -7), new Vector2(4, 1));
        UIKit.AddCircle(hs, new Color(0, 0, 0, 0.35f));
        var hb = UIKit.Fill(handle, "Body");
        var himg = UIKit.AddCircle(hb, Color.white, true);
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
