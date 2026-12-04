using System.Collections.Generic;
using System.Linq;
using System.Text;
using Leaving.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

namespace Leaving.Diagnostics
{
    /// <summary>
    /// TEMPORARY: traces input state to the Player.log so control problems in a build can be pinned down.
    /// Logs only changes: focus, devices, scene loads, time scale, player movement lock, UI selection, the state of
    /// the player's actions, every button press, what a click lands on, and the frame rate every few seconds.
    /// Every line starts with [InputTrace]. Remove once the cause is found.
    /// </summary>
    public class InputTrace : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("InputTrace");
            DontDestroyOnLoad(go);
            go.AddComponent<InputTrace>();
        }

        static void Log(string text) => Debug.Log($"[InputTrace] f{Time.frameCount} t{Time.unscaledTime:0.00} {text}");

        float lastTimeScale = -1f;
        string lastMovement = "", lastSelected = "", lastActions = "", lastEventSystem = "";
        float fpsSince;
        int fpsFrames;

        void Awake()
        {
            Log($"start: focused {Application.isFocused}, runInBackground {Application.runInBackground}, " +
                $"background behaviour {InputSystem.settings.backgroundBehavior}, update mode {InputSystem.settings.updateMode}, " +
                $"vSync {QualitySettings.vSyncCount}, target fps {Application.targetFrameRate}");
            LogDevices("devices at start");
            InputSystem.onDeviceChange += (device, change) => Log($"device {change}: {Describe(device)}");
            InputSystem.onAnyButtonPress.Call(control => Log($"press {control.path}"));
            SceneManager.sceneLoaded += (scene, mode) => Log($"scene loaded {scene.name} ({mode})");
            Application.focusChanged += focused => Log($"focus {focused}");
        }

        static string Describe(InputDevice d) =>
            $"{d.name} ({d.layout}) id {d.deviceId} enabled {d.enabled} canRunInBackground {d.canRunInBackground}";

        static void LogDevices(string title)
        {
            var text = new StringBuilder(title + ":");
            foreach (InputDevice d in InputSystem.devices)
                text.Append("\n    ").Append(Describe(d));
            Log(text.ToString());
        }

        void Update()
        {
            if (!Mathf.Approximately(Time.timeScale, lastTimeScale))
            {
                lastTimeScale = Time.timeScale;
                Log($"timeScale {lastTimeScale}");
            }

            var player = FindAnyObjectByType<PlayerMovement>();
            string movement = player == null ? "no player" : $"MovementEnabled {player.MovementEnabled}";
            if (movement != lastMovement)
            {
                lastMovement = movement;
                Log(movement);
            }

            string eventSystems = string.Join(", ", FindObjectsByType<EventSystem>()
                .Select(e => $"{e.name}{(e == EventSystem.current ? "*" : "")}{(e.isActiveAndEnabled ? "" : "(off)")}"));
            if (eventSystems != lastEventSystem)
            {
                lastEventSystem = eventSystems;
                Log($"event systems: {(eventSystems.Length == 0 ? "none" : eventSystems)}");
            }

            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            string selectedName = selected == null ? "nothing" : selected.name;
            if (selectedName != lastSelected)
            {
                lastSelected = selectedName;
                Log($"UI selected {selectedName}");
            }

            string actions = DescribeActions();
            if (actions != lastActions)
            {
                lastActions = actions;
                Log($"actions: {actions}");
            }

            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                LogClick(Mouse.current.position.ReadValue());

            fpsFrames++;
            if (Time.unscaledTime - fpsSince > 5f)
            {
                Log($"fps {fpsFrames / (Time.unscaledTime - fpsSince):0}");
                fpsSince = Time.unscaledTime;
                fpsFrames = 0;
            }
        }

        static string DescribeActions()
        {
            var parts = new List<string>();
            foreach (InputAction action in InputSystem.ListEnabledActions())
                parts.Add($"{action.actionMap?.asset?.name}/{action.actionMap?.name}/{action.name}");
            parts.Sort();
            return $"{parts.Count} enabled [{string.Join(", ", parts)}]";
        }

        static readonly List<RaycastResult> hits = new List<RaycastResult>();

        static void LogClick(Vector2 position)
        {
            if (EventSystem.current == null)
            {
                Log($"click at {position}: no EventSystem");
                return;
            }
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            Log($"click at {position}: " + (hits.Count == 0 ? "hits nothing" :
                string.Join(" > ", hits.Take(4).Select(h => $"{h.gameObject.name} (canvas {h.gameObject.GetComponentInParent<Canvas>()?.rootCanvas.name})"))));
        }
    }
}
