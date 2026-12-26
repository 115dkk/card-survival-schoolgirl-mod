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
        var start = UnityEngine.Time.realtimeSinceStartup;
        while (stack.Count > 0)
        {
            object current = null;
            try
            {
                if (UnityEngine.Time.realtimeSinceStartup - start > 800) throw new TimeoutException("smoke test took too long");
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
        yield return new WaitForSecondsRealtime(5f);      // BepInEx는 로그를 2초마다 저장한다. 바로 끄면 마지막 줄이 빠져 실패로 판정된다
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
        Check(girl.CharacterScore == 1500, "score 1500, got " + girl.CharacterScore);
        Call(menu, "SelectCharacter", mode.PlayableCharacters.Length - 1);
        Call(menu, "ScrollToCharacter", mode.PlayableCharacters.Length - 1);
        yield return Shot("character");

        // 특성 구매. 사용자 지정 캐릭터 화면은 목록만 확인하고 해를 넣어 산다.
        var perk = girl.CharacterPerks.First(p => p.name == "Pk_2_Schoolgirl");
        var rice = girl.CharacterPerks.First(p => p.name == "Pk_5_RiceCulture");
        var all = Get<System.Collections.Generic.List<CharacterPerk>>(menu, "AllCharacterPerks");
        GameLoad.Instance.SaveData.Suns = 100;
        foreach (var p in new[] { perk, rice })
        {
            Check(all.Contains(p), p.name + " is in the shop");
            Call(menu, "BuyPerk", all.IndexOf(p));
            Check(GameLoad.Instance.SaveData.UnlockedPerks.Any(u => u.StartsWith(p.UniqueID)), p.name + " can be bought");
        }
        Check((string)rice.PerkName == "쌀밥 문화권" || (string)rice.PerkName == "Rice Culture", "rice perk is named " + (string)rice.PerkName);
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
        var filth = GM.AllStats.First(s => s.StatModel.name == "Filth").CurrentBaseValue;
        Check(filth >= 0f && filth <= 5f, "starts clean, filth " + filth);
        var water = GM.AllStats.First(s => s.StatModel.name == "Hydration").CurrentBaseValue;
        Check(water >= 235f && water <= 240f, "starts well hydrated, " + water);
        var heat = perk.EquippedCards.Where(c => c.PassiveStatEffects != null).SelectMany(c => c.PassiveStatEffects)
            .Where(e => e.Stat && e.Stat.name == "TemperaturePerceived").Sum(e => e.ValueModifier.x);
        Check(heat == 3.25f, "starting clothes warm by 3.25, got " + heat);
        Check(Has("ParachuteDeployed"), "parachute is on the board");
        Check(GM.CurrentEnvironment.name == "Env_JungleHighlands", "starts in the highlands");
        yield return Shot("board");
        Rice(girl, rice);

        var bag = GM.AllCards.First(c => c.CardModel && c.CardModel.name == "SchoolBackpack");
        MBSingleton<GraphicsManager>.Instance.InspectCard(bag, false);
        yield return Shot("backpack");
        foreach (var p in FindObjectsOfType<InspectionPopup>()) p.Hide(false);

        MBSingleton<GraphicsManager>.Instance.CharacterWindow.gameObject.SetActive(true);
        yield return Shot("character_window");
        MBSingleton<GraphicsManager>.Instance.CharacterWindow.gameObject.SetActive(false);

        var bottle = GM.AllCards.First(c => c.CardModel && c.CardModel.name == "ColaBottle");
        Check(bottle.ContainedLiquid && bottle.ContainedLiquid.CardModel.name == "LQ_Cola", "bottle holds cola");
        Check(bottle.CurrentSlotInfo.SlotType == SlotsTypes.Item && !bottle.CurrentContainer, "cola is in the hand, " + bottle.CurrentSlotInfo.SlotType);
        var tumbler = Find("Tumbler");
        Check(tumbler.ContainedLiquid && tumbler.ContainedLiquid.CardModel.name == "LQ_Water" && tumbler.ContainedLiquid.CurrentLiquidQuantity == 450f, "tumbler is full of water");
        Check(tumbler.CurrentContainer == bag, "tumbler is in the backpack");
        Check(bag.InventoryWeight(true) <= bag.MaxWeightCapacity, $"backpack holds {bag.InventoryWeight(true)}/{bag.MaxWeightCapacity}");
        ShowsLiquid(bottle, "LQ_Cola", bottle.CardModel.LiquidImages[0].LiquidImage, "cola");
        var pictures = new[] { bottle.CardModel.CardImage, bottle.CardModel.DefaultLiquidImage, bottle.CardModel.LiquidImages[0].LiquidImage };
        Check(pictures.All(p => p) && pictures.Distinct().Count() == 3, "bottle has three pictures");
        var drink = bottle.ContainedLiquidModel.DismantleActions[0];
        yield return GameManager.PerformActionAsEnumerator(drink, bottle.ContainedLiquid, false);
        yield return new WaitForSecondsRealtime(2f);
        Dump("after cola");
        ShowsLiquid(bottle, null, bottle.CardModel.CardImage, "empty bottle");
        yield return FillBottle(bottle, tumbler);
        // 0.2.6에서 넘어온 저장 파일. 낙하산이 남아 있으면 과제도 남아 있어야 한다.
        yield return LoadOldSave();
        Check(Has("ParachuteDeployed") && Time("SchoolgirlParachuteGone") == 0, "old save with a parachute keeps the task open");
        ShowsLiquid(Find("ColaBottle"), "LQ_Water", Card("ColaBottle").DefaultLiquidImage, "water after a reload");
        yield return Journal();

        Check(GameLoad.Instance.SaveGame(0, false), "saves");
        yield return new WaitForSecondsRealtime(1f);
        GameLoad.Instance.LoadGame(0);
        yield return new WaitForSecondsRealtime(1f);
        yield return WaitForGame();
        yield return new WaitForSecondsRealtime(2f);
        Dump("loaded");
        Check(GameManager.CurrentPlayerCharacter == girl, "character survives a reload");
        Check(objectives.All(o => o.Complete), "journal survives a reload, missing: " + Missing());
        Rice(girl, rice);
        Check(Has("LeafSKirt") && Has("ShirtCloth") && GM.CurrentEnvironment.name == "Env_MacaqueDen", "cards survive a reload");
        yield return Shot("loaded");

        // 낙하산을 이미 다 자른 0.2.6 저장 파일에서는 과제를 끝낸 것으로 쳐야 한다.
        yield return LoadOldSave();
        yield return Wait(1);
        objectives = GM.AllObjectives.Where(o => o.name.StartsWith("ObjS")).ToArray();
        Expect("ObjS2_Parachute");
        Check(objectives.All(o => o.Complete), "journal survives an old save, missing: " + Missing());
    }

    /// <summary>비밀의 계곡에서 벼와 레몬그라스가 나올 가중치. 특성은 벼에서만, 이 특성이 있을 때만 근시 보정을 빼야 한다.</summary>
    private void Rice(PlayerCharacter girl, CharacterPerk perk)
    {
        var names = new[] { "Skill_Herbology", "Myopia", "Rice_ValleyPop", "LemonGrass_HighlandsPop" };
        var before = names.Select(n => GM.AllStats.First(s => s.StatModel.name == n).CurrentBaseValue).ToArray();
        int Weight(string drop) => GM.GetCollectionDropsReport(Card("SecretValley").DismantleActions[0], null, true).DropsInfo.First(d => d.CollectionName == drop).FinalWeight;
        void Expect(float herbology, float myopia, int rice, int lemon, string what)
        {
            SetStat("Skill_Herbology", herbology);
            SetStat("Myopia", myopia);
            var got = (Weight("Rice"), Weight("Lemon Grass"));
            Check(got == (rice, lemon), $"{what}: rice {got.Item1}/{rice}, lemongrass {got.Item2}/{lemon}");
        }
        SetStat("Rice_ValleyPop", 10000f);
        SetStat("LemonGrass_HighlandsPop", 20000f);
        Expect(0f, 0f, 100, 100, "with the perk");
        Expect(5.3f, 0f, 114, 114, "with the perk, herbology 5.3");
        Expect(5.3f, 3f, 114, 14, "with the perk, shortsighted");
        girl.CharacterPerks.Remove(perk);
        Expect(0f, 0f, 0, 100, "without the perk");
        Expect(5.3f, 0f, 14, 114, "without the perk, herbology 5.3");
        girl.CharacterPerks.Add(perk);
        for (var i = 0; i < names.Length; i++) SetStat(names[i], before[i]);
    }

    /// <summary>저장한 뒤 0.2.7에서 추가한 수치와 과제를 저장 데이터에서 지우고 불러온다.</summary>
    private IEnumerator LoadOldSave()
    {
        Check(GameLoad.Instance.SaveGame(0, false), "saves for the old save test");
        yield return new WaitForSecondsRealtime(1f);
        var save = GameLoad.Instance.Games[0].MainData;
        var stats = save.AllStats.RemoveAll(s => s.StatID.Contains("3be0f7a4d2c84d1e9f56a08b7c12e404"));
        var tasks = save.AllObjectives.RemoveAll(o => o.UniqueID.Contains("a15f0de2c7b94e63b08d4f7a9c216e14"));
        Check(stats == 1 && tasks == 1, $"removed the new data, {stats} and {tasks}");
        save.StatsDict.Clear();
        save.ObjectivesDict.Clear();
        GameLoad.Instance.LoadGame(0);
        yield return new WaitForSecondsRealtime(1f);
        yield return WaitForGame();
        yield return new WaitForSecondsRealtime(2f);
    }

    private Objective[] objectives;
    private bool allowRaids = true;
    private readonly System.Collections.Generic.List<string> events = new System.Collections.Generic.List<string>();

    private string Missing() => string.Join(", ", objectives.Where(o => !o.Complete).Select(o => o.name));

    private bool Done(string name) => objectives.First(o => o.name == name).Complete;

    private void Expect(string name, bool done = true) => Check(Done(name) == done, $"{name} {(done ? "is complete" : "is still open")}");

    private IEnumerator Journal()
    {
        objectives = GM.AllObjectives.Where(o => o.name.StartsWith("ObjS")).ToArray();
        Check(objectives.Length == 25, "25 journal objectives, got " + objectives.Length);
        Check(objectives.All(o => o.IsAlive()), "every objective is in the journal");
        Expect("ObjS1_DrinkCola");
        Check(objectives.Count(o => o.Complete) == 1, "nothing else is complete yet");
        yield return Pages("before");

        // 시작하고 12시간 동안은 원숭이가 습격하지 않고, 물통도 그대로 있어야 한다.
        yield return Wait(48);
        Logger.LogInfo("SMOKE events in the first 12 hours: " + (events.Count == 0 ? "none" : string.Join(", ", events)));
        Check(!events.Any(e => e.Contains("Macaque")), "no macaque raid in the first 12 hours");
        Check(Has("SchoolBackpack") && Has("ColaBottle") && Has("Tumbler") && Has("ParachuteDeployed"), "bag, bottles and parachute are still here");

        allowRaids = false;     // 여기부터는 과제만 확인한다. 습격은 무작위라 시험을 멈추게 한다

        // 낙하산은 두 번 잘라야 없어진다.
        yield return Give("KnifeMilitary");
        for (var cut = 1; cut <= 2; cut++)
        {
            Expect("ObjS2_Parachute", false);
            var parachute = Find("ParachuteDeployed");
            yield return GameManager.PerformCardOnCardAction(parachute.CardModel.CardInteractions[0], Find("KnifeMilitary"), parachute);
            yield return Wait(1);
        }
        Check(!Has("ParachuteDeployed"), "parachute is gone");
        Expect("ObjS2_Parachute");

        // 먹고 살기. 맨밥은 레시피로 만든 요리가 아니다.
        Expect("ObjS2_FindRice", false);
        yield return Give("RicePlant");
        yield return Wait(1);
        Expect("ObjS2_FindRice");
        foreach (var food in new[] { "RiceCooked", "EggFriedRice" })
        {
            Expect("ObjS2_EatDish", false);
            yield return Give(food);
            SetStat("Satiation", 40f);
            yield return GameManager.PerformActionAsEnumerator(Card(food).DismantleActions.First(a => a.ActionName.DefaultText == "Eat"), Find(food), false);
            yield return new WaitForSecondsRealtime(1f);
            Check(Time("Satiation") > 40f, "ate " + food);
            yield return Wait(1);
        }
        Expect("ObjS2_EatDish");
        Expect("ObjS2_RicePaddy", false);
        yield return Give("RicePaddyEmpty");
        yield return Wait(1);
        Expect("ObjS2_RicePaddy");

        // 살아남기와 하우징
        foreach (var card in new[] { "LeafBed", "SpearRustic", "MacaqueCarcass", "ShedEntrance", "WaterReservoir", "ClayBowl", "CookingPot", "StoveExtinguished", "Sack", "Basket", "BasketPlaced", "ChairPlaced" })
            yield return Give(card);
        yield return Wait(1);
        foreach (var o in new[] { "ObjS1_LeafBed", "ObjS1_Spear", "ObjS2_KillMacaque", "ObjS2_Hut", "ObjS2_ClayBowl", "ObjS2_CookingPot", "ObjS5_Stove" }) Expect(o);
        Expect("ObjS5_Chest", false);      // 포대와 바구니로는 안 된다
        yield return Give("ChestPlaced");
        yield return Wait(1);
        Expect("ObjS5_Chest");
        Expect("ObjS2_Cistern", false);      // 물이 증발하는 집수지로는 안 된다
        yield return Give("Cistern");
        yield return Wait(1);
        Expect("ObjS2_Cistern");
        Expect("ObjS5_Furniture", false);
        yield return Pages("chair_only", "journalSchoolgirl4_Housing");
        yield return Give("Table");
        yield return Wait(1);
        Expect("ObjS5_Furniture");
        yield return Give("Hammock");
        yield return Wait(1);
        Expect("ObjS5_Bed", false);      // 나뭇잎 침대와 해먹만으로는 안 된다
        yield return Give("BedRustic");
        yield return Wait(1);
        Expect("ObjS5_Bed");

        // 교복은 상의를 찢고 치마는 해지게 둔다.
        var top = Find("SchoolUniformTop");
        yield return GameManager.PerformActionAsEnumerator(top.CardModel.DismantleActions[0], top, false);
        yield return Wait(1);
        Expect("ObjS6_Uniform", false);
        yield return Pages("top_only", "journalSchoolgirl4_Deviation");
        // 실제 플레이처럼 내구도를 조금 남기고 시간을 보내 해지게 한다. '해졌다' 창은 Confirm이 닫는다.
        var skirt = Find("SchoolUniformSkirt");
        skirt.CurrentUsageDurability = 1f;
        GM.StartCoroutine(Confirm());
        yield return Wait(3);
        yield return new WaitForSecondsRealtime(2f);
        Check(!Has("SchoolUniformTop") && !Has("SchoolUniformSkirt"), "uniform is gone");
        Expect("ObjS6_Uniform");

        SetStat("Satiation", 125f);
        yield return Wait(1, false);
        Expect("ObjS6_Binge", false);
        // 수치를 직접 올리지 않고 실제로 먹어서 '매우 배부름'이 되게 한다.
        SetStat("Satiation", 84f);
        yield return Give("ChickenSandwich");
        yield return GameManager.PerformActionAsEnumerator(Card("ChickenSandwich").DismantleActions[0], Find("ChickenSandwich"), false);
        yield return new WaitForSecondsRealtime(1f);
        Check(Time("Satiation") >= 126f, "ate too much, " + Time("Satiation"));
        Expect("ObjS6_Binge");
        SetStat("Alcohol", 5f);
        yield return Wait(1);
        Expect("ObjS6_Alcohol");

        // 원시인 룩. 정해진 것만 입어야 하고, 어긋나면 처음부터 다시 센다.
        foreach (var name in new[] { "SchoolBackpack", "GymJacket", "GymPants", "T-Shirt", "Socks", "Sneakers" })
        {
            var card = Find(name);
            GM.StartCoroutine((IEnumerator)AccessTools.Method(typeof(GameManager), "RemoveCard").Invoke(GM, RemoveArgs(card)));
            yield return new WaitForSecondsRealtime(1.5f);
        }
        foreach (var name in new[] { "CoconutSandals", "LeafSKirt", "HatWoven", "SeashellNecklace" }) yield return Equip(name);
        yield return Wait(2);
        Check(Time("SchoolgirlPrimitiveTime") == 0, "does not count without a top");
        yield return Equip("T-Shirt");
        yield return Wait(1);
        Check(Time("SchoolgirlPrimitiveTime") == 0, "a T-shirt does not count");
        yield return Pages("tshirt", "journalSchoolgirl5_Primitive");
        GM.StartCoroutine((IEnumerator)AccessTools.Method(typeof(GameManager), "RemoveCard").Invoke(GM, RemoveArgs(Find("T-Shirt"))));
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Equip("ShirtCloth");
        yield return Wait(10);
        Check(Time("SchoolgirlPrimitiveTime") == 10, "counts 10 ticks, got " + Time("SchoolgirlPrimitiveTime"));
        yield return Equip("Socks");
        yield return Wait(1);
        Check(Time("SchoolgirlPrimitiveTime") == 0, "socks reset the count");
        GM.StartCoroutine((IEnumerator)AccessTools.Method(typeof(GameManager), "RemoveCard").Invoke(GM, RemoveArgs(Find("Socks"))));
        yield return new WaitForSecondsRealtime(1.5f);

        // 조용히 허용하는 것은 걸쳐도 계속 세고, 허용하지 않는 것은 하나만 걸쳐도 처음으로 돌아간다.
        foreach (var name in new[] { "SeagullCharm", "SpearFlint", "SpearCopper", "Waterskin", "Rope", "GourdBottle", "BowRustic", "Shield", "LeatherVest", "LeatherBracers", "LeatherGloves", "SharkHeadpiece" }) yield return Equip(name);
        yield return Wait(3);
        Check(Time("SchoolgirlPrimitiveTime") == 3, "tolerated items keep counting, got " + Time("SchoolgirlPrimitiveTime"));
        yield return Pages("tolerated", "journalSchoolgirl5_Primitive");
        yield return Unequip("HatWoven");
        yield return Wait(1);
        Check(Time("SchoolgirlPrimitiveTime") == 0, "a bare head resets the count");
        yield return Equip("ChinaRoseFlowers");
        yield return Wait(2);
        Check(Time("SchoolgirlPrimitiveTime") == 2, "a flower counts as headwear, got " + Time("SchoolgirlPrimitiveTime"));
        yield return Pages("flower", "journalSchoolgirl5_Primitive");
        foreach (var name in new[] { "BowRustic", "GourdBottle", "Rope", "LeatherGloves" }) yield return Unequip(name);
        foreach (var name in new[] { "Satchel", "SpearScrap", "BackpackBasket", "BowComposite", "BeltBag", "Quiver", "StrawCape", "BeeSuit", "FiberArmor", "HandWrappings", "FootWrappings" })
        {
            yield return Equip(name);
            yield return Wait(1);
            Check(Time("SchoolgirlPrimitiveTime") == 0, name + " resets the count");
            yield return Unequip(name);
            yield return Wait(1);
            Check(Time("SchoolgirlPrimitiveTime") == 1, "counts again without " + name + ", got " + Time("SchoolgirlPrimitiveTime"));
        }
        // 꽃은 시들 수 있으므로 모자로 바꾸고 0부터 다시 센다.
        yield return Unequip("ChinaRoseFlowers");
        yield return Wait(1);
        yield return Equip("HatWoven");
        yield return Wait(95);
        Expect("ObjS6_Primitive", false);
        yield return Pages("primitive95", "journalSchoolgirl5_Primitive");
        yield return Pages("primitive95", "journalSchoolgirl4_Deviation");
        yield return Wait(1);
        Expect("ObjS6_Primitive");
        Expect("ObjS6_Deviation".Replace("S6", "S4"));

        // 동굴에 들어가 문을 단다.
        Expect("ObjS4_Den", false);
        var raft = Card("Bp_Raft");
        Check(GM.BlueprintModelStates[raft] == BlueprintModelState.Locked, "raft is locked, " + GM.BlueprintModelStates[raft]);
        yield return GameManager.PerformActionAsEnumerator(Card("MacaqueDenEntranceClear").DismantleActions[0], Find("MacaqueDenEntrance"), false);
        yield return new WaitForSecondsRealtime(1f);
        Check(GM.CurrentEnvironment.name == "Env_MacaqueDen", "entered the den");
        yield return Wait(1);
        Expect("ObjS4_Den");
        Expect("ObjS7_Liberation", false);
        yield return Give("Imp_Door", true);
        yield return Wait(2);
        Expect("ObjS5_Door");
        Expect("ObjS4_Housing");
        yield return Wait(2);
        Expect("ObjS7_Liberation");
        Check(GM.BlueprintModelStates[raft] is BlueprintModelState.Purchasable or BlueprintModelState.Available, "raft is unlocked, " + GM.BlueprintModelStates[raft]);
        Logger.LogInfo("SMOKE determination " + Time("Determination"));
        yield return Pages("after");
    }

    private IEnumerator Pages(string when, string only = null)
    {
        while (GM.CurrentEventCard) yield return Click();
        GM.OpenJournal();
        yield return null;
        var journal = Get<ContentDisplayer>(GM, "Journal");
        foreach (var page in journal.AllPages.Where(p => only == null || p.name == only).ToArray())
        {
            journal.OpenPage(page);
            yield return Shot($"{when}_{page.name}");
        }
        GM.CloseJournal();
        yield return new WaitForSecondsRealtime(.5f);
    }

    private IEnumerator Wait(int ticks, bool feed = true)
    {
        for (var i = 0; i < ticks; i++)
        {
            foreach (var (name, value) in new[] { ("Hydration", 200f), ("Stamina", 32f), ("Stress", 0f), ("Nausea", 0f), ("Wakefulness", 90f), ("Health", 1000f) }) SetStat(name, value);
            if (feed) SetStat("Satiation", 90f);
            if (!allowRaids)
                foreach (var stat in GM.AllStats.Where(x => x.StatModel.name.EndsWith("RaidCounter"))) stat.CurrentBaseValue = 0f;
            var ticking = true;
            GM.StartCoroutine(Tick(() => ticking = false));
            for (var waited = 0f; ticking; waited += UnityEngine.Time.unscaledDeltaTime)
            {
                yield return null;
                if (waited < 15f) continue;
                Logger.LogWarning("SMOKE stuck: " + Blockers());
                waited = 0f;
                var popup = MBSingleton<GraphicsManager>.Instance.ActionHighlightPopup.gameObject;
                if (popup.activeSelf) popup.SetActive(false);
                if (GM.CurrentEventCard) { events.Add(GM.CurrentEventCard.CardModel.name); yield return Click(); }
            }
            while (GM.CurrentEventCard)
            {
                events.Add(GM.CurrentEventCard.CardModel.name);
                yield return Click();
            }
        }
        yield return new WaitForSecondsRealtime(.5f);
    }

    private static string Slots()
    {
        var window = MBSingleton<GraphicsManager>.Instance.CharacterWindow;
        return string.Join(", ", window.EquippedTags.Where(t => t.Value > 0).Select(t => $"{t.Key.name}={t.Value}")) + " | "
            + string.Join(", ", window.EquipmentSlotsLine.Slots.Where(x => x.AssignedCard).Select(x => x.AssignedCard.CardModel ? x.AssignedCard.CardModel.name : "?"));
    }

    private static IEnumerator Confirm()
    {
        for (var i = 0; i < 40; i++)
        {
            yield return new WaitForSecondsRealtime(.5f);
            var popup = MBSingleton<GraphicsManager>.Instance.ActionHighlightPopup.gameObject;
            if (popup.activeSelf) popup.SetActive(false);
        }
    }

    private static IEnumerator Tick(Action done)
    {
        yield return (IEnumerator)AccessTools.Method(typeof(GameManager), "SpendDaytimePoints")
            .Invoke(GM, new object[] { 1, true, false, true, null, FadeToBlackTypes.None, "", false, false, null, null, null });
        done();
    }

    /// <summary>시간이 흐르지 않을 때 무엇이 막고 있는지 남긴다.</summary>
    private static string Blockers()
    {
        var g = MBSingleton<GraphicsManager>.Instance;
        return $"event {(GM.CurrentEventCard ? GM.CurrentEventCard.CardModel.name : "-")}, queued {string.Join("+", GM.QueuedCardActions.Select(q => $"{q.OnCard?.CardModel?.name}:{(string)q.Action.ActionName}"))}, "
            + $"highlight {g.ActionHighlightPopup.gameObject.activeSelf}, encounter {g.EncounterPopupWindow.gameObject.activeSelf}, over {GameOverMenu.IsGameOver}/{EndgameMenu.IsGameOver}";
    }

    private IEnumerator Click()
    {
        yield return new WaitForSecondsRealtime(.5f);
        var popup = FindObjectsOfType<InspectionPopup>().FirstOrDefault(p => p.CurrentCard && p.CurrentCard == GM.CurrentEventCard);
        if (popup) popup.OnButtonClicked(0, false);
        yield return new WaitForSecondsRealtime(.5f);
    }

    private static CardData Card(string name) => GameLoad.Instance.DataBase.AllData.OfType<CardData>().First(c => c.name == name);

    private static InGameCardBase Find(string name) => GM.AllCards.First(c => c && c.CardModel && c.CardModel.name == name);

    private IEnumerator Give(string name, bool complete = false)
    {
        GameManager.GiveCard(Card(name), complete);
        yield return new WaitForSecondsRealtime(.4f);
        Check(Has(name), "gave " + name);
    }

    /// <summary>텀블러의 물을 카드를 끌어다 놓을 때와 같은 행동으로 콜라 병에 옮긴다.</summary>
    private IEnumerator FillBottle(InGameCardBase bottle, InGameCardBase tumbler)
    {
        yield return Shot("bottle_empty");
        var pour = CardData.GenerateLiquidTransferAction(bottle, tumbler, out var reversed);
        Check(!reversed, "water goes into the bottle");
        GameManager.PerformCardOnCardAction(pour, tumbler, bottle);
        yield return new WaitForSecondsRealtime(2f);
        ShowsLiquid(bottle, "LQ_Water", bottle.CardModel.DefaultLiquidImage, "water");
        yield return Shot("bottle_water");
    }

    private void ShowsLiquid(InGameCardBase bottle, string liquid, Sprite picture, string what)
    {
        var holds = bottle.ContainedLiquid ? bottle.ContainedLiquidModel.name : null;
        var shown = bottle.CardVisuals ? Get<UnityEngine.UI.Image>(bottle.CardVisuals, "CardImage").overrideSprite : null;
        Check(holds == liquid && bottle.CurrentImage == picture && shown == picture, $"bottle shows {what}, holds {holds}, visuals {(bool)bottle.CardVisuals}");
    }

    private IEnumerator Equip(string name)
    {
        var add = AccessTools.GetDeclaredMethods(typeof(GameManager)).First(m => m.Name == "AddCard" && m.GetParameters().Length > 15);
        var args = add.GetParameters().Select(p => p.HasDefaultValue ? p.DefaultValue : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
        args[0] = Card(name);
        args[1] = new SlotInfo(SlotsTypes.Equipment, -2);
        args[4] = true;
        GM.StartCoroutine((IEnumerator)add.Invoke(GM, args));
        yield return new WaitForSecondsRealtime(1.5f);
        if (Has(name) && !MBSingleton<GraphicsManager>.Instance.GetEquippedCards(false).Any(c => c.CardModel.name == name))
            Logger.LogInfo($"SMOKE {name} went to {Find(name).CurrentSlotInfo?.SlotType}, slots: {Slots()}");
        Check(MBSingleton<GraphicsManager>.Instance.GetEquippedCards(false).Any(c => c.CardModel.name == name), "equipped " + name);
    }

    private IEnumerator Unequip(string name)
    {
        var card = MBSingleton<GraphicsManager>.Instance.GetEquippedCards(false).First(c => c.CardModel.name == name);
        GM.StartCoroutine((IEnumerator)AccessTools.Method(typeof(GameManager), "RemoveCard").Invoke(GM, RemoveArgs(card)));
        yield return new WaitForSecondsRealtime(1.5f);
    }

    private static object[] RemoveArgs(InGameCardBase card)
    {
        var args = AccessTools.Method(typeof(GameManager), "RemoveCard").GetParameters()
            .Select(p => p.HasDefaultValue ? p.DefaultValue : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null).ToArray();
        args[0] = card;
        return args;
    }

    private static float Time(string stat) => GM.AllStats.First(s => s.StatModel.name == stat).SimpleCurrentValue;

    private static void SetStat(string name, float value)
    {
        var stat = GM.AllStats.FirstOrDefault(s => s.StatModel.name == name);
        if (stat) stat.CurrentBaseValue = value;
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
