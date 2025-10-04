using Assets.Scripts.Inventory__Items__Pickups.Interactables;
using Assets.Scripts.Saves___Serialization.Progression.Stats;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using Il2CppInterop.Runtime.Injection;

namespace MEGABONK_SIMPLE_MOD
{
    [BepInPlugin(GUID, MODNAME, VERSION)]
    public class Plugin : BasePlugin
    {
        public const string
            MODNAME = "SpawnLogger",
            AUTHOR = "Antiparty",
            GUID = AUTHOR + "_" + MODNAME,
            VERSION = "0.4.2";

        public Plugin() => log = Log;

        public override void Load()
        {
            log.LogInfo($"Loading {MODNAME} v{VERSION} by {AUTHOR}");

            var harmony = new Harmony(GUID);
            harmony.PatchAll();

            log.LogInfo($"{MODNAME} loaded successfully!");
        }

        public static ManualLogSource log;
        public static bool disableTracker; // disables tracking outside of rounds
    }

    // --- Static Chest Tracker ---
    public static class ChestTracker
    {
        public static int totalChests = 0;
        public static int unopenedChests = 0;

        public static void Reset()
        {
            totalChests = 0;
            unopenedChests = 0;
        }
    }

    // --- GUI Overlay for unopened chests ---
    public class ChestOverlay : MonoBehaviour
    {
        private GUIStyle style;
        private Rect boxRect;

        void Start()
        {
            style = new GUIStyle { fontSize = 16, normal = { textColor = Color.yellow } };
            boxRect = new Rect(10, Screen.height * 0.8f, 220, 50);
        }

        void OnGUI()
        {
            if (Plugin.disableTracker || ChestTracker.totalChests == 0) return;

            GUI.Label(new Rect(boxRect.x + 10, boxRect.y + 5, 200, 20),
                $"Total spawned: {ChestTracker.totalChests}", style);
            GUI.Label(new Rect(boxRect.x + 10, boxRect.y + 25, 200, 20),
                $"Unopened: {ChestTracker.unopenedChests}", style);
        }
    }

    // --- Harmony patches for SpawnInteractables ---
    [HarmonyPatch(typeof(SpawnInteractables))]
    public static class SpawnInteractablesPatches
    {
        private static bool overlaySpawned = false;

        [HarmonyPostfix]
        [HarmonyPatch("SpawnChests")]
        public static void Postfix_SpawnChests(SpawnInteractables __instance)
        {
            if (Plugin.disableTracker) return;

            ChestTracker.totalChests += __instance.numChests;
            ChestTracker.unopenedChests += __instance.numChests;
            Plugin.log.LogInfo($"[SpawnLogger] Chests spawned: {__instance.numChests}");

            if (!overlaySpawned)
            {
                overlaySpawned = true;
                ClassInjector.RegisterTypeInIl2Cpp<ChestOverlay>();
                var go = new GameObject("ChestOverlay");
                Object.DontDestroyOnLoad(go);
                go.AddComponent<ChestOverlay>();
                Plugin.log.LogInfo("[SpawnLogger] Chest overlay GUI spawned.");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("SpawnShrines")]
        public static void Postfix_SpawnShrines(SpawnInteractables __instance)
        {
            if (Plugin.disableTracker) return;
            Plugin.log.LogInfo($"[SpawnLogger] Shrines spawned: {__instance.numShrines}");
        }

        [HarmonyPostfix]
        [HarmonyPatch("SpawnShit")]
        public static void Postfix_SpawnShit(SpawnInteractables __instance)
        {
            if (Plugin.disableTracker) return;
            Plugin.log.LogInfo(
                $"[SpawnLogger] Totals -> Chests: {__instance.numChests}, Shrines: {__instance.numShrines}, Rails: {__instance.numRails}"
            );
        }
    }

    // --- Harmony patches for TrackStats to track chests being opened ---
    [HarmonyPatch(typeof(TrackStats))]
    public static class TrackStatsPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(TrackStats.OnChestOpened))]
        public static void Postfix_OnChestOpened()
        {
            if (Plugin.disableTracker) return;

            ChestTracker.unopenedChests = Mathf.Max(0, ChestTracker.unopenedChests - 1);
            Plugin.log.LogInfo($"[ChestTracker] Chest opened! Remaining unopened: {ChestTracker.unopenedChests}");
        }
    }

    // --- Harmony patches for InteractableShadyGuy ---
    [HarmonyPatch(typeof(InteractableShadyGuy))]
    public static class ShadyGuyPatches
    {
        private static int totalShadyGuys = 0;
        private static int interactedShadyGuys = 0;

        [HarmonyPostfix]
        [HarmonyPatch("Start")]
        public static void Postfix_Start(InteractableShadyGuy __instance)
        {
            if (Plugin.disableTracker) return;

            totalShadyGuys++;
            Plugin.log.LogInfo(
                $"[ShadyGuy] Spawned new ShadyGuy (Total: {totalShadyGuys}) | Rarity: {__instance.rarity}"
            );
        }

        [HarmonyPostfix]
        [HarmonyPatch("Interact")]
        public static void Postfix_Interact(InteractableShadyGuy __instance, ref bool __result)
        {
            if (Plugin.disableTracker || !__result) return;

            interactedShadyGuys++;
            Plugin.log.LogInfo(
                $"[ShadyGuy] Interacted with ShadyGuy! (Interacted: {interactedShadyGuys}/{totalShadyGuys})"
            );
        }

        [HarmonyPostfix]
        [HarmonyPatch("Disappear")]
        public static void Postfix_Disappear(InteractableShadyGuy __instance)
        {
            if (Plugin.disableTracker) return;

            Plugin.log.LogInfo($"[ShadyGuy] A ShadyGuy has disappeared (Rarity: {__instance.rarity})");
        }
    }

    // --- Round Start/End Hooks ---
    [HarmonyPatch(typeof(GameManager), "StartPlaying")]
    public static class Patch_GameManager_StartPlaying
    {
        private static void Postfix()
        {
            // Enable tracking for the current round
            Plugin.disableTracker = false;
            Plugin.log.LogInfo("[SpawnLogger] Round started: Tracking enabled.");
        }
    }

    [HarmonyPatch(typeof(GameManager), "OnDied")]
    public static class Patch_GameManager_OnDied
    {
        private static void Postfix()
        {
            // Disable tracking and reset counters for the next round
            Plugin.disableTracker = true;
            ChestTracker.Reset();
            Plugin.log.LogInfo("[SpawnLogger] Round ended: Tracking paused and counters reset.");
        }
    }
}
