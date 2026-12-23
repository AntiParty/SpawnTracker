using System;
using Assets.Scripts.Inventory__Items__Pickups.Chests;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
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
            VERSION = "0.6.0";

        public static ManualLogSource log;

        public override void Load()
        {
            log = Log;
            AddComponent<ChestOverlay>();
            log.LogInfo($"{MODNAME} v{VERSION} by {AUTHOR} loaded");
        }
    }

    public readonly record struct SpawnCount(int Used, int Total)
    {
        public int Remaining => Math.Max(0, Total - Used);

        // The game keeps a spawned/used counter per interactable type and clears
        // them before each stage is generated, so nothing has to be patched.
        public static SpawnCount Read(string debugName)
        {
            var counters = InteractablesStatus.interactablesByName;
            if (counters == null || debugName == null || !counters.ContainsKey(debugName))
                return default;

            var counter = counters[debugName];
            return new SpawnCount(counter.numUsed, counter.numTotal);
        }
    }

    public readonly record struct SpawnCounts(SpawnCount Chests, SpawnCount ShadyGuys, SpawnCount Shrines, SpawnCount Moais)
    {
        public bool Any => Chests.Total > 0 || ShadyGuys.Total > 0 || Shrines.Total > 0 || Moais.Total > 0;

        public static SpawnCounts Read()
        {
            // Only show counts while a run is active.
            var game = GameManager.Instance;
            if (game == null || game.isGameOver)
                return default;

            return new SpawnCounts(
                SpawnCount.Read(InteractableChest.debugName),
                SpawnCount.Read(InteractableShadyGuy.debugName),
                SpawnCount.Read(ChargeShrine.debugName),
                SpawnCount.Read(InteractableShrineMoai.debugName));
        }
    }

    public class ChestOverlay : MonoBehaviour
    {
        private const float RefreshSeconds = 0.25f;

        private SpawnCounts counts;
        private TextMeshProUGUI text;
        private float nextRefresh;
        private bool failed;

        public ChestOverlay(IntPtr ptr) : base(ptr) { }

        private void Update()
        {
            if (failed || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshSeconds;

            try
            {
                Refresh();
            }
            catch (Exception ex)
            {
                // Most likely a game update changed the counters or HUD: log once and hide.
                failed = true;
                Plugin.log.LogError($"Overlay disabled: {ex}");
                if (text != null) text.gameObject.SetActive(false);
            }
        }

        [HideFromIl2Cpp]
        private void Refresh()
        {
            var latest = SpawnCounts.Read();
            var changed = latest != counts;
            counts = latest;

            // The HUD is rebuilt with every stage, taking the text with it.
            if (text == null)
            {
                if (!counts.Any) return;
                text = CreateText();
                if (text == null) return;
                changed = true;
            }

            if (!changed) return;

            text.gameObject.SetActive(counts.Any);
            if (!counts.Any) return;

            text.text =
                $"Chests {counts.Chests.Remaining}/{counts.Chests.Total}\n" +
                $"Shady Guys {counts.ShadyGuys.Used}/{counts.ShadyGuys.Total}\n" +
                $"Shrines {counts.Shrines.Remaining}/{counts.Shrines.Total}\n" +
                $"Moais {counts.Moais.Used}/{counts.Moais.Total}";

            Plugin.log.LogInfo(
                $"Used/total: Chests {counts.Chests.Used}/{counts.Chests.Total}, " +
                $"ShadyGuys {counts.ShadyGuys.Used}/{counts.ShadyGuys.Total}, " +
                $"Shrines {counts.Shrines.Used}/{counts.Shrines.Total}, " +
                $"Moai {counts.Moais.Used}/{counts.Moais.Total}");
        }

        // Clones the kill counter so the font, material and scaling are the game's own.
        // Returns null while the HUD does not exist yet.
        [HideFromIl2Cpp]
        private static TextMeshProUGUI CreateText()
        {
            var ui = UiManager.Instance;
            if (ui == null || ui.hud == null) return null;

            var counter = ui.hud.GetComponentInChildren<KillsAndGoldCounter>(true);
            if (counter == null || counter.t_kills == null) return null;

            var clone = Instantiate(counter.t_kills.gameObject, ui.hud.transform);
            clone.name = "SpawnTracker";

            // Bottom-left, in the HUD's 1920x1080 units: lined up with the counters at the
            // top-left, and above the item rows and the chat box.
            var rect = clone.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(20, 310);
            rect.sizeDelta = new Vector2(400, 140);

            var label = clone.GetComponent<TextMeshProUGUI>();
            label.enableAutoSizing = false;
            label.fontSize = 28;
            label.enableWordWrapping = false;
            label.alignment = TextAlignmentOptions.BottomLeft;
            label.raycastTarget = false;
            return label;
        }
    }
}
