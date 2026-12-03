#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Imports the three supplied UI sounds with their GUIDs, then validates the saved menu and mixer routing.
public static class MainMenuAudioAssetSetup
{
    private const string Inbox = "Assets/Tutaj wstawic prosze";
    private const string ProjectInbox = "Assets/Project/Tutaj wstawic prosze";
    public const string MixerPath = "Assets/Project/Scripts/Player/Audio/Mixers/GameAudio.mixer";
    [MenuItem("Tools/Kucharze/Main Menu/Assign Supplied UI Sounds")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.MenuAudioClips);
        foreach (string filename in new[] { "button_hover.mp3", "button_click.mp3", "button_click_start.mp3" })
        {
            string destination = ProjectAssetPaths.MenuAudioClips + "/" + filename;
            string source = AssetDatabase.LoadAssetAtPath<AudioClip>(Inbox + "/" + filename) != null ? Inbox + "/" + filename : ProjectInbox + "/" + filename;
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(source) != null)
            {
                if (AssetDatabase.LoadAssetAtPath<AudioClip>(destination) != null) throw new InvalidOperationException("Destination already contains " + filename);
                string guid = AssetDatabase.AssetPathToGUID(source);
                string error = AssetDatabase.MoveAsset(source, destination);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                if (AssetDatabase.AssetPathToGUID(destination) != guid) throw new InvalidOperationException("Audio GUID changed during relocation.");
            }
            if (AssetDatabase.LoadAssetAtPath<AudioClip>(destination) == null) throw new InvalidOperationException("Missing supplied sound: " + filename);
            var importer = (AudioImporter)AssetImporter.GetAtPath(destination);
            var sample = importer.defaultSampleSettings;
            if (!sample.preloadAudioData || sample.loadType != AudioClipLoadType.DecompressOnLoad || importer.loadInBackground)
            {
                sample.preloadAudioData = true; sample.loadType = AudioClipLoadType.DecompressOnLoad;
                importer.defaultSampleSettings = sample; importer.loadInBackground = false;
                importer.SaveAndReimport();
            }
        }
        // Keep the team's named drop folder, within the project's content root.
        if (AssetDatabase.IsValidFolder(Inbox) && !AssetDatabase.IsValidFolder(ProjectInbox) && !Directory.EnumerateFileSystemEntries(Inbox).Any())
        {
            string error = AssetDatabase.MoveAsset(Inbox, ProjectInbox);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }
        RemoveGeneratedDuplicate();
        MainMenuFeedbackSetup.Refresh();
        Validate();
    }
    private static void RemoveGeneratedDuplicate()
    {
        Scene scene = SceneManager.GetSceneByPath(MainMenuSceneSetup.ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(MainMenuSceneSetup.ScenePath, OpenSceneMode.Additive);
        if (scene.isDirty) throw new InvalidOperationException("Save the menu before assigning audio.");
        try
        {
            var sounds = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MenuUISounds>(true)).ToArray();
            if (sounds.Any(item => item.transform.parent != null))
                foreach (var duplicate in sounds.Where(item => item.transform.parent == null && item.name == "Menu UI Sounds - assign clips here"
                    && item.transform.childCount == 0 && item.GetComponents<Component>().All(component => component is Transform || component is AudioSource || component is MenuUISounds)))
                    UnityEngine.Object.DestroyImmediate(duplicate.gameObject);
            EditorSceneManager.SaveScene(scene);
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
    public static void Validate()
    {
        Scene scene = SceneManager.GetSceneByPath(MainMenuSceneSetup.ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (opened) scene = EditorSceneManager.OpenScene(MainMenuSceneSetup.ScenePath, OpenSceneMode.Additive);
        try
        {
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var sounds = all.Select(item => item.GetComponent<MenuUISounds>()).Single(item => item != null);
        var settings = all.Select(item => item.GetComponent<MenuAudioSettings>()).Single(item => item != null);
        var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
        if (mixer == null) throw new InvalidOperationException("GameAudio mixer is missing.");
        foreach (string parameter in new[] { "SoundsVolume", "MusicVolume" })
            if (!mixer.GetFloat(parameter, out _)) throw new InvalidOperationException("Missing exposed mixer parameter " + parameter);
        var soundData = new SerializedObject(sounds);
        foreach (string field in new[] { "hoverClip", "clickClip", "startClickClip" })
        {
            var clip = soundData.FindProperty(field).objectReferenceValue as AudioClip;
            if (clip == null || clip.length <= 0 || !AssetDatabase.GetAssetPath(clip).StartsWith(ProjectAssetPaths.MenuAudioClips + "/"))
                throw new InvalidOperationException("Missing or invalid UI sound " + field);
        }
        var sfx = mixer.FindMatchingGroups("SFX").Single();
        var music = mixer.FindMatchingGroups("Music").Single();
        if (soundData.FindProperty("outputMixerGroup").objectReferenceValue != sfx || sounds.GetComponent<AudioSource>().outputAudioMixerGroup != sfx)
            throw new InvalidOperationException("UI audio bypasses SFX.");
        var musicData = new SerializedObject(settings);
        if (musicData.FindProperty("mixer").objectReferenceValue != mixer || musicData.FindProperty("musicOutput").objectReferenceValue != music)
            throw new InvalidOperationException("Music settings bypass the Music group.");
        foreach (var button in all.Select(item => item.GetComponent<Button>()).Where(item => item != null))
        {
            var feedback = button.GetComponent<MenuSoundFeedback>();
            bool expected = Enumerable.Range(0, button.onClick.GetPersistentEventCount())
                .Any(index => new[] { "ShowPlay", "Host", "Join" }.Contains(button.onClick.GetPersistentMethodName(index)));
            if (feedback == null || new SerializedObject(feedback).FindProperty("startClick").boolValue != expected)
                throw new InvalidOperationException("Incorrect click sound on " + button.name);
        }
        Debug.Log("PASS: three relocated UI clips, saved references, start/default button mapping, SFX/Music routing and exposed mixer controls.");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }
    public static void PlayBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("PlayBatch is for explicit command-line validation.");
        EditorSceneManager.OpenScene(MainMenuSceneSetup.ScenePath, OpenSceneMode.Single);
        Validate(); EditorApplication.EnterPlaymode();
    }
}
#endif
