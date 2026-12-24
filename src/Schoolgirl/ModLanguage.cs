using System.Collections.Generic;
using System.IO;
using HarmonyLib;

/// <summary>
/// 모드 폴더의 lang/*.csv(키,문구)를 게임의 번역 사전에 넣는다.
/// 게임이 언어를 바꿀 때마다 사전을 비우므로 그때마다 다시 넣는다.
/// </summary>
internal static class ModLanguage
{
    private static readonly AccessTools.FieldRef<Dictionary<string, string>> CurrentTexts =
        AccessTools.StaticFieldRefAccess<Dictionary<string, string>>(AccessTools.Field(typeof(LocalizationManager), "CurrentTexts"));

    private static string folder;

    public static void Init(Harmony harmony, string modFolder)
    {
        folder = Path.Combine(modFolder, "lang");
        harmony.Patch(AccessTools.Method(typeof(LocalizationManager), nameof(LocalizationManager.LoadLanguage)),
            postfix: new HarmonyMethod(typeof(ModLanguage), nameof(Apply)));
    }

    public static void Apply()
    {
        ref var texts = ref CurrentTexts();
        if (texts == null) texts = new Dictionary<string, string>();
        Read("en.csv", texts);
        // 게임 데이터의 한국어 이름은 끝에 공백이 붙어 있다.
        switch (LocalizationManager.CurrentLanguageName.Trim())
        {
            case "한국어": Read("ko.csv", texts); break;
            case "简体中文": Read("zh.csv", texts); break;
        }
    }

    private static void Read(string file, Dictionary<string, string> texts)
    {
        var path = Path.Combine(folder, file);
        if (!File.Exists(path)) return;
        foreach (var line in File.ReadAllLines(path))
        {
            var comma = line.IndexOf(',');
            if (comma > 0) texts[line.Substring(0, comma).Trim()] = line.Substring(comma + 1).Trim().Replace("\\n", "\n");
        }
    }
}
