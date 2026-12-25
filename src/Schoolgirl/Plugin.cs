using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace Schoolgirl;

[BepInPlugin("115dkk.Schoolgirl", "Schoolgirl", "0.2.9")]
public class Plugin : BaseUnityPlugin
{
    internal static ManualLogSource Log;
    internal static string Folder;

    private void Awake()
    {
        Log = Logger;
        Folder = Path.GetDirectoryName(Info.Location);
        var harmony = new Harmony("115dkk.Schoolgirl");
        ModLanguage.Init(harmony, Folder);
        harmony.PatchAll(typeof(Plugin));
        harmony.PatchAll(typeof(PrimitiveLook));
        harmony.PatchAll(typeof(Journal));
        harmony.PatchAll(typeof(Parachute));
        harmony.PatchAll(typeof(RiceCulture));
        harmony.PatchAll(typeof(Content.ColaInPocket));
    }

    // 카드 데이터가 모두 등록된 뒤, 메인 메뉴가 뜨기 전에 불린다.
    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    [HarmonyPatch(typeof(GameLoad), nameof(GameLoad.LoadGameFilesData))]
    private static void AfterDataLoaded()
    {
        try
        {
            Content.Install();
        }
        catch (Exception e)
        {
            Log.LogError(e);
        }
    }
}
