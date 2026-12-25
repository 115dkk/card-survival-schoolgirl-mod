using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Schoolgirl;

/// <summary>
/// '낙하산 분해하기' 과제. 낙하산은 두 번 자르면 없어지므로, 없어질 때 숨은 수치에 남긴다.
/// 행동 횟수로 세지 않는 것은 한 번 자른 뒤에 이 판으로 올린 게임에서도 끝낼 수 있게 하려는 것이다.
/// </summary>
internal static class Parachute
{
    private const string Deployed = "3e57adbd2e5daf54b91f2ce6b5ca7dfb";

    public static GameStat Gone;

    public static CardData Model => GameData.Card(Deployed);

    public static void CountWhenGone()
    {
        var action = Model.Progress.OnZero;
        action.StatModifications = (action.StatModifications ?? new StatModifier[0])
            .Append(new StatModifier { Stat = Gone, ValueModifier = Vector2.one }).ToArray();
    }

    // 0.2.6까지의 저장 파일에는 이 수치가 없다. 그때 이미 낙하산을 다 잘랐으면 과제를 끝낼 수 없게 되므로 끝낸 것으로 친다.
    // 낙하산은 버릴 수 없어서, 저장 파일 어디에도 없으면 다 자른 것이다. 다른 지역에 있는 카드도 저장 파일에 함께 들어 있다.
    [HarmonyPostfix, HarmonyPatch(typeof(GameManager), "InitializeStatsAndActions")]
    private static void OnLoad(GameManager __instance)
    {
        var save = __instance.CurrentSaveData;
        if (!Gone || save == null || !save.HasCardsData || save.StatsDict.ContainsKey(Gone.UniqueID)) return;
        if (!__instance.StatsDict.TryGetValue(Gone, out var stat) || JsonUtility.ToJson(save).Contains(Deployed)) return;
        stat.CurrentBaseValue = 1f;
    }
}
