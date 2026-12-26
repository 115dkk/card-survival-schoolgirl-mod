// 게임의 Assembly-CSharp.dll 대신 컴파일할 때만 쓰는 빈 껍데기.
//
// 게임 파일은 저작권 때문에 저장소나 CI에 올릴 수 없다. 여기에는 모드가 쓰는 형식의 이름과 모양만
// 직접 선언했고, 게임의 코드는 들어 있지 않다. 모드에서 새 형식이나 멤버를 쓰면 여기에도 추가한다.
// 이름, 형식, 필드와 속성의 구분, 열거형의 값이 게임과 같아야 한다.
// tools/check_stubs.py가 게임 파일로 빌드한 결과와 바이트까지 같은지 확인한다.

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum CardModifications { None, DurabilityChanges, Transform, Destroy }

public enum ObjectiveNotificationFrequencies { OnCompleteOnly, OnPercentThreshold, Never }

public class MBSingleton<T> : MonoBehaviour where T : MonoBehaviour
{
    public static T Instance => null;
}

public class UniqueIDScriptable : ScriptableObject
{
    public string UniqueID;
    public static UniqueIDScriptable GetFromID(string _ID) => null;
    public static T GetFromID<T>(string _ID) where T : UniqueIDScriptable => null;
    public virtual void Init() { }
}

public struct LocalizedString
{
    public string LocalizationKey;
    public string DefaultText;
    public static implicit operator string(LocalizedString s) => null;
}

public class LocalizationManager : MBSingleton<LocalizationManager>
{
    public static string CurrentLanguageName => null;
    public static void LoadLanguage() { }
}

public class GameDataBase : ScriptableObject
{
    public List<UniqueIDScriptable> AllData;
}

public class GameLoad : MonoBehaviour
{
    public GameDataBase DataBase;
    public static GameLoad Instance;
    public void LoadGameFilesData() { }
}

public class GameManager : MBSingleton<GameManager>
{
    public static PlayerCharacter CurrentPlayerCharacter;
    public Dictionary<GameStat, InGameStat> StatsDict;
    public bool IsCatchingUp { get; private set; }
    public GameSaveData CurrentSaveData => null;
}

public class GameSaveData
{
    public Dictionary<string, StatSaveData> StatsDict;
    public bool HasCardsData => false;
}

public class StatSaveData { }

public class GraphicsManager : MBSingleton<GraphicsManager>
{
    public List<InGameCardBase> GetEquippedCards(bool _CountInInventories) => null;
}

public class InGameCardBase : MonoBehaviour
{
    public CardData CardModel { get; private set; }
}

public enum SlotsTypes { Item, Base, Location, Event, Environment, Weather, Hand, Blueprint, Equipment, Inventory, Exploration, Explorable, Improvement, EnvDamage }

public class SlotInfo
{
    public SlotInfo(SlotsTypes _Type, int _Index = 0) { }
}

public class InGameStat : MonoBehaviour
{
    public float CurrentBaseValue;
}

public class GameStat : UniqueIDScriptable
{
    public LocalizedString GameName;
    public float BaseValue;
    public Vector2 MinMaxValue;
}

public struct StatModifier
{
    public GameStat Stat;
    public Vector2 ValueModifier;
    public Vector2 RateModifier;
}

public struct StatValueTrigger
{
    public GameStat Stat;
    public Vector2 TriggerRange;
}

public class CardTag : ScriptableObject { }

public class EquipmentTag : ScriptableObject { }

public class CardTabGroup : ScriptableObject
{
    public List<CardData> IncludedCards;
}

public class CardFilterGroup : ScriptableObject
{
    public List<CardData> IncludedCards;
}

public class CardData : UniqueIDScriptable
{
    public LocalizedString CardName;
    public LocalizedString CardDescription;
    public Sprite CardImage;
    public float ObjectWeight;
    public float WeightReductionWhenEquipped;
    public EquipmentTag[] EquipmentTags;
    public bool CannotBeTrashed;
    public DurabilityStat UsageDurability;
    public DurabilityStat Progress;
    public CardOnCardAction[] CardInteractions;
    public List<DismantleCardAction> DismantleActions;
    public StatModifier[] PassiveStatEffects;
    public RemotePassiveEffect[] RemotePassiveEffects;
    public float MaxLiquidCapacity;
    public LiquidDrop DefaultLiquidContained;
    public Sprite DefaultLiquidImage;
    public LiquidVisuals[] LiquidImages;
    public CardData[] InventorySlots;
    public List<CardOnBoardSubObjective> CardsOnBoard;
    public List<StatSubObjective> StatValues;
    public List<ObjectiveSubObjective> CompletedObjectives;
    public BlueprintStage[] BlueprintStages;
    public int BuildingDaytimeCost;
    public CardDrop[] BlueprintResult;
    public CardDataRef[] EnvironmentImprovements;
}

public class CardDataRef
{
    public CardData Card;
}

public struct CardOrTagRef
{
    public ScriptableObject Target;
}

public struct CardDrop
{
    public CardData DroppedCard;
    public Vector2Int Quantity;
    public CardDrop(CardData _Card, Vector2Int _Quantity) { DroppedCard = _Card; Quantity = _Quantity; }
}

public class CardsDropCollection
{
    public string CollectionName;
    public int CollectionWeight;
    public bool ContainsCard(CardData _Card, bool _CountEmptyDrops) => false;
    public void GetStatWeightMods(CardData _CardObject, List<StatDropWeightModReport> _Reports, bool _ClearList = true) { }
}

public struct StatDropWeightModReport
{
    public GameStat Stat;
    public int BonusWeight;
}

public struct LiquidDrop
{
    public CardData LiquidCard;
    public Vector2 Quantity;
}

public class LiquidVisuals
{
    public List<CardData> LiquidCards;
    public Sprite LiquidImage;
}

public struct LiquidContentCondition
{
    public Vector2 RequiredQuantity;
}

public struct CardStateChange
{
    public CardModifications ModType;
    public Vector2 UsageChange;
    public Vector2 LiquidQuantityChange;
}

public struct BlueprintElement
{
    public CardStateChange EffectOnIngredient;
    public int GetLiquidQuantity => 0;
}

public class BlueprintStage
{
    public BlueprintElement[] RequiredElements;
}

public struct PassiveEffect
{
    public string EffectName;
    public StatModifier[] StatModifiers;
    public float WeightCapacityModifier;
}

public struct RemotePassiveEffect
{
    public CardOrTagRef[] AppliesTo;
    public PassiveEffect Effect;
}

public class OptionalFloatValue { }

public class DurabilityStat : OptionalFloatValue
{
    public CardAction OnZero;
}

public class ExtraDurabilityChange
{
    public List<CardData> AffectedCards;
    public EnvironmentCardDataRef[] SendToEnvironment;
}

public class EnvironmentCardDataRef { }

public class CardAction
{
    public LocalizedString ActionName;
    public CardsDropCollection[] ProducedCards;
    public StatModifier[] StatModifications;
    public ExtraDurabilityChange[] ExtraDurabilityModifications;
}

public class CardOnCardAction : CardAction { }

public class DismantleCardAction : CardAction { }

public class FromStatChangeAction : CardAction { }

public class SelfTriggeredAction : UniqueIDScriptable
{
    public FromStatChangeAction[] Actions;
}

public abstract class SubObjective
{
    public string ObjectiveName;
    public int CompletionWeight;
    public bool Complete { get; protected set; }
}

public class ActionSubObjective : SubObjective
{
    public CardData OnCard;
    public string ActionName;
}

public class CardOnBoardSubObjective : SubObjective
{
    public CardData Card;
    public int Quantity;
}

public class TagOnBoardSubObjective : SubObjective
{
    public CardTag Tag;
    public int Quantity;
}

public class StatSubObjective : SubObjective
{
    public StatValueTrigger StatCondition;
}

public class ObjectiveSubObjective : SubObjective { }

public abstract class CompletableObject : UniqueIDScriptable
{
    public bool Complete { get; private set; }
}

public struct ObjectiveNotificationSettings
{
    public ObjectiveNotificationFrequencies Frequency;
    public float PercentThreshold;
}

public class Objective : CompletableObject
{
    public LocalizedString ObjectiveDescription;
    public ObjectiveNotificationSettings NotificationSettings;
}

public struct ObjectiveCondition
{
    public Objective TargetObjective;
}

public struct ContentPageLink
{
    public ContentPage TargetPage;
    public ContentPageLink(LocalizedString _Text, ContentPage _Page) { TargetPage = _Page; }
}

public struct PieceOfInfo
{
    public LocalizedString Title;
    public Sprite Image;
    public LocalizedString Content;
    public Objective RelatedObjective;
    public ContentPageLink[] PageLinks;
    public ObjectiveCondition[] Conditions;
}

public struct ContentSection
{
    public PieceOfInfo[] Entries;
}

public class ContentPage : ScriptableObject
{
    public LocalizedString PageTitle;
    public ContentPage RightButton;
    public ContentPage LeftButton;
    public ContentSection[] Sections;
}

public class ContentDisplayer : MonoBehaviour
{
    public virtual void OpenPage(ContentPage _Page) { }
}

public class CharacterPerk : CompletableObject
{
    public LocalizedString PerkName;
    public LocalizedString PerkDescription;
    public Sprite PerkIcon;
    public int DifficultyRating;
    public CardData[] AddedCards;
    public CardData[] EquippedCards;
    public StatModifier[] StartingStatModifiers;
}

public class PerkGroup : UniqueIDScriptable
{
    public CharacterPerk[] PerksList;
}

public class PerkTabGroup : UniqueIDScriptable
{
    public List<CharacterPerk> ContainedPerks;
}

public class PlayerCharacter : UniqueIDScriptable
{
    public LocalizedString CharacterName;
    public LocalizedString CharacterDescription;
    public Sprite CharacterPortrait;
    public int SunsCost;
    public int MoonsCost;
    public CardData Environment;
    public CardData[] BaseAndItemCards;
    public CardData[] StartingClothes;
    public StatModifier[] InitialStatModifiers;
    public ContentDisplayer Journal;
    public List<CharacterPerk> CharacterPerks;
    public int CharacterScore => 0;
}

public class Gamemode : UniqueIDScriptable
{
    public PlayerCharacter[] PlayableCharacters;
}
