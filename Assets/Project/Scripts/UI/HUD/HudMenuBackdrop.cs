using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Experimental.Rendering;
using UnityEngine.UI;

namespace ModularMovement
{
    // Owns the live menu texture without changing the camera or relying on a global scene texture.
    [DisallowMultipleComponent]
    public sealed class HudMenuBackdrop : MonoBehaviour
    {
        [SerializeField, Range(1, 8), Tooltip("Scene capture reduction. Higher values make the existing Gaussian blur broader and cheaper.")]
        private int captureDownsample = 2;
        public int CaptureDownsample => Mathf.Clamp(captureDownsample, 1, 8);
        private Camera sourceCamera;
        private RawImage blurImage;
        private Texture previousTexture;
        private Material previousMaterial;
        private Material captureMaterial;
        private RTHandle capture;
        private bool previousEnabled;

        private void OnEnable()
        {
            blurImage = GetComponentInChildren<RawImage>(true);
            if (blurImage == null) return;
            previousEnabled = blurImage.enabled;
            previousTexture = blurImage.texture;
            previousMaterial = blurImage.material;
            blurImage.enabled = false;
            captureMaterial = new Material(previousMaterial);
            blurImage.material = captureMaterial;
            RefreshCapture();
        }

        private void LateUpdate() => RefreshCapture();

        public void RefreshCapture()
        {
            if (blurImage == null || captureMaterial == null) return;
            var camera = Camera.main;
            if (camera == null)
                foreach (var candidate in Camera.allCameras)
                    if (candidate.isActiveAndEnabled && candidate.cameraType == CameraType.Game
                        && candidate.gameObject.scene == gameObject.scene && candidate.targetTexture == null)
                    { if (camera != null) { camera = null; break; } camera = candidate; }
            if (camera != sourceCamera)
            { ReleaseCapture(); sourceCamera = camera; }
            if (sourceCamera == null) { blurImage.enabled = false; return; }
            int width = Mathf.Max(1, (sourceCamera.pixelWidth + CaptureDownsample - 1) / CaptureDownsample);
            int height = Mathf.Max(1, (sourceCamera.pixelHeight + CaptureDownsample - 1) / CaptureDownsample);
            if (capture != null && capture.rt.width == width && capture.rt.height == height)
            {
                HudMenuCaptureFeature.Register(sourceCamera, capture);
                blurImage.enabled = true;
                return;
            }
            ReleaseCapture();
            capture = RTHandles.Alloc(width, height, colorFormat: GraphicsFormat.R8G8B8A8_UNorm,
                filterMode: FilterMode.Bilinear, wrapMode: TextureWrapMode.Clamp, name: "Pause Menu Scene");
            HudMenuCaptureFeature.Register(sourceCamera, capture);
            blurImage.texture = capture.rt;
            captureMaterial.mainTexture = capture.rt;
            blurImage.enabled = true;
        }

        private void ReleaseCapture()
        {
            if (capture == null) return;
            HudMenuCaptureFeature.Unregister(sourceCamera, capture);
            capture.Release();
            capture = null;
        }

        private void OnDisable()
        {
            if (blurImage != null)
            {
                blurImage.texture = previousTexture;
                blurImage.material = previousMaterial;
                blurImage.enabled = previousEnabled;
            }
            ReleaseCapture();
            if (captureMaterial != null) Destroy(captureMaterial);
            captureMaterial = null;
            previousMaterial = null;
            blurImage = null;
            previousTexture = null;
            sourceCamera = null;
        }
    }
}
