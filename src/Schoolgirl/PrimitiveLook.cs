using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Schoolgirl;

/// <summary>
/// '원시인 룩' 과제의 시간을 재고 체크리스트를 만든다. 정해진 차림으로 보낸 틱을 숨은 수치에 쌓고, 차림이 어긋난 틱에는 0으로 되돌린다.
/// 수치는 원작 수치와 함께 저장되므로 불러온 뒤에도 이어진다.
/// 윗옷(직접 만든 셔츠)은 반드시 입어야 하고, 티셔츠는 인정하지 않는다.
/// <see cref="Tolerated"/>에 있는 것은 걸쳐도 되지만 체크리스트에는 알리지 않는다.
/// </summary>
internal static class PrimitiveLook
{
    public const float Ticks = 96f;     // 24시간

    private const string Shirt = "ShirtCloth";
    private static readonly string[] Required = { Shirt, "LeafSKirt", "CoconutSandals" };
    private static readonly string[] Necklaces = { "FlowerNecklace", "SeashellNecklace", "PearlNecklace" };
    private static readonly string[] Headwear = { "HatWoven", "ChinaRoseFlowers" };

    // 원시인이 지닐 법한 것. 여기에 없으면 모두 어긋난 차림이다.
    // 구리 창은 석기 시대 끝 무렵에도 쓰던 재료라 넣었고, 고철 창은 현대의 잔해로 만들므로 뺐다. 가방, 화살통, 합성궁, 섬유 옷, 손싸개와 발싸개도 일부러 뺀 것이다.
    private static readonly string[] Tolerated =
    {
        "Underwear",
        "SpearFlint", "SpearFlintInvincible", "SpearFlintOPOP", "SpearFlintUseless", "SpearObsidian", "SpearCopper", "HarpoonBone",
        "BowRustic", "Shield", "Waterskin", "GourdBottle", "Rope",
        "LeatherVest", "LeatherBracers", "LeatherGloves", "LeatherHelmet", "LeatherPants", "LeatherStealthyPants", "LeatherShoes", "LeatherJacketDisabled",
        "SeagullCharm", "SharkHeadpiece", "LizardDrum",
    };

    public static GameStat Time;
    public static Objective Goal;
    public static ContentPage Page;

    // 상처와 붕대도 장비 칸에 들어가지만 옷이 아니므로 세지 않는다.
    private static List<CardData> Worn() => MBSingleton<GraphicsManager>.Instance.GetEquippedCards(false)
        .Where(c => c && c.CardModel && c.CardModel.EquipmentTags.Any(t => t && !t.name.StartsWith("eTag_W")))
        .Select(c => c.CardModel).ToList();

    private static List<CardData> Extras(List<CardData> worn)
    {
        var extras = worn.Where(c => !Required.Contains(c.name) && !Headwear.Contains(c.name) && !Necklaces.Contains(c.name) && !Tolerated.Contains(c.name)).ToList();
        extras.AddRange(worn.Where(c => Necklaces.Contains(c.name)).Skip(1));       // 목걸이는 하나만
        return extras;
    }

    private static bool IsWorn()
    {
        var worn = Worn();
        return Extras(worn).Count == 0 && Required.All(n => worn.Any(c => c.name == n))
            && worn.Any(c => Headwear.Contains(c.name)) && worn.Any(c => Necklaces.Contains(c.name));
    }

    /// <summary>지금 입은 것을 기준으로 한 체크리스트. 과제를 끝낸 뒤에는 모두 채운 것으로 표시한다.</summary>
    private static string Checklist()
    {
        var done = Goal.Complete;
        var worn = Worn();
        var extras = Extras(worn);
        var lines = new List<string> { Line(done || worn.Any(c => Headwear.Contains(c.name)), GameData.Text("Primitive_Headwear")) };
        lines.AddRange(Required.Select(n => Line(done || worn.Any(c => c.name == n),
            n == Shirt ? GameData.Text("Primitive_Shirt") : GameData.CardNamed(n).CardName)));
        lines.Add(Line(done || worn.Any(c => Necklaces.Contains(c.name)), GameData.Text("Primitive_Necklace")));
        string nothingElse = GameData.Text("Primitive_NothingElse");
        if (!done && extras.Count > 0) nothingElse += $" ({GameData.Text("Primitive_DoesNotFit")}: {string.Join(", ", extras.Select(c => ((string)c.CardName).Trim()).Distinct())})";
        lines.Add(Line(done || extras.Count == 0, nothingElse));
        return string.Join("\n", lines);
    }

    internal static string Line(bool ok, string text) => ok ? $"<color=#2C6E34>● {text.Trim()}</color>" : $"○ {text.Trim()}";

    [HarmonyPrefix, HarmonyPatch(typeof(ContentDisplayer), nameof(ContentDisplayer.OpenPage))]
    private static void OnOpenPage(ContentPage _Page)
    {
        if (_Page && _Page == Page) _Page.Sections[0].Entries[0].Content = new LocalizedString { DefaultText = GameData.Text("ObjS6_Primitive_Content") + "\n\n" + Checklist() };
    }

    // 시간이 한 틱 흐를 때마다 불린다. 다른 지역의 밀린 시간을 한꺼번에 계산할 때도 불리므로 그때는 건너뛴다.
    [HarmonyPrefix, HarmonyPatch(typeof(GameManager), "ApplyRates")]
    private static void OnTick(GameManager __instance, int _CatchupTick)
    {
        if (!Time || _CatchupTick > 0 || __instance.IsCatchingUp || !__instance.StatsDict.TryGetValue(Time, out var stat)) return;
        stat.CurrentBaseValue = IsWorn() ? Mathf.Min(stat.CurrentBaseValue + 1f, Ticks) : 0f;
    }
}
