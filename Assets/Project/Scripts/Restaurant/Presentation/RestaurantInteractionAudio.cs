using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace ModularMovement
{
    // Plays short sounds at the station or entrance that reported a confirmed event.
    [DisallowMultipleComponent]
    public sealed class RestaurantInteractionAudio : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup output;
        [SerializeField] private AudioClip guestArrival, fridge, trash;
        [SerializeField] private RestaurantItemDefinition fridgeIngredient;
        [SerializeField] private AudioClip[] placingClips = Array.Empty<AudioClip>();
        private readonly Dictionary<RestaurantStation, Action<RestaurantStationInteraction>> listeners = new();
        private readonly Dictionary<Transform, AudioSource> sources = new();
        private readonly System.Random random = new();
        private RestaurantGuestEntrance entrance;

        private void OnEnable()
        {
            foreach (GameObject root in gameObject.scene.GetRootGameObjects())
            {
                if (entrance == null) entrance = root.GetComponentInChildren<RestaurantGuestEntrance>(true);
                foreach (var station in root.GetComponentsInChildren<RestaurantStation>(true))
                {
                    Action<RestaurantStationInteraction> listener = interaction => OnInteraction(station, interaction);
                    station.InteractionConfirmed += listener;
                    listeners.Add(station, listener);
                }
            }
            if (entrance != null) entrance.GuestAppeared += OnGuestAppeared;
        }

        private void OnInteraction(RestaurantStation station, RestaurantStationInteraction interaction)
        {
            AudioClip clip = interaction switch
            {
                RestaurantStationInteraction.PlacedItem when placingClips.Length > 0
                    => placingClips[random.Next(placingClips.Length)],
                RestaurantStationInteraction.UsedSupply when fridgeIngredient != null && station.SuppliedIngredient == fridgeIngredient
                    => fridge,
                RestaurantStationInteraction.DiscardedItem => trash,
                _ => null
            };
            PlayAt(station.transform, station.InteractionPoint, clip);
        }

        private void OnGuestAppeared(Vector3 position) => PlayAt(entrance.transform, position, guestArrival);

        private void PlayAt(Transform anchor, Vector3 position, AudioClip clip)
        {
            if (clip == null || !isActiveAndEnabled) return;
            if (!sources.TryGetValue(anchor, out var source) || source == null)
            {
                var point = new GameObject("Restaurant Interaction Audio");
                point.transform.SetParent(anchor, false);
                source = point.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.outputAudioMixerGroup = output;
                source.spatialBlend = 0.85f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 3f;
                source.maxDistance = 24f;
                source.dopplerLevel = 0f;
                sources[anchor] = source;
            }
            source.transform.position = position;
            source.PlayOneShot(clip, 0.6f);
        }

        private void OnDisable()
        {
            if (entrance != null) entrance.GuestAppeared -= OnGuestAppeared;
            entrance = null;
            foreach (var pair in listeners)
                if (pair.Key != null) pair.Key.InteractionConfirmed -= pair.Value;
            listeners.Clear();
            foreach (var source in sources.Values)
                if (source != null)
                {
                    source.Stop();
                    Destroy(source.gameObject);
                }
            sources.Clear();
        }
    }
}
