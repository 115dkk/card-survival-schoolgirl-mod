using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using static Schoolgirl.GameData;

namespace Schoolgirl;

/// <summary>
/// 여고생 전용 일지. 원작 일지의 쪽을 복제해 여백과 배치를 물려받고, 항목과 목표만 바꾼다.
/// '여고생의 해방'을 끝내면 원작과 똑같이 섬 탈출과 정착 가운데 하나를 고를 수 있다.
/// </summary>
internal static class Journal
{
    // 원작 데이터
    private const string ModelObjective = "2573885f8ff0c904caa4d179525bfa99";      // 투박한 창 제작하기
    private const string SummonDetermination = "fadb1deb0caa49543a9ea210230fe653";
    private const string Raft = "Bp_Raft";
    private const string LeafBed = "9184469fbdbb00b4285a33ef55496d9c";
    private const string MacaqueCarcass = "MacaqueCarcass";
    private const string EnvMacaqueDen = "c90b316906462ea468311f29ddb3baf7";
    private const string ShedEntrance = "b422a356e0b8df64a966c8178495af72";
    private const string MudHutEntrance = "a56409d0f788ebc40bb2bed9c0d32710";
    private const string StoneHutEntrance = "e6198e12cc0ecd24582df79879a1262f";
    private const string Cistern = "efcd6982c566b5c4ab2851da091618ab";      // 저수조. 물이 증발하는 집수지(WaterReservoir)와 다른 시설이다
    private const string ClayBowl = "a968f3eaffc6b9743b82982b5af2ab8c";
    private const string CookingPot = "5d5ebb1bb10a9904fa2dfd8d58f21048";
    private const string StoveOff = "63badea3ab5d34c4792e9d9b1f35563d";
    private const string StoveOn = "f124e68738466c44b99b660ff303e7c1";
    private const string ChestPlaced = "518988b4e21511f4e953d652f87517bd";
    private const string ChestCarried = "2daa7f9ceb2e7534a943e22c3cc6b027";
    private const string ChairPlaced = "3a9ca5994f8fbd943a522670218663e3";
    private const string Table = "c62a04a89aef404429313fb52b95dbcf";
    private const string BedRustic = "1010f586b0571af4bac35f48ed42e05f";
    private const string BedWooden = "0c3516c0a8a0a3849bffa69d858111f7";
    private const string Door = "ac4f41052ca83ab43961f21270259714";

    private const string RicePlant = "b32169d90c4f5164785b756f136a3cc9";
    private const string RicePaddy = "53c18cb8c8b677e468dcb525fb5ae5da";
    private const string RicePaddyEmpty = "0f6f84da9dabfa14dbcd0ea608618326";

    // 요리 탭의 레시피로 만드는 음식. 냄비에서 꺼내 먹는 것은 꺼낸 카드, 염지한 것은 다 마른 카드다.
    // 불에 굽거나 삶기만 한 것과, 레시피로 만들어도 음료인 것은 치지 않는다.
    private static readonly string[] Dishes =
    {
        "ChickenSandwich", "CoconutFish", "IslandChicken", "FriedPuffballs", "FishNChips", "MacaqueSkewers", "LizardFry", "SagoSlime", "FishTaco",
        "SeafoodCup", "DrunkenCrab", "EggFriedRice", "Sushi", "OysterMeatBaked", "JungleSalad", "FishOmelette", "HoneyGlazedPork", "GoatStew", "YamCurry", "HeartyFeast",
        "CandiedGinger", "HoneyCandy", "YamJam", "FriedBanana", "SagoCake",
        "FishSalted", "MeatSaltedDried", "BoneBroth", "Cheese", "Butter", "ProteinBar"
    };

    // 저장 파일에 남는 값이므로 바꾸면 안 된다.
    private static readonly Dictionary<string, string> Ids = new Dictionary<string, string>
    {
        ["ObjS1_DrinkCola"] = "a15f0de2c7b94e63b08d4f7a9c216e01",
        ["ObjS1_LeafBed"] = "a15f0de2c7b94e63b08d4f7a9c216e02",
        ["ObjS1_Spear"] = "a15f0de2c7b94e63b08d4f7a9c216e03",
        ["ObjS2_KillMacaque"] = "a15f0de2c7b94e63b08d4f7a9c216e04",
        ["ObjS2_Hut"] = "a15f0de2c7b94e63b08d4f7a9c216e05",
        ["ObjS2_Cistern"] = "a15f0de2c7b94e63b08d4f7a9c216e06",
        ["ObjS4_Den"] = "a15f0de2c7b94e63b08d4f7a9c216e07",
        ["ObjS4_Housing"] = "a15f0de2c7b94e63b08d4f7a9c216e08",
        ["ObjS4_Deviation"] = "a15f0de2c7b94e63b08d4f7a9c216e09",
        ["ObjS5_Stove"] = "a15f0de2c7b94e63b08d4f7a9c216e0a",
        // 0b로 끝나는 값은 0.3.2까지 있던 베틀 과제의 것이다. 이전 세이브에 남아 있으므로 다시 쓰지 않는다.
        ["ObjS5_Furniture"] = "a15f0de2c7b94e63b08d4f7a9c216e0c",
        ["ObjS5_Door"] = "a15f0de2c7b94e63b08d4f7a9c216e0d",
        ["ObjS6_Alcohol"] = "a15f0de2c7b94e63b08d4f7a9c216e0e",
        ["ObjS6_Uniform"] = "a15f0de2c7b94e63b08d4f7a9c216e0f",
        ["ObjS6_Binge"] = "a15f0de2c7b94e63b08d4f7a9c216e10",
        ["ObjS6_Primitive"] = "a15f0de2c7b94e63b08d4f7a9c216e11",
        ["ObjS7_Liberation"] = "a15f0de2c7b94e63b08d4f7a9c216e12",
        ["ObjS5_Bed"] = "a15f0de2c7b94e63b08d4f7a9c216e13",
        ["ObjS2_Parachute"] = "a15f0de2c7b94e63b08d4f7a9c216e14",
        ["ObjS2_ClayBowl"] = "a15f0de2c7b94e63b08d4f7a9c216e15",
        ["ObjS2_CookingPot"] = "a15f0de2c7b94e63b08d4f7a9c216e16",
        ["ObjS2_FindRice"] = "a15f0de2c7b94e63b08d4f7a9c216e17",
        ["ObjS2_EatDish"] = "a15f0de2c7b94e63b08d4f7a9c216e18",
        ["ObjS2_RicePaddy"] = "a15f0de2c7b94e63b08d4f7a9c216e19",
        ["ObjS5_Chest"] = "a15f0de2c7b94e63b08d4f7a9c216e1a"
    };

    private static List<UniqueIDScriptable> created;
    private static Objective model;

    // 두 가지를 해야 끝나는 과제. 쪽을 열 때마다 설명 아래에 어느 쪽을 끝냈는지 표시한다.
    private static readonly List<(ContentPage page, Objective goal, (CardData card, SubObjective part)[] parts)> twoPart = new List<(ContentPage, Objective, (CardData, SubObjective)[])>();

    public static ContentDisplayer Create(List<UniqueIDScriptable> register, List<Action> edits, CardData cola, CardData bottle, CardData top, CardData skirt, GameStat topGone, GameStat skirtGone, GameStat primitiveTime)
    {
        created = register;
        model = Find<Objective>(ModelObjective);

        // 살아남기
        var drink = Action("ObjS1_DrinkCola", cola, cola.DismantleActions[0].ActionName.DefaultText);
        var bed = Cards("ObjS1_LeafBed", AnyOf(LeafBed));
        var spear = Objective("ObjS1_Spear");
        Set(spear, "TagsOnBoardObjectives", new List<TagOnBoardSubObjective>
        {
            new TagOnBoardSubObjective { ObjectiveName = "Spear", CompletionWeight = 1, Tag = ByName<CardTag>("tag_Spear"), Quantity = 1 }
        });
        var parachute = Stats("ObjS2_Parachute", ("Parachute", Parachute.Gone, 1f));
        var bowl = Cards("ObjS2_ClayBowl", AnyOf(ClayBowl));
        var carcass = CardNamed(MacaqueCarcass);
        var macaque = Cards("ObjS2_KillMacaque", AnyOf(carcass.UniqueID));
        var hut = Cards("ObjS2_Hut", AnyOf(ShedEntrance, MudHutEntrance, StoneHutEntrance));
        var cistern = Cards("ObjS2_Cistern", AnyOf(Cistern));
        var pot = Cards("ObjS2_CookingPot", AnyOf(CookingPot));
        // 이전 판에서 벼를 이미 베거나 심은 게임도 있으므로 벼에서 나온 것도 인정한다.
        var rice = Cards("ObjS2_FindRice", AnyOf(new[] { RicePlant }.Concat(new[] { "RiceStalks", "RiceGrains", "RiceCooked", "CropPlotRice", "RicePaddy" }.Select(n => CardNamed(n).UniqueID)).ToArray()));
        var dish = Eat("ObjS2_EatDish", Dishes);
        var paddy = Cards("ObjS2_RicePaddy", AnyOf(RicePaddyEmpty, RicePaddy));

        // 하우징
        var stove = Cards("ObjS5_Stove", AnyOf(StoveOff, StoveOn));
        var chest = Cards("ObjS5_Chest", AnyOf(ChestPlaced, ChestCarried));      // 포대와 바구니는 치지 않는다
        var furniture = Cards("ObjS5_Furniture", AnyOf(ChairPlaced).Concat(AnyOf(Table)));
        var realBed = Cards("ObjS5_Bed", AnyOf(BedRustic, BedWooden));      // 나뭇잎 침대와 해먹은 치지 않는다
        var door = Cards("ObjS5_Door", AnyOf(Door));

        // 일탈
        var alcohol = Stats("ObjS6_Alcohol", ("Alcohol", Stat("Alcohol"), 1f));
        var uniform = Stats("ObjS6_Uniform", ("Top", topGone, 1f), ("Skirt", skirtGone, 1f));
        var binge = Stats("ObjS6_Binge", ("Satiation", Stat("Satiation"), 126f));      // 원작의 '매우 배부름'부터
        var primitive = Stats("ObjS6_Primitive", ("Time", primitiveTime, PrimitiveLook.Ticks));
        // 이 과제는 오래 걸리므로 진행 막대를 표시하고 6시간마다 알린다.
        primitive.NotificationSettings = new ObjectiveNotificationSettings { Frequency = ObjectiveNotificationFrequencies.OnPercentThreshold, PercentThreshold = 0.25f };

        // 여고생의 해방
        var den = Cards("ObjS4_Den", AnyOf(EnvMacaqueDen));
        var housing = Nested("ObjS4_Housing", stove, chest, furniture, realBed, door);
        var deviation = Nested("ObjS4_Deviation", alcohol, uniform, binge, primitive);
        var liberation = Nested("ObjS7_Liberation", den, housing, deviation);

        // 뗏목 설계도는 이름이 같은 조건 가운데 하나만 채우면 열린다. 관광객의 '만족스러운 휴일'과 같은 역할이다.
        var raft = CardNamed(Raft);
        var ready = raft.CompletedObjectives[0].ObjectiveName;
        edits.Add(() => raft.CompletedObjectives.Add(Requires(ready, liberation)));

        var p1 = Page("journalTourist1_Priorities", "journalSchoolgirl1");
        var settleIn = Page("journalTourist1_Priorities", "journalSchoolgirl2_SettleIn");
        var eatAndLive = Page("journalTourist1_Priorities", "journalSchoolgirl2_EatAndLive");
        var p2 = Page("journalTourist1_Priorities", "journalSchoolgirl2");
        var p3 = Page("journalTourist5_HolidayToRemember", "journalSchoolgirl3_Liberation");
        var housingPage = Page("journalTourist5_PartyTime", "journalSchoolgirl4_Housing");
        var deviationPage = Page("journalTourist5_PartyTime", "journalSchoolgirl4_Deviation");
        var checklistPage = Page("journalTourist5_HolidayToRemember", "journalSchoolgirl5_Primitive");
        var destiny = Page("journalDefault_FacingDestiny", "journalSchoolgirl5_FacingDestiny", false);
        var escape = Page("journalDefault_IslandEscape", "journalSchoolgirl6_IslandEscape", false);
        var home = Page("journalDefault_IslandHome", "journalSchoolgirl6_IslandHome", false);

        Entries(p1, (drink, bottle.LiquidImages[0].LiquidImage), (bed, Card(LeafBed).CardImage), (spear, CardNamed("SpearRustic").CardImage));
        Entries(settleIn, (parachute, Parachute.Model.CardImage), (bowl, Card(ClayBowl).CardImage), (macaque, carcass.CardImage));
        Entries(eatAndLive, (pot, Card(CookingPot).CardImage), (rice, Card(RicePlant).CardImage), (dish, CardNamed("EggFriedRice").CardImage));
        Entries(p2, (paddy, Card(RicePaddy).CardImage), (hut, Card(ShedEntrance).CardImage), (cistern, Card(Cistern).CardImage));
        Entries(housingPage, (stove, Card(StoveOn).CardImage), (chest, Card(ChestPlaced).CardImage), (furniture, Card(Table).CardImage), (realBed, Card(BedWooden).CardImage), (door, Card(Door).CardImage));
        Entries(deviationPage, (alcohol, CardNamed("Waterskin").CardImage), (uniform, skirt.CardImage), (binge, CardNamed("ChickenSandwich").CardImage), (primitive, CardNamed("LeafSKirt").CardImage));

        twoPart.Clear();
        TwoPart(housingPage, furniture, "CardsOnBoardObjectives", Card(ChairPlaced), Card(Table));
        TwoPart(deviationPage, uniform, "StatsObjectives", top, skirt);

        // 원시인 룩은 체크리스트 쪽을 따로 둔다. 내용은 쪽을 열 때마다 PrimitiveLook이 지금 차림에 맞춰 바꾼다.
        ref var look = ref deviationPage.Sections[1].Entries[1];
        look.Content = Text("ObjS6_Primitive_Short");      // 버튼과 겹치지 않게 짧게 끊은 문장
        look.PageLinks = new[] { new ContentPageLink(Text("journalSchoolgirl5_Primitive_Link"), checklistPage) };
        var checklist = checklistPage.Sections[1].Entries[0];
        Branch(ref checklist, primitive, CardNamed("LeafSKirt").CardImage, null);
        checklist.Title = default;
        checklist.Content = default;
        checklistPage.Sections[1].Entries = new[] { checklist };
        PrimitiveLook.Goal = primitive;
        PrimitiveLook.Page = checklistPage;

        // 해방 쪽은 머리말 한 칸과 과제 세 칸으로 되어 있고, 뒤의 두 과제에는 세부 쪽으로 가는 버튼이 있다.
        p3.Sections[0].Entries[0].Content = Text("journalSchoolgirl3_Liberation_Content");
        var branches = p3.Sections[1].Entries;
        Branch(ref branches[0], den, Card(EnvMacaqueDen).CardImage, null);
        Branch(ref branches[1], housing, Card(MudHutEntrance).CardImage, housingPage);
        Branch(ref branches[2], deviation, top.CardImage, deviationPage);

        // 운명과 마주하기는 원작과 같고, 조건만 결의 대신 해방이다.
        var determination = Find<Objective>(SummonDetermination);
        foreach (var page in new[] { destiny, escape, home }) Replace(page, determination, liberation, escape, home);
        ref var condition = ref destiny.Sections[0].Entries[0];
        condition.Title = Text("ObjS7_Liberation_ObjectiveDescription");
        condition.Content = Text("journalSchoolgirl5_FacingDestiny_Content");

        Link(p1, null, settleIn);
        Link(settleIn, p1, eatAndLive);
        Link(eatAndLive, settleIn, p2);
        Link(p2, eatAndLive, p3);
        Link(p3, p2, destiny);
        Link(housingPage, p3, null);
        Link(deviationPage, p3, null);
        Link(checklistPage, deviationPage, null);
        Link(destiny, p3, null);
        Link(escape, destiny, null);
        Link(home, destiny, null);
        return Displayer(p1, new List<ContentPage> { p1, settleIn, eatAndLive, p2, p3, housingPage, deviationPage, checklistPage, destiny, escape, home });
    }

    private static void TwoPart(ContentPage page, Objective goal, string field, params CardData[] cards)
    {
        var parts = ((System.Collections.IEnumerable)AccessTools.Field(typeof(CompletableObject), field).GetValue(goal)).Cast<SubObjective>();
        twoPart.Add((page, goal, cards.Zip(parts, (card, part) => (card, part)).ToArray()));
    }

    [HarmonyPrefix, HarmonyPatch(typeof(ContentDisplayer), nameof(ContentDisplayer.OpenPage))]
    private static void OnOpenPage(ContentPage _Page)
    {
        foreach (var (page, goal, parts) in twoPart)
        {
            if (!_Page || page != _Page) continue;
            var progress = string.Join("  ", parts.Select(p => PrimitiveLook.Line(goal.Complete || p.part.Complete, p.card.CardName)));
            foreach (var section in page.Sections)
                for (var i = 0; i < section.Entries.Length; i++)
                    if (section.Entries[i].RelatedObjective == goal)
                        section.Entries[i].Content = new LocalizedString { DefaultText = GameData.Text(goal.name + "_Content") + "\n" + progress };
        }
    }

    // ---------- 목표 ----------
    private static Objective Objective(string name)
    {
        var o = Clone(model, Ids[name], name);
        o.ObjectiveDescription = Text(name + "_ObjectiveDescription", name);
        foreach (var field in new[] { "ActionObjectives", "CardsOnBoardObjectives", "TagsOnBoardObjectives", "StatsObjectives", "TimeObjectives", "NestedObjectives" })
        {
            var f = AccessTools.Field(typeof(CompletableObject), field);
            f.SetValue(o, Activator.CreateInstance(f.FieldType));
        }
        // 진행률이 오를 때마다 알리면 24시간 과제가 1시간에 네 번씩 울린다. 끝났을 때만 알린다.
        o.NotificationSettings = new ObjectiveNotificationSettings { Frequency = ObjectiveNotificationFrequencies.OnCompleteOnly };
        // 원작 기본 일지처럼 과제를 끝내면 결의가 오른다. 정착 엔딩에는 결의 4000이 필요하다.
        var reward = ((List<CardAction>)AccessTools.Field(typeof(Objective), "OnCompleteActions").GetValue(o))[0];
        reward.StatModifications = reward.StatModifications.Append(Value("Determination", 100f)).ToArray();
        created.Add(o);
        return o;
    }

    private static void Set(Objective o, string field, object value) => AccessTools.Field(typeof(CompletableObject), field).SetValue(o, value);

    private static Objective Action(string name, CardData card, string action)
    {
        var o = Objective(name);
        Set(o, "ActionObjectives", new List<ActionSubObjective>
        {
            new ActionSubObjective { ObjectiveName = "Action", CompletionWeight = 1, OnCard = card, ActionName = action }
        });
        return o;
    }

    /// <summary>음식 가운데 아무거나 하나를 먹으면 끝난다. 먹는 행동의 이름은 음식마다 조금씩 다르다.</summary>
    private static Objective Eat(string name, params string[] foods)
    {
        var o = Objective(name);
        Set(o, "ActionObjectives", foods.Select(CardNamed).Select(food => new ActionSubObjective
        {
            ObjectiveName = "Eat", CompletionWeight = 1, OnCard = food,
            ActionName = food.DismantleActions.Select(a => a.ActionName.DefaultText).First(a => a is "Eat" or "Eat Fish" or "Drink")
        }).ToList());
        return o;
    }

    /// <summary>이름이 같은 조건은 하나만 채우면 모두 채운 것으로 친다.</summary>
    private static IEnumerable<CardOnBoardSubObjective> AnyOf(params string[] cards) =>
        cards.Select(id => new CardOnBoardSubObjective { ObjectiveName = cards[0], CompletionWeight = 1, Card = Card(id), Quantity = 1 });

    private static Objective Cards(string name, IEnumerable<CardOnBoardSubObjective> cards)
    {
        var o = Objective(name);
        Set(o, "CardsOnBoardObjectives", cards.ToList());
        return o;
    }

    private static Objective Stats(string name, params (string name, GameStat stat, float atLeast)[] stats)
    {
        var o = Objective(name);
        Set(o, "StatsObjectives", stats.Select(s => new StatSubObjective
        {
            ObjectiveName = s.name, CompletionWeight = 1,
            StatCondition = new StatValueTrigger { Stat = s.stat, TriggerRange = new Vector2(s.atLeast, s.stat.MinMaxValue.y) }
        }).ToList());
        return o;
    }

    private static Objective Nested(string name, params Objective[] parts)
    {
        var o = Objective(name);
        Set(o, "NestedObjectives", parts.Select(p => Requires(p.name, p)).ToList());
        return o;
    }

    private static ObjectiveSubObjective Requires(string name, Objective objective)
    {
        var sub = new ObjectiveSubObjective { ObjectiveName = name, CompletionWeight = 1 };
        AccessTools.Field(typeof(ObjectiveSubObjective), "ObjectiveCondition").SetValue(sub, objective);
        return sub;
    }

    // ---------- 쪽 ----------
    private static ContentPage Page(string source, string name, bool newTitle = true)
    {
        var page = UnityEngine.Object.Instantiate(ByName<ContentPage>(source));
        page.hideFlags = HideFlags.DontUnloadUnusedAsset;
        page.name = name;
        if (newTitle) page.PageTitle = Text(name + "_PageTitle", name);
        return page;
    }

    private static void Link(ContentPage page, ContentPage left, ContentPage right)
    {
        page.LeftButton = left;
        page.RightButton = right;
    }

    /// <summary>그림과 설명, 목표가 붙은 항목을 나열한다. 네 개부터는 두 단으로 나눈다.</summary>
    private static void Entries(ContentPage page, params (Objective objective, Sprite image)[] items)
    {
        var section = page.Sections[0];
        var style = section.Entries[0];
        var entries = items.Select(item =>
        {
            var e = style;
            e.Title = Text(item.objective.name + "_ObjectiveDescription", item.objective.name);
            e.Content = Text(item.objective.name + "_Content");
            e.Image = item.image;
            e.RelatedObjective = item.objective;
            return e;
        }).ToArray();
        var columns = entries.Length > 3 ? 2 : 1;
        var perColumn = (entries.Length + columns - 1) / columns;
        page.Sections = Enumerable.Range(0, columns).Select(i =>
        {
            var s = section;
            s.Entries = entries.Skip(i * perColumn).Take(perColumn).ToArray();
            return s;
        }).ToArray();
    }

    private static void Branch(ref PieceOfInfo entry, Objective objective, Sprite image, ContentPage target)
    {
        entry.Title = Text(objective.name + "_ObjectiveDescription", objective.name);
        entry.Content = Text(objective.name + "_Content");
        entry.Image = image;
        entry.RelatedObjective = objective;
        entry.PageLinks = target ? new[] { new ContentPageLink(Text(objective.name + "_ObjectiveDescription"), target) } : new ContentPageLink[0];
    }

    private static void Replace(ContentPage page, Objective from, Objective to, ContentPage escape, ContentPage home)
    {
        foreach (var section in page.Sections)
        {
            for (var i = 0; i < section.Entries.Length; i++)
            {
                ref var e = ref section.Entries[i];
                if (e.RelatedObjective == from) e.RelatedObjective = to;
                for (var c = 0; c < (e.Conditions?.Length ?? 0); c++)
                    if (e.Conditions[c].TargetObjective == from) e.Conditions[c].TargetObjective = to;
                for (var l = 0; l < (e.PageLinks?.Length ?? 0); l++)
                {
                    var target = e.PageLinks[l].TargetPage;
                    e.PageLinks[l].TargetPage = target && target.name.EndsWith("IslandEscape") ? escape : home;
                }
            }
        }
    }

    /// <summary>일지 창은 프리팹이다. 꺼 둔 부모 밑에 복제해 두면 게임이 그것을 다시 복제해 연다.</summary>
    private static ContentDisplayer Displayer(ContentPage first, List<ContentPage> pages)
    {
        var shelf = new GameObject("SchoolgirlJournal") { hideFlags = HideFlags.HideAndDontSave };
        shelf.SetActive(false);
        UnityEngine.Object.DontDestroyOnLoad(shelf);
        var journal = UnityEngine.Object.Instantiate(Find<PlayerCharacter>(Content.Tourist).Journal, shelf.transform);
        journal.name = "JournalSchoolgirl";
        AccessTools.Field(typeof(ContentDisplayer), "DefaultPage").SetValue(journal, first);
        AccessTools.Field(typeof(ContentDisplayer), "ExplicitPageContent").SetValue(journal, pages);
        return journal;
    }
}
