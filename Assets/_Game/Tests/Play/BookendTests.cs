using System.Collections;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.UI;
using Leaving.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>The title screen, the prologue and the epilogue, and the save they write.</summary>
    public class BookendTests
    {
        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        static IEnumerator Load(string scene)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }

        static IEnumerator AdvanceUntilScene(string scene, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (SceneManager.GetActiveScene().name != scene && Time.realtimeSinceStartup < deadline)
            {
                var runner = PlayTestUtility.MainRunner();
                if (runner != null && runner.IsDialogueRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.AreEqual(scene, SceneManager.GetActiveScene().name, $"{scene} did not load.");
        }

        [UnityTest]
        public IEnumerator MainMenu_NewGame_ClearsTheSave_AndOpensThePrologue()
        {
            SaveSystem.RecordChapter("Chapter1", new[] { "$ch1_wants_to_carve" }, "Chapter2");
            yield return Load("MainMenu");
            var menu = Object.FindAnyObjectByType<MainMenu>();
            Assert.IsNotNull(menu);
            yield return new WaitForSecondsRealtime(0.2f);

            menu.NewGame();
            Assert.IsFalse(SaveSystem.HasProgress, "New game starts from nothing.");
            float deadline = Time.realtimeSinceStartup + 6f;
            while (SceneManager.GetActiveScene().name != "Prologue" && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual("Prologue", SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator MainMenu_Chapters_AreFaceUpOnlyOnceOpen_AndTicketsSlideWhenChosen()
        {
            SaveSystem.Clear();
            SaveSystem.RecordChapter("Prologue", new string[0], "Chapter1");
            SaveSystem.RecordChapter("Chapter1", new string[0], "Chapter2");
            yield return Load("MainMenu");
            var menu = Object.FindAnyObjectByType<MainMenu>();
            yield return new WaitForSecondsRealtime(0.3f);

            // Selecting a ticket slides it out and punches its stub.
            var tickets = Object.FindObjectsByType<MenuSelectable>(FindObjectsInactive.Exclude);
            MenuSelectable ticket = System.Array.Find(tickets, t => t.name == "New gameTicket");
            Assert.IsNotNull(ticket, "The title screen has a New game ticket.");
            Vector2 rest = ((RectTransform)ticket.transform.Find("Body")).anchoredPosition;
            UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(ticket.gameObject);
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.IsTrue(ticket.IsSelected);
            Assert.Greater(((RectTransform)ticket.transform.Find("Body")).anchoredPosition.x, rest.x + 10f, "The chosen ticket did not slide out.");
            Assert.IsTrue(ticket.transform.Find("Body/Punch").gameObject.activeSelf, "The chosen ticket's stub is not punched.");

            menu.ShowChapters();
            yield return null;
            var cards = GameObject.Find("ChapterPanel/CardGroup").transform;
            for (int i = 0; i < cards.childCount; i++)
            {
                bool open = i <= 2;
                Assert.AreEqual(open, cards.GetChild(i).GetComponent<UnityEngine.UI.Button>().interactable, $"Card {i} open state.");
                Assert.AreEqual(open, cards.GetChild(i).Find("Body/Front").gameObject.activeSelf, $"Card {i} should show its picture only when open.");
                Assert.AreEqual(!open, cards.GetChild(i).Find("Body/Back").gameObject.activeSelf, $"Card {i} should be face down when closed.");
            }
            Assert.AreEqual(cards.GetChild(2).gameObject, UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject,
                "The chapter list starts on the furthest open chapter.");
        }

        [UnityTest]
        public IEnumerator Prologue_PlaysByItself_AndOpensChapterOne()
        {
            SaveSystem.Clear();
            yield return Load("Prologue");
            yield return AdvanceUntilScene("Chapter1", 30f);
            Assert.IsTrue(SaveSystem.IsCompleted("Prologue"));
            Assert.AreEqual("Chapter1", SaveSystem.Load().continueScene);
        }

        [UnityTest]
        public IEnumerator Epilogue_LightsTheHouse_AndReturnsToTheTitle() => EpilogueEnds("Epi_Lights");

        [UnityTest]
        public IEnumerator Epilogue_Close_EndsOnTheLeavingCard() => EpilogueEnds("Epi_Close");

        [UnityTest]
        public IEnumerator Epilogue_Far_EndsOnTheLeavingCard() => EpilogueEnds("Epi_Far");

        static IEnumerator EpilogueEnds(string endingNode)
        {
            yield return Load("Epilogue");
            var lights = Object.FindAnyObjectByType<HouseLights>();
            var bridge = Object.FindAnyObjectByType<DialogueBridge>();
            var runner = PlayTestUtility.MainRunner();
            Assert.IsFalse(lights.IsLit, "The house starts dark.");

            // Let the opening thoughts finish, then play the ending.
            float deadline = Time.realtimeSinceStartup + 15f;
            while ((runner.IsDialogueRunning || Time.realtimeSinceStartup < deadline - 12f) && Time.realtimeSinceStartup < deadline)
            {
                if (runner.IsDialogueRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            bridge.StartNode(endingNode);
            bool sawLit = false;
            deadline = Time.realtimeSinceStartup + 30f;
            while (SceneManager.GetActiveScene().name != PauseMenu.TitleScene && Time.realtimeSinceStartup < deadline)
            {
                if (lights != null && lights.IsLit)
                    sawLit = true;
                if (runner != null && runner.IsDialogueRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.IsTrue(sawLit, "The lights never came on.");
            Assert.AreEqual(PauseMenu.TitleScene, SceneManager.GetActiveScene().name);
            Assert.IsTrue(SaveSystem.IsCompleted("Epilogue"));
        }

        [UnityTest]
        public IEnumerator SavedChoices_AreRememberedInLaterChapters()
        {
            SaveSystem.Clear();
            SaveSystem.RecordChapter("Chapter1", new[] { "$ch1_wants_to_carve" }, "Chapter2");
            yield return Load("Chapter5");
            yield return null;
            var runner = PlayTestUtility.MainRunner();
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch1_wants_to_carve", out bool carve) && carve,
                "Chapter 5 does not remember the Chapter 1 choice.");
        }

        [UnityTest]
        public IEnumerator Pause_StopsTime_AndResumes()
        {
            yield return Load("Chapter1");
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            Assert.IsNotNull(pause, "Chapters have a pause menu.");
            pause.Pause();
            Assert.AreEqual(0f, Time.timeScale);
            pause.Resume();
            Assert.AreEqual(1f, Time.timeScale);
        }
    }
}
