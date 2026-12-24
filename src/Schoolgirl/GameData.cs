using System;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace Schoolgirl;

/// <summary>원작 데이터를 찾고, 복제하고, 등록하는 일을 맡는다.</summary>
internal static class GameData
{
    public static T Find<T>(string id) where T : UniqueIDScriptable
    {
        var item = UniqueIDScriptable.GetFromID<T>(id);
        return item ? item : throw new InvalidOperationException($"{typeof(T).Name} not found: {id}");
    }

    public static CardData Card(string id) => Find<CardData>(id);

    /// <summary>이름으로 카드를 찾는다. 원작 카드 이름은 게임 안에서 겹치지 않는다.</summary>
    public static CardData CardNamed(string name) =>
        GameLoad.Instance.DataBase.AllData.OfType<CardData>().FirstOrDefault(c => c.name == name) ?? throw new InvalidOperationException("Card not found: " + name);

    /// <summary>
    /// 빈 객체를 만들면 게임이 비어 있지 않다고 가정하는 배열이 null이 된다. 그래서 같은 종류의 원작 데이터를 복제한다.
    /// id는 저장 파일에 남으므로 한번 배포한 뒤에는 바꾸면 안 된다.
    /// </summary>
    public static T Clone<T>(T model, string id, string name) where T : UniqueIDScriptable
    {
        var copy = UnityEngine.Object.Instantiate(model);
        copy.hideFlags = HideFlags.DontUnloadUnusedAsset;
        copy.name = name;
        copy.UniqueID = id;
        return copy;
    }

    public static CardData CloneCard(CardData model, string id, string name, Sprite image = null)
    {
        var card = Clone(model, id, name);
        card.CardName = Text(name + "_CardName", name);
        card.CardDescription = Text(name + "_CardDescription");
        if (image) card.CardImage = image;
        return card;
    }

    public static void Register(UniqueIDScriptable item)
    {
        item.Init();
        GameLoad.Instance.DataBase.AllData.Add(item);
    }

    public static LocalizedString Text(string key, string fallback = "") =>
        new LocalizedString { LocalizationKey = key, DefaultText = fallback };

    public static GameStat Stat(string name) => ByName<GameStat>(name);

    public static T ByName<T>(string name) where T : UnityEngine.Object
    {
        var item = Resources.FindObjectsOfTypeAll<T>().FirstOrDefault(o => o.name == name);
        return item ? item : throw new InvalidOperationException($"{typeof(T).Name} not found: {name}");
    }

    public static StatModifier Value(string stat, float amount) =>
        new StatModifier { Stat = Stat(stat), ValueModifier = new Vector2(amount, amount) };

    public static StatModifier Rate(string stat, float perTick) =>
        new StatModifier { Stat = Stat(stat), RateModifier = new Vector2(perTick, perTick) };

    /// <summary>카드 한 장이 나오는 행동 결과. DroppedCards는 private이라 리플렉션으로 넣는다.</summary>
    public static CardsDropCollection[] Drops(CardData card)
    {
        var drop = new CardsDropCollection { CollectionName = card.name, CollectionWeight = 1 };
        AccessTools.Field(typeof(CardsDropCollection), "DroppedCards")
            .SetValue(drop, new[] { new CardDrop(card, new Vector2Int(1, 1)) });
        return new[] { drop };
    }

    /// <summary>그림의 가로 폭을 원작 그림(like)과 같은 크기로 보이게 맞춘다.</summary>
    public static Sprite LoadSprite(string file, Sprite like)
    {
        var name = Path.GetFileName(file);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp };
        texture.LoadImage(File.ReadAllBytes(Path.Combine(Plugin.Folder, "Images", file + ".png")), true);
        var ppu = like.pixelsPerUnit * texture.width / like.rect.width;
        var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
        sprite.name = name;
        return sprite;
    }
}
