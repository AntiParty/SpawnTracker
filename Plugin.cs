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
            VERSION = "0.4.3";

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

    // --- Static ShadyGuy Tracker ---
    public static class ShadyGuyTracker
    {
        public static int total = 0;
        public static int interacted = 0;

        public static void Reset()
        {
            total = 0;
            interacted = 0;
        }
    }

    // --- GUI Overlay ---
    public class ChestOverlay : MonoBehaviour
    {
        private GUIStyle textStyle;
        private GUIStyle boxStyle;
        private Rect boxRect;
        private Texture2D bgTex;
        private bool stylesReady = false;

        void OnGUI()
        {
            if (!stylesReady)
            {
                SetupStyles();
                stylesReady = true;
            }

            if (Plugin.disableTracker)
                return;

            GUI.BeginGroup(boxRect, GUIContent.none, boxStyle);
            try
            {
                DrawShadowedLabel(new Rect(10, 8, 230, 25), $"Chests: {ChestTracker.unopenedChests}/{ChestTracker.totalChests}");
                DrawShadowedLabel(new Rect(10, 32, 230, 25), $"ShadyGuys: {ShadyGuyTracker.interacted}/{ShadyGuyTracker.total}");

                if (ChestTracker.totalChests == 0 && ShadyGuyTracker.total == 0)
                    DrawShadowedLabel(new Rect(10, 56, 230, 25), "Waiting for spawns...");
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private void SetupStyles()
        {
            // Text style
            textStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 20,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft
            };
            textStyle.normal.textColor = Color.white;

            // Background box (semi-transparent black)
            bgTex = new Texture2D(1, 1);
            bgTex.SetPixel(0, 0, new Color(0, 0, 0, 0.5f));
            bgTex.Apply();

            boxStyle = new GUIStyle(GUI.skin.box);
            boxStyle.normal.background = bgTex;
            boxStyle.border = new RectOffset(); // ← use default constructor
            boxStyle.border.left = 6;
            boxStyle.border.right = 6;
            boxStyle.border.top = 6;
            boxStyle.border.bottom = 6;

            // Position bottom-left
            boxRect = new Rect(10, Screen.height * 0.8f, 250, 70);
        }

        private void DrawShadowedLabel(Rect position, string text)
        {
            if (textStyle == null) return;

            // Shadow
            Color originalColor = textStyle.normal.textColor;
            textStyle.normal.textColor = Color.black;
            GUI.Label(new Rect(position.x + 2, position.y + 2, position.width, position.height), text, textStyle);

            // Main text
            textStyle.normal.textColor = originalColor;
            GUI.Label(position, text, textStyle);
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

            // Spawn overlay once
            if (!overlaySpawned || GameObject.FindObjectOfType<ChestOverlay>() == null)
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
            Plugin.log.LogInfo($"[SpawnLogger] Totals -> Chests: {__instance.numChests}, Shrines: {__instance.numShrines}, Rails: {__instance.numRails}");
        }
    }

    // --- Harmony patch for TrackStats (chests opened) ---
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
        [HarmonyPostfix]
        [HarmonyPatch("Start")]
        public static void Postfix_Start(InteractableShadyGuy __instance)
        {
            if (Plugin.disableTracker) return;

            ShadyGuyTracker.total++;
            Plugin.log.LogInfo($"[ShadyGuy] Spawned new ShadyGuy (Total: {ShadyGuyTracker.total}) | Rarity: {__instance.rarity}");
        }

        [HarmonyPostfix]
        [HarmonyPatch("Interact")]
        public static void Postfix_Interact(InteractableShadyGuy __instance, ref bool __result)
        {
            if (Plugin.disableTracker || !__result) return;

            ShadyGuyTracker.interacted++;
            Plugin.log.LogInfo($"[ShadyGuy] Interacted with ShadyGuy! ({ShadyGuyTracker.interacted}/{ShadyGuyTracker.total})");
        }

        [HarmonyPostfix]
        [HarmonyPatch("Disappear")]
        public static void Postfix_Disappear(InteractableShadyGuy __instance)
        {
            if (Plugin.disableTracker) return;
            Plugin.log.LogInfo($"[ShadyGuy] A ShadyGuy disappeared (Rarity: {__instance.rarity})");
        }
    }

    // --- Round Start/End Hooks ---
    public static class Patch_GameManager_StartPlaying
    {
        internal static bool firstStartHandled = false; // shared flag between patches

        private static void Postfix()
        {
            // Only reset at the start of a *new* session, not mid-load
            if (!firstStartHandled)
            {
                ChestTracker.Reset();
                ShadyGuyTracker.Reset();
                Plugin.log.LogInfo("[SpawnLogger] Round initialized: Counters reset once.");
                firstStartHandled = true;
            }

            Plugin.disableTracker = false;
            Plugin.log.LogInfo("[SpawnLogger] Round started: Tracking enabled.");
        }
    }

    [HarmonyPatch(typeof(GameManager), "OnDied")]
    public static class Patch_GameManager_OnDied
    {
        private static void Postfix()
        {
            Plugin.disableTracker = true;
            ChestTracker.Reset();
            ShadyGuyTracker.Reset();

            // Allow reset again when a new round starts
            Patch_GameManager_StartPlaying.firstStartHandled = false;

            Plugin.log.LogInfo("[SpawnLogger] Round ended: Tracking paused and counters reset.");
        }
    }
}
