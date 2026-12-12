using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public enum UpgradeId { ArrowSpeed = 0, FireRate, Homing, MultiShot, BirdValue, AutoSell, HuntTime, NextStage, RareChance, RarePrice, FeverChance, Pierce, Crit, Explosive, Combo, SpawnRate, CritDamage, RapidFire, RapidDuration, RapidCooldown, RapidRate, RapidExtend }
public enum UpgradeCategory { Bow, Shop }
public enum BirdKind { Normal, Rare, Special }

[Serializable]
public struct CatchRecord
{
    public int stage;
    public BirdKind kind;
    public int species; // 사냥터별 일반 새 종류 (BirdSpecies)
    public double baseValue;
    public double bonus; // 치명타 x 콤보 배율 (0이면 1로 취급)
}

[Serializable]
public class PendingWrap
{
    public CatchRecord[] items;
}

public class UpgradeDef
{
    public UpgradeId id;
    public UpgradeCategory category;
    public string name;
    public string desc;
    public int maxLevel;
    public double baseCost;
    public double costMul;
}

/// <summary>
/// 게임 전체 데이터 매니저: 골드, 업그레이드 레벨, 스테이지, 정산 대기 목록, 저장/불러오기.
/// </summary>
public static class GameData
{
    public const double MansionPrice = 500000000000d; // 5천억
    public const double UpgradeCostScale = 1.0; // 강화 비용 전체 배율 (사냥터 해금 비용은 제외)
    const string K = "AH_";

    public static readonly string[] StageNames = { "입구 숲", "안개 숲", "설산", "용암 지대" };
    public static readonly string[] StageGimmicks = { "기본 사냥터", "짙은 안개로 시야 제한", "빠른 흰매와 귀한 두루미", "특수새 '불사조' 등장" };
    public static readonly double[] StageBirdPrice = { 15, 500, 8300, 70000 };
    public static readonly double[] StageUnlockCost = { 0, 950, 6100000, 3400000000 };

    public static readonly UpgradeDef[] Defs =
    {
        // 밸런스: 시뮬레이션 기준 평균 실력으로 약 54판에 5천억 달성 (Stage 2/3/4 해금 ≈ 6/17/36판, 속사 스킬 포함). 새 출현량 강화로 사격 능력보다 새가 많아지도록 설계
        new UpgradeDef { id = UpgradeId.ArrowSpeed,  category = UpgradeCategory.Bow,  name = "화살 속도",        desc = "화살 탄속이 빨라져 맞히기 쉬워집니다",       maxLevel = 20, baseCost = 30,    costMul = 2.6 },
        new UpgradeDef { id = UpgradeId.FireRate,    category = UpgradeCategory.Bow,  name = "발사 속도",        desc = "시위를 당기는 시간과 장전 쿨타임이 줄어듭니다", maxLevel = 20, baseCost = 50,    costMul = 2.6 },
        new UpgradeDef { id = UpgradeId.Homing,      category = UpgradeCategory.Bow,  name = "유도 화살",        desc = "화살이 주변 새를 자동으로 추적합니다",       maxLevel = 10, baseCost = 600,   costMul = 4.5 },
        new UpgradeDef { id = UpgradeId.MultiShot,   category = UpgradeCategory.Bow,  name = "다중 사격",        desc = "한 번에 여러 발의 화살을 부채꼴로 발사합니다", maxLevel = 4,  baseCost = 3000,  costMul = 12 },
        new UpgradeDef { id = UpgradeId.BirdValue,   category = UpgradeCategory.Shop, name = "새 가치 증가",      desc = "모든 새의 판매가가 증가합니다",              maxLevel = 40, baseCost = 60,    costMul = 1.7 },
        new UpgradeDef { id = UpgradeId.AutoSell,    category = UpgradeCategory.Shop, name = "자동 판매",        desc = "정산을 클릭 없이 자동으로 처리합니다",        maxLevel = 1,  baseCost = 1800,  costMul = 1 },
        new UpgradeDef { id = UpgradeId.HuntTime,    category = UpgradeCategory.Shop, name = "사냥 시간 증가",    desc = "사냥 제한시간이 늘어납니다",                maxLevel = 10, baseCost = 300,   costMul = 5 },
        new UpgradeDef { id = UpgradeId.NextStage,   category = UpgradeCategory.Shop, name = "다음 사냥터 해금",  desc = "더 비싼 새가 사는 사냥터를 엽니다",          maxLevel = 3,  baseCost = 0,     costMul = 1 },
        new UpgradeDef { id = UpgradeId.RareChance,  category = UpgradeCategory.Shop, name = "희귀새 등장 확률",  desc = "황금빛 희귀새가 더 자주 나타납니다",          maxLevel = 15, baseCost = 600,   costMul = 3.5 },
        new UpgradeDef { id = UpgradeId.RarePrice,   category = UpgradeCategory.Shop, name = "희귀새 판매가 증가", desc = "희귀새 전용 판매 배율이 올라갑니다",          maxLevel = 20, baseCost = 900,   costMul = 2.5 },
        new UpgradeDef { id = UpgradeId.FeverChance, category = UpgradeCategory.Shop, name = "피버 타임 확률",    desc = "새 떼 대량 출현 확률과 지속시간이 증가합니다", maxLevel = 15, baseCost = 1200,  costMul = 3.2 },
        new UpgradeDef { id = UpgradeId.Pierce,      category = UpgradeCategory.Bow,  name = "관통 화살",        desc = "화살이 새를 맞혀도 멈추지 않고 뒤의 새까지 관통합니다", maxLevel = 3,  baseCost = 4800,  costMul = 20 },
        new UpgradeDef { id = UpgradeId.Crit,        category = UpgradeCategory.Bow,  name = "치명타 확률",      desc = "치명타가 터질 확률이 올라갑니다 (판매가에 치명타 배율 적용)",       maxLevel = 15, baseCost = 1800,  costMul = 3.3 },
        new UpgradeDef { id = UpgradeId.Explosive,   category = UpgradeCategory.Bow,  name = "폭발 화살",        desc = "명중 시 주변 범위의 새도 함께 처치합니다",        maxLevel = 8,  baseCost = 12000, costMul = 7 },
        new UpgradeDef { id = UpgradeId.Combo,       category = UpgradeCategory.Shop, name = "연속 처치 보너스",  desc = "빗맞히지 않고 연속 처치하면 판매가 보너스",      maxLevel = 10, baseCost = 2400,  costMul = 6 },
        new UpgradeDef { id = UpgradeId.SpawnRate,   category = UpgradeCategory.Shop, name = "새 출현량",        desc = "새가 더 자주, 가끔은 무리 지어 나타납니다",          maxLevel = 10, baseCost = 480,   costMul = 6 },
        new UpgradeDef { id = UpgradeId.CritDamage,  category = UpgradeCategory.Bow,  name = "치명타 배율",       desc = "치명타가 터졌을 때 판매가 배율이 올라갑니다",   maxLevel = 10, baseCost = 4000,  costMul = 3.6 },
        // 액티브 스킬: 속사 (SPACE/Q 또는 화면 버튼으로 발동 → 지속시간 동안 꾹 누르면 연사)
        new UpgradeDef { id = UpgradeId.RapidFire,     category = UpgradeCategory.Bow, name = "속사 스킬",      desc = "스킬 발동 중엔 꾹 누르고 있으면 화살을 연사합니다 (SPACE/Q)", maxLevel = 1, baseCost = 25000, costMul = 1 },
        new UpgradeDef { id = UpgradeId.RapidDuration, category = UpgradeCategory.Bow, name = "속사 지속시간",  desc = "속사 스킬이 더 오래 유지됩니다",            maxLevel = 8, baseCost = 20000, costMul = 3.5 },
        new UpgradeDef { id = UpgradeId.RapidCooldown, category = UpgradeCategory.Bow, name = "속사 쿨타임",    desc = "속사 스킬을 더 자주 쓸 수 있습니다",         maxLevel = 8, baseCost = 20000, costMul = 3.5 },
        new UpgradeDef { id = UpgradeId.RapidRate,     category = UpgradeCategory.Bow, name = "속사 연사력",    desc = "속사 중 1초에 쏘는 화살 수가 늘어납니다",     maxLevel = 8, baseCost = 30000, costMul = 3.8 },
        new UpgradeDef { id = UpgradeId.RapidExtend,   category = UpgradeCategory.Bow, name = "속사 연장",      desc = "속사 중 새를 잡을 때마다 확률적으로 지속시간이 0.3초 늘어납니다", maxLevel = 10, baseCost = 40000, costMul = 3.8 },
    };

    public static double Gold;
    public static int[] Levels = new int[Defs.Length];
    public static int SelectedStage;
    public static bool MansionOwned;
    public static int TotalCaught;
    public static int HuntCount;
    public static double TotalEarned;
    public static List<CatchRecord> PendingCatch = new List<CatchRecord>();
    /// <summary>사냥을 마치고 상점으로 왔음 (한 마리도 못 잡아도 결과 창을 띄우기 위한 플래그, 저장 안 함)</summary>
    public static bool ShowResult;

    static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        loaded = false;
        ShowResult = false;
        Levels = new int[Defs.Length];
        PendingCatch = new List<CatchRecord>();
    }

    // ---------- 업그레이드 ----------
    public static UpgradeDef Def(UpgradeId id) => Defs[(int)id];
    public static int Level(UpgradeId id) => Levels[(int)id];
    public static bool IsMax(UpgradeId id) => Level(id) >= Def(id).maxLevel;
    public static int UnlockedStages => 1 + Level(UpgradeId.NextStage);

    // 선행 조건: (필요 강화, 필요 레벨)
    public static readonly Dictionary<UpgradeId, KeyValuePair<UpgradeId, int>> Requires = new Dictionary<UpgradeId, KeyValuePair<UpgradeId, int>>
    {
        { UpgradeId.Homing,      new KeyValuePair<UpgradeId, int>(UpgradeId.ArrowSpeed, 3) },
        { UpgradeId.MultiShot,   new KeyValuePair<UpgradeId, int>(UpgradeId.FireRate, 5) },
        { UpgradeId.AutoSell,    new KeyValuePair<UpgradeId, int>(UpgradeId.BirdValue, 3) },
        { UpgradeId.FeverChance, new KeyValuePair<UpgradeId, int>(UpgradeId.HuntTime, 3) },
        { UpgradeId.RarePrice,   new KeyValuePair<UpgradeId, int>(UpgradeId.RareChance, 3) },
        { UpgradeId.Crit,        new KeyValuePair<UpgradeId, int>(UpgradeId.ArrowSpeed, 5) },
        { UpgradeId.Pierce,      new KeyValuePair<UpgradeId, int>(UpgradeId.ArrowSpeed, 10) },
        { UpgradeId.Explosive,   new KeyValuePair<UpgradeId, int>(UpgradeId.MultiShot, 2) },
        { UpgradeId.Combo,       new KeyValuePair<UpgradeId, int>(UpgradeId.BirdValue, 5) },
        { UpgradeId.CritDamage,  new KeyValuePair<UpgradeId, int>(UpgradeId.Crit, 3) },
        { UpgradeId.RapidFire,     new KeyValuePair<UpgradeId, int>(UpgradeId.FireRate, 8) },
        { UpgradeId.RapidDuration, new KeyValuePair<UpgradeId, int>(UpgradeId.RapidFire, 1) },
        { UpgradeId.RapidCooldown, new KeyValuePair<UpgradeId, int>(UpgradeId.RapidFire, 1) },
        { UpgradeId.RapidRate,     new KeyValuePair<UpgradeId, int>(UpgradeId.RapidFire, 1) },
        { UpgradeId.RapidExtend,   new KeyValuePair<UpgradeId, int>(UpgradeId.RapidDuration, 2) },
    };

    public static bool IsUnlocked(UpgradeId id)
    {
        return !Requires.TryGetValue(id, out var r) || Level(r.Key) >= r.Value;
    }

    public static string RequireText(UpgradeId id)
    {
        return Requires.TryGetValue(id, out var r) ? $"{Def(r.Key).name} Lv.{r.Value} 필요" : "";
    }

    public static double Cost(UpgradeId id)
    {
        int l = Level(id);
        if (id == UpgradeId.NextStage) return l + 1 < StageUnlockCost.Length ? StageUnlockCost[l + 1] : 0;
        var d = Def(id);
        return Math.Max(1, Math.Floor(d.baseCost * UpgradeCostScale * Math.Pow(d.costMul, l)));
    }

    public static bool TryBuy(UpgradeId id)
    {
        if (IsMax(id) || !IsUnlocked(id)) return false;
        double c = Cost(id);
        if (Gold < c) return false;
        Gold -= c;
        Levels[(int)id]++;
        if (id == UpgradeId.NextStage) SelectedStage = UnlockedStages - 1;
        Save();
        return true;
    }

    // ---------- 레벨별 능력치 ----------
    public static float ArrowSpeedAt(int l) => 28f + 4f * l;
    public static float FireCooldownAt(int l) => Mathf.Max(0.08f, 0.7f * Mathf.Pow(0.87f, l));
    public static float HomingTurnAt(int l) => 60f * l;   // 초당 꺾는 각도 (Lv10 = 600도/초)
    public static float HomingRangeAt(int l) => l <= 0 ? 0f : 10f + 2f * l;
    public static float DrawTimeAt(int l) => 0.35f * Mathf.Pow(0.97f, l);   // 시위를 끝까지 당기는 시간
    public static int ArrowCountAt(int l) => 1 + l;
    public static float ValueMultAt(int l) => 1f + 0.25f * l;
    public static float HuntTimeAt(int l) => 30f + 5f * l; // 초반 30초, 강화 1레벨당 +5초 (최대 80초)
    public static float RareChanceAt(int l) => 0.05f + 0.02f * l;
    public static float RareMultAt(int l) => 5f + 1.5f * l;
    public static float FeverChanceAt(int l) => Mathf.Min(0.9f, 0.12f + 0.04f * l);
    public static float FeverDurationAt(int l) => 6f + 0.6f * l;
    public static int PierceAt(int l) => l;
    public static float CritChanceAt(int l) => 0.04f * l;
    public static float RapidDurationAt(int l) => 3f + 0.4f * l;     // 속사 지속시간 (Lv8 = 6.2초)
    public static float RapidCooldownAt(int l) => 25f - 1.5f * l;    // 속사 쿨타임 (Lv8 = 13초)
    public static float RapidRateAt(int l) => 4f + 0.5f * l;         // 속사 중 초당 발사 수 (Lv8 = 8발)
    // 속사 중 처치 시 +1초 확률 (Lv10 = 5%). 제한이 없으므로 '초당 처치 수 x 확률'이 1을 넘지 않도록 낮게 유지
    public static float RapidExtendChanceAt(int l) => 0.005f * l;
    public const float RapidExtendSeconds = 0.3f;                    // 한 번 연장될 때 늘어나는 시간
    // 완벽 타이밍 사격: 끝까지 당긴 직후('딱' 소리) 짧은 구간에 놓으면 치명타 확률·탄속 보너스
    public const float PerfectWindow = 0.12f;     // PERFECT 구간 길이(초)
    public const float PerfectCritBonus = 0.3f;   // PERFECT 시 치명타 확률 +30%p
    public const float PerfectSpeedMul = 1.15f;   // PERFECT 시 탄속 x1.15
    // 오래 버티기의 대가: 꽉 당긴 채 SwayDelay초가 지나면 조준이 흔들리기 시작, SwayRamp초에 걸쳐 최대치
    public const float SwayDelay = 1.0f;
    public const float SwayRamp = 1.5f;
    public const float SwayMax = 0.035f;          // 최대 흔들림 (화면 높이 대비)
    public static float CritMultAt(int l) => 2f + 0.15f * l;   // 치명타 판매가 배율 (기본 x2, Lv10 = x3.5)
    public static float ExplosionRadiusAt(int l) => l <= 0 ? 0f : 0.8f + 0.25f * l;
    public static float ComboStepAt(int l) => 0.01f * l;
    public static float SpawnMultAt(int l) => 1f + 0.3f * l;      // 출현 속도 (Lv10 = x4)
    public static float FlockChanceAt(int l) => 0.03f * l;          // 무리 출현 확률 (Lv10 = 30%)

    public static float ArrowSpeed => ArrowSpeedAt(Level(UpgradeId.ArrowSpeed));
    public static float FireCooldown => FireCooldownAt(Level(UpgradeId.FireRate));
    public static float DrawTime => DrawTimeAt(Level(UpgradeId.FireRate));
    public static int ArrowCount => ArrowCountAt(Level(UpgradeId.MultiShot));
    public static float ValueMult => ValueMultAt(Level(UpgradeId.BirdValue));
    public static float HuntTime => HuntTimeAt(Level(UpgradeId.HuntTime));
    public static float RareChance => RareChanceAt(Level(UpgradeId.RareChance));
    public static float RareMult => RareMultAt(Level(UpgradeId.RarePrice));
    public static float FeverChance => FeverChanceAt(Level(UpgradeId.FeverChance));
    public static float FeverDuration => FeverDurationAt(Level(UpgradeId.FeverChance));
    public static int PierceCount => PierceAt(Level(UpgradeId.Pierce));
    public static float CritChance => CritChanceAt(Level(UpgradeId.Crit));
    public static float CritMult => CritMultAt(Level(UpgradeId.CritDamage));
    public static bool HasRapid => Level(UpgradeId.RapidFire) > 0;
    public static float RapidDuration => RapidDurationAt(Level(UpgradeId.RapidDuration));
    public static float RapidCooldown => RapidCooldownAt(Level(UpgradeId.RapidCooldown));
    public static float RapidRate => RapidRateAt(Level(UpgradeId.RapidRate));
    public static float RapidExtendChance => RapidExtendChanceAt(Level(UpgradeId.RapidExtend));
    public static float ExplosionRadius => ExplosionRadiusAt(Level(UpgradeId.Explosive));
    public static float ComboStep => ComboStepAt(Level(UpgradeId.Combo));
    public static float SpawnMult => SpawnMultAt(Level(UpgradeId.SpawnRate));
    public static float FlockChance => FlockChanceAt(Level(UpgradeId.SpawnRate));

    public static string StatText(UpgradeId id, int l)
    {
        switch (id)
        {
            case UpgradeId.ArrowSpeed: return $"탄속 {ArrowSpeedAt(l):0}";
            case UpgradeId.FireRate: return $"당기기 {DrawTimeAt(l):0.00}초   쿨타임 {FireCooldownAt(l):0.00}초";
            case UpgradeId.Homing: return l == 0 ? "유도 없음" : $"휨 {HomingTurnAt(l):0}°/초   범위 {HomingRangeAt(l):0}m";
            case UpgradeId.MultiShot: return $"{ArrowCountAt(l)}발 동시 발사";
            case UpgradeId.BirdValue: return $"판매가 x{ValueMultAt(l):0.00}";
            case UpgradeId.AutoSell: return l == 0 ? "수동 정산" : "자동 정산";
            case UpgradeId.HuntTime: return $"{HuntTimeAt(l):0}초";
            case UpgradeId.NextStage: return $"Stage {Mathf.Min(l + 1, 4)}까지";
            case UpgradeId.RareChance: return $"{RareChanceAt(l) * 100f:0}%";
            case UpgradeId.RarePrice: return $"희귀새 x{RareMultAt(l):0.0}";
            case UpgradeId.FeverChance: return $"{FeverChanceAt(l) * 100f:0}% / {FeverDurationAt(l):0.0}초";
            case UpgradeId.Pierce: return l == 0 ? "관통 없음" : $"{l}마리 추가 관통";
            case UpgradeId.Crit: return $"확률 {CritChanceAt(l) * 100f:0}%";
            case UpgradeId.CritDamage: return $"치명타 시 x{CritMultAt(l):0.00}";
            case UpgradeId.RapidFire: return l == 0 ? "스킬 없음" : "속사 사용 가능";
            case UpgradeId.RapidDuration: return $"지속 {RapidDurationAt(l):0.0}초";
            case UpgradeId.RapidCooldown: return $"쿨타임 {RapidCooldownAt(l):0.0}초";
            case UpgradeId.RapidRate: return $"초당 {RapidRateAt(l):0.#}발";
            case UpgradeId.RapidExtend: return l == 0 ? "연장 없음" : $"처치 시 {RapidExtendChanceAt(l) * 100f:0.#}% 확률 +{RapidExtendSeconds:0.0}초";
            case UpgradeId.Explosive: return l == 0 ? "폭발 없음" : $"반경 {ExplosionRadiusAt(l):0.0}m";
            case UpgradeId.Combo: return l == 0 ? "보너스 없음" : $"콤보당 +{l}% (최대 20콤보)";
            case UpgradeId.SpawnRate: return l == 0 ? "기본 출현량" : $"출현 x{SpawnMultAt(l):0.0}   무리 {FlockChanceAt(l) * 100f:0}%";
        }
        return "";
    }

    public static double SellValue(CatchRecord r)
    {
        double v = r.baseValue * ValueMult;
        if (r.kind == BirdKind.Rare) v *= RareMult;
        if (r.bonus > 0) v *= r.bonus; // 치명타/콤보 보너스
        return Math.Floor(v);
    }

    public static void AddGold(double v)
    {
        Gold += v;
        TotalEarned += v;
    }

    public static string FormatGold(double v)
    {
        v = Math.Floor(Math.Max(0, v));
        if (v < 10000) return v.ToString("N0", CultureInfo.InvariantCulture);
        long n = (long)v;
        long jo = n / 1000000000000;
        if (jo > 0)
        {
            long e = (n % 1000000000000) / 100000000;
            return e > 0 ? $"{jo:N0}조 {e:N0}억" : $"{jo:N0}조";
        }
        long eok = n / 100000000;
        long man = (n % 100000000) / 10000;
        long rest = n % 10000;
        if (eok > 0) return man > 0 ? $"{eok:N0}억 {man:N0}만" : $"{eok:N0}억";
        return rest > 0 ? $"{man:N0}만 {rest:N0}" : $"{man:N0}만";
    }

    // ---------- 저장 ----------
    /// <summary>이어할 수 있는 진행이 있는지 (골드/사냥/강화/정산 대기 중 하나라도 있으면 true)</summary>
    public static bool HasSave()
    {
        EnsureLoaded();
        if (Gold > 0 || HuntCount > 0 || PendingCatch.Count > 0 || MansionOwned) return true;
        foreach (var l in Levels) if (l > 0) return true;
        return false;
    }

    public static void EnsureLoaded()
    {
        if (loaded) return;
        loaded = true;
        Load();
    }

    static void Load()
    {
        Gold = ParseD(PlayerPrefs.GetString(K + "gold", "0"));
        TotalEarned = ParseD(PlayerPrefs.GetString(K + "earned", "0"));
        Levels = new int[Defs.Length];
        string ls = PlayerPrefs.GetString(K + "levels", "");
        if (ls.Length > 0)
        {
            var parts = ls.Split(',');
            for (int i = 0; i < parts.Length && i < Levels.Length; i++)
            {
                int.TryParse(parts[i], out Levels[i]);
                Levels[i] = Mathf.Clamp(Levels[i], 0, Defs[i].maxLevel);
            }
        }
        SelectedStage = PlayerPrefs.GetInt(K + "stage", 0);
        MansionOwned = PlayerPrefs.GetInt(K + "mansion", 0) == 1;
        TotalCaught = PlayerPrefs.GetInt(K + "caught", 0);
        HuntCount = PlayerPrefs.GetInt(K + "hunts", 0);
        PendingCatch = new List<CatchRecord>();
        string pj = PlayerPrefs.GetString(K + "pending", "");
        if (pj.Length > 0)
        {
            var w = JsonUtility.FromJson<PendingWrap>(pj);
            if (w != null && w.items != null) PendingCatch.AddRange(w.items);
        }
        SelectedStage = Mathf.Clamp(SelectedStage, 0, UnlockedStages - 1);
    }

    static double ParseD(string s)
    {
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0;
    }

    public static void Save()
    {
        PlayerPrefs.SetString(K + "gold", Gold.ToString("R", CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(K + "earned", TotalEarned.ToString("R", CultureInfo.InvariantCulture));
        PlayerPrefs.SetString(K + "levels", string.Join(",", Levels));
        PlayerPrefs.SetInt(K + "stage", SelectedStage);
        PlayerPrefs.SetInt(K + "mansion", MansionOwned ? 1 : 0);
        PlayerPrefs.SetInt(K + "caught", TotalCaught);
        PlayerPrefs.SetInt(K + "hunts", HuntCount);
        PlayerPrefs.SetString(K + "pending", JsonUtility.ToJson(new PendingWrap { items = PendingCatch.ToArray() }));
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        foreach (var key in new[] { "gold", "earned", "levels", "stage", "mansion", "caught", "hunts", "pending" })
            PlayerPrefs.DeleteKey(K + key);
        PlayerPrefs.Save();
        loaded = false;
        EnsureLoaded();
    }
}
