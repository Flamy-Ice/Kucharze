using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace ModularMovement
{
    // Gently shifts a lobby-style Cinemachine view while keeping the whole room on screen.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(CinemachineCamera))]
    [DefaultExecutionOrder(-100)]
    public sealed class RestaurantCameraRig : MonoBehaviour
    {
        [SerializeField] private RestaurantGrid room;
        [SerializeField] private Camera outputCamera;
        [SerializeField, Range(10, 100), Tooltip("Vertical lens angle in degrees. The lobby uses 25 degrees.")] private float fieldOfView = 25;
        [SerializeField, Range(15, 85), Tooltip("Downward angle in degrees. The lobby uses 45 degrees.")] private float pitch = 45;
        [SerializeField, Range(0, 1)] private float followStrength = 0.15f;
        [SerializeField, Tooltip("Maximum displacement from the room center along world X/Z, in meters.")]
        private Vector2 maximumOffset = new Vector2(0.6f, 0.4f);
        [SerializeField, Min(0.01f), Tooltip("Follow response time in seconds.")] private float smoothTime = 0.8f;
        [SerializeField, Min(0), Tooltip("Additional room framing margin in meters.")] private float framingPadding = 0.25f;
        [SerializeField, Min(0), Tooltip("Extra distance in meters. The camera never zooms inside the safe room frame.")]
        private float extraDistance;
        [SerializeField, Min(1), Tooltip("Closest allowed distance from the room focus, in meters. Larger rooms can move the camera farther away.")]
        private float minimumDistance = 20f;
        [SerializeField, Min(0.05f), Tooltip("Seconds between room-bound checks during play. Editing updates immediately.")]
        private float boundsRefreshInterval = 0.25f;
        private CinemachineCamera virtualCamera;
        private Vector3 offset;
        private Vector3 velocity;
        private Bounds roomBounds;
        private readonly List<Bounds> framingParts = new List<Bounds>();
        private bool hasBounds;
        private RestaurantGrid cachedRoom;
        private float nextBoundsRefresh;
        private Vector3 framingCenter;
        private Vector3 centerVelocity;
        private bool hasCenter;

        private void OnEnable() { offset = velocity = centerVelocity = Vector3.zero; hasCenter = false; RefreshRoomBounds(); FrameNow(); }
        private void LateUpdate() => FrameNow();

        public void RefreshRoomBounds()
        {
            hasBounds = room != null;
            if (hasBounds) roomBounds = room.GetWorldBounds(framingParts);
            cachedRoom = room;
            nextBoundsRefresh = Time.unscaledTime + Mathf.Max(0.05f, boundsRefreshInterval);
        }

        public void FrameNow()
        {
            if (room == null || outputCamera == null) return;
            if (virtualCamera == null) virtualCamera = GetComponent<CinemachineCamera>();
            if (!Application.isPlaying || !hasBounds || cachedRoom != room || Time.unscaledTime >= nextBoundsRefresh) RefreshRoomBounds();
            Bounds bounds = roomBounds;
            if (!Application.isPlaying || !hasCenter) { framingCenter = bounds.center; hasCenter = true; }
            else framingCenter = Vector3.SmoothDamp(framingCenter, bounds.center, ref centerVelocity,
                Mathf.Max(0.01f, smoothTime), Mathf.Infinity, Time.deltaTime);
            Vector3 desired = Vector3.zero;
            int count = 0;
            foreach (RestaurantCameraTarget target in RestaurantCameraTarget.Active)
            {
                if (target == null || target.gameObject.scene != room.gameObject.scene) continue;
                desired += target.transform.position;
                count++;
            }
            if (count > 0) desired = (desired / count - bounds.center) * followStrength;
            desired = new Vector3(Mathf.Clamp(desired.x, -Mathf.Abs(maximumOffset.x), Mathf.Abs(maximumOffset.x)), 0,
                Mathf.Clamp(desired.z, -Mathf.Abs(maximumOffset.y), Mathf.Abs(maximumOffset.y)));
            offset = Application.isPlaying ? Vector3.SmoothDamp(offset, desired, ref velocity,
                Mathf.Max(0.01f, smoothTime), Mathf.Infinity, Time.deltaTime) : Vector3.zero;
            Quaternion rotation = Quaternion.Euler(pitch, 0, 0);
            // Reserve the entire allowed movement envelope so following never causes zoom pumping.
            Vector3 margin = Vector3.one * Mathf.Max(0, framingPadding)
                + new Vector3(Mathf.Abs(maximumOffset.x), 0, Mathf.Abs(maximumOffset.y));
            float requiredDistance = RestaurantCameraFraming.RequiredDistance(
                framingParts, framingCenter, rotation, fieldOfView, outputCamera.aspect, margin, out float verticalOffset);
            float distance = Mathf.Max(Mathf.Max(1, minimumDistance), requiredDistance) + Mathf.Max(0, extraDistance);
            transform.SetPositionAndRotation(
                framingCenter + offset + rotation * new Vector3(0, verticalOffset, -distance), rotation);
            var lens = virtualCamera.Lens;
            lens.ModeOverride = LensSettings.OverrideModes.Perspective;
            lens.FieldOfView = fieldOfView;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = distance + Vector3.Distance(framingCenter, bounds.center) + (bounds.extents + margin).magnitude + 10;
            virtualCamera.Lens = lens;
        }
    }
}
