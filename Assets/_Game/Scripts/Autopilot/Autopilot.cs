#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Leaving.Core;
using Leaving.Minigames;
using Leaving.Minigames.LeafCatching;
using Leaving.Minigames.MoonBattle;
using Leaving.Minigames.StoneSkipping;
using Leaving.Minigames.TeaSteeping;
using Leaving.Player;
using Leaving.UI;
using Leaving.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Yarn.Unity;

namespace Leaving.Autopilot
{
    /// <summary>
    /// Plays the whole game by itself, for recording footage and as a smoke test (editor only). It works through a
    /// virtual keyboard and mouse added to the Input System, with the real ones switched off while it runs, so
    /// everything responds exactly as it would to a player: it walks to each thing in turn, talks to everyone,
    /// reads each line for a while before going on, picks choices (memories first, never the same one twice if it
    /// can help it), plays each minigame properly and goes to bed when the chapter is done.
    /// Started by Leaving > Record > Autoplay, which sets the session flag below. Progress goes to
    /// Library/Autopilot.log.
    /// </summary>
    public class Autopilot : MonoBehaviour
    {
        public const string SessionFlag = "Leaving.Autopilot";
        const string LogPath = "Library/Autopilot.log";

        Keyboard keyboard;
        Mouse mouse;
        readonly HashSet<Key> held = new HashSet<Key>();
        readonly List<InputDevice> switchedOff = new List<InputDevice>();
        readonly Dictionary<string, int> optionsPicked = new Dictionary<string, int>();
        Coroutine run;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (!UnityEditor.SessionState.GetBool(SessionFlag, false))
                return;
            var pilot = new GameObject("Autopilot").AddComponent<Autopilot>();
            DontDestroyOnLoad(pilot.gameObject);
        }

        InputSettings.EditorInputBehaviorInPlayMode oldEditorBehaviour;
        InputSettings.BackgroundBehavior oldBackground;

        void Awake()
        {
            File.WriteAllText(LogPath, $"STARTED {System.DateTime.Now:HH:mm:ss}\n");
            // The editor normally ignores keyboards unless the Game view has focus; the autopilot plays unwatched.
            oldEditorBehaviour = InputSystem.settings.editorInputBehaviorInPlayMode;
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            foreach (InputDevice device in InputSystem.devices.ToList())
                if (device is Keyboard || device is Mouse || device is Gamepad)
                {
                    InputSystem.DisableDevice(device);
                    switchedOff.Add(device);
                }
            keyboard = InputSystem.AddDevice<Keyboard>("AutopilotKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("AutopilotMouse");
            SceneManager.sceneLoaded += OnSceneLoaded;
            run = StartCoroutine(PlayScene());
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            InputSystem.settings.editorInputBehaviorInPlayMode = oldEditorBehaviour;
            InputSystem.settings.backgroundBehavior = oldBackground;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            foreach (InputDevice device in switchedOff)
                if (device.added)
                    InputSystem.EnableDevice(device);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (run != null)
                StopCoroutine(run);
            ReleaseAll();
            run = StartCoroutine(PlayScene());
        }

        static void Log(string text)
        {
            File.AppendAllText(LogPath, $"{System.DateTime.Now:HH:mm:ss} [{SceneManager.GetActiveScene().name}] {text}\n");
        }

        // ---------------------------------------------------------------- input

        void SetKeys()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(held.ToArray()));
        }

        void Hold(Key key) { if (held.Add(key)) SetKeys(); }
        void Release(Key key) { if (held.Remove(key)) SetKeys(); }
        void ReleaseAll() { held.Clear(); if (keyboard != null) SetKeys(); }

        IEnumerator Press(Key key)
        {
            Hold(key);
            yield return null;
            yield return null;
            Release(key);
            yield return null;
        }

        void PointMouse(Vector2 position, bool down)
        {
            var state = new MouseState { position = position };
            state = state.WithButton(MouseButton.Left, down);
            InputSystem.QueueStateEvent(mouse, state);
        }

        // ---------------------------------------------------------------- scenes

        IEnumerator PlayScene()
        {
            yield return new WaitForSeconds(1.5f);
            string scene = SceneManager.GetActiveScene().name;
            Log("scene start");
            if (scene == "MainMenu")
            {
                if (seenEpilogue)
                {
                    Log("FINISHED the game");
                    yield return new WaitForSeconds(4f);
                    UnityEditor.EditorApplication.ExitPlaymode();
                    yield break;
                }
                yield return StartNewGame();
                yield break;
            }
            if (scene == "Epilogue")
                seenEpilogue = true;
            yield return PlayChapter();
        }

        static bool seenEpilogue;

        IEnumerator StartNewGame()
        {
            yield return new WaitForSeconds(3f);
            Button newGame = FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Trim() == "New game"));
            if (newGame == null)
            {
                Log("no New game button; loading the prologue");
                SceneManager.LoadScene(MainMenu.NewGameScene);
                yield break;
            }
            EventSystem.current.SetSelectedGameObject(newGame.gameObject);
            yield return new WaitForSeconds(1.5f);
            ExecuteEvents.Execute(newGame.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
            Log("New game");
        }

        IEnumerator PlayChapter()
        {
            var manager = FindAnyObjectByType<AreaManager>();
            var chapter = FindAnyObjectByType<ChapterState>();
            var player = FindAnyObjectByType<PlayerMovement>();
            var done = new HashSet<Interactable>();
            var visitedAreas = new HashSet<Area>();

            // Whatever opens the scene (the prologue, a chapter's first lines) plays first.
            yield return WaitForQuiet();

            if (manager == null || player == null)
            {
                // A scene without walking: just keep reading until it moves on.
                while (true)
                    yield return WaitForQuiet();
            }

            for (int pass = 0; pass < 4; pass++)
            {
                visitedAreas.Clear();
                var queue = new List<Area> { manager.Current };
                while (queue.Count > 0)
                {
                    Area area = queue[0];
                    queue.RemoveAt(0);
                    if (visitedAreas.Contains(area))
                        continue;
                    if (manager.Current != area)
                        yield return TravelTo(manager, player, area);
                    if (manager.Current != area)
                        continue;
                    visitedAreas.Add(area);
                    Log($"pass {pass + 1}, area {area.name}");
                    yield return VisitArea(area, player, chapter, done, pass);
                    if (chapter != null && chapter.IsFinished)
                        break;
                    foreach (AreaExit exit in Exits(area))
                        if (!visitedAreas.Contains(exit.Target) && !queue.Contains(exit.Target))
                            queue.Add(exit.Target);
                }
                if (chapter == null || chapter.IsFinished)
                    break;
            }

            if (chapter != null && !chapter.IsFinished)
            {
                Log($"NOT FINISHED after four passes (dialogue {chapter.DialogueComplete}, minigame {chapter.MinigameComplete}); marking it done to go on");
                chapter.MarkDialogueComplete();
                chapter.MarkMinigameComplete();
            }

            // Bed (or, in the epilogue, whatever is left to say).
            Area bedroom = manager.Areas.FirstOrDefault(a => a.name == "Bedroom");
            if (bedroom != null)
            {
                if (manager.Current != bedroom)
                    yield return TravelTo(manager, player, bedroom);
                Interactable bed = Interactable.All.FirstOrDefault(i => i.YarnNode != null && i.YarnNode.EndsWith("_Bed"));
                if (bed != null)
                {
                    Log("going to bed");
                    yield return Use(bed, player);
                }
            }
            while (true)
                yield return WaitForQuiet();
        }

        static IEnumerable<AreaExit> Exits(Area area) =>
            area.GetComponentsInChildren<AreaExit>(true);

        IEnumerator VisitArea(Area area, PlayerMovement player, ChapterState chapter, HashSet<Interactable> done, int pass)
        {
            // Left to right or right to left, whichever end is nearer first.
            List<Interactable> things = Interactable.All
                .Where(i => i != null && i.transform.IsChildOf(area.transform) && i.GetComponent<AreaExit>() == null)
                .Where(i => i.YarnNode == null || !i.YarnNode.EndsWith("_Bed"))
                .ToList();
            float x = player.transform.position.x;
            bool rightward = things.Count == 0 || Mathf.Abs(x - things.Min(t => t.transform.position.x)) < Mathf.Abs(x - things.Max(t => t.transform.position.x));
            things = rightward ? things.OrderBy(t => t.transform.position.x).ToList() : things.OrderByDescending(t => t.transform.position.x).ToList();

            foreach (Interactable thing in things)
            {
                bool talker = thing.GetComponent<Speaker>() != null || thing.GetComponentInParent<Speaker>() != null;
                if (done.Contains(thing) && !(pass > 0 && talker))
                    continue;
                if (pass > 0 && !talker)
                    continue;
                Log($"use {thing.name} ({thing.Prompt}, {thing.YarnNode})");
                yield return Use(thing, player);
                done.Add(thing);
                if (chapter != null && chapter.IsFinished && pass > 0)
                    yield break;
            }
        }

        IEnumerator TravelTo(AreaManager manager, PlayerMovement player, Area target)
        {
            // Breadth-first over the exits.
            var previous = new Dictionary<Area, AreaExit>();
            var frontier = new Queue<Area>();
            frontier.Enqueue(manager.Current);
            previous[manager.Current] = null;
            while (frontier.Count > 0)
            {
                Area here = frontier.Dequeue();
                if (here == target)
                    break;
                foreach (AreaExit exit in Exits(here))
                    if (exit.Target != null && !previous.ContainsKey(exit.Target))
                    {
                        previous[exit.Target] = exit;
                        frontier.Enqueue(exit.Target);
                    }
            }
            if (!previous.ContainsKey(target))
            {
                Log($"no way to {target.name}");
                yield break;
            }
            var path = new List<AreaExit>();
            for (Area step = target; previous[step] != null; step = previous[step].GetComponentInParent<Area>())
                path.Insert(0, previous[step]);
            foreach (AreaExit exit in path)
            {
                Log($"travel to {exit.Target.name}");
                yield return Use(exit.GetComponent<Interactable>(), player);
                float deadline = Time.time + 8f;
                while ((manager.IsTravelling || manager.Current != exit.Target) && Time.time < deadline)
                    yield return null;
                yield return new WaitForSeconds(0.6f);
            }
        }

        // ---------------------------------------------------------------- walking and using things

        IEnumerator WalkTo(PlayerMovement player, float x)
        {
            float deadline = Time.time + 25f;
            float lastX = player.transform.position.x, stuckSince = Time.time;
            while (Time.time < deadline)
            {
                float dx = x - player.transform.position.x;
                if (Mathf.Abs(dx) < 0.18f)
                    break;
                Hold(dx > 0f ? Key.D : Key.A);
                Release(dx > 0f ? Key.A : Key.D);
                // Jump if walking has stopped making progress (a step, a kerb).
                if (Mathf.Abs(player.transform.position.x - lastX) > 0.05f)
                {
                    lastX = player.transform.position.x;
                    stuckSince = Time.time;
                }
                else if (Time.time - stuckSince > 0.6f)
                {
                    yield return Press(Key.Space);
                    stuckSince = Time.time;
                }
                yield return null;
            }
            Release(Key.A);
            Release(Key.D);
            yield return new WaitForSeconds(0.35f);
        }

        IEnumerator Use(Interactable thing, PlayerMovement player)
        {
            if (thing == null)
                yield break;
            yield return WaitForQuiet();
            yield return WalkTo(player, thing.transform.position.x);
            // Stand a moment at the prompt, the way a player reads it.
            yield return new WaitForSeconds(0.7f);
            yield return Press(Key.E);
            yield return new WaitForSeconds(0.5f);
            yield return WaitForQuiet();
        }

        // ---------------------------------------------------------------- dialogue and minigames

        /// <summary>Reads through any conversation, plays any minigame, and waits out fades, until all is still.</summary>
        IEnumerator WaitForQuiet()
        {
            float stillSince = Time.time;
            while (Time.time - stillSince < 1.2f)
            {
                var runner = FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None).FirstOrDefault(r => r.GetComponent<Leaving.Dialogue.AsideChannel>() == null);
                var minigames = FindAnyObjectByType<MinigameController>();
                var manager = FindAnyObjectByType<AreaManager>();
                var transition = FindAnyObjectByType<ChapterTransition>();
                bool busy = false;

                if (minigames != null && minigames.IsRunning)
                {
                    busy = true;
                    yield return PlayMinigame(minigames);
                }
                else if (runner != null && runner.IsDialogueRunning)
                {
                    busy = true;
                    yield return DialogueStep();
                }
                else if ((manager != null && manager.IsTravelling) || (transition != null && transition.IsSleeping))
                {
                    busy = true;
                    yield return null;
                }
                else
                    yield return null;

                if (busy)
                    stillSince = Time.time;
            }
        }

        string lastLine = "";
        float lineShownAt;

        IEnumerator DialogueStep()
        {
            OptionItem[] options = FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                .Where(o => o.isActiveAndEnabled && o.interactable).ToArray();
            if (options.Length > 0)
            {
                yield return new WaitForSeconds(1.2f);
                OptionItem choice = Choose(options);
                if (choice != null)
                {
                    EventSystem.current?.SetSelectedGameObject(choice.gameObject);
                    yield return new WaitForSeconds(0.9f);
                    if (choice != null && choice.isActiveAndEnabled)
                    {
                        Log($"choose \"{OptionText(choice)}\"");
                        choice.InvokeOptionSelected();
                    }
                    yield return new WaitForSeconds(0.4f);
                }
                yield break;
            }

            string line = CurrentLine();
            if (line != lastLine)
            {
                lastLine = line;
                lineShownAt = Time.time;
                if (!string.IsNullOrEmpty(line))
                    Log($"  \"{(line.Length > 70 ? line.Substring(0, 70) + "..." : line)}\"");
            }
            // Time to type it out and to read it.
            int length = line.Length;
            float wait = Mathf.Clamp(1.4f + length * 0.065f, 1.6f, 8f);
            if (string.IsNullOrEmpty(line))
                wait = 1.5f;
            if (Time.time - lineShownAt < wait)
            {
                yield return null;
                yield break;
            }
            yield return Press(Key.E);
            lineShownAt = Time.time - wait + 0.6f;   // if the line hasn't changed, press again shortly
        }

        static string CurrentLine()
        {
            GameObject presenter = GameObject.Find("Line Presenter");
            if (presenter == null)
                return "";
            return presenter.GetComponentsInChildren<TMP_Text>()
                .Select(t => t.text ?? "")
                .OrderByDescending(t => t.Length)
                .FirstOrDefault() ?? "";
        }

        static string OptionText(OptionItem item)
        {
            try { return item.Option.Line.TextWithoutCharacterName.Text; }
            catch { return item.GetComponentInChildren<TMP_Text>()?.text ?? ""; }
        }

        static readonly string[] Avoid = { "Leave it", "Leave them", "Not yet", "In a minute", "Stay standing", "Suit yourself" };

        OptionItem Choose(OptionItem[] options)
        {
            OptionItem best = null;
            float bestScore = float.MaxValue;
            foreach (OptionItem option in options)
            {
                bool available = true;
                try { available = option.Option.IsAvailable; } catch { }
                if (!available)
                    continue;
                string text = OptionText(option);
                optionsPicked.TryGetValue(text, out int picked);
                float score = picked * 10f;
                if (Avoid.Any(a => text.StartsWith(a)))
                    score += 6f;
                if (text.StartsWith("Remember"))
                    score -= 3f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = option;
                }
            }
            if (best != null)
            {
                string text = OptionText(best);
                optionsPicked.TryGetValue(text, out int picked);
                optionsPicked[text] = picked + 1;
            }
            return best;
        }

        IEnumerator PlayMinigame(MinigameController controller)
        {
            MinigameBase game = controller.Minigame;
            Log($"minigame {game.GetType().Name}");
            switch (game)
            {
                case LeafCatchingMinigame leaves: yield return PlayLeaves(leaves); break;
                case StoneSkippingMinigame stones: yield return PlayStones(stones, controller.Config as StoneSkippingConfig); break;
                case TeaSteepingMinigame tea: yield return PlayTea(tea); break;
                case MoonBattleMinigame battle:
                    // Each round is a Yarn option; the conversation picks the moves, so only read on.
                    while (battle.State == MinigameState.Active)
                        yield return BetweenThrows();
                    break;
                default:
                    while (game.State == MinigameState.Active)
                        yield return null;
                    break;
            }
            ReleaseAll();
            Log($"minigame over: {game.State}");
            yield return new WaitForSeconds(1f);
        }

        IEnumerator PlayLeaves(LeafCatchingMinigame game)
        {
            var player = FindAnyObjectByType<PlayerMovement>();
            float nextPress = 0f;
            while (game.State == MinigameState.Active)
            {
                Vector3 me = player.transform.position;
                LeafMotion target = FindObjectsByType<LeafMotion>(FindObjectsSortMode.None)
                    .Where(l => l.isActiveAndEnabled && l.transform.position.y > me.y + 0.2f)
                    .OrderBy(l => l.transform.position.y - me.y + Mathf.Abs(l.transform.position.x - me.x) * 0.4f)
                    .FirstOrDefault();
                if (target != null)
                {
                    float dx = target.transform.position.x - me.x;
                    if (Mathf.Abs(dx) > 0.25f)
                    {
                        Hold(dx > 0f ? Key.D : Key.A);
                        Release(dx > 0f ? Key.A : Key.D);
                    }
                    else
                    {
                        Release(Key.A);
                        Release(Key.D);
                    }
                    float dy = target.transform.position.y - me.y;
                    if (Mathf.Abs(dx) < 0.7f && dy < 2.6f && Time.time > nextPress)
                    {
                        yield return Press(Key.E);
                        nextPress = Time.time + 0.18f;
                    }
                }
                yield return null;
            }
        }

        IEnumerator PlayStones(StoneSkippingMinigame game, StoneSkippingConfig config)
        {
            int stone = 0;
            float[] powers = { 0.92f, 0.85f, 0.97f, 0.8f, 0.9f, 0.88f, 0.95f };
            while (game.State == MinigameState.Active)
            {
                if (!game.Aiming)
                {
                    yield return BetweenThrows();
                    continue;
                }
                yield return new WaitForSeconds(0.8f);
                // Tilt to the ideal angle.
                float ideal = config != null ? config.idealAngle : 15f;
                float deadline = Time.time + 3f;
                while (game.Aiming && Mathf.Abs(game.Angle - ideal) > 0.8f && Time.time < deadline)
                {
                    Key key = game.Angle < ideal ? Key.W : Key.S;
                    Hold(key);
                    yield return null;
                    Release(key);
                }
                Release(Key.W);
                Release(Key.S);
                yield return new WaitForSeconds(0.4f);
                // Hold, and let go at the chosen power.
                float target = powers[stone % powers.Length];
                Hold(Key.E);
                deadline = Time.time + 4f;
                while (game.Aiming && game.Power < target && Time.time < deadline)
                    yield return null;
                Release(Key.E);
                stone++;
                Log($"throw {stone}: power {game.Power:0.00}, angle {game.Angle:0}");
                while (game.State == MinigameState.Active && game.Aiming)
                    yield return null;
                while (game.State == MinigameState.Active && !game.Aiming)
                    yield return BetweenThrows();
            }
        }

        // The throws are Yarn steps: between them the talk goes on, so read it.
        IEnumerator BetweenThrows()
        {
            var runner = FindObjectsByType<DialogueRunner>(FindObjectsSortMode.None).FirstOrDefault(r => r.GetComponent<Leaving.Dialogue.AsideChannel>() == null);
            if (runner != null && runner.IsDialogueRunning)
                yield return DialogueStep();
            else
                yield return null;
        }

        IEnumerator PlayTea(TeaSteepingMinigame game)
        {
            // Each level is a step Yarn starts; here every cup is poured to full and lifted in the middle of its window.
            while (game.State == MinigameState.Active)
            {
                if (!game.StepRunning || game.Cup == null)
                {
                    yield return null;
                    continue;
                }
                TeaCup cup = game.Cup;
                if (cup.Phase == CupPhase.Pouring)
                {
                    yield return new WaitForSeconds(0.6f);
                    Hold(Key.E);
                    float deadline = Time.time + 10f;
                    while (game.StepRunning && game.Cup == cup && cup.Phase == CupPhase.Pouring && cup.Fill < 1f && Time.time < deadline)
                        yield return null;
                    Release(Key.E);
                    yield return null;
                    yield return null;
                    continue;
                }
                // Steeping: lift the first cup that has reached the middle of its window.
                for (int i = 0; i < game.Cups.Count && game.StepRunning; i++)
                {
                    TeaCup each = game.Cups[i];
                    if (each.Phase == CupPhase.Steeping && each.SteepTime >= each.WindowMid)
                    {
                        game.Select(i);
                        yield return Press(Key.E);
                        break;
                    }
                }
                yield return null;
            }
        }
    }
}
#endif
