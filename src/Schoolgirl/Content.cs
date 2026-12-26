using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using static Schoolgirl.GameData;

namespace Schoolgirl;

/// <summary>여고생 캐릭터와 특성, 소지품, 도입부를 게임에 추가한다.</summary>
internal static class Content
{
    // 원작 데이터
    private const string Gamemode = "e8d7860778c38b941b614506ea2e9fd7";
    internal const string Tourist = "78bf0df61ac1f2d4c91f72110e180ade";
    private const string PerkTourist = "8b9b63790e504f945b70dc92eb3ff945";
    private const string PerkJungleHighlands = "6f30f13ac569b454985607d5264b95f6";
    private const string PerkMacaqueCurse = "5c9da1d564459a64f8f8d3e8c0c4d7c3";
    private const string PerkParachute = "74024cc26285acb4fb5227fad01c0104";
    private const string PerkHerbologist = "890f1266e24a68d47a29a8186833b165";
    private const string GroupClothing = "38d7c0c818a36a243bc3291ab732bbee";
    private const string TabBackground = "335cd7a47a90df5419abc30a4105db1a";
    private const string EnvJungleHighlands = "61435e60c66c44d4ebc5e91ce3f398d6";
    private const string MacaqueDenEntrance = "c622042373c977a4aa03009ab59efe33";
    private const string IntroTourist = "eb15893cc7bb23a4cab7f43dd8e938b3";
    private const string BackpackTourist = "3736f7dd107bd894ca8f11e260102348";
    private const string TShirt = "e3b90964e2fc59442b5267435b59d07e";
    private const string Shorts = "ae76167a4487bda49ac967aff4249b24";
    private const string Underwear = "a4b3cc05b1a93d24db4504133663e770";
    private const string Socks = "c0022a3aac2d8f9418750d406569638d";
    private const string Sneakers = "1598b94c9cfa16148902fed6c462a248";
    private const string PlasticBottleFull = "2e48255bf8840f3488c01cd7ca80ba4d";
    private const string CoconutWater = "8181b39749c241a45b2197486eab3447";
    private const string HolidaySatisfaction = "bfe73a5b1f2bef044ada65af8132e8a8";
    private const string SugarWater = "d20c330654cc0ae459cad0da4003fd23";
    private const string RiceCooked = "7c0d49069665de946aace89d6e6781ef";

    // 저장 파일에 남는 값이므로 바꾸면 안 된다.
    private const string CharacterId = "4d1f0c7b2a9e4c53b6f8e07a915d3c21";
    private const string PerkId = "9a63e2f10b7d4d8e8c15f4a7602be9d8";
    private const string RiceCultureId = "2d7c51b8e60f4a93b1c84e9f37a5d062";
    private const string TopId = "c27b9d04e5f14a6f9e3801d6ab47f510";
    private const string SkirtId = "18e4a6f97c3b4b02a5d9f36c0e72b8a4";
    private const string GymJacketId = "6fb05c3d91e84f27b48a2e7d10c9f653";
    private const string GymPantsId = "e39d7182bc4f4065912fa8c6057e1db3";
    private const string BackpackId = "50c8f2ae637d49b1a71e94d3b80f26c7";
    private const string ColaBottleId = "b7146e9fd0a2473c85e6c13f9a2d7048";
    private const string TopGoneId = "3be0f7a4d2c84d1e9f56a08b7c12e401";
    private const string SkirtGoneId = "3be0f7a4d2c84d1e9f56a08b7c12e402";
    private const string PrimitiveTimeId = "3be0f7a4d2c84d1e9f56a08b7c12e403";
    private const string ParachuteGoneId = "3be0f7a4d2c84d1e9f56a08b7c12e404";
    private const string ColaId = "2e85d0c4f79b4136ad5207e8b16c93fa";
    private const string TumblerId = "f0a93b576c1e4de8b2747d9135e6c80b";
    private static readonly string[] IntroIds =
    {
        "83c6d15ea07f4b92964bd2f8e7013ca5", "d94f7a20b8e34c61a3f50e96c27b18d4",
        "07ab4ec8f1d2459b8e6c935d7af420b6", "7be21f9560cd4a3e9f08b4c7d6e5a312"
    };

    private static Sprite cardImage;
    private static ContentDisplayer journal;

    // 원작 데이터를 고치는 일은 여기에 모아 두었다가 새 데이터가 모두 만들어진 뒤에 한다.
    private static readonly List<Action> edits = new List<Action>();

    public static void Install()
    {
        if (UniqueIDScriptable.GetFromID(CharacterId)) return;

        cardImage = Card(IntroTourist).CardImage;
        var created = new List<UniqueIDScriptable>();
        var perk = CreatePerk(created);
        var rice = RiceCulture.Perk = CreateRiceCulture();
        var character = CreateCharacter(perk, rice, CreateIntro(created));
        created.Add(perk);
        created.Add(rice);
        created.Add(character);

        foreach (var item in created) Register(item);
        foreach (var edit in edits) edit();

        var group = Find<PerkGroup>(GroupClothing);
        group.PerksList = group.PerksList.Append(perk).ToArray();
        var tab = Find<PerkTabGroup>(TabBackground);
        tab.ContainedPerks.Insert(tab.ContainedPerks.IndexOf(Find<CharacterPerk>(PerkTourist)) + 1, perk);
        tab.ContainedPerks.Insert(tab.ContainedPerks.IndexOf(Find<CharacterPerk>(PerkHerbologist)) + 1, rice);
        var mode = Find<global::Gamemode>(Gamemode);
        mode.PlayableCharacters = mode.PlayableCharacters.Append(character).ToArray();

        Plugin.Log.LogInfo($"{character.name}: score {character.CharacterScore}, perks {string.Join(", ", character.CharacterPerks.Select(p => p.name))}");
    }

    private static PlayerCharacter CreateCharacter(CharacterPerk perk, CharacterPerk rice, CardData intro)
    {
        var model = Find<PlayerCharacter>(Tourist);
        var c = Clone(model, CharacterId, "Schoolgirl");
        c.CharacterName = Text("Schoolgirl_CharacterName", "Schoolgirl");
        c.CharacterDescription = Text("Schoolgirl_CharacterDescription");
        c.CharacterPortrait = LoadSprite("sua/Schoolgirl", model.CharacterPortrait);
        c.Journal = journal;
        c.SunsCost = 0;
        c.MoonsCost = 0;
        c.Environment = Card(EnvJungleHighlands);
        c.BaseAndItemCards = new[] { intro };
        c.StartingClothes = new CardData[0];        // 옷은 여고생 특성이 준다
        c.InitialStatModifiers = new StatModifier[0];
        c.CharacterPerks = new List<CharacterPerk>
        {
            Find<CharacterPerk>(PerkJungleHighlands), Find<CharacterPerk>(PerkMacaqueCurse), Find<CharacterPerk>(PerkParachute), perk, rice
        };
        return c;
    }

    private static CharacterPerk CreatePerk(List<UniqueIDScriptable> created)
    {
        // 시작할 때 입은 것의 체온 합은 3.25다. 원작 운동화와 양말만으로 3이라, 교복까지 더우면 맑은 날 첫날에 과열과 탈수로 죽는다.
        var top = Clothing(TShirt, TopId, "SchoolUniformTop", "sua/", 200f,
            Value("SunProtection", 1f), Value("BugProtection", 1f), Value("Armor", 10f),
            Rate("Structure", 0.1f), Rate("Morale", -0.2f));
        var topGone = Counter(TopGoneId, "SchoolgirlTopGone", 1f);
        var skirt = Clothing(Shorts, SkirtId, "SchoolUniformSkirt", "sua/", 200f,
            Value("TemperaturePerceived", -0.5f), Rate("Structure", 0.1f), Rate("Morale", -0.1f));
        var skirtGone = Counter(SkirtGoneId, "SchoolgirlSkirtGone", 1f);
        CountWhenGone(top, topGone);
        CountWhenGone(skirt, skirtGone);
        var jacket = Clothing(TShirt, GymJacketId, "GymJacket", "", 100f,
            Value("TemperaturePerceived", 1f), Value("SunProtection", 2f), Value("BugProtection", 2f), Value("Armor", 10f),
            Rate("Structure", 0.1f));
        var pants = Clothing(Shorts, GymPantsId, "GymPants", "", 100f,
            Value("TemperaturePerceived", 1f), Value("SunProtection", 1f), Value("BugProtection", 1f), Value("LegProtection", 2f),
            Rate("Structure", 0.1f));

        var cola = CreateCola();
        var bottle = Bottle(ColaBottleId, "ColaBottle");
        bottle.LiquidImages = new[]
        {
            new LiquidVisuals { LiquidCards = new List<CardData> { cola }, LiquidImage = LoadSprite("ColaBottleFull", cardImage) }
        };
        bottle.DefaultLiquidImage = LoadSprite("ColaBottleWater", cardImage);        // 콜라가 아닌 액체는 모두 이 그림이다
        bottle.DefaultLiquidContained = new LiquidDrop { LiquidCard = cola, Quantity = new Vector2(300f, 300f) };
        var tumbler = Bottle(TumblerId, "Tumbler");
        tumbler.MaxLiquidCapacity = 450f;
        tumbler.DefaultLiquidContained = new LiquidDrop { LiquidCard = Card(PlasticBottleFull).DefaultLiquidContained.LiquidCard, Quantity = new Vector2(450f, 450f) };

        var backpack = CloneCard(Card(BackpackTourist), BackpackId, "SchoolBackpack");
        // 배낭 용량은 500이고 이 셋이 448이다. 콜라까지 넣으면 넘치므로 주머니에 넣어 온 것으로 하고 손패에 준다.
        backpack.InventorySlots = new[] { jacket, pants, tumbler };

        // 원숭이는 옷을 태그로 알아보지만 가방과 병은 목록에 있어야 훔쳐 간다.
        edits.Add(() => LetMacaquesSteal(Card(BackpackTourist), backpack));
        edits.Add(() => LetMacaquesSteal(Card(PlasticBottleFull), bottle, tumbler));
        created.AddRange(new[] { top, skirt, jacket, pants, cola, bottle, tumbler, backpack });

        PrimitiveLook.Time = Counter(PrimitiveTimeId, "SchoolgirlPrimitiveTime", PrimitiveLook.Ticks);
        Parachute.Gone = Counter(ParachuteGoneId, "SchoolgirlParachuteGone", 1f);
        edits.Add(Parachute.CountWhenGone);
        created.AddRange(new[] { topGone, skirtGone, PrimitiveLook.Time, Parachute.Gone });
        journal = Journal.Create(created, edits, cola, bottle, top, skirt, topGone, skirtGone, PrimitiveLook.Time);

        var perk = Clone(Find<CharacterPerk>(PerkTourist), PerkId, "Pk_2_Schoolgirl");
        perk.PerkName = Text("Pk_2_Schoolgirl_PerkName", "Schoolgirl");
        perk.PerkDescription = Text("Pk_2_Schoolgirl_PerkDescription");
        perk.PerkIcon = top.CardImage;
        perk.DifficultyRating = -500;
        perk.AddedCards = new[] { bottle };
        // 수분은 원작의 180에 60을 얹는다. 비행기에서 마시고 온 것으로 한다.
        // 원작은 표류자를 기준으로 불결함을 350에서 시작하고 낙하산 특성이 225를 뺀다. 여고생은 방금 비행기에서 내렸으므로 0에서 시작한다. 0 아래로는 내려가지 않는다.
        perk.StartingStatModifiers = new[] { Value("Filth", -Stat("Filth").BaseValue), Value("Hydration", 60f) };
        perk.EquippedCards = new[] { backpack, top, Card(TShirt), skirt, Card(Underwear), Card(Socks), Card(Sneakers) };
        return perk;
    }

    /// <summary>효과는 RiceCulture의 패치에 있다. 특성 자체는 물건도 수치도 주지 않는다.</summary>
    private static CharacterPerk CreateRiceCulture()
    {
        var perk = Clone(Find<CharacterPerk>(PerkHerbologist), RiceCultureId, "Pk_5_RiceCulture");
        perk.PerkName = Text("Pk_5_RiceCulture_PerkName", "Rice Culture");
        perk.PerkDescription = Text("Pk_5_RiceCulture_PerkDescription");
        perk.PerkIcon = Card(RiceCooked).CardImage;
        perk.DifficultyRating = -250;
        perk.AddedCards = new CardData[0];
        perk.StartingStatModifiers = new StatModifier[0];
        return perk;
    }

    // 원작은 특성이 주는 물건을 바닥에 놓는다. 콜라는 주머니에 넣어 온 것이므로 손패에 놓는다. 저장을 불러올 때는 놓을 칸이 정해져 있어 바뀌지 않는다.
    [HarmonyPatch]
    internal static class ColaInPocket
    {
        private static MethodBase TargetMethod() => AccessTools.GetDeclaredMethods(typeof(GameManager)).First(m => m.Name == "AddCard" && m.GetParameters().Length > 15);

        private static void Prefix(CardData _Data, ref SlotInfo _Slot)
        {
            if (_Slot == null && _Data && _Data.UniqueID == ColaBottleId) _Slot = new SlotInfo(SlotsTypes.Item, -2);
        }
    }

    private static CardData Clothing(string model, string id, string name, string folder, float weight, params StatModifier[] whileWorn)
    {
        var card = CloneCard(Card(model), id, name, LoadSprite(folder + name, cardImage));
        card.ObjectWeight = weight;
        card.WeightReductionWhenEquipped = -weight;
        card.PassiveStatEffects = whileWorn;
        return card;
    }

    /// <summary>일지 과제에 쓰는 숨은 수치. 화면에 나오지 않는 원작 수치를 복제한다.</summary>
    private static GameStat Counter(string id, string name, float max)
    {
        var stat = Clone(Find<GameStat>(HolidaySatisfaction), id, name);
        stat.GameName = Text(name + "_GameName", name);
        stat.BaseValue = 0f;
        stat.MinMaxValue = new Vector2(0f, max);
        return stat;
    }

    /// <summary>교복을 찢거나 다 입어서 해지면 수치에 남긴다. 그냥 버리면 과제를 끝낼 수 없게 되므로 버리기는 막는다.</summary>
    private static void CountWhenGone(CardData clothing, GameStat gone)
    {
        clothing.CannotBeTrashed = true;
        foreach (var action in new CardAction[] { clothing.DismantleActions[0], clothing.UsageDurability.OnZero })
            action.StatModifications = (action.StatModifications ?? new StatModifier[0])
                .Append(new StatModifier { Stat = gone, ValueModifier = Vector2.one }).ToArray();
    }

    private static CardData Bottle(string id, string name)
    {
        var model = Card(PlasticBottleFull);
        var card = CloneCard(model, id, name, LoadSprite(name, cardImage));
        card.CardInteractions = new CardOnCardAction[0];        // 꽃을 꽂으면 원작 플라스틱 병으로 바뀌므로 뺀다
        edits.Add(() => JoinGroups(model, card));
        return card;
    }

    private static CardData CreateCola()
    {
        var cola = CloneCard(Card(CoconutWater), ColaId, "LQ_Cola");
        // 마시는 행동은 설탕물의 것을 복제해 쓴다. 발효되는 성질은 가져오지 않는다.
        var drink = UnityEngine.Object.Instantiate(Card(SugarWater)).DismantleActions[0];
        drink.StatModifications = new[]
        {
            Value("Hydration", 30f), Value("Stomach", 24f), Value("Satiation", 10f), Value("SaturationSugar", 30f),
            Value("Caffeine", 4f), Value("Morale", 15f)
        };
        cola.DismantleActions = new List<DismantleCardAction> { drink };
        var drinkable = ByName<CardTabGroup>("GpTag_Drinkable");
        edits.Add(() => drinkable.IncludedCards.Add(cola));
        return cola;
    }

    private static void JoinGroups(CardData model, CardData card)
    {
        foreach (var group in Resources.FindObjectsOfTypeAll<CardTabGroup>().Where(g => g.IncludedCards.Contains(model)))
            group.IncludedCards.Add(card);
        foreach (var filter in Resources.FindObjectsOfTypeAll<CardFilterGroup>().Where(f => f.IncludedCards.Contains(model)))
            filter.IncludedCards.Add(card);
    }

    private static void LetMacaquesSteal(CardData model, params CardData[] cards)
    {
        var actions = GameLoad.Instance.DataBase.AllData.SelectMany(item => item switch
        {
            CardData c when c.DismantleActions != null => c.DismantleActions.Cast<CardAction>(),
            SelfTriggeredAction s when s.Actions != null => s.Actions,
            _ => Enumerable.Empty<CardAction>()
        });
        foreach (var change in actions.Where(a => a?.ExtraDurabilityModifications != null).SelectMany(a => a.ExtraDurabilityModifications))
        {
            if (change.AffectedCards != null && change.AffectedCards.Contains(model) && change.SendToEnvironment is { Length: > 0 })
                change.AffectedCards = change.AffectedCards.Concat(cards).ToList();
        }
    }

    /// <summary>
    /// 도입부는 이벤트 카드 네 장이 이어진 것이다. 앞 카드의 버튼을 누르면 다음 카드가 나오고,
    /// 마지막 버튼을 누르면 긴꼬리원숭이 동굴이 지역에 나타난다.
    /// </summary>
    private static CardData CreateIntro(List<UniqueIDScriptable> created)
    {
        var den = Card(MacaqueDenEntrance);
        CardData next = den;
        for (var i = IntroIds.Length; i >= 1; i--)
        {
            var name = "Event_SchoolgirlIntro" + i;
            // 마지막 장은 원작의 동굴 그림을 쓴다. 원작 그림은 배포하지 않고 게임 안에서 참조만 한다.
            var card = CloneCard(Card(IntroTourist), IntroIds[i - 1], name, i == IntroIds.Length ? den.CardImage : LoadSprite("sua/" + name, cardImage));
            var action = card.DismantleActions[0];
            action.ActionName = Text(name + "_ActionName", "...");
            action.ProducedCards = Drops(next);
            created.Add(card);
            next = card;
        }
        return next;
    }
}
