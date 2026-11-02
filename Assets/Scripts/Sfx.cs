using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 오디오 관리자. 효과음(풀 재생) + 배경음악(크로스페이드) + 음량 설정(전체/효과음/BGM, PlayerPrefs 저장).
/// 씬이 바뀌어도 유지되며, AudioListener도 여기 하나만 둠.
/// 음량 설정은 세이브 데이터(AH_)와 별개 키(OPT_)라 새 게임을 해도 유지됨.
/// </summary>
public static class Sfx
{
    const int PoolSize = 12;
    const float SfxBase = 0.8f;   // 효과음 기본 크기
    const float BgmBase = 0.45f;  // BGM 기본 크기 (효과음보다 작게)
    const float BgmFade = 0.8f;   // 곡 전환 페이드 시간(초)

    static AudioSource[] pool;
    static AudioSource[] bgm;     // 크로스페이드용 2개
    static int bgmCur;
    static string bgmName;
    static readonly float[] bgmFadeVol = new float[2];
    static readonly float[] bgmFadeTarget = new float[2];
    static int next;
    static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

    // ---------------- 음량 설정 (0~1) ----------------
    static float master = -1f, sfxVol = -1f, bgmVol = -1f;

    public static float Master
    {
        get { if (master < 0f) master = PlayerPrefs.GetFloat("OPT_Master", 0.8f); return master; }
        set { master = Mathf.Clamp01(value); PlayerPrefs.SetFloat("OPT_Master", master); ApplyBgmVolume(); }
    }
    public static float SfxVolume
    {
        get { if (sfxVol < 0f) sfxVol = PlayerPrefs.GetFloat("OPT_Sfx", 1f); return sfxVol; }
        set { sfxVol = Mathf.Clamp01(value); PlayerPrefs.SetFloat("OPT_Sfx", sfxVol); }
    }
    public static float BgmVolume
    {
        get { if (bgmVol < 0f) bgmVol = PlayerPrefs.GetFloat("OPT_Bgm", 0.7f); return bgmVol; }
        set { bgmVol = Mathf.Clamp01(value); PlayerPrefs.SetFloat("OPT_Bgm", bgmVol); ApplyBgmVolume(); }
    }
    public static void SaveSettings() { PlayerPrefs.Save(); }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pool = null; bgm = null; bgmName = null; bgmCur = 0;
        next = 0;
        master = sfxVol = bgmVol = -1f;
        clips.Clear();
        lastPlayed.Clear();
    }

    static void Ensure()
    {
        if (pool != null && pool[0] != null) return;
        var go = new GameObject("Audio");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<AudioListener>();
        go.AddComponent<SfxRunner>();
        pool = new AudioSource[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            pool[i] = s;
        }
        bgm = new AudioSource[2];
        for (int i = 0; i < 2; i++)
        {
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = true;
            s.spatialBlend = 0f;
            s.volume = 0f;
            bgm[i] = s;
            bgmFadeVol[i] = 0f; bgmFadeTarget[i] = 0f;
        }
    }

    static AudioClip Get(string name)
    {
        if (clips.TryGetValue(name, out var c) && c != null) return c;
        c = Resources.Load<AudioClip>("Sounds/" + name);
        clips[name] = c;
        return c;
    }

    /// <summary>효과음 재생. minGap(초) 안에 같은 소리가 또 오면 무시 (연타 소음 방지).</summary>
    public static void Play(string name, float volume = 1f, float pitch = 1f, float minGap = 0.03f)
    {
        float v = volume * SfxBase * Master * SfxVolume;
        if (v <= 0.001f) return;
        var clip = Get(name);
        if (clip == null) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(name, out float last) && now - last < minGap) return;
        lastPlayed[name] = now;

        Ensure();
        var s = pool[next];
        next = (next + 1) % PoolSize;
        s.clip = clip;
        s.volume = Mathf.Clamp01(v);
        s.pitch = pitch;
        s.Play();
    }

    /// <summary>음높이를 살짝 랜덤하게 바꿔 재생 (반복음이 덜 지루하게).</summary>
    public static void PlayVar(string name, float volume = 1f, float spread = 0.06f)
    {
        Play(name, volume, 1f + Random.Range(-spread, spread));
    }

    // ---------------- BGM ----------------
    /// <summary>배경음악 재생 (이미 같은 곡이면 그대로 유지, 다른 곡이면 크로스페이드).</summary>
    public static void PlayBgm(string name)
    {
        Ensure();
        if (bgmName == name && bgm[bgmCur].isPlaying) return;
        var clip = Get(name);
        if (clip == null) return;
        bgmName = name;
        bgmFadeTarget[bgmCur] = 0f;          // 이전 곡 페이드 아웃
        bgmCur = 1 - bgmCur;
        var s = bgm[bgmCur];
        s.clip = clip;
        s.time = 0f;
        bgmFadeVol[bgmCur] = 0f;
        bgmFadeTarget[bgmCur] = 1f;
        s.volume = 0f;
        s.Play();
    }

    public static void StopBgm()
    {
        if (bgm == null) return;
        bgmName = null;
        bgmFadeTarget[0] = bgmFadeTarget[1] = 0f;
    }

    static void ApplyBgmVolume()
    {
        if (bgm == null || bgm[0] == null) return;
        for (int i = 0; i < 2; i++) bgm[i].volume = bgmFadeVol[i] * BgmBase * Master * BgmVolume;
    }

    internal static void Tick(float dt)
    {
        if (bgm == null || bgm[0] == null) return;
        for (int i = 0; i < 2; i++)
        {
            bgmFadeVol[i] = Mathf.MoveTowards(bgmFadeVol[i], bgmFadeTarget[i], dt / BgmFade);
            if (bgmFadeVol[i] <= 0f && bgmFadeTarget[i] <= 0f && bgm[i].isPlaying) bgm[i].Stop();
        }
        ApplyBgmVolume();
    }
}

/// <summary>BGM 페이드를 매 프레임 갱신 (일시정지 중에도 동작하도록 unscaled).</summary>
public class SfxRunner : MonoBehaviour
{
    void Update() { Sfx.Tick(Time.unscaledDeltaTime); }
}
