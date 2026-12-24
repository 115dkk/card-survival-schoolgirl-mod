using System;
using System.Collections;
using System.IO;
using System.Linq;
using BepInEx;
using HarmonyLib;
using UnityEngine;

/// <summary>
/// 게임 복사본에서만 쓰는 시험 플러그인. 메뉴에서 여고생을 골라 새 게임을 시작하고,
/// 도입부를 넘기고, 콜라를 마시고, 저장했다가 다시 불러오면서 화면과 상태를 남긴다.
/// tools/smoke_test.py가 복사본을 만들어 실행한다. 게임 설치 폴더에는 넣지 않는다.
/// </summary>
[BepInPlugin("115dkk.Schoolgirl.SmokeTest", "Schoolgirl Smoke Test", "1.0.0")]
[BepInDependency("115dkk.Schoolgirl")]
public class SmokeTest : BaseUnityPlugin
{
    private static string shots;
    private int shot;

    private void Awake()
    {
        if (!Application.productName.EndsWith("Test"))
        {
            Logger.LogError("Not a test copy of the game. Doing nothing.");
            return;
        }
        shots = Path.Combine(Paths.GameRootPath, "shots");
        Directory.CreateDirectory(shots);
        Harmony.CreateAndPatchAll(typeof(SmokeTest));
        var runner = new GameObject("SmokeTest") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(runner);
        runner.AddComponent<Runner>().StartCoroutine(Guard(Run()));
    }

    private class Runner : MonoBehaviour { }

    // 스팀에 연결하지 않는다. 업적과 클라우드 세이브에 영향을 주지 않으려는 것이다.
    [HarmonyPrefix, HarmonyPatch(typeof(SteamManager), "Awake")]
    private static bool NoSteam(SteamManager __instance)
    {
        AccessTools.Field(typeof(SteamManager), "s_instance").SetValue(null, __instance);
        DontDestroyOnLoad(__instance.gameObject);
        return false;
    }

    private IEnumerator Guard(IEnumerator body)
    {
        var stack = new System.Collections.Generic.Stack<IEnumerator>();
        stack.Push(body);
        var start = Time.realtimeSinceStartup;
        while (stack.Count > 0)
        {
            object current = null;
            try
            {
                if (Time.realtimeSinceStartup - start > 240) throw new TimeoutException("smoke test took too long");
                if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                current = stack.Peek().Current;
            }
            catch (Exception e)
            {
                Logger.LogError("SMOKE FAIL " + e);
                break;
            }
            if (current is IEnumerator inner) { stack.Push(inner); continue; }
            yield return current;
        }
        if (stack.Count == 0) Logger.LogInfo("SMOKE DONE");
        yield return Shot("end");
        Application.Quit();
    }

    private IEnumerator Shot(string name)
    {
        yield return new WaitForSecondsRealtime(1f);
        ScreenCapture.CaptureScreenshot(Path.Combine(shots, $"{++shot:00}_{name}.png"));
        yield return new WaitForSecondsRealtime(.5f);
    }

    private static object Call(object target, string method, params object[] args) =>
        AccessTools.Method(target.GetType(), method, args.Select(a => a.GetType()).ToArray()).Invoke(target, args);

    private static T Get<T>(object target, string field) => (T)AccessTools.Field(target.GetType(), field).GetValue(target);

    private static GameManager GM => MBSingleton<GameManager>.Instance;

    private IEnumerator Run()
    {
        MainMenu menu = null;
        while (!(menu = FindObjectOfType<MainMenu>()) || AsyncLoading.Loading) yield return null;
        AudioListener.volume = 0;
        yield return new WaitForSecondsRealtime(1f);
        Get<GameObject>(MBSingleton<AsyncLoading>.Instance, "InitLoadingVisuals").SetActive(false);

        menu.ClickOnSlot(0);
        yield return null;
        var mode = Resources.FindObjectsOfTypeAll<Gamemode>().First(m => m.name == "CharacterList");
        var girl = mode.PlayableCharacters.Last();
        Check(girl.name == "Schoolgirl", "character is listed");
        Check(girl.CharacterScore == 1750, "score 1750, got " + girl.CharacterScore);
        Call(menu, "SelectCharacter", mode.PlayableCharacters.Length - 1);
        Call(menu, "ScrollToCharacter", mode.PlayableCharacters.Length - 1);
        yield return Shot("character");

        // 특성 구매. 사용자 지정 캐릭터 화면은 목록만 확인하고 해를 넣어 산다.
        var perk = girl.CharacterPerks.Last();
        var all = Get<System.Collections.Generic.List<CharacterPerk>>(menu, "AllCharacterPerks");
        Check(all.Contains(perk), "perk is in the shop");
        GameLoad.Instance.SaveData.Suns = 100;
        Call(menu, "BuyPerk", all.IndexOf(perk));
        Check(GameLoad.Instance.SaveData.UnlockedPerks.Any(p => p.StartsWith(perk.UniqueID)), "perk can be bought");
        Logger.LogInfo("SMOKE suns left " + GameLoad.Instance.SaveData.Suns);

        menu.HideEasyPackagePopup();
        menu.OnSafeModeValueChanged(false);
        menu.StartGame();
        yield return WaitForGame();

        for (var i = 1; i <= 4; i++)
        {
            while (!GM.CurrentEventCard || GM.CurrentEventCard.CardModel.name != "Event_SchoolgirlIntro" + i) yield return null;
            yield return Shot("intro" + i);
            var popup = FindObjectsOfType<InspectionPopup>().First(p => p.CurrentCard == GM.CurrentEventCard);
            popup.OnButtonClicked(0, false);
        }
        yield return new WaitForSecondsRealtime(3f);
        Dump("start");
        Check(Has("MacaqueDenEntrance"), "den is on the board");
        Check(Has("ParachuteDeployed"), "parachute is on the board");
        Check(GM.CurrentEnvironment.name == "Env_JungleHighlands", "starts in the highlands");
        yield return Shot("board");

        var bag = GM.AllCards.First(c => c.CardModel && c.CardModel.name == "SchoolBackpack");
        MBSingleton<GraphicsManager>.Instance.InspectCard(bag, false);
        yield return Shot("backpack");
        foreach (var p in FindObjectsOfType<InspectionPopup>()) p.Hide(false);

        MBSingleton<GraphicsManager>.Instance.CharacterWindow.gameObject.SetActive(true);
        yield return Shot("character_window");
        MBSingleton<GraphicsManager>.Instance.CharacterWindow.gameObject.SetActive(false);

        var bottle = GM.AllCards.First(c => c.CardModel && c.CardModel.name == "ColaBottle");
        Check(bottle.ContainedLiquid && bottle.ContainedLiquid.CardModel.name == "LQ_Cola", "bottle holds cola");
        var drink = bottle.ContainedLiquidModel.DismantleActions[0];
        yield return GameManager.PerformActionAsEnumerator(drink, bottle.ContainedLiquid, false);
        yield return new WaitForSecondsRealtime(2f);
        Dump("after cola");
        Check(!bottle.ContainedLiquid, "bottle is empty after drinking");

        Check(GameLoad.Instance.SaveGame(0, false), "saves");
        yield return new WaitForSecondsRealtime(1f);
        GameLoad.Instance.LoadGame(0);
        yield return new WaitForSecondsRealtime(1f);
        yield return WaitForGame();
        yield return new WaitForSecondsRealtime(2f);
        Dump("loaded");
        Check(GameManager.CurrentPlayerCharacter == girl, "character survives a reload");
        Check(Has("SchoolUniformTop") && Has("ColaBottle") && Has("Tumbler") && Has("MacaqueDenEntrance"), "cards survive a reload");
        yield return Shot("loaded");
    }

    private static IEnumerator WaitForGame()
    {
        while (AsyncLoading.Loading || !GM || !GM.CurrentEnvironment || GameManager.PerformingAction && !GM.CurrentEventCard) yield return null;
        yield return new WaitForSecondsRealtime(1f);
    }

    private static bool Has(string name) => GM.AllCards.Any(c => c && c.CardModel && c.CardModel.name == name);

    private void Dump(string when)
    {
        Logger.LogInfo($"SMOKE [{when}] cards: " + string.Join(", ", GM.AllCards.Where(c => c && c.CardModel)
            .Select(c => $"{c.CardModel.name}@{(c.CurrentContainer ? c.CurrentContainer.CardModel.name : c.CurrentSlotInfo?.SlotType.ToString())}")));
        Logger.LogInfo($"SMOKE [{when}] stats: " + string.Join(", ", GM.AllStats
            .Where(s => new[] { "Morale", "Hydration", "Satiation", "Caffeine", "Stomach", "TemperaturePerceived", "BugProtection", "SunProtection", "MacaqueFear" }.Contains(s.StatModel.name))
            .Select(s => $"{s.StatModel.name}={s.CurrentValue(false):0.##}")));
    }

    private void Check(bool ok, string what) => Logger.Log(ok ? BepInEx.Logging.LogLevel.Info : BepInEx.Logging.LogLevel.Error, $"SMOKE {(ok ? "ok" : "NG")}: {what}");
}
