using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace ModularMovement
{
    // Plays this player's footsteps, dash and received dash impacts.
    [DisallowMultipleComponent, AddComponentMenu("Audio/Player Audio")]
    [RequireComponent(typeof(PlayerStates), typeof(PlayerBus))]
    public sealed class PlayerAudio : MonoBehaviour
    {
        [SerializeField] private AudioMixerGroup outputMixerGroup;
        [SerializeField] private AudioClip[] walkClips = System.Array.Empty<AudioClip>();
        // Keep the old saved field only to move existing Walk assignments into the list.
        [SerializeField, HideInInspector] private AudioClip walkClip;
        [SerializeField] private AudioClip dashClip;
        [SerializeField, Tooltip("Plays when a confirmed dash pushes this player.")] private AudioClip dashImpactClip;
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.7f;
        [SerializeField, Range(0f, 0.3f)] private float pitchVariation = 0.08f;
        [SerializeField, Range(0f, 1f)] private float dashVolume = 0.8f;

        private PlayerStates states;
        private PlayerBus bus;
        // Choose random clips and pitches separately for each player, without changing other random game events.
        private readonly System.Random random = new System.Random(System.Guid.NewGuid().GetHashCode());
        // Separate playback sources let each overlapping sound keep its own pitch.
        private readonly AudioSource[] footstepSources = new AudioSource[4];
        private readonly AudioSource[] dashSources = new AudioSource[4];
        private AudioMixerGroup appliedMixerGroup;
        private GameObject audioObject;
        private int nextFootstepSource;
        private int nextDashSource;
        private float previousPitch = 1f;
        private const float ReferenceRefreshInterval = 0.5f;
        private readonly List<Animator> animatorCandidates = new List<Animator>();
        private PlayerAnimation playerAnimation;
        private Animator configuredModelAnimator;
        private Animator resolvedFootstepAnimator;
        private Animator receiverAnimator;
        private bool hadPlayerAnimation;
        private bool hadResolvedAnimator;
        private bool referencesDirty = true;
        private float nextReferenceRefresh;
        private PlayerFootstepEvents footstepEvents;

        // Use the model chosen in PlayerAnimation, or the player's only Animator if there is no such component.
        internal Animator ResolvedFootstepAnimator
        {
            get
            {
                RefreshFootstepReferences();
                return resolvedFootstepAnimator;
            }
        }

        public AudioClip[] WalkClips
        {
            get => (AudioClip[])walkClips.Clone();
            set => walkClips = value == null ? System.Array.Empty<AudioClip>() : (AudioClip[])value.Clone();
        }
        internal void GetPlayingFootstepClips(List<AudioClip> clips) => GetPlayingClips(footstepSources, clips);

        internal void GetPlayingDashClips(List<AudioClip> clips) => GetPlayingClips(dashSources, clips);

        private static void GetPlayingClips(AudioSource[] sources, List<AudioClip> clips)
        {
            clips.Clear();
            foreach (AudioSource source in sources)
                if (source != null && source.isActiveAndEnabled && source.isPlaying
                    && source.clip != null && !clips.Contains(source.clip))
                    clips.Add(source.clip);
        }
        public AudioClip DashClip { get => dashClip; set => dashClip = value; }
        public float PitchVariation
        {
            get => pitchVariation;
            set => pitchVariation = IsFinite(value) ? Mathf.Clamp(value, 0f, 0.3f) : 0.08f;
        }
        public float FootstepVolume
        {
            get => footstepVolume;
            set => footstepVolume = Volume(value, 0.7f);
        }
        public float DashVolume
        {
            get => dashVolume;
            set => dashVolume = Volume(value, 0.8f);
        }

        private void OnEnable()
        {
            MigrateWalkClip();
            states = GetComponent<PlayerStates>();
            bus = GetComponent<PlayerBus>();
            referencesDirty = true;
            RefreshFootstepReceiver();
            if (bus != null)
            {
                bus.DashStarted += OnDashStarted;
                bus.DashImpactReceived += OnDashImpactReceived;
            }
        }

        private void OnDisable()
        {
            if (bus != null)
            {
                bus.DashStarted -= OnDashStarted;
                bus.DashImpactReceived -= OnDashImpactReceived;
            }
            BindFootstepReceiver(null);
            receiverAnimator = null;
            // These sources belong only to this component; other player sounds keep playing.
            foreach (AudioSource source in footstepSources)
                if (source != null) source.Stop();
            foreach (AudioSource source in dashSources)
                if (source != null) source.Stop();
        }

        private void OnDestroy()
        {
            if (audioObject != null) Destroy(audioObject);
        }

        private void LateUpdate()
        {
            RefreshMixerRouting();
            RefreshFootstepReceiver();
        }

        private void OnTransformChildrenChanged() => referencesDirty = true;

        private bool IsLocalAnimator(Animator animator)
            => states != null && animator != null && animator.GetComponentInParent<PlayerStates>(true) == states;

        private bool RefreshFootstepReferences()
        {
            bool selectionChanged = playerAnimation != null && playerAnimation.ModelAnimator != configuredModelAnimator;
            bool referenceDestroyed = (hadPlayerAnimation && playerAnimation == null)
                || (hadResolvedAnimator && resolvedFootstepAnimator == null);
            if (Application.isPlaying && !referencesDirty && !selectionChanged && !referenceDestroyed
                && Time.unscaledTime < nextReferenceRefresh) return false;

            referencesDirty = false;
            nextReferenceRefresh = Time.unscaledTime + ReferenceRefreshInterval;
            if (states == null) states = GetComponent<PlayerStates>();
            playerAnimation = GetComponent<PlayerAnimation>();
            hadPlayerAnimation = playerAnimation != null;
            configuredModelAnimator = playerAnimation != null ? playerAnimation.ModelAnimator : null;
            resolvedFootstepAnimator = null;
            if (playerAnimation != null)
            {
                Animator selected = playerAnimation.ResolvedAnimator;
                if (IsLocalAnimator(selected)) resolvedFootstepAnimator = selected;
            }
            else
            {
                // Reuse the list, including when no model or several models can be found.
                GetComponentsInChildren(true, animatorCandidates);
                foreach (Animator animator in animatorCandidates)
                {
                    if (!IsLocalAnimator(animator)) continue;
                    if (resolvedFootstepAnimator != null)
                    {
                        resolvedFootstepAnimator = null;
                        break;
                    }
                    resolvedFootstepAnimator = animator;
                }
                animatorCandidates.Clear();
            }
            hadResolvedAnimator = resolvedFootstepAnimator != null;
            return true;
        }

        private void RefreshFootstepReceiver()
        {
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                BindFootstepReceiver(null);
                return;
            }
            bool refreshed = RefreshFootstepReferences();
            Animator animator = resolvedFootstepAnimator;
            if (!refreshed && receiverAnimator == animator && (animator == null || footstepEvents != null)) return;
            PlayerFootstepEvents receiver = animator == null ? null : animator.GetComponent<PlayerFootstepEvents>();
            if (animator != null && receiver == null)
                receiver = animator.gameObject.AddComponent<PlayerFootstepEvents>();
            BindFootstepReceiver(receiver);
            receiverAnimator = animator;
        }

        private void BindFootstepReceiver(PlayerFootstepEvents receiver)
        {
            if (footstepEvents == receiver) return;
            if (footstepEvents != null) footstepEvents.Footstep -= OnAnimationFootstep;
            footstepEvents = receiver;
            if (footstepEvents != null) footstepEvents.Footstep += OnAnimationFootstep;
        }

        private void OnAnimationFootstep()
        {
            if (!isActiveAndEnabled
                || footstepEvents == null || !footstepEvents.isActiveAndEnabled
                || receiverAnimator != ResolvedFootstepAnimator || !IsLocalAnimator(receiverAnimator)) return;
            if (!states.isActiveAndEnabled || !states.IsGrounded || Time.deltaTime <= 0f) return;
            string source = states.ActiveMovementSource;
            // The walk animation still reaches its foot contacts when the requested movement hits a wall.
            if ((source == "Walk" || source == "Run") && states.RequestedHorizontalVelocity.sqrMagnitude > 0.000001f)
                PlayFootstep();
        }

        private void OnDashStarted()
        {
            // A selected dash counts even when a wall prevents it from travelling.
            if (!isActiveAndEnabled) return;
            RefreshMixerRouting();
            // A dash cuts off this player's footstep tails, even when its own sound is muted.
            foreach (AudioSource footstepSource in footstepSources)
                if (footstepSource != null) footstepSource.Stop();
            if (!IsFinite(Time.deltaTime) || Time.deltaTime <= 0f || dashClip == null || dashVolume <= 0f) return;
            AudioSource source = GetSource(dashSources, ref nextDashSource);
            if (source.isActiveAndEnabled) PlaySound(source, dashClip, dashVolume);
        }

        private void PlayFootstep()
        {
            if (footstepVolume <= 0f) return;
            AudioClip clip = ChooseFootstep();
            if (clip == null) return;
            AudioSource source = GetSource(footstepSources, ref nextFootstepSource);
            if (!source.isActiveAndEnabled) return;
            PlaySound(source, clip, footstepVolume);
        }

        private void OnDashImpactReceived()
        {
            if (dashImpactClip == null || dashVolume <= 0f) return;
            AudioSource source = GetSource(dashSources, ref nextDashSource);
            if (source.isActiveAndEnabled) PlaySound(source, dashImpactClip, dashVolume);
        }

        private void PlaySound(AudioSource source, AudioClip clip, float volume)
        {
            float pitch = 1f + ((float)random.NextDouble() * 2f - 1f) * pitchVariation;
            // Even a single recording gets a different pitch on the next sound by default.
            if (pitchVariation > 0f && pitch == previousPitch)
                pitch = pitch <= 1f ? 1f + pitchVariation : 1f - pitchVariation;
            source.Stop();
            source.clip = clip;
            source.pitch = pitch;
            source.PlayOneShot(clip, volume);
            previousPitch = pitch;
        }

        private AudioClip ChooseFootstep()
        {
            AudioClip selected = null;
            int candidates = 0;
            foreach (AudioClip clip in walkClips)
            {
                if (clip == null) continue;
                // Include every valid entry. Excluding the last clip forces two clips to alternate.
                if (random.Next(++candidates) == 0) selected = clip;
            }
            return selected;
        }

        private AudioSource GetSource(AudioSource[] sources, ref int nextSource)
        {
            for (int offset = 0; offset < sources.Length; offset++)
            {
                int index = (nextSource + offset) % sources.Length;
                AudioSource source = sources[index];
                if (source != null && source.isPlaying) continue;
                if (source == null) source = sources[index] = CreateSource();
                nextSource = (index + 1) % sources.Length;
                return source;
            }
            // If all four sources are busy, stop and reuse the next one instead of adding more.
            AudioSource oldest = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            return oldest;
        }

        private AudioSource CreateSource()
        {
            if (audioObject == null)
            {
                audioObject = new GameObject("PlayerMovementAudio");
                audioObject.transform.SetParent(transform, false);
            }
            AudioSource source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = 1f;
            source.maxDistance = 25f;
            source.outputAudioMixerGroup = outputMixerGroup;
            return source;
        }

        private void RefreshMixerRouting()
        {
            if (appliedMixerGroup == outputMixerGroup) return;
            // Send already created sound sources to the new Mixer group when its assignment changes.
            appliedMixerGroup = outputMixerGroup;
            foreach (AudioSource source in footstepSources)
                if (source != null) source.outputAudioMixerGroup = outputMixerGroup;
            foreach (AudioSource source in dashSources)
                if (source != null) source.outputAudioMixerGroup = outputMixerGroup;
        }

        private void OnValidate()
        {
            referencesDirty = true;
            PitchVariation = pitchVariation;
            FootstepVolume = footstepVolume;
            DashVolume = dashVolume;
            MigrateWalkClip();
        }

        private void MigrateWalkClip()
        {
            if (walkClips == null) walkClips = System.Array.Empty<AudioClip>();
            if (walkClips.Length == 0 && walkClip != null) walkClips = new[] { walkClip };
            walkClip = null;
        }

        private static float Volume(float value, float fallback)
            => IsFinite(value) ? Mathf.Clamp01(value) : fallback;
        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
