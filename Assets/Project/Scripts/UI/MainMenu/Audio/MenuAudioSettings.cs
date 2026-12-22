using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace ModularMovement
{
    // Saves local volume settings and keeps one music source across the menu and lobby.
    [DisallowMultipleComponent, RequireComponent(typeof(AudioSource))]
    public sealed class MenuAudioSettings : MonoBehaviour
    {
        private const string MusicKey = "Kucharze.Audio.Music";
        private const string SoundsKey = "Kucharze.Audio.Sounds";
        private static MenuAudioSettings instance;
        [SerializeField] private AudioMixer mixer;
        [SerializeField, Tooltip("Drag the music file for the main menu here. An empty field means no menu music.")]
        private AudioClip menuMusic;
        [SerializeField] private AudioMixerGroup musicOutput;
        [SerializeField] private AudioMixerGroup effectsOutput;
        [SerializeField] private AudioClip buttonClick;
        [SerializeField] private AudioClip buttonHover;
        [SerializeField] private string menuScene;
        [SerializeField] private string lobbyScene;
        private AudioSource music;
        private AudioSource effects;
        private float nextButtonHoverTime;

        public static MenuAudioSettings Instance => instance;
        public float MusicVolume { get; private set; }
        public float SoundsVolume { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => instance = null;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                // A return to the menu reuses the music player that survived the scene change.
                if (menuMusic != null) instance.menuMusic = menuMusic;
                instance.RefreshMusic(SceneManager.GetActiveScene());
                Destroy(gameObject);
                return;
            }
            instance = this;
            // Leave the editor's folder so this service can survive scene changes on its own.
            transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
            music = GetComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0f;
            music.outputAudioMixerGroup = musicOutput;
            MusicVolume = SavedVolume(MusicKey);
            SoundsVolume = SavedVolume(SoundsKey);
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Mixer parameters must be applied after Awake, when Unity's audio system is ready.
        private void Start()
        {
            ApplyVolumes();
            RefreshMusic(SceneManager.GetActiveScene());
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = ValidVolume(value);
            PlayerPrefs.SetFloat(MusicKey, MusicVolume);
            ApplyVolumes();
        }

        public void SetSoundsVolume(float value)
        {
            SoundsVolume = ValidVolume(value);
            PlayerPrefs.SetFloat(SoundsKey, SoundsVolume);
            ApplyVolumes();
        }

        public void Save() => PlayerPrefs.Save();

        public void PlayButtonClick() => PlayEffect(buttonClick);

        // A scene opened directly has the audio settings service but may lack the main menu's player.
        public void PlayButtonHover()
        {
            if (buttonHover == null || Time.unscaledTime < nextButtonHoverTime) return;
            nextButtonHoverTime = Time.unscaledTime + 0.04f;
            PlayEffect(buttonHover, 0.14f);
        }

        // Keep short UI sounds alive while a scene transition replaces their caller.
        public void PlayEffect(AudioClip clip) => PlayEffect(clip, 0.7f);

        private void PlayEffect(AudioClip clip, float volume)
        {
            if (clip == null || effectsOutput == null) return;
            if (effects == null)
            {
                effects = gameObject.AddComponent<AudioSource>();
                effects.playOnAwake = false;
                effects.spatialBlend = 0f;
                effects.outputAudioMixerGroup = effectsOutput;
            }
            effects.PlayOneShot(clip, volume);
        }

        private void ApplyVolumes()
        {
            if (mixer == null) return;
            mixer.SetFloat("MusicVolume", Decibels(MusicVolume));
            mixer.SetFloat("SoundsVolume", Decibels(SoundsVolume));
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RefreshMusic(scene);

        private void RefreshMusic(Scene scene)
        {
            if (music == null) return;
            if (menuMusic == null || string.IsNullOrEmpty(scene.path) || (scene.path != menuScene && scene.path != lobbyScene))
            {
                music.Stop();
                return;
            }
            if (music.clip == menuMusic && music.isPlaying) return;
            music.clip = menuMusic;
            music.Play();
        }

        private static float SavedVolume(string key) => ValidVolume(PlayerPrefs.GetFloat(key, 1f));
        private static float ValidVolume(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp01(value);
        private static float Decibels(float value) => value <= 0f ? -80f : Mathf.Log10(value) * 20f;

        private void OnApplicationPause(bool paused) { if (paused && instance == this) Save(); }
        private void OnApplicationQuit() { if (instance == this) Save(); }
        private void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            instance = null;
        }
    }
}
