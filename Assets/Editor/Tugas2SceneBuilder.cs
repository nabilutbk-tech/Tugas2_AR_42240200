using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// Opsi cepat Tugas 2 AR (P4-P7): membangun Canvas, HUD 4 baris, 5 tombol Thumb Zone,
/// menyambungkan OnClick, serta mengisi referensi ARTugas2UnityManager dan ARNonARCoreFallback.
/// AR Session dan XR Origin (Mobile AR) TETAP dibuat manual oleh mahasiswa.
/// Jalankan lewat menu: Tugas2 > Bangun UI & Wiring.
/// </summary>
public static class Tugas2SceneBuilder
{
    private const string NamaMahasiswa = "Nabil Ghibran";
    private const string NimMahasiswa = "42240200";
    private const string CloudUrl = "https://raw.githubusercontent.com/nabilutbk-tech/Tugas2_AR_42240200/main/cloud_status.json";
    private const string GeneratedCanvasName = "Tugas2_Canvas";
    private const int UiLayer = 5;

    private const string InitialHudText =
        "TUGAS 2 AR (P4-P7) | Nabil Ghibran (42240200)\n" +
        "FPS: 60 (Min 60) | Cahaya: TERANG | Pos: (0.00,0.00,1.20)m\n" +
        "IoT: AMAN (26.5C, 58%) | SYNC #0 (0 ms) | Skala: TERKUNCI 1:1\n" +
        "Info: Unit normal - siap pantau Cloud/IoT";

    [MenuItem("Tugas2/Bangun UI & Wiring")]
    public static void BuildUiAndWiring()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Tugas 2 AR", "Hentikan Play Mode dulu sebelum menjalankan builder.", "OK");
            return;
        }

        // TMP_Text tidak akan tampil tanpa TMP Essential Resources.
        if (TMP_Settings.GetSettings() == null)
        {
            EditorUtility.DisplayDialog(
                "Tugas 2 AR - TMP Essentials belum ada",
                "Import TextMeshPro Essential Resources dulu lewat menu:\n" +
                "Window > TextMeshPro > Import TMP Essential Resources\n\n" +
                "Setelah selesai, jalankan lagi Tugas2 > Bangun UI & Wiring.",
                "OK");
            return;
        }

        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont == null)
        {
            EditorUtility.DisplayDialog(
                "Tugas 2 AR - Font TMP belum ada",
                "Font default TextMeshPro belum tersedia. Jalankan:\n" +
                "Window > TextMeshPro > Import TMP Essential Resources\n\n" +
                "lalu ulangi Tugas2 > Bangun UI & Wiring.",
                "OK");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || string.IsNullOrEmpty(scene.name))
        {
            EditorUtility.DisplayDialog("Tugas 2 AR", "Tidak ada scene aktif yang valid.", "OK");
            return;
        }

        // Kumpulkan Canvas lama (termasuk Canvas buatan manual) agar UI tidak dobel.
        List<GameObject> oldCanvasObjects = new List<GameObject>();
        List<string> oldCanvasNames = new List<string>();
        Canvas[] existingCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Canvas existingCanvas in existingCanvases)
        {
            if (existingCanvas == null)
            {
                continue;
            }

            Transform parent = existingCanvas.transform.parent;
            if (parent != null && parent.GetComponentInParent<Canvas>(true) != null)
            {
                continue; // Canvas bersarang ikut terhapus bersama Canvas induknya
            }

            if (!oldCanvasObjects.Contains(existingCanvas.gameObject))
            {
                oldCanvasObjects.Add(existingCanvas.gameObject);
                oldCanvasNames.Add(existingCanvas.gameObject.name);
            }
        }

        if (!EditorUtility.DisplayDialog(
            "Tugas 2 AR - Bangun UI & Wiring",
            "Builder akan:\n" +
            "- membuat/menemukan VirtualCube, Directional Light, Tugas2Manager, ARNonARCoreFallback\n" +
            "- membuat ulang Canvas, HUD 4 baris, dan 5 tombol Thumb Zone\n" +
            "- menyambungkan OnClick dan referensi ARTugas2UnityManager\n\n" +
            "AR Session dan XR Origin (Mobile AR) TIDAK dibuat otomatis.\n" +
            "Scene aktif: " + scene.name + "\n\nLanjutkan?",
            "Bangun", "Batal"))
        {
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Tugas2: Bangun UI & Wiring");
        int undoGroup = Undo.GetCurrentGroup();

        if (oldCanvasObjects.Count > 0)
        {
            string oldList = string.Join(", ", oldCanvasNames.ToArray());
            bool hasManualCanvas = false;
            foreach (GameObject oldCanvas in oldCanvasObjects)
            {
                if (oldCanvas.name != GeneratedCanvasName)
                {
                    hasManualCanvas = true;
                    break;
                }
            }

            if (hasManualCanvas && !EditorUtility.DisplayDialog(
                "Tugas 2 AR - Canvas lama ditemukan",
                "Scene sudah memiliki Canvas: " + oldList + ".\n\n" +
                "Canvas lama akan DIHAPUS dan diganti UI Tugas2 yang baru (bisa di-Undo dengan Ctrl+Z).\n" +
                "Lanjutkan?",
                "Hapus & Bangun Ulang", "Batal"))
            {
                return;
            }

            foreach (GameObject oldCanvas in oldCanvasObjects)
            {
                Undo.DestroyObjectImmediate(oldCanvas);
            }
        }

        List<string> warnings = new List<string>();

        // 1. VirtualCube: kubus 0.25 m di posisi (0, 0, 1.2).
        GameObject cubeGo = FindRoot("VirtualCube");
        bool cubeCreated = false;
        if (cubeGo == null)
        {
            cubeGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cubeGo.name = "VirtualCube";
            cubeCreated = true;
            Undo.RegisterCreatedObjectUndo(cubeGo, "Buat VirtualCube");
            cubeGo.transform.rotation = Quaternion.identity;
        }
        else
        {
            Undo.RecordObject(cubeGo.transform, "Atur VirtualCube");
        }
        cubeGo.SetActive(true);
        cubeGo.transform.position = new Vector3(0f, 0f, 1.2f);
        cubeGo.transform.localScale = Vector3.one * 0.25f;

        Renderer cubeRenderer = cubeGo.GetComponent<Renderer>();
        if (cubeRenderer == null)
        {
            cubeRenderer = cubeGo.GetComponentInChildren<Renderer>(true);
        }
        Transform cubeTransform = cubeGo.transform;
        if (cubeRenderer == null)
        {
            warnings.Add("VirtualCube tidak memiliki Renderer. Hapus VirtualCube lalu jalankan builder lagi.");
        }

        // 2. Directional Light dengan Soft Shadows dan intensitas awal 1.30 (mode TERANG).
        Light mainLight = null;
        Light[] existingLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Light light in existingLights)
        {
            if (light != null && light.type == LightType.Directional)
            {
                mainLight = light;
                break;
            }
        }

        if (mainLight == null)
        {
            GameObject lightGo = FindRoot("Directional Light");
            bool lightCreated = lightGo == null;
            if (lightCreated)
            {
                lightGo = new GameObject("Directional Light");
                Undo.RegisterCreatedObjectUndo(lightGo, "Buat Directional Light");
            }
            else
            {
                Undo.RecordObject(lightGo, "Tambah Directional Light");
            }

            mainLight = lightGo.AddComponent<Light>();
            mainLight.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        Undo.RecordObject(mainLight, "Atur Directional Light");
        mainLight.type = LightType.Directional;
        mainLight.intensity = 1.3f;
        mainLight.shadows = LightShadows.Soft;
        EditorUtility.SetDirty(mainLight);

        // 3. Cari kamera AR dan ARCameraBackground (dari XR Origin yang dibuat manual).
        Camera arCamera = null;
        ARCameraBackground arBackground = null;

        ARCameraBackground[] backgrounds = Object.FindObjectsByType<ARCameraBackground>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (backgrounds.Length > 0)
        {
            arBackground = backgrounds[0];
            arCamera = arBackground.GetComponent<Camera>();
        }

        if (arCamera == null)
        {
            Camera[] cameras = Object.FindObjectsByType<Camera>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Camera cam in cameras)
            {
                if (cam != null && cam.CompareTag("MainCamera"))
                {
                    arCamera = cam;
                    break;
                }
            }
        }

        if (arBackground == null && arCamera != null)
        {
            arBackground = arCamera.GetComponent<ARCameraBackground>();
        }

        if (arCamera == null)
        {
            warnings.Add("Kamera AR tidak ditemukan. Buat AR Session + XR Origin (Mobile AR) dulu, lalu jalankan builder lagi.");
        }
        if (arBackground == null)
        {
            warnings.Add("ARCameraBackground tidak ditemukan di kamera AR. Pastikan XR Origin memakai Main Camera dengan ARCameraBackground.");
        }

        // 4. Tugas2Manager + ARTugas2UnityManager.
        ARTugas2UnityManager manager = Object.FindFirstObjectByType<ARTugas2UnityManager>(FindObjectsInactive.Include);
        if (manager == null)
        {
            GameObject managerGo = FindRoot("Tugas2Manager");
            bool managerCreated = managerGo == null;
            if (managerCreated)
            {
                managerGo = new GameObject("Tugas2Manager");
                Undo.RegisterCreatedObjectUndo(managerGo, "Buat Tugas2Manager");
            }
            else
            {
                Undo.RecordObject(managerGo, "Tambah ARTugas2UnityManager");
            }

            managerGo.SetActive(true);
            manager = managerGo.AddComponent<ARTugas2UnityManager>();
        }

        // 5. ARNonARCoreFallback.
        ARNonARCoreFallback fallback = Object.FindFirstObjectByType<ARNonARCoreFallback>(FindObjectsInactive.Include);
        if (fallback == null)
        {
            GameObject fallbackGo = FindRoot("ARNonARCoreFallback");
            bool fallbackCreated = fallbackGo == null;
            if (fallbackCreated)
            {
                fallbackGo = new GameObject("ARNonARCoreFallback");
                Undo.RegisterCreatedObjectUndo(fallbackGo, "Buat ARNonARCoreFallback");
            }
            else
            {
                Undo.RecordObject(fallbackGo, "Tambah ARNonARCoreFallback");
            }

            fallbackGo.SetActive(true);
            fallback = fallbackGo.AddComponent<ARNonARCoreFallback>();
        }

        // 6. Canvas + CanvasScaler (Scale With Screen Size 1080x1920).
        GameObject canvasGo = new GameObject(GeneratedCanvasName, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(canvasGo, "Buat Canvas Tugas2");
        canvasGo.layer = UiLayer;

        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;

        CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        // Ikuti lebar layar agar lebar panel dan tombol tetap konsisten di berbagai rasio HP.
        scaler.matchWidthOrHeight = 0f;
        scaler.referencePixelsPerUnit = 100f;

        canvasGo.AddComponent<GraphicRaycaster>();

        // 6a. HUD_Panel di atas + HUD_InfoText (4 baris).
        RectTransform hudRect = CreateUiRect("HUD_Panel", canvasGo.transform);
        Image hudBackground = hudRect.gameObject.AddComponent<Image>();
        hudBackground.color = new Color(0.02f, 0.03f, 0.06f, 0.72f);
        hudBackground.raycastTarget = false;

        hudRect.anchorMin = new Vector2(0f, 1f);
        hudRect.anchorMax = new Vector2(1f, 1f);
        hudRect.pivot = new Vector2(0.5f, 1f);
        hudRect.anchoredPosition = new Vector2(0f, -24f);
        hudRect.sizeDelta = new Vector2(-48f, 220f);

        TextMeshProUGUI hudText = CreateTmpText("HUD_InfoText", hudRect, defaultFont);
        hudText.text = InitialHudText;
        hudText.fontSize = 26f;
        hudText.fontSizeMin = 16f;
        hudText.fontSizeMax = 26f;
        hudText.alignment = TextAlignmentOptions.TopLeft;
        hudText.textWrappingMode = TextWrappingModes.NoWrap;
        hudText.overflowMode = TextOverflowModes.Overflow;
        hudText.lineSpacing = 6f;
        hudText.color = new Color(0.95f, 0.98f, 1f, 1f);

        RectTransform hudTextRect = hudText.rectTransform;
        hudTextRect.anchorMin = Vector2.zero;
        hudTextRect.anchorMax = Vector2.one;
        hudTextRect.offsetMin = new Vector2(16f, 12f);
        hudTextRect.offsetMax = new Vector2(-16f, -12f);

        // 6b. ThumbZone_Panel di bawah berisi 5 tombol (2 kolom + 1 tombol lebar).
        RectTransform thumbRect = CreateUiRect("ThumbZone_Panel", canvasGo.transform);
        Image thumbBackground = thumbRect.gameObject.AddComponent<Image>();
        thumbBackground.color = new Color(0.02f, 0.03f, 0.06f, 0.55f);
        thumbBackground.raycastTarget = false;

        thumbRect.anchorMin = new Vector2(0f, 0f);
        thumbRect.anchorMax = new Vector2(1f, 0f);
        thumbRect.pivot = new Vector2(0.5f, 0f);
        thumbRect.anchoredPosition = new Vector2(0f, 40f);
        thumbRect.sizeDelta = new Vector2(-48f, 380f);

        CreateButton(thumbRect, "Btn_SyncCloud", "Sync Cloud",
            new Vector2(10f, -10f), new Vector2(500f, 112f),
            new Color(0.08f, 0.40f, 0.75f, 0.95f), defaultFont, manager.OnSyncCloudClicked);

        CreateButton(thumbRect, "Btn_GantiStatusIoT", "Ganti Status IoT",
            new Vector2(522f, -10f), new Vector2(500f, 112f),
            new Color(0.71f, 0.33f, 0.04f, 0.95f), defaultFont, manager.OnCycleIoTStatusClicked);

        CreateButton(thumbRect, "Btn_UjiCahayaRedup", "Uji Cahaya Redup",
            new Vector2(10f, -134f), new Vector2(500f, 112f),
            new Color(0.43f, 0.16f, 0.85f, 0.95f), defaultFont, manager.OnToggleLightClicked);

        CreateButton(thumbRect, "Btn_KunciSkala1to1", "Kunci Skala 1:1",
            new Vector2(522f, -134f), new Vector2(500f, 112f),
            new Color(0.02f, 0.47f, 0.34f, 0.95f), defaultFont, manager.OnToggleScaleLockClicked);

        CreateButton(thumbRect, "Btn_ResetPosisiKubus", "Reset Posisi Kubus",
            new Vector2(10f, -258f), new Vector2(1012f, 112f),
            new Color(0.28f, 0.33f, 0.41f, 0.95f), defaultFont, manager.OnResetCubeFrontClicked);

        // 7. EventSystem (StandaloneInputModule butuh Active Input Handling = Both).
        EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include);
        if (eventSystem == null)
        {
            GameObject eventSystemGo = new GameObject("EventSystem");
            Undo.RegisterCreatedObjectUndo(eventSystemGo, "Buat EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<StandaloneInputModule>();
        }
        else if (eventSystem.GetComponent<BaseInputModule>() == null)
        {
            Undo.RecordObject(eventSystem.gameObject, "Tambah StandaloneInputModule");
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }

        // 8. Wiring referensi ARTugas2UnityManager.
        Undo.RecordObject(manager, "Wiring ARTugas2UnityManager");
        manager.namaMahasiswa = NamaMahasiswa;
        manager.nimMahasiswa = NimMahasiswa;
        manager.cloudEndpointUrl = CloudUrl;
        manager.targetCubeRenderer = cubeRenderer;
        manager.targetCubeTransform = cubeTransform;
        manager.mainDirectionalLight = mainLight;
        manager.hudInfoText = hudText;
        EditorUtility.SetDirty(manager);

        // 9. Wiring referensi ARNonARCoreFallback.
        Undo.RecordObject(fallback, "Wiring ARNonARCoreFallback");
        fallback.targetCube = cubeTransform;
        if (arCamera != null)
        {
            fallback.arCamera = arCamera;
        }
        if (arBackground != null)
        {
            fallback.arCameraBackground = arBackground;
        }
        EditorUtility.SetDirty(fallback);

        EditorSceneManager.MarkSceneDirty(scene);
        Undo.CollapseUndoOperations(undoGroup);
        Selection.activeGameObject = manager.gameObject;

        StringBuilder report = new StringBuilder();
        report.AppendLine("Selesai! Scene '" + scene.name + "' sudah dibangun:");
        report.AppendLine("- VirtualCube (0, 0, 1.2 m; skala 0.25)");
        report.AppendLine("- Directional Light (intensity 1.30, Soft Shadows)");
        report.AppendLine("- Tugas2Manager + ARTugas2UnityManager (identitas & Raw URL terisi)");
        report.AppendLine("- ARNonARCoreFallback (referensi terisi bila kamera AR ada)");
        report.AppendLine("- Canvas 1080x1920: HUD_InfoText 4 baris + 5 tombol Thumb Zone");
        report.AppendLine("- OnClick kelima tombol tersambung ke ARTugas2UnityManager");
        report.AppendLine("- EventSystem tersedia");

        if (warnings.Count > 0)
        {
            report.AppendLine();
            report.AppendLine("PERLU DICEK:");
            foreach (string warning in warnings)
            {
                report.AppendLine("- " + warning);
            }
        }

        report.AppendLine();
        report.AppendLine("Langkah berikutnya:");
        report.AppendLine("1. Simpan scene (Ctrl+S).");
        report.AppendLine("2. AR Session + XR Origin (Mobile AR) harus sudah ada di scene. Jika belum, buat manual lalu jalankan menu ini lagi.");
        report.AppendLine("3. Pastikan Active Input Handling = Both (agar tombol merespons), lalu Build & Run ke HP.");

        EditorUtility.DisplayDialog("Tugas 2 AR - Selesai", report.ToString(), "OK");
    }

    private static GameObject FindRoot(string objectName)
    {
        Scene scene = SceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == objectName)
            {
                return root;
            }
        }
        return null;
    }

    private static RectTransform CreateUiRect(string objectName, Transform parent)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static TextMeshProUGUI CreateTmpText(string objectName, Transform parent, TMP_FontAsset font)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.enableAutoSizing = true;
        tmp.alignment = TextAlignmentOptions.TopLeft;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Button CreateButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 topLeft,
        Vector2 size,
        Color backgroundColor,
        TMP_FontAsset font,
        UnityAction onClick)
    {
        GameObject go = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        go.layer = UiLayer;
        go.transform.SetParent(parent, false);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = topLeft;
        rect.sizeDelta = size;

        Image image = go.GetComponent<Image>();
        image.color = backgroundColor;
        image.raycastTarget = true;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
        colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        if (onClick != null)
        {
            UnityEventTools.AddPersistentListener(button.onClick, onClick);
        }

        TextMeshProUGUI labelText = CreateTmpText("Label", go.transform, font);
        labelText.text = label;
        labelText.fontSize = 30f;
        labelText.fontSizeMin = 18f;
        labelText.fontSizeMax = 30f;
        labelText.alignment = TextAlignmentOptions.Center;

        RectTransform labelRect = labelText.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(12f, 4f);
        labelRect.offsetMax = new Vector2(-12f, -4f);

        return button;
    }
}
