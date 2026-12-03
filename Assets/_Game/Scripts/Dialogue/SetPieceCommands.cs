using System;
using System.Collections;
using Leaving.World;
using UnityEngine;
using Yarn.Unity;

namespace Leaving.Dialogue
{
    /// <summary>
    /// Yarn commands for a chapter's set pieces. Every chapter has the memory tint; the train and the house lights
    /// are optional and only the chapters that have them use their commands.
    /// <code>
    /// &lt;&lt;memory on&gt;&gt; / &lt;&lt;memory off&gt;&gt;   tint the screen while a memory plays
    /// &lt;&lt;train_arrive&gt;&gt; / &lt;&lt;train_leave&gt;&gt;  move the station train, waiting until it stops
    /// &lt;&lt;lights_on&gt;&gt;                      switch on the house lights
    /// &lt;&lt;wait_seconds 2&gt;&gt;                 a pause with nothing on screen
    /// </code>
    /// </summary>
    public class SetPieceCommands : MonoBehaviour
    {
        [SerializeField] DialogueRunner runner;
        [Tooltip("A full-screen warm tint, shown while a memory plays.")]
        [SerializeField] CanvasGroup memoryTint;
        [SerializeField] float memoryFade = 0.8f;
        [Tooltip("Where a memory's picture is shown, inside the memory tint.")]
        [SerializeField] UnityEngine.UI.Image memoryPicture;
        [Tooltip("The memory pictures, found by name: <<memory on Photo>> shows the one named Photo.")]
        [SerializeField] Sprite[] memoryPictures;
        [SerializeField] StationTrain train;
        [SerializeField] HouseLights lights;
        [Tooltip("Optional. A soft music layer that rises while a memory plays.")]
        [SerializeField] AudioSource memoryMusic;

        public bool MemoryShowing { get; private set; }

        void Awake()
        {
            runner.AddCommandHandler("memory", (Func<string, string, YarnTask>)Memory);
            runner.AddCommandHandler("train_arrive", (Func<YarnTask>)TrainArrive);
            runner.AddCommandHandler("train_leave", (Func<YarnTask>)TrainLeave);
            runner.AddCommandHandler("lights_on", (Action)LightsOn);
            runner.AddCommandHandler("wait_seconds", (Func<float, YarnTask>)WaitSeconds);
            runner.AddCommandHandler("fade_black", (Func<YarnTask>)FadeBlack);
            if (memoryTint != null)
                memoryTint.alpha = 0f;
        }

        async YarnTask Memory(string state, string picture = "")
        {
            bool on = state != "off";
            MemoryShowing = on;
            if (on && memoryPicture != null)
            {
                Sprite shown = Array.Find(memoryPictures ?? new Sprite[0], sprite => sprite != null && sprite.name == picture);
                memoryPicture.sprite = shown;
                memoryPicture.transform.parent.gameObject.SetActive(shown != null);
            }
            if (memoryMusic != null && on && !memoryMusic.isPlaying)
                memoryMusic.Play();
            if (memoryTint == null)
                return;

            float from = memoryTint.alpha, to = on ? 1f : 0f;
            float musicFrom = memoryMusic != null ? memoryMusic.volume : 0f;
            for (float time = 0f; time < memoryFade; time += Time.unscaledDeltaTime)
            {
                if (this == null)
                    return;
                float t = time / memoryFade;
                memoryTint.alpha = Mathf.Lerp(from, to, t);
                if (memoryMusic != null)
                    memoryMusic.volume = Mathf.Lerp(musicFrom, on ? 0.5f : 0f, t);
                await YarnTask.Yield();
            }
            memoryTint.alpha = to;
            if (memoryMusic != null && !on)
                memoryMusic.Stop();
        }

        YarnTask TrainArrive() => Run(train != null ? train.Arrive() : null);
        YarnTask TrainLeave() => Run(train != null ? train.Leave() : null);

        void LightsOn()
        {
            if (lights != null)
                lights.Set(true);
        }

        /// <summary>
        /// Fades the screen to black and lifts the conversation box above the fade, so the lines after boarding a
        /// train are read over black. The departure that follows fades from black to black and loads the next scene.
        /// </summary>
        async YarnTask FadeBlack()
        {
            var fader = FindAnyObjectByType<Leaving.UI.ScreenFader>();
            Canvas box = runner != null ? runner.GetComponentInChildren<Canvas>(true) : null;
            if (box == null && runner != null)
                box = runner.GetComponentInParent<Canvas>();
            if (fader == null)
                return;
            bool done = false;
            StartCoroutine(Run());
            while (!done)
            {
                if (this == null)
                    return;
                await YarnTask.Yield();
            }
            if (box != null)
                box.sortingOrder = 100;

            IEnumerator Run()
            {
                yield return fader.FadeOut(1.2f);
                done = true;
            }
        }

        async YarnTask WaitSeconds(float seconds)
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                if (this == null)
                    return;
                await YarnTask.Yield();
            }
        }

        async YarnTask Run(IEnumerator routine)
        {
            if (routine == null)
                return;
            bool done = false;
            StartCoroutine(Wrap(routine, () => done = true));
            while (!done && this != null)
                await YarnTask.Yield();
        }

        static IEnumerator Wrap(IEnumerator routine, Action finished)
        {
            yield return routine;
            finished();
        }
    }
}
