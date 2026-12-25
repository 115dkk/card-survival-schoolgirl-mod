using System.Collections.Generic;
using HarmonyLib;

namespace Schoolgirl;

/// <summary>
/// '쌀밥 문화권' 특성. 벼를 찾을 때 근시 보정을 빼고 계산한다.
/// 원작은 근시가 아닌 캐릭터에게도 근시 보정의 최솟값(-100)을 적용해서, 약초학이 낮으면 비밀의 계곡에서 벼가 거의 나오지 않는다.
/// </summary>
internal static class RiceCulture
{
    private const string RicePlant = "b32169d90c4f5164785b756f136a3cc9";
    private const string Myopia = "66ec011e3547cce40a0c8364f5dc666f";

    public static CharacterPerk Perk;

    // 원작 데이터를 고치면 다른 캐릭터에게도 적용되므로, 가중치를 계산할 때마다 특성이 있는지 본다.
    [HarmonyPostfix, HarmonyPatch(typeof(CardsDropCollection), nameof(CardsDropCollection.GetStatWeightMods))]
    private static void IgnoreMyopia(CardsDropCollection __instance, List<StatDropWeightModReport> _Reports)
    {
        var character = GameManager.CurrentPlayerCharacter;
        if (_Reports == null || !Perk || !character || character.CharacterPerks == null || !character.CharacterPerks.Contains(Perk)) return;
        if (__instance.ContainsCard(GameData.Card(RicePlant), false)) _Reports.RemoveAll(r => r.Stat && r.Stat.UniqueID == Myopia);
    }
}
