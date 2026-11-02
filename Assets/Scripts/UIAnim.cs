using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>코루틴 실행용 숨은 오브젝트 (씬마다 자동 생성).</summary>
public class TweenRunner : MonoBehaviour { }

/// <summary>
/// 가벼운 UI 트윈 모음: 팝인, 펄스, 흔들기, 페이드, 슬라이드.
/// 버튼(UIButtonFx)은 호버 크기와 섞이도록 fx.anim 값을 사용.
/// </summary>
public static class Anim
{
    static TweenRunner runner;

    static TweenRunner R
    {
        get
        {
            if (runner == null) runner = new GameObject("TweenRunner").AddComponent<TweenRunner>();
            return runner;
        }
    }

    public static Coroutine Run(IEnumerator e) => R.StartCoroutine(e);

    public static float EaseOutCubic(float t) { t = Mathf.Clamp01(t); float u = 1f - t; return 1f - u * u * u; }
    public static float EaseInCubic(float t) { t = Mathf.Clamp01(t); return t * t * t; }
    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float x = t - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    public static void SetScale(Transform t, float s)
    {
        if (t == null) return;
        var fx = t.GetComponent<UIButtonFx>();
        if (fx != null) fx.anim = s;
        else t.localScale = new Vector3(s, s, 1f);
    }

    /// <summary>0에서 튀어나오며 등장 (delay 후).</summary>
    public static void PopIn(Transform t, float dur = 0.32f, float delay = 0f, CanvasGroup g = null)
    {
        if (t == null) return;
        SetScale(t, 0f);
        if (g != null) g.alpha = 0f;
        Run(PopInCo(t, dur, delay, g));
    }

    static IEnumerator PopInCo(Transform t, float dur, float delay, CanvasGroup g)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        for (float k = 0f; k < dur; k += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            SetScale(t, EaseOutBack(k / dur));
            if (g != null) g.alpha = Mathf.Clamp01(k / (dur * 0.6f));
            yield return null;
        }
        SetScale(t, 1f);
        if (g != null) g.alpha = 1f;
    }

    /// <summary>한 번 톡 커졌다 돌아옴.</summary>
    public static void Pulse(Transform t, float amount = 0.14f, float dur = 0.28f)
    {
        if (t == null) return;
        Run(PulseCo(t, amount, dur));
    }

    static IEnumerator PulseCo(Transform t, float amount, float dur)
    {
        for (float k = 0f; k < dur; k += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            float x = k / dur;
            SetScale(t, 1f + amount * Mathf.Sin(x * Mathf.PI) * (1f - x * 0.3f));
            yield return null;
        }
        SetScale(t, 1f);
    }

    /// <summary>좌우로 흔들기 (실패 피드백).</summary>
    public static void Shake(RectTransform t, float strength = 10f, float dur = 0.3f)
    {
        if (t == null) return;
        Run(ShakeCo(t, strength, dur));
    }

    static IEnumerator ShakeCo(RectTransform t, float strength, float dur)
    {
        Vector2 basePos = t.anchoredPosition;
        for (float k = 0f; k < dur; k += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            float x = k / dur;
            t.anchoredPosition = basePos + new Vector2(Mathf.Sin(x * Mathf.PI * 7f) * strength * (1f - x), 0f);
            yield return null;
        }
        if (t != null) t.anchoredPosition = basePos;
    }

    public static void Fade(CanvasGroup g, float from, float to, float dur, float delay = 0f, Action done = null)
    {
        if (g == null) return;
        g.alpha = from;
        Run(FadeCo(g, from, to, dur, delay, done));
    }

    static IEnumerator FadeCo(CanvasGroup g, float from, float to, float dur, float delay, Action done)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        for (float k = 0f; k < dur; k += Time.unscaledDeltaTime)
        {
            if (g == null) yield break;
            g.alpha = Mathf.Lerp(from, to, EaseOutCubic(k / dur));
            yield return null;
        }
        if (g != null) g.alpha = to;
        done?.Invoke();
    }

    /// <summary>offset 만큼 떨어진 곳에서 제자리로 미끄러지며 등장.</summary>
    public static void SlideIn(RectTransform t, Vector2 offset, float dur = 0.45f, float delay = 0f, CanvasGroup g = null)
    {
        if (t == null) return;
        Vector2 target = t.anchoredPosition;
        t.anchoredPosition = target + offset;
        if (g != null) g.alpha = 0f;
        Run(SlideCo(t, target + offset, target, dur, delay, g));
    }

    static IEnumerator SlideCo(RectTransform t, Vector2 from, Vector2 to, float dur, float delay, CanvasGroup g)
    {
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        for (float k = 0f; k < dur; k += Time.unscaledDeltaTime)
        {
            if (t == null) yield break;
            float e = EaseOutCubic(k / dur);
            t.anchoredPosition = Vector2.LerpUnclamped(from, to, e);
            if (g != null) g.alpha = e;
            yield return null;
        }
        if (t != null) t.anchoredPosition = to;
        if (g != null) g.alpha = 1f;
    }
    public static CanvasGroup Group(Component c)
    {
        var g = c.GetComponent<CanvasGroup>();
        if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
        return g;
    }


    /// <summary>모달 등장: 배경 페이드 + 창 팝인.</summary>
    public static void OpenModal(RectTransform overlay, RectTransform window)
    {
        Sfx.Play("whoosh", 0.6f);
        var g = Group(overlay);
        Fade(g, 0f, 1f, 0.2f);
        Run(ModalCo(window, 0.9f, 1f, 0.3f, true));
    }

    /// <summary>모달 닫기: 창 축소 + 페이드 후 파괴.</summary>
    public static void CloseModal(RectTransform overlay, RectTransform window, Action done = null)
    {
        if (overlay == null) { done?.Invoke(); return; }
        var g = Group(overlay);
        g.blocksRaycasts = false;
        Run(ModalCo(window, 1f, 0.92f, 0.16f, false));
        Fade(g, g.alpha, 0f, 0.18f, 0f, () =>
        {
            if (overlay != null) UnityEngine.Object.Destroy(overlay.gameObject);
            done?.Invoke();
        });
    }

    static IEnumerator ModalCo(RectTransform w, float from, float to, float dur, bool back)
    {
        for (float k = 0f; k < dur; k += Time.unscaledDeltaTime)
        {
            if (w == null) yield break;
            float e = back ? EaseOutBack(k / dur) : EaseOutCubic(k / dur);
            float s = Mathf.LerpUnclamped(from, to, e);
            w.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        if (w != null) w.localScale = new Vector3(to, to, 1f);
    }

    /// <summary>대상 위에 번쩍이는 빛을 입혔다가 사라짐 (강화 성공 피드백).</summary>
    public static void Flash(RectTransform target, Color c, float radius = 18f, float dur = 0.35f)
    {
        if (target == null) return;
        var f = UIKit.Fill(target, "Flash");
        UIKit.AddRound(f, c, radius);
        var g = f.gameObject.AddComponent<CanvasGroup>();
        g.blocksRaycasts = false;
        Fade(g, 1f, 0f, dur, 0f, () => { if (f != null) UnityEngine.Object.Destroy(f.gameObject); });
    }

    /// <summary>위로 떠오르며 사라지는 글자.</summary>
    public static void FloatText(RectTransform parent, Vector2 pos, string s, int size, Color c)
    {
        var rt = UIKit.Place(parent, "Float", new Vector2(0.5f, 0.5f), pos, new Vector2(400, 60));
        var t = UIKit.AddText(rt, s, size, c, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIKit.AddShadow(t, 2f);
        Run(FloatCo(rt, t));
    }

    static IEnumerator FloatCo(RectTransform rt, Text t)
    {
        Vector2 p0 = rt.anchoredPosition;
        Color c = t.color;
        for (float k = 0f; k < 0.8f; k += Time.unscaledDeltaTime)
        {
            if (rt == null) yield break;
            rt.anchoredPosition = p0 + new Vector2(0, EaseOutCubic(k / 0.8f) * 70f);
            c.a = 1f - Mathf.Clamp01((k - 0.4f) / 0.4f);
            t.color = c;
            yield return null;
        }
        if (rt != null) UnityEngine.Object.Destroy(rt.gameObject);
    }
}

/// <summary>
/// 씬 전환 페이드. SceneFader.Load("Shop") 처럼 사용. 씬이 바뀌어도 유지되는 검은 막.
/// </summary>
public class SceneFader : MonoBehaviour
{
    static SceneFader inst;
    CanvasGroup group;
    bool busy;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { inst = null; }

    static SceneFader I
    {
        get
        {
            if (inst != null) return inst;
            var c = UIKit.CreateCanvas("SceneFader", 1000);
            DontDestroyOnLoad(c.gameObject);
            inst = c.gameObject.AddComponent<SceneFader>();
            var img = UIKit.AddImage(UIKit.Fill(c.transform, "Black"), new Color(0.03f, 0.05f, 0.08f), true);
            inst.group = c.gameObject.AddComponent<CanvasGroup>();
            inst.group.alpha = 0f;
            inst.group.blocksRaycasts = false;
            return inst;
        }
    }

    public static void Load(string scene)
    {
        if (I.busy) return;
        Sfx.Play("whoosh", 0.5f, 0.85f);
        I.StartCoroutine(I.LoadCo(scene));
    }

    IEnumerator LoadCo(string scene)
    {
        busy = true;
        group.blocksRaycasts = true;
        for (float k = 0f; k < 0.25f; k += Time.unscaledDeltaTime)
        {
            group.alpha = Anim.EaseInCubic(k / 0.25f) * 0.6f + (k / 0.25f) * 0.4f;
            yield return null;
        }
        group.alpha = 1f;
        var op = SceneManager.LoadSceneAsync(scene);
        while (op != null && !op.isDone) yield return null;
        yield return null;
        for (float k = 0f; k < 0.35f; k += Time.unscaledDeltaTime)
        {
            group.alpha = 1f - Anim.EaseOutCubic(k / 0.35f);
            yield return null;
        }
        group.alpha = 0f;
        group.blocksRaycasts = false;
        busy = false;
    }
}
