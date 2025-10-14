using Assets.Scripts.Saves___Serialization.Progression.Stats;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using UnityEngine;

namespace MEGABONK_SIMPLE_MOD
{
    [BepInPlugin(GUID, MODNAME, VERSION)]
    public class Plugin : BasePlugin
    {
        public const string
            MODNAME = "SpawnLogger",
            AUTHOR = "Antiparty",
            GUID = AUTHOR + "_" + MODNAME,
            VERSION = "0.5.3";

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



    public static class OverlayManager
    {
        public static GameObject overlayObject;

        public static void CreateOverlay()
        {
            if (overlayObject != null)
            {
                overlayObject.SetActive(true); // Show if hidden
                return;
            }

            ClassInjector.RegisterTypeInIl2Cpp<ChestOverlay>();
            overlayObject = new GameObject("ChestOverlay");
            UnityEngine.Object.DontDestroyOnLoad(overlayObject);
            overlayObject.AddComponent<ChestOverlay>();
            Plugin.log.LogInfo("[OverlayManager] Created overlay GUI");

        }
        public static void HideOverlay()
        {
            if (overlayObject != null)
            {
                overlayObject.SetActive(false); // Just hide, don’t destroy
                Plugin.log.LogInfo("[OverlayManager] Overlay hidden.");
            }
        }

        public static void DestroyOverlay()
        {
            if (overlayObject != null)
            {
                UnityEngine.Object.DestroyImmediate(overlayObject);
                overlayObject = null;
            }
        }
        public static void SafeCleanup()
        {
            try
            {
                HideOverlay(); // Hide instead of destroy

                ChestTracker.Reset();
                ShadyGuyTracker.Reset();
                ChargeShrineTracker.Reset();
                MoaiTracker.Reset();

                Plugin.disableTracker = true;
                ChargeShrineTracker.IsRoundActive = false;
                GameManagerPatches.roundStarted = false;

                Plugin.log.LogInfo("[OverlayManager] All trackers reset and overlay hidden.");
            }
            catch (System.Exception ex)
            {
                Plugin.log.LogError($"[OverlayManager] SafeCleanup failed: {ex}");
            }
        }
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
        public static int disappeared = 0;

        public static void Reset()
        {
            total = 0;
            interacted = 0;
            disappeared = 0;
        }
    }

    // --- Static ChargeShrine Tracker ---
    public static class ChargeShrineTracker
    {
        public static int ActiveShrineCount = 0;
        public static bool IsRoundActive = false;
        public static int interacted = 0;
        public static int total = 0;

        public static void Reset()
        {
            ActiveShrineCount = 0;
            interacted = 0;
        }
    }

    public static class MoaiTracker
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



            GUI.BeginGroup(boxRect, GUIContent.none, boxStyle);
            try
            {
                DrawShadowedLabel(new Rect(10, 8, 230, 25), $"Chests: {ChestTracker.unopenedChests}/{ChestTracker.totalChests}");
                DrawShadowedLabel(new Rect(10, 32, 230, 25), $"ShadyGuys: {ShadyGuyTracker.disappeared}/{ShadyGuyTracker.total}");
                DrawShadowedLabel(new Rect(10, 56, 230, 25), $"Shrines: {ChargeShrineTracker.ActiveShrineCount}/{ChargeShrineTracker.total}");
                DrawShadowedLabel(new Rect(10, 80, 230, 25), $"Moai: {MoaiTracker.interacted}/{MoaiTracker.total}");

                if (ChestTracker.totalChests == 0 && ShadyGuyTracker.total == 0 && ChargeShrineTracker.ActiveShrineCount == 0)
                    DrawShadowedLabel(new Rect(10, 80, 230, 25), "Waiting for spawns...");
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
            boxRect = new Rect(10, Screen.height * 0.8f, 250, 130);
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

        private void OnDisable()
        {
            OverlayManager.SafeCleanup();
        }

        private void OnDestroy()
        {
            OverlayManager.SafeCleanup();
        }
    }

    [HarmonyPatch(typeof(InteractableShrineMoai))]
    public static class MoaiPatches
    {
        // Patch Interact() to listen when a player uses the Moai Shrine
        [HarmonyPostfix]
        [HarmonyPatch(nameof(InteractableShrineMoai.Interact))]
        public static void Postfix_Interact(InteractableShrineMoai __instance, ref bool __result)
        {
            // Only count if the shrine was actually interacted with successfully
            if ((Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) || !__result)
                return;

            MoaiTracker.interacted++;
            Plugin.log.LogInfo($"[Moai] Interacted with Moai Shrine! ({MoaiTracker.interacted}/{MoaiTracker.total})");
        }
    }

    [HarmonyPatch]
    public static class MoaiSpawnPatch
    {
        private static System.Reflection.MethodBase TargetMethod()
        {
            // The Moai shrines are usually spawned by SpawnInteractables.SpawnShrines
            // If you want to count them individually, this hook will cover all spawn events.
            return AccessTools.Method(typeof(SpawnInteractables), "SpawnShrines");
        }

        private static void Postfix()
        {
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive)
                return;

            MoaiTracker.total++;
            Plugin.log.LogInfo($"[Moai] Spawned a Moai Shrine! (Total: {MoaiTracker.total})");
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
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;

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
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;
            Plugin.log.LogInfo($"[SpawnLogger] Shrines spawned: {__instance.numShrines}");
        }

        [HarmonyPostfix]
        [HarmonyPatch("SpawnShit")]
        public static void Postfix_SpawnShit(SpawnInteractables __instance)
        {
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;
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
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;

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
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;

            ShadyGuyTracker.total++;
            Plugin.log.LogInfo($"[ShadyGuy] Spawned new ShadyGuy (Total: {ShadyGuyTracker.total})");
        }

        [HarmonyPostfix]
        [HarmonyPatch("Interact")]
        public static void Postfix_Interact(InteractableShadyGuy __instance, ref bool __result)
        {
            if ((Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) || !__result) return;

            ShadyGuyTracker.interacted++;
            Plugin.log.LogInfo($"[ShadyGuy] Interacted with ShadyGuy! ({ShadyGuyTracker.interacted}/{ShadyGuyTracker.total})");
        }

        [HarmonyPostfix]
        [HarmonyPatch("Disappear")]
        public static void Postfix_Disappear(InteractableShadyGuy __instance)
        {
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;
            Plugin.log.LogInfo($"[ShadyGuy] A ShadyGuy disappeared (Rarity: {__instance.rarity})");
            ShadyGuyTracker.disappeared++;
        }
    }

    // --- ChargeShrine Patches ---
    [HarmonyPatch]
    public static class ChargeShrineStartPatch
    {
        private static System.Reflection.MethodBase TargetMethod()
        {
            System.Type type = AccessTools.TypeByName("ChargeShrine");
            return AccessTools.Method(type, "Start", null, null);
        }

        private static void Postfix()
        {
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;

            ChargeShrineTracker.ActiveShrineCount++;
            ChargeShrineTracker.total++;
            Plugin.log.LogInfo($"[ShrineTracker] A Charge Shrine was counted! Total Shrines: {ChargeShrineTracker.ActiveShrineCount}");
        }
    }

    [HarmonyPatch]
    public static class ChargeShrineCompletePatch
    {
        private static System.Reflection.MethodBase TargetMethod()
        {
            System.Type type = AccessTools.TypeByName("ChargeShrine");
            return AccessTools.Method(type, "Complete", null, null);
        }

        private static void Postfix()
        {
            if (Plugin.disableTracker && !ChargeShrineTracker.IsRoundActive) return;

            ChargeShrineTracker.ActiveShrineCount = Mathf.Max(0, ChargeShrineTracker.ActiveShrineCount - 1);
            Plugin.log.LogInfo($"[ShrineTracker] A Charge Shrine was completed! Remaining: {ChargeShrineTracker.ActiveShrineCount}");
        }
    }

    // --- Round Start Hooks ---
    [HarmonyPatch(typeof(GameManager))]
    public static class GameManagerPatches
    {
        public static bool roundStarted = false;

        [HarmonyPostfix]
        [HarmonyPatch("StartPlaying")]
        public static void Postfix_StartPlaying()
        {
            if (!roundStarted)
            {
                ResetAllTrackers();
                Plugin.disableTracker = false;
                ChargeShrineTracker.IsRoundActive = true;
                roundStarted = true;
                Plugin.log.LogInfo("[SpawnLogger] Round started via StartPlaying: Tracking enabled.");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("TryInit")]
        public static void Postfix_TryInit()
        {
            if (!roundStarted)
            {
                ResetAllTrackers();
                Plugin.disableTracker = false;
                ChargeShrineTracker.IsRoundActive = true;
                roundStarted = true;
                Plugin.log.LogInfo("[SpawnLogger] Round started via TryInit: Tracking enabled.");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch("CreateInstances")]
        public static void Postfix_CreateInstances()
        {
            if (!roundStarted)
            {
                ResetAllTrackers();
                Plugin.disableTracker = false;
                ChargeShrineTracker.IsRoundActive = true;
                roundStarted = true;
                Plugin.log.LogInfo("[SpawnLogger] Round started via CreateInstances: Tracking enabled.");
            }
        }

        private static void ResetAllTrackers()
        {
            ChestTracker.Reset();
            ShadyGuyTracker.Reset();
            ChargeShrineTracker.Reset();
        }
    }

    // --- Round End Hooks ---
    [HarmonyPatch(typeof(GameManager), "OnDied")]
    public static class Patch_GameManager_OnDied
    {
        private static void Postfix()
        {
            Plugin.disableTracker = true;
            ChargeShrineTracker.IsRoundActive = false;
            ChestTracker.Reset();
            ShadyGuyTracker.Reset();
            ChargeShrineTracker.Reset();

            // Reset the round started flag
            GameManagerPatches.roundStarted = false;

            Plugin.log.LogInfo("[SpawnLogger] Player died: Tracking paused and counters reset.");
        }
    }

    [HarmonyPatch(typeof(GameManager), "OnDestroy")]
    public static class Patch_GameManager_OnDestroy
    {
        private static void Postfix()
        {
            Plugin.log.LogInfo("[SpawnLogger] GameManager destroyed — hiding overlay and resetting trackers.");
            OverlayManager.SafeCleanup();
        }
    }

    // --- Additional patch for stage/level changes ---
    [HarmonyPatch]
    public static class SpawnPlayerPortal_StartPortal
    {
        private static System.Reflection.MethodBase TargetMethod()
        {
            System.Type type = AccessTools.TypeByName("SpawnPlayerPortal");
            return AccessTools.Method(type, "StartPortal", null, null);
        }

        private static void Postfix()
        {
            // Reset for new stage/level
            //ChargeShrineTracker.ActiveShrineCount = 0;
            ChargeShrineTracker.IsRoundActive = true;
            Plugin.disableTracker = false;

            // Reset the round started flag
            GameManagerPatches.roundStarted = true;

            Plugin.log.LogInfo("[SpawnLogger] Stage Start/Next Stage/Restart Stage: Shrines reset, tracking enabled.");
        }
    }
}