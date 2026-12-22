using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace ModularMovement
{
    // Plays sounds from the stations doing confirmed work in this restaurant.
    [DisallowMultipleComponent]
    public sealed class RestaurantWorkAudio : MonoBehaviour
    {
        [Serializable]
        private struct WorkSound
        {
            public RestaurantPreparationDefinition preparation;
            public RestaurantCookingDefinition cooking;
            public AudioClip[] clips;
            [Range(0f, 1f)] public float volume;
            public bool loop;
            [Min(0f)] public float repeatSeconds;
        }

        private sealed class StationPlayback
        {
            public RestaurantStation Station;
            public RestaurantPreparationStation Preparation;
            public RestaurantStove Stove;
            public AudioSource Source;
            public int Playing = -1;
            public float NextHit;
        }

        [SerializeField] private AudioMixerGroup output;
        [SerializeField] private WorkSound[] sounds = Array.Empty<WorkSound>();
        private readonly List<StationPlayback> stations = new List<StationPlayback>();
        private readonly System.Random random = new System.Random();

        private void OnEnable()
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
                foreach (var station in root.GetComponentsInChildren<RestaurantStation>(true))
                {
                    station.TryGetComponent(out RestaurantPreparationStation preparation);
                    station.TryGetComponent(out RestaurantStove stove);
                    if (preparation != null || stove != null)
                        stations.Add(new StationPlayback { Station = station, Preparation = preparation, Stove = stove });
                }
        }

        private void LateUpdate()
        {
            foreach (var station in stations)
            {
                int next = FindSound(station);
                if (station.Playing != next)
                {
                    station.Playing = next;
                    station.NextHit = float.PositiveInfinity;
                    if (station.Source != null) station.Source.Stop();
                    if (next >= 0) station.NextHit = Time.time;
                }
                if (next < 0) continue;
                WorkSound sound = sounds[next];
                if (Time.time < station.NextHit) continue;
                station.NextHit = !sound.loop && sound.repeatSeconds > 0f
                    ? Time.time + sound.repeatSeconds : float.PositiveInfinity;
                AudioClip clip = sound.clips[random.Next(sound.clips.Length)];
                if (clip == null) continue;
                if (station.Source == null) station.Source = CreateSource(station.Station);
                station.Source.clip = clip;
                station.Source.loop = sound.loop;
                station.Source.volume = sound.volume;
                station.Source.Play();
            }
        }

        private int FindSound(StationPlayback playback)
        {
            var station = playback.Station;
            if (station == null || !station.isActiveAndEnabled || station.ServiceStopped || Time.timeScale <= 0f)
                return -1;
            var preparation = playback.Preparation;
            var profile = preparation != null && preparation.isActiveAndEnabled && preparation.IsWorking
                ? preparation.GetPreparation(station.Item) : null;
            var stove = playback.Stove;
            var cooking = stove != null && stove.CanHeat(station.Item) && station.Kind == RestaurantStationKind.Stove
                && station.Item.Definition != stove.Cooking.Burnt ? stove.Cooking : null;
            for (int i = 0; i < sounds.Length; i++)
                if (sounds[i].clips != null && sounds[i].clips.Length > 0
                    && (profile != null && sounds[i].preparation == profile || cooking != null && sounds[i].cooking == cooking))
                    return i;
            return -1;
        }

        private AudioSource CreateSource(RestaurantStation station)
        {
            var point = new GameObject("Station Work Audio");
            point.transform.SetParent(station.transform, false);
            point.transform.position = station.InteractionPoint;
            var source = point.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = output;
            source.spatialBlend = 0.85f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3f;
            source.maxDistance = 24f;
            source.dopplerLevel = 0f;
            return source;
        }

        private void OnDisable()
        {
            foreach (var station in stations)
                if (station.Source != null)
                {
                    station.Source.Stop();
                    Destroy(station.Source.gameObject);
                }
            stations.Clear();
        }
    }
}
