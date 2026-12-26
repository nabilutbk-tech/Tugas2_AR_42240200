using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Fallback sederhana untuk perangkat non-ARCore (ARSession.state = Unsupported / NeedsInstall).
/// Menampilkan kamera belakang lewat WebCamTexture pada RawImage yang berada JAUH di belakang kubus,
/// lalu meletakkan kubus 1.2 m di depan kamera.
///
/// CATATAN JUJUR: bagian ini paling berisiko dan BELUM TERUJI di HP non-ARCore.
/// Skrip ini tidak mengubah pengaturan ARTugas2UnityManager dan aman bila referensi kosong.
/// </summary>
public class ARNonARCoreFallback : MonoBehaviour
{
    [Header("Referensi Scene (boleh kosong, dicari otomatis saat runtime)")]
    public Transform targetCube;
    public Camera arCamera;
    public Behaviour arCameraBackground;

    private WebCamTexture _webCamTexture;
    private RawImage _rawImage;
    private GameObject _fallbackCanvasGo;
    private bool _fallbackActive;

    // Jalankan pengecekan ketersediaan ARCore, lalu aktifkan fallback hanya bila perlu.
    private IEnumerator Start()
    {
        // ARSession.CheckAvailability() berupa coroutine; tunggu sampai state pasti.
        yield return ARSession.CheckAvailability();

        // Perangkat mendukung ARCore -> jangan lakukan apa pun.
        if (ARSession.state != ARSessionState.Unsupported &&
            ARSession.state != ARSessionState.NeedsInstall)
        {
            yield break;
        }

        yield return EnableFallbackRoutine();
    }

    private IEnumerator EnableFallbackRoutine()
    {
        _fallbackActive = true;
        ResolveReferences();

        // Matikan latar AR dan ubah clearFlags kamera agar kubus tetap terlihat.
        if (arCameraBackground != null)
        {
            arCameraBackground.enabled = false;
        }
        if (arCamera != null)
        {
            arCamera.clearFlags = CameraClearFlags.SolidColor;
            arCamera.backgroundColor = Color.black;
        }

        // Letakkan kubus 1.2 m di depan kamera saat fallback aktif.
        PlaceCubeInFrontOfCamera();

        if (arCamera == null)
        {
            Debug.LogWarning("[ARNonARCoreFallback] Kamera tidak ditemukan; latar kamera fallback tidak dibuat.");
            yield break;
        }

        // Minta izin kamera sebelum membuat WebCamTexture.
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        }
        if (!Application.HasUserAuthorization(UserAuthorization.WebCam))
        {
            Debug.LogWarning("[ARNonARCoreFallback] Izin kamera ditolak; latar kamera tidak ditampilkan.");
            yield break;
        }

        // Pilih kamera belakang (non-front facing); bila tidak ada, pakai kamera pertama.
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices == null || devices.Length == 0)
        {
            Debug.LogWarning("[ARNonARCoreFallback] Tidak ada kamera perangkat yang terdeteksi.");
            yield break;
        }

        string backCameraName = null;
        for (int i = 0; i < devices.Length; i++)
        {
            if (!devices[i].isFrontFacing)
            {
                backCameraName = devices[i].name;
                break;
            }
        }
        if (string.IsNullOrEmpty(backCameraName))
        {
            backCameraName = devices[0].name;
        }

        // Buat dan jalankan WebCamTexture. Bungkus try/catch agar tidak crash bila kamera gagal.
        bool webCamStarted = false;
        try
        {
            _webCamTexture = new WebCamTexture(backCameraName, 1280, 720, 30);
            _webCamTexture.Play();
            webCamStarted = true;
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[ARNonARCoreFallback] Gagal memulai WebCamTexture: " + ex.Message);
            _webCamTexture = null;
        }

        if (!webCamStarted || _webCamTexture == null)
        {
            yield break;
        }

        EnsureCanvasAndRawImage();
        if (_rawImage != null)
        {
            _rawImage.texture = _webCamTexture;
        }

        // Beri beberapa frame agar ukuran dan orientasi kamera terbaca valid.
        for (int i = 0; i < 15 && _webCamTexture != null; i++)
        {
            if (_webCamTexture.width > 16 && _webCamTexture.height > 16)
            {
                break;
            }
            yield return null;
        }

        UpdatePreviewLayout();
    }

    private void ResolveReferences()
    {
        if (arCamera == null)
        {
            arCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        }
        if (arCameraBackground == null && arCamera != null)
        {
            arCameraBackground = arCamera.GetComponent<ARCameraBackground>();
        }
        if (arCameraBackground == null)
        {
            arCameraBackground = FindFirstObjectByType<ARCameraBackground>();
        }
    }

    private void PlaceCubeInFrontOfCamera()
    {
        if (targetCube == null || arCamera == null)
        {
            return;
        }

        Transform cam = arCamera.transform;
        Vector3 forward = cam.forward;
        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = Vector3.forward;
        }

        targetCube.gameObject.SetActive(true);
        targetCube.position = cam.position + forward.normalized * 1.2f;
    }

    // Canvas Screen Space - Camera diletakkan jauh (>= 20 m) di belakang kubus (1.2 m),
    // bukan Screen Space - Overlay, supaya kubus tidak tertutup video kamera.
    private void EnsureCanvasAndRawImage()
    {
        if (_rawImage != null || arCamera == null)
        {
            return;
        }

        _fallbackCanvasGo = new GameObject("FallbackCameraCanvas");
        Canvas canvas = _fallbackCanvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = arCamera;
        canvas.planeDistance = ComputeFarPlaneDistance();
        canvas.sortingOrder = -100;
        // Sengaja tanpa GraphicRaycaster agar RawImage tidak menangkap sentuhan tombol UI.

        GameObject rawGo = new GameObject("FallbackCameraRawImage", typeof(RectTransform), typeof(RawImage));
        rawGo.transform.SetParent(_fallbackCanvasGo.transform, false);

        _rawImage = rawGo.GetComponent<RawImage>();
        _rawImage.raycastTarget = false;
        _rawImage.color = Color.white;

        RectTransform rt = _rawImage.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
    }

    private float ComputeFarPlaneDistance()
    {
        float far = arCamera != null ? arCamera.farClipPlane : 1000f;
        float targetDistance = Mathf.Max(20f, 1.2f + 10f);
        float maxDistance = Mathf.Max(1.25f, far - 1f);
        return Mathf.Min(targetDistance, maxDistance);
    }

    private void Update()
    {
        if (!_fallbackActive)
        {
            return;
        }
        UpdatePreviewLayout();
    }

    // Tangani rotasi video dan cermin vertikal. videoVerticallyMirrored bisa berubah
    // setelah beberapa frame, jadi diperiksa ulang setiap Update.
    private void UpdatePreviewLayout()
    {
        if (_rawImage == null || _webCamTexture == null)
        {
            return;
        }

        RectTransform rt = _rawImage.rectTransform;
        int rotationAngle = _webCamTexture.videoRotationAngle;
        bool sideways = Mathf.Abs(rotationAngle % 180) == 90;

        // Tanpa CanvasScaler, satuan RectTransform = piksel layar.
        Vector2 targetSize = sideways
            ? new Vector2(Screen.height, Screen.width)
            : new Vector2(Screen.width, Screen.height);
        if (rt.sizeDelta != targetSize)
        {
            rt.sizeDelta = targetSize;
        }

        // videoRotationAngle adalah sudut searah jarum jam; UI positif Z berlawanan jarum jam.
        rt.localEulerAngles = new Vector3(0f, 0f, -rotationAngle);

        // Balik sumbu Y lokal bila citra kamera terbalik vertikal.
        rt.localScale = _webCamTexture.videoVerticallyMirrored
            ? new Vector3(1f, -1f, 1f)
            : Vector3.one;
    }

    private void OnDestroy()
    {
        if (_webCamTexture != null)
        {
            if (_webCamTexture.isPlaying)
            {
                _webCamTexture.Stop();
            }
            Destroy(_webCamTexture);
            _webCamTexture = null;
        }

        if (_fallbackCanvasGo != null)
        {
            Destroy(_fallbackCanvasGo);
            _fallbackCanvasGo = null;
        }
    }
}
