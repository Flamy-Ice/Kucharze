using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModularMovement
{
    // Checks real UI playback, mixer controls and saved volumes only with an explicit test argument.
    public sealed class MenuAudioValidationProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (!Environment.GetCommandLineArgs().Contains("-kucharze-menu-audio")) return;
            var owner = new GameObject("Explicit Menu Audio Probe"); DontDestroyOnLoad(owner); owner.AddComponent<MenuAudioValidationProbe>();
        }
        private IEnumerator Start()
        {
            IEnumerator checks = Check();
            while (true)
            {
                object current;
                try { if (!checks.MoveNext()) break; current = checks.Current; }
                catch (Exception exception) { (checks as IDisposable)?.Dispose(); Finish("FAILED: " + exception, 1); yield break; }
                yield return current;
            }
            Finish("PASS: UI hover/default/start playback, disabled controls, separate SFX/Music routing and levels, mute, saved/reloaded volumes and one persistent UI player; original preferences restored.", 0);
        }
        private IEnumerator Check()
        {
            yield return null; yield return null;
            const string musicKey = "Kucharze.Audio.Music", soundsKey = "Kucharze.Audio.Sounds";
            bool hadMusic = PlayerPrefs.HasKey(musicKey), hadSounds = PlayerPrefs.HasKey(soundsKey);
            float savedMusic = PlayerPrefs.GetFloat(musicKey, 1), savedSounds = PlayerPrefs.GetFloat(soundsKey, 1);
            var settings = MenuAudioSettings.Instance;
            Require(settings != null && MenuUISounds.Instance != null, "Missing audio services.");
            float initialMusic = settings.MusicVolume, initialSounds = settings.SoundsVolume;
            var mixer = Read<AudioMixer>(settings, "mixer");
            bool musicExposed = mixer.GetFloat("MusicVolume", out float oldMusic);
            bool soundsExposed = mixer.GetFloat("SoundsVolume", out float oldSounds);
            Require(musicExposed && soundsExposed, "Missing exposed volume parameters.");
            AudioClip tone = null;
            try
            {
                var source = MenuUISounds.Instance.GetComponent<AudioSource>();
                Require(!source.playOnAwake && source.spatialBlend == 0 && source.outputAudioMixerGroup.name == "SFX", "UI source has incorrect routing or playback settings.");
                var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                Button play = buttons.Single(button => HasAction(button, "ShowPlay"));
                Button options = buttons.Single(button => HasAction(button, "ShowOptions"));
                Require(!source.isPlaying, "The menu played hover on startup.");
                float deadline = Time.realtimeSinceStartup + 5;
                while (!play.IsInteractable() && Time.realtimeSinceStartup < deadline) yield return null;
                Require(play.IsInteractable(), "Menu entrance did not finish.");
                var pointer = new PointerEventData(EventSystem.current);
                ExecuteEvents.Execute(play.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                Require(source.isPlaying, "Hover did not play; active=" + play.gameObject.activeInHierarchy + ", interactable=" + play.IsInteractable()
                    + ", mobile=" + MenuPlatform.IsMobile + ", listenerPaused=" + AudioListener.pause + ", service=" + MenuUISounds.Instance.isActiveAndEnabled
                    + ", clip=" + Read<AudioClip>(MenuUISounds.Instance, "hoverClip").loadState + ", next=" + Read<float>(MenuUISounds.Instance, "nextHoverTime")
                    + ", audioDevice=" + AudioSettings.GetConfiguration().speakerMode); source.Stop();
                options.interactable = false;
                ExecuteEvents.Execute(options.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
                Require(!source.isPlaying, "Disabled control played hover."); options.interactable = true;
                play.onClick.Invoke(); Require(source.isPlaying, "Start click did not play after its button hid."); source.Stop();
                var navigation = FindAnyObjectByType<MainMenuNavigation>(FindObjectsInactive.Include); navigation.ShowHome();
                deadline = Time.realtimeSinceStartup + 5;
                while (!options.IsInteractable() && Time.realtimeSinceStartup < deadline) yield return null;
                options.onClick.Invoke(); Require(source.isPlaying, "Normal click did not play."); source.Stop();
                var audioOptions = FindAnyObjectByType<MenuAudioOptions>(FindObjectsInactive.Include);
                deadline = Time.realtimeSinceStartup + 5;
                while (!Read<Slider>(audioOptions, "musicSlider").IsInteractable() && Time.realtimeSinceStartup < deadline) yield return null;
                Read<Slider>(audioOptions, "musicSlider").value = 0.37f;
                Read<Slider>(audioOptions, "soundsSlider").value = 0.63f;
                yield return null;
                CheckLevel(mixer, "MusicVolume", 0.37f); CheckLevel(mixer, "SoundsVolume", 0.63f);
                settings.Save();
                Require(Mathf.Abs(PlayerPrefs.GetFloat(musicKey) - 0.37f) < 0.001f && Mathf.Abs(PlayerPrefs.GetFloat(soundsKey) - 0.63f) < 0.001f, "Sliders did not save their levels.");
                tone = AudioClip.Create("Explicit audio routing test tone", 44100, 1, 44100, false);
                var data = new float[44100]; for (int index = 0; index < data.Length; index++) data[index] = Mathf.Sin(index * 2 * Mathf.PI * 440 / 44100) * 0.15f;
                tone.SetData(data, 0);
                source.clip = tone; source.loop = true; source.Play();
                settings.SetMusicVolume(0); settings.SetSoundsVolume(1);
                yield return new WaitForSecondsRealtime(0.3f);
                float audible = Energy();
                settings.SetSoundsVolume(0);
                yield return new WaitForSecondsRealtime(0.3f);
                float muted = Energy();
                CheckLevel(mixer, "MusicVolume", 0); CheckLevel(mixer, "SoundsVolume", 0);
                if (audible > 0.00001f) Require(muted < audible * 0.02f, "Sounds mute did not attenuate the real listener output.");
                else Debug.Log("Audio PCM unavailable in this batch device; mixer values and playback are checked, hardware listening is not verified.");
                source.Stop(); source.clip = null; source.loop = false;
                var musicSource = settings.GetComponent<AudioSource>();
                Require(musicSource.outputAudioMixerGroup.name == "Music" && musicSource.spatialBlend == 0, "Music bypassed its mixer group.");
                AudioClip originalMusicClip = musicSource.clip; bool musicWasPlaying = musicSource.isPlaying;
                try
                {
                    musicSource.clip = tone; musicSource.Play();
                    settings.SetSoundsVolume(0); settings.SetMusicVolume(1);
                    yield return new WaitForSecondsRealtime(0.3f);
                    float musicAudible = Energy();
                    settings.SetMusicVolume(0);
                    yield return new WaitForSecondsRealtime(0.3f);
                    if (musicAudible > 0.00001f) Require(Energy() < musicAudible * 0.02f, "Music mute did not attenuate listener output.");
                }
                finally { musicSource.Stop(); musicSource.clip = originalMusicClip; if (musicWasPlaying) musicSource.Play(); }
                settings.SetMusicVolume(0.37f); settings.SetSoundsVolume(0.63f);
                settings.Save();
                Destroy(settings.gameObject); yield return null;
#if UNITY_EDITOR
                yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                    "Assets/Project/Scenes/Debug/Kuba/Main Menu.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#else
                yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Main Menu");
#endif
                yield return null; yield return null;
                settings = MenuAudioSettings.Instance;
                Require(Mathf.Abs(settings.MusicVolume - 0.37f) < 0.001f && Mathf.Abs(settings.SoundsVolume - 0.63f) < 0.001f, "Reload did not restore saved volumes.");
                CheckLevel(mixer, "MusicVolume", 0.37f); CheckLevel(mixer, "SoundsVolume", 0.63f);
                Require(FindObjectsByType<MenuUISounds>(FindObjectsSortMode.None).Length == 1, "Scene return duplicated UI audio.");
                MenuUISounds.Instance.PlayStartClick(); Require(MenuUISounds.Instance.GetComponent<AudioSource>().isPlaying, "Start clip was lost on scene return.");
            }
            finally
            {
                if (MenuUISounds.Instance != null)
                { var source = MenuUISounds.Instance.GetComponent<AudioSource>(); source.Stop(); source.clip = null; source.loop = false; }
                if (MenuAudioSettings.Instance != null) { MenuAudioSettings.Instance.SetMusicVolume(initialMusic); MenuAudioSettings.Instance.SetSoundsVolume(initialSounds); }
                if (hadMusic) PlayerPrefs.SetFloat(musicKey, savedMusic); else PlayerPrefs.DeleteKey(musicKey);
                if (hadSounds) PlayerPrefs.SetFloat(soundsKey, savedSounds); else PlayerPrefs.DeleteKey(soundsKey);
                PlayerPrefs.Save(); mixer.SetFloat("MusicVolume", oldMusic); mixer.SetFloat("SoundsVolume", oldSounds);
                if (tone != null) Destroy(tone);
            }
        }
        private static float Energy() { var samples = new float[2048]; AudioListener.GetOutputData(samples, 0); return Mathf.Sqrt(samples.Sum(value => value * value) / samples.Length); }
        private static bool HasAction(Button button, string name) => Enumerable.Range(0, button.onClick.GetPersistentEventCount()).Any(index => button.onClick.GetPersistentMethodName(index) == name);
        private static T Read<T>(object instance, string name) => (T)instance.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(instance);
        private static void CheckLevel(AudioMixer mixer, string parameter, float normalized)
        {
            float expected = normalized <= 0 ? -80 : Mathf.Log10(normalized) * 20;
            Require(mixer.GetFloat(parameter, out float value) && Mathf.Abs(value - expected) < 0.02f, "Incorrect mixer level for " + parameter);
        }
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private static void Finish(string message, int code)
        {
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(), "Kucharze-MenuAudio.result"), message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
