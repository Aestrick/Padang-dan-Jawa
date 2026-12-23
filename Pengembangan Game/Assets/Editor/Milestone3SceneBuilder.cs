using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Milestone3SceneBuilder
{
    private const string ScenePath = "Assets/Scenes/BunkerScene.unity";
    private const string TexturesDir = "Assets/Textures";
    private const string MaterialsDir = "Assets/Materials";
    private const string DataDir = "Assets/Data";
    private const string VolumeProfilePath = "Assets/Data/BunkerVolumeProfile.asset";
    private const string WilliamPrefabPath = "Assets/Models/william_afton.prefab";
    private const string WilliamPrefabAltPath = "Assets/Prefabs/five_nights_at_freddys_3__william_afton.prefab";
    private const string WilliamGlbPath = "Assets/Models/william_afton.glb";
    private const string WilliamGlbAltPath = "Assets/Models/five_nights_at_freddys_3__william_afton.glb";

    [MenuItem("Tools/Milestone 3/Build BunkerScene")]
    public static void Build()
    {
        EnsureFolder(TexturesDir);
        EnsureFolder(MaterialsDir);
        EnsureFolder(DataDir);

        // 1. Configure URP Asset anti-blur settings & ensure active URP pipeline
        ConfigureURPAsset();

        // 1b. Convert any legacy/Standard materials in Assets/Materials to URP/Lit
        ConvertAllMaterialsToURP();

        // 2. Generate procedural PBR textures & materials
        Material matWall = CreateConcreteWallMaterial();
        Material matFloor = CreateBunkerFloorMaterial();
        Material matCeiling = CreateCeilingMaterial();
        Material matIron = CreateDarkIronMaterial();
        Material matNote = CreateNotePaperMaterial();
        Material matKeycard = CreateEmissiveAccentMaterial("Mat_Keycard_Cyan", new Color(0.15f, 0.78f, 0.98f, 1f), new Color(0.1f, 0.9f, 1.3f, 1f));
        Material matBattery = CreateEmissiveAccentMaterial("Mat_Battery_Green", new Color(0.22f, 0.9f, 0.35f, 1f), new Color(0.15f, 1.1f, 0.3f, 1f));
        Material matLockedDoor = CreateLitMaterial("Mat_LockedDoor_RedIron", null, new Color(0.32f, 0.13f, 0.12f, 1f), 0.42f, 0.75f, Vector2.one);

        // 3. Create 4 Lore NoteData ScriptableObjects in Assets/Data/
        NoteData noteObserver = CreateOrUpdateNoteAsset(
            $"{DataDir}/Note_Observer.asset",
            "Catatan #01 — Sifat The Observer",
            "Jika kau menemukan catatan ini, jangan panik dulu.\n\n" +
            "Subjek 09 (The Observer) masih dalam kondisi DORMANT selama sistem sekring belum disentuh. " +
            "Namun begitu kau mengambil sekring pertama, alarm darurat akan membangunkannya!\n\n" +
            "Ingat aturan mutlaknya: The Observer HANYA MEMBEKU saat terkena cahaya senter (Normal [F] atau UV [Q]) dan masuk pandangan matamu. " +
            "Semakin banyak sekring terpasang di FuseBox, semakin cepat ia memburu!"
        );

        NoteData noteKeycard = CreateOrUpdateNoteAsset(
            $"{DataDir}/Note_Keycard.asset",
            "Catatan #02 — Akses ID Card Teknisi",
            "Pintu baja menuju Sayap Utara (Gudang Gelap) sudah kami kunci rapat untuk menahan Subjek 09.\n\n" +
            "Aku meninggalkan ID Card Teknisi di atas meja sisi selatan Ruang Generator (Sayap Barat ini). " +
            "Ambil ID Card tersebut untuk membuka pintu Sayap Utara — sekring terakhir dan separuh kode lift tersimpan di dalam gudang."
        );

        NoteData noteUV = CreateOrUpdateNoteAsset(
            $"{DataDir}/Note_UVKeypad.asset",
            "Catatan #03 — Senter UV & Kode Terpecah",
            "Demi keamanan, kode 4 digit Keypad Lift kami pecah menjadi DUA bagian menggunakan tinta ultraviolet:\n\n" +
            "• Bagian 1 (2 digit awal) tertulis di dinding koridor Sayap Timur.\n" +
            "• Bagian 2 (2 digit akhir) tertulis di dinding utara Gudang Gelap (Sayap Utara).\n\n" +
            "Tekan [Q] untuk Senter UV (lebih boros baterai!). Ambil baterai cadangan (+45%) di meja jika daya menipis."
        );

        NoteData noteElevator = CreateOrUpdateNoteAsset(
            $"{DataDir}/Note_Elevator.asset",
            "Catatan #04 — Prosedur Evakuasi Lift",
            "Langkah evakuasi darurat Bunker Sektor-09:\n" +
            "1. Ambil ID Card Teknisi di Sayap Barat untuk membuka Gudang Gelap.\n" +
            "2. Kumpulkan 3 sekring kuning dan pasang semuanya di FuseBox dekat pintu keluar Central Hub.\n" +
            "3. Setelah listrik menyala (3/3), gabungkan 2 bagian kode UV dan masukkan 4 digitnya di Keypad.\n" +
            "4. Segera lari (Shift) masuk ke Elevator Bay — hati-hati stamina bisa habis!"
        );

        // 4. Open BunkerScene
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        // 5. Atmosphere & Fog
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.025f, 0.045f, 0.035f, 1f);
        RenderSettings.fogDensity = 0.04f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.035f, 0.045f, 0.04f, 1f);

        // 6. Rebuild expanded 4-zone bunker geometry (~40x36m)
        Transform bunkerRoot = BuildBunkerGeometry(matWall, matFloor, matCeiling, matIron);

        // 7. Find key scene objects
        FirstPersonController player = Object.FindFirstObjectByType<FirstPersonController>();
        ObserverAI observer = Object.FindFirstObjectByType<ObserverAI>();
        FuseBox fuseBox = Object.FindFirstObjectByType<FuseBox>();
        KeypadDoor keypadDoor = Object.FindFirstObjectByType<KeypadDoor>();
        EscapeTrigger escapeTrigger = Object.FindFirstObjectByType<EscapeTrigger>();

        // 8. Position Player at Central Hub spawn & configure camera SMAA + flashlight shadows
        if (player != null)
        {
            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            player.transform.position = new Vector3(0f, 1.0f, -2.5f);
            player.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            if (cc != null) cc.enabled = true;

            Camera cam = player.PlayerCamera ?? player.GetComponentInChildren<Camera>(true);
            if (cam != null)
            {
                UniversalAdditionalCameraData camData = cam.GetComponent<UniversalAdditionalCameraData>();
                if (camData == null) camData = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                camData.SetRenderer(0);
                camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                camData.antialiasingQuality = AntialiasingQuality.High;
                camData.renderPostProcessing = true;
            }

            // Sync URP-safe flashlight defaults onto FirstPersonController serialized fields
            SerializedObject playerSo = new SerializedObject(player);
            SerializedProperty prop;
            if ((prop = playerSo.FindProperty("normalIntensity")) != null) prop.floatValue = 8f;
            if ((prop = playerSo.FindProperty("normalRange")) != null) prop.floatValue = 20f;
            if ((prop = playerSo.FindProperty("normalSpotAngle")) != null) prop.floatValue = 55f;
            if ((prop = playerSo.FindProperty("uvIntensity")) != null) prop.floatValue = 10f;
            if ((prop = playerSo.FindProperty("uvRange")) != null) prop.floatValue = 18f;
            if ((prop = playerSo.FindProperty("uvSpotAngle")) != null) prop.floatValue = 55f;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            Light[] playerLights = player.GetComponentsInChildren<Light>(true);
            foreach (Light l in playerLights)
            {
                if (l.type == LightType.Spot)
                {
                    l.intensity = 8f;
                    l.range = 20f;
                    l.spotAngle = 55f;
                    l.shadows = LightShadows.Soft;
                }
            }
        }

        // Disable shadows on all non-player lights for GTX 1650 performance
        Light[] allLights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (Light l in allLights)
        {
            if (player != null && l.transform.IsChildOf(player.transform)) continue;
            l.shadows = LightShadows.None;
        }

        // 9. Position FuseBox, KeypadDoor, ExitDoor, ElevatorBay / EscapeTrigger
        Transform exitDoor = null;
        if (fuseBox == null)
        {
            GameObject fbGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fbGo.name = "FuseBox";
            fbGo.transform.localScale = new Vector3(1.1f, 1.2f, 0.35f);
            MeshRenderer fbMr = fbGo.GetComponent<MeshRenderer>();
            if (fbMr != null && matIron != null) fbMr.sharedMaterial = matIron;
            fuseBox = fbGo.AddComponent<FuseBox>();
        }

        if (fuseBox != null)
        {
            // Dinding Hub_South_L berada di Z = -6.0 dengan ketebalan 0.5 (muka depan Z = -5.75).
            // Dengan Z = -5.48 dan ketebalan 0.45, FuseBox menonjol jelas keluar dari dinding (-5.705 .. -5.255) agar pasti terkena Raycast.
            fuseBox.gameObject.SetActive(true);
            fuseBox.transform.position = new Vector3(-3.2f, 1.3f, -5.48f);
            fuseBox.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            fuseBox.transform.localScale = new Vector3(1.1f, 1.2f, 0.45f);

            int defaultLayer = LayerMask.NameToLayer("Default");
            foreach (Transform t in fuseBox.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = defaultLayer;
            }

            BoxCollider fbCol = fuseBox.GetComponent<BoxCollider>();
            if (fbCol == null) fbCol = fuseBox.gameObject.AddComponent<BoxCollider>();
            fbCol.enabled = true;
            fbCol.isTrigger = false;
            fbCol.center = Vector3.zero;
            fbCol.size = Vector3.one;

            EditorUtility.SetDirty(fuseBox.gameObject);
        }

        // Ensure KeypadDoor exists in BunkerScene so 4-digit UV code & KeypadUI flow works
        if (keypadDoor == null)
        {
            GameObject kpGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            kpGo.name = "KeypadDoor";
            kpGo.transform.localScale = new Vector3(0.45f, 0.65f, 0.14f);
            MeshRenderer kpMr = kpGo.GetComponent<MeshRenderer>();
            if (kpMr != null && matIron != null) kpMr.sharedMaterial = matIron;
            keypadDoor = kpGo.AddComponent<KeypadDoor>();
        }

        if (keypadDoor != null)
        {
            keypadDoor.transform.position = new Vector3(2.4f, 1.35f, -5.65f);
            keypadDoor.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
            SerializedObject kpSo = new SerializedObject(keypadDoor);
            SerializedProperty exitDoorProp = kpSo.FindProperty("exitDoor");
            if (exitDoorProp != null && exitDoorProp.objectReferenceValue != null)
            {
                exitDoor = exitDoorProp.objectReferenceValue as Transform;
            }
        }

        if (exitDoor == null)
        {
            GameObject foundDoor = GameObject.Find("ExitDoor");
            if (foundDoor != null)
            {
                exitDoor = foundDoor.transform;
            }
            else
            {
                GameObject doorGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                doorGo.name = "ExitDoor";
                MeshRenderer doorMr = doorGo.GetComponent<MeshRenderer>();
                if (doorMr != null && matIron != null) doorMr.sharedMaterial = matIron;
                exitDoor = doorGo.transform;
            }
        }

        if (exitDoor != null)
        {
            exitDoor.gameObject.SetActive(true);
            exitDoor.SetParent(null, true);
            exitDoor.position = new Vector3(0f, 1.8f, -6.0f);
            exitDoor.rotation = Quaternion.identity;
            exitDoor.localScale = new Vector3(3.6f, 3.6f, 0.35f);

            // Pastikan ExitDoor TIDAK Static agar bisa digeser saat runtime
            foreach (Transform t in exitDoor.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.isStatic = false;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
            }

            BoxCollider doorCol = exitDoor.GetComponent<BoxCollider>();
            if (doorCol == null) doorCol = exitDoor.gameObject.AddComponent<BoxCollider>();
            doorCol.enabled = true;
            doorCol.isTrigger = false;
        }

        if (escapeTrigger == null)
        {
            GameObject foundEsc = GameObject.Find("EscapeTrigger");
            if (foundEsc != null)
            {
                escapeTrigger = foundEsc.GetComponent<EscapeTrigger>();
                if (escapeTrigger == null) escapeTrigger = foundEsc.AddComponent<EscapeTrigger>();
            }
            else
            {
                GameObject escGo = new GameObject("EscapeTrigger");
                escapeTrigger = escGo.AddComponent<EscapeTrigger>();
            }
        }

        if (escapeTrigger != null)
        {
            escapeTrigger.gameObject.SetActive(true);
            escapeTrigger.transform.SetParent(null, true);
            escapeTrigger.transform.position = new Vector3(0f, 1.8f, -9.2f);
            escapeTrigger.transform.rotation = Quaternion.identity;
            escapeTrigger.transform.localScale = Vector3.one;

            BoxCollider bc = escapeTrigger.GetComponent<BoxCollider>();
            if (bc == null) bc = escapeTrigger.gameObject.AddComponent<BoxCollider>();
            bc.enabled = true;
            bc.isTrigger = true;
            bc.center = Vector3.zero;
            bc.size = new Vector3(3.6f, 3.4f, 2.2f);
        }

        // 10. Position 3 FuseItems on grounded industrial tables/pedestals at room edges (no floating)
        const float TableHeight = 0.85f;
        FuseItem[] fuses = Object.FindObjectsByType<FuseItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        (Vector3 floorPos, Vector3 tableSize)[] fuseTablePlacements =
        {
            (new Vector3(-15.5f, 0f, 7.1f),  new Vector3(1.1f, TableHeight, 0.85f)),  // Sayap Barat (pinggir dinding Utara)
            (new Vector3(19.1f, 0f, 0.0f),   new Vector3(0.85f, TableHeight, 1.1f)),  // Sayap Timur (pinggir dinding Timur)
            (new Vector3(4.5f, 0f, 23.1f),   new Vector3(1.1f, TableHeight, 0.85f))   // Sayap Utara (pinggir dinding Utara)
        };
        for (int i = 0; i < fuses.Length; i++)
        {
            if (i < fuseTablePlacements.Length)
            {
                var placement = fuseTablePlacements[i];
                CreateSupportTable(
                    $"Fuse_{i + 1}_Table",
                    bunkerRoot,
                    placement.floorPos,
                    placement.tableSize,
                    matWall,
                    matIron
                );
                fuses[i].gameObject.name = $"Fuse_{i + 1}";
                PlaceObjectOnSurface(fuses[i].gameObject, placement.floorPos.x, placement.floorPos.z, placement.tableSize.y);
            }
        }

        // 11. Position TheObserver & integrate William Afton 3D model
        if (observer != null)
        {
            CharacterController occ = observer.GetComponent<CharacterController>();
            if (occ != null)
            {
                occ.enabled = false;
                occ.center = new Vector3(0f, occ.height * 0.5f, 0f);
            }

            CapsuleCollider cap = observer.GetComponent<CapsuleCollider>();
            if (cap != null)
            {
                cap.center = new Vector3(0f, cap.height * 0.5f, 0f);
            }

            observer.transform.position = new Vector3(-2.5f, 0.0f, 20.5f); // Sayap Utara, far from player spawn
            observer.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            IntegrateWilliamAfton(observer);

            if (occ != null) occ.enabled = true;
        }

        // 12. Global Volume + HorrorPostProcessController
        Volume globalVolume = SetupGlobalVolume();
        HorrorPostProcessController ppCtrl = Object.FindFirstObjectByType<HorrorPostProcessController>();
        if (ppCtrl == null)
        {
            ppCtrl = globalVolume.gameObject.AddComponent<HorrorPostProcessController>();
        }
        SerializedObject ppSo = new SerializedObject(ppCtrl);
        ppSo.FindProperty("globalVolume").objectReferenceValue = globalVolume;
        ppSo.ApplyModifiedPropertiesWithoutUndo();

        // 13. HUDCanvas (Screen Space - Overlay): ObjectiveTracker, BatteryHUD, StaminaHUD, NotePanel, KeypadUI, PauseMenuUI
        Canvas hudCanvas = EnsureHUDCanvas();
        TMP_Text objectiveTmp = SetupObjectiveTrackerHUD(hudCanvas);
        SetupBatteryHUD(hudCanvas, player);
        SetupStaminaHUD(hudCanvas, player);
        NoteReaderUI noteReaderUI = SetupNoteReaderUI(hudCanvas, player);
        KeypadUI keypadUI = SetupKeypadUI(hudCanvas, player);
        SetupPauseMenuUI(hudCanvas, player, keypadUI, noteReaderUI);

        // Wire ObjectiveText to PlayerInteractor
        if (player != null && objectiveTmp != null)
        {
            PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
            if (interactor != null)
            {
                SerializedObject piSo = new SerializedObject(interactor);
                SerializedProperty objProp = piSo.FindProperty("objectiveText");
                if (objProp != null) objProp.objectReferenceValue = objectiveTmp;
                piSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(interactor);
            }
        }

        // 14. Create 4 Lore StoryNotes on grounded tables (1 per zone)
        Vector3 note1TablePos = new Vector3(-5.15f, 0f, -3.8f); // Central Hub, pinggir dinding Barat
        CreateSupportTable("StoryNote_Observer_Table", bunkerRoot, note1TablePos, new Vector3(0.85f, TableHeight, 1.1f), matWall, matIron);
        CreateOrUpdateStoryNote("StoryNote_Observer", note1TablePos, TableHeight, noteObserver, noteReaderUI, matNote);

        Vector3 note2TablePos = new Vector3(-10.85f, 0f, -6.2f); // Sayap Barat (Ruang Generator)
        CreateSupportTable("StoryNote_Keycard_Table", bunkerRoot, note2TablePos, new Vector3(0.85f, TableHeight, 1.1f), matWall, matIron);
        CreateOrUpdateStoryNote("StoryNote_Keycard", note2TablePos, TableHeight, noteKeycard, noteReaderUI, matNote);

        Vector3 note3TablePos = new Vector3(10.85f, 0f, -3.8f); // Sayap Timur (Ruang Arsip)
        CreateSupportTable("StoryNote_UVKeypad_Table", bunkerRoot, note3TablePos, new Vector3(0.85f, TableHeight, 1.1f), matWall, matIron);
        CreateOrUpdateStoryNote("StoryNote_UVKeypad", note3TablePos, TableHeight, noteUV, noteReaderUI, matNote);

        Vector3 note4TablePos = new Vector3(-10.85f, 0f, 14.5f); // Sayap Utara (Gudang Gelap)
        CreateSupportTable("StoryNote_Elevator_Table", bunkerRoot, note4TablePos, new Vector3(0.85f, TableHeight, 1.1f), matWall, matIron);
        CreateOrUpdateStoryNote("StoryNote_Elevator", note4TablePos, TableHeight, noteElevator, noteReaderUI, matNote);

        // 14b. Keycard ("ID Card Teknisi") on table in Sayap Barat + LockedDoor sealing Sayap Utara
        Transform statusTrForItems = hudCanvas != null ? hudCanvas.transform.Find("StatusText") : null;
        TMP_Text statusTmpForItems = statusTrForItems != null ? statusTrForItems.GetComponent<TMP_Text>() : null;

        Vector3 keycardTablePos = new Vector3(-15.5f, 0f, -7.1f); // Sayap Barat, sisi selatan Ruang Generator
        CreateSupportTable("Keycard_Table", bunkerRoot, keycardTablePos, new Vector3(1.1f, TableHeight, 0.85f), matWall, matIron);
        CreateOrUpdateKeycard("Keycard_Technician", keycardTablePos, TableHeight, matKeycard, statusTmpForItems);

        SetupNorthLockedDoor(matLockedDoor, statusTmpForItems);

        // 14c. 2 BatteryPickups (+45%) on tables in Sayap Timur & Sayap Utara
        Vector3 batEastTablePos = new Vector3(10.85f, 0f, 4.0f); // Sayap Timur
        CreateSupportTable("Battery_East_Table", bunkerRoot, batEastTablePos, new Vector3(0.85f, TableHeight, 1.1f), matWall, matIron);
        CreateOrUpdateBatteryPickup("BatteryPickup_East", batEastTablePos, TableHeight, matBattery, statusTmpForItems);

        Vector3 batNorthTablePos = new Vector3(10.85f, 0f, 14.5f); // Sayap Utara
        CreateSupportTable("Battery_North_Table", bunkerRoot, batNorthTablePos, new Vector3(0.85f, TableHeight, 1.1f), matWall, matIron);
        CreateOrUpdateBatteryPickup("BatteryPickup_North", batNorthTablePos, TableHeight, matBattery, statusTmpForItems);

        // 15. Create/update Split UVClueTexts (2+2 digits: Part 1 in East corridor, Part 2 in North Wing)
        UVClueText[] uvClues = SetupSplitUVClueTexts(player);

        // 16. Wire KeypadDoor references
        if (keypadDoor != null)
        {
            SerializedObject kpSo = new SerializedObject(keypadDoor);
            kpSo.FindProperty("uvClueText").objectReferenceValue = uvClues.Length > 0 ? uvClues[0] : null;
            SerializedProperty uvArrayProp = kpSo.FindProperty("uvClueTexts");
            if (uvArrayProp != null)
            {
                uvArrayProp.arraySize = uvClues.Length;
                for (int i = 0; i < uvClues.Length; i++)
                {
                    uvArrayProp.GetArrayElementAtIndex(i).objectReferenceValue = uvClues[i];
                }
            }
            kpSo.FindProperty("keypadUI").objectReferenceValue = keypadUI;
            kpSo.FindProperty("exitDoor").objectReferenceValue = exitDoor;
            SerializedProperty offsetProp = kpSo.FindProperty("doorOpenOffset");
            if (offsetProp != null) offsetProp.vector3Value = new Vector3(0f, 3.6f, 0f);
            if (statusTmpForItems != null)
            {
                kpSo.FindProperty("statusText").objectReferenceValue = statusTmpForItems;
            }
            kpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(keypadDoor);
        }

        // Wire FuseBox statusText reference
        if (fuseBox != null && hudCanvas != null)
        {
            Transform statusTr = hudCanvas.transform.Find("StatusText");
            if (statusTr != null)
            {
                TMP_Text statusTmp = statusTr.GetComponent<TMP_Text>();
                if (statusTmp != null)
                {
                    SerializedObject fbSo = new SerializedObject(fuseBox);
                    SerializedProperty fbStatusProp = fbSo.FindProperty("statusText");
                    if (fbStatusProp != null) fbStatusProp.objectReferenceValue = statusTmp;
                    fbSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(fuseBox);
                }
            }
        }

        // 17. Dim corridor lights (no shadows, some flickering)
        BuildCorridorLights();

        // Save scene and assets
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("MILESTONE 3 BUILD SUKSES!");
    }

    private static void EnsureFolder(string path)
    {
        if (!AssetDatabase.IsValidFolder(path))
        {
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string name = Path.GetFileName(path);
            AssetDatabase.CreateFolder(parent, name);
        }
    }

    private static void ConfigureURPAsset()
    {
        string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
        UniversalRenderPipelineAsset primaryAsset = null;

        if (guids.Length == 0)
        {
            const string settingsDir = "Assets/Settings";
            EnsureFolder(settingsDir);

            UniversalRendererData rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
            string rendererPath = $"{settingsDir}/BunkerURP_Renderer.asset";
            AssetDatabase.CreateAsset(rendererData, rendererPath);

            primaryAsset = UniversalRenderPipelineAsset.Create(rendererData);
            string assetPath = $"{settingsDir}/BunkerURP_Asset.asset";
            AssetDatabase.CreateAsset(primaryAsset, assetPath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Milestone3SceneBuilder] Created URP Pipeline Asset at {assetPath}");
        }
        else
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (asset != null)
                {
                    if (primaryAsset == null) primaryAsset = asset;
                    asset.renderScale = 1.0f;
                    asset.msaaSampleCount = 4;
                    EditorUtility.SetDirty(asset);
                    Debug.Log($"[Milestone3SceneBuilder] Configured URP Asset: {path} (renderScale=1.0, MSAA=4)");
                }
            }
        }

        if (primaryAsset != null)
        {
            primaryAsset.renderScale = 1.0f;
            primaryAsset.msaaSampleCount = 4;
            EditorUtility.SetDirty(primaryAsset);

            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                GraphicsSettings.defaultRenderPipeline = primaryAsset;
                Debug.Log("[Milestone3SceneBuilder] Assigned GraphicsSettings.defaultRenderPipeline to URP Asset.");
            }
        }
    }

    private static Shader GetURPLitShader()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null && GraphicsSettings.defaultRenderPipeline != null && GraphicsSettings.defaultRenderPipeline.defaultMaterial != null)
        {
            shader = GraphicsSettings.defaultRenderPipeline.defaultMaterial.shader;
        }
        return shader;
    }

    private static void ConvertMaterialToURPLit(Material mat)
    {
        if (mat == null) return;
        Shader urpLit = GetURPLitShader();
        if (urpLit == null) return;

        string sn = mat.shader != null ? mat.shader.name : "";
        if (sn == "Universal Render Pipeline/Lit") return;

        // Preserve properties before switching shader
        Color color = Color.white;
        if (mat.HasProperty("_BaseColor")) color = mat.GetColor("_BaseColor");
        else if (mat.HasProperty("_Color")) color = mat.GetColor("_Color");

        Texture baseMap = null;
        Vector2 scale = Vector2.one;
        Vector2 offset = Vector2.zero;
        if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null)
        {
            baseMap = mat.GetTexture("_BaseMap");
            scale = mat.GetTextureScale("_BaseMap");
            offset = mat.GetTextureOffset("_BaseMap");
        }
        else if (mat.HasProperty("_MainTex") && mat.GetTexture("_MainTex") != null)
        {
            baseMap = mat.GetTexture("_MainTex");
            scale = mat.GetTextureScale("_MainTex");
            offset = mat.GetTextureOffset("_MainTex");
        }

        Texture bumpMap = mat.HasProperty("_BumpMap") ? mat.GetTexture("_BumpMap") : null;
        float smoothness = mat.HasProperty("_Smoothness") ? mat.GetFloat("_Smoothness")
            : (mat.HasProperty("_Glossiness") ? mat.GetFloat("_Glossiness") : 0.2f);
        float metallic = mat.HasProperty("_Metallic") ? mat.GetFloat("_Metallic") : 0f;

        mat.shader = urpLit;
        mat.SetColor("_BaseColor", color);
        if (baseMap != null)
        {
            mat.SetTexture("_BaseMap", baseMap);
            mat.SetTextureScale("_BaseMap", scale);
            mat.SetTextureOffset("_BaseMap", offset);
        }
        if (bumpMap != null)
        {
            mat.SetTexture("_BumpMap", bumpMap);
            mat.EnableKeyword("_NORMALMAP");
        }
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
    }

    private static void ConvertAllMaterialsToURP()
    {
        string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { MaterialsDir });
        int converted = 0;
        foreach (string guid in matGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) continue;
            string sn = mat.shader != null ? mat.shader.name : "";
            if (string.IsNullOrEmpty(sn) || sn == "Standard" || sn.Contains("InternalError") || !sn.StartsWith("Universal Render Pipeline/"))
            {
                ConvertMaterialToURPLit(mat);
                converted++;
            }
        }
        if (converted > 0)
        {
            Debug.Log($"[Milestone3SceneBuilder] Converted {converted} material(s) in {MaterialsDir} to URP/Lit.");
        }
    }

    private static Texture2D CreateProceduralTexture(string name, Color baseA, Color baseB, int size, float scale, bool gridLines)
    {
        string path = $"{TexturesDir}/{name}.png";
        Texture2D existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (existing != null) return existing;

        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (float)x / size;
                float v = (float)y / size;
                float n = Mathf.PerlinNoise(u * scale + 13.7f, v * scale + 41.3f);
                float fine = Mathf.PerlinNoise(u * scale * 3.5f + 7.1f, v * scale * 3.5f + 9.2f) * 0.35f;
                float t = Mathf.Clamp01(n * 0.7f + fine);
                Color c = Color.Lerp(baseA, baseB, t);

                if (gridLines)
                {
                    if (x % 64 < 3 || y % 64 < 3)
                    {
                        c *= 0.6f;
                    }
                }

                tex.SetPixel(x, y, c);
            }
        }
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material CreateLitMaterial(string matName, Texture2D albedo, Color tint, float smoothness, float metallic, Vector2 tiling)
    {
        string path = $"{MaterialsDir}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = GetURPLitShader();
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        if (albedo != null)
        {
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        mat.SetColor("_BaseColor", tint);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateConcreteWallMaterial()
    {
        Texture2D tex = CreateProceduralTexture("Tex_BunkerConcrete",
            new Color(0.24f, 0.26f, 0.25f), new Color(0.38f, 0.40f, 0.38f), 256, 8f, true);
        return CreateLitMaterial("Mat_BunkerWall", tex, Color.white, 0.18f, 0.05f, new Vector2(2f, 1.5f));
    }

    private static Material CreateBunkerFloorMaterial()
    {
        Texture2D tex = CreateProceduralTexture("Tex_BunkerFloor",
            new Color(0.14f, 0.15f, 0.15f), new Color(0.24f, 0.25f, 0.24f), 256, 10f, true);
        return CreateLitMaterial("Mat_BunkerFloor", tex, Color.white, 0.28f, 0.15f, new Vector2(6f, 6f));
    }

    private static Material CreateCeilingMaterial()
    {
        Texture2D tex = CreateProceduralTexture("Tex_BunkerCeiling",
            new Color(0.12f, 0.13f, 0.13f), new Color(0.20f, 0.21f, 0.20f), 256, 6f, false);
        return CreateLitMaterial("Mat_BunkerCeiling", tex, Color.white, 0.1f, 0.1f, new Vector2(4f, 4f));
    }

    private static Material CreateDarkIronMaterial()
    {
        Texture2D tex = CreateProceduralTexture("Tex_BunkerIron",
            new Color(0.16f, 0.13f, 0.12f), new Color(0.26f, 0.24f, 0.22f), 128, 12f, false);
        return CreateLitMaterial("Mat_BunkerIron", tex, Color.white, 0.45f, 0.75f, new Vector2(1f, 1f));
    }

    private static Material CreateNotePaperMaterial()
    {
        return CreateLitMaterial("Mat_StoryNotePaper", null, new Color(0.88f, 0.84f, 0.72f), 0.1f, 0.0f, Vector2.one);
    }

    private static Material CreateEmissiveAccentMaterial(string matName, Color baseColor, Color emissionColor)
    {
        Material mat = CreateLitMaterial(matName, null, baseColor, 0.55f, 0.25f, Vector2.one);
        if (mat != null)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor);
            EditorUtility.SetDirty(mat);
        }
        return mat;
    }

    private static NoteData CreateOrUpdateNoteAsset(string path, string title, string content)
    {
        NoteData data = AssetDatabase.LoadAssetAtPath<NoteData>(path);
        if (data == null)
        {
            data = ScriptableObject.CreateInstance<NoteData>();
            AssetDatabase.CreateAsset(data, path);
        }
        data.noteTitle = title;
        data.noteContent = content;
        EditorUtility.SetDirty(data);
        return data;
    }

    private static Transform BuildBunkerGeometry(Material matWall, Material matFloor, Material matCeiling, Material matIron)
    {
        // Delete ALL old graybox & previous build geometry before rebuilding 4-zone bunker
        string[] oldGeometryNames =
        {
            "BunkerEnvironment_M3",
            "BunkerEnvironment",
            "GrayboxLevel",
            "Floor",
            "Ceiling",
            "Wall_South",
            "Wall_East",
            "Wall_West",
            "Wall_North_Left",
            "Wall_North_Right",
            "Wall_North_Lintel",
            "SekatKoridor",
            "ElevatorBay",
            "RoomCenterPointLight",
            "Fuse_1_Pedestal",
            "Fuse_2_Pedestal",
            "Fuse_3_Pedestal"
        };
        foreach (string oldName in oldGeometryNames)
        {
            GameObject oldObj = GameObject.Find(oldName);
            while (oldObj != null)
            {
                Object.DestroyImmediate(oldObj);
                oldObj = GameObject.Find(oldName);
            }
        }

        GameObject root = new GameObject("BunkerEnvironment_M3");
        float h = 4.2f;
        float halfH = h * 0.5f;
        float wallT = 0.5f;

        // Global floor & ceiling covering ~40x36m (X: -20..20, Z: -12..24)
        CreateBox("Bunker_Floor", root.transform, new Vector3(0f, -0.25f, 6f), new Vector3(42f, 0.5f, 38f), matFloor);
        CreateBox("Bunker_Ceiling", root.transform, new Vector3(0f, h + 0.25f, 6f), new Vector3(42f, 0.5f, 38f), matCeiling);

        // Outer perimeter walls
        CreateBox("Outer_West", root.transform, new Vector3(-20f, halfH, 6f), new Vector3(wallT, h, 36f), matWall);
        CreateBox("Outer_East", root.transform, new Vector3(20f, halfH, 6f), new Vector3(wallT, h, 36f), matWall);
        CreateBox("Outer_North", root.transform, new Vector3(0f, halfH, 24f), new Vector3(40f, h, wallT), matWall);
        CreateBox("Outer_South", root.transform, new Vector3(0f, halfH, -11.5f), new Vector3(40f, h, wallT), matWall);

        // --- Central Hub (X: -6..6, Z: -6..6) ---
        // South wall of Hub with doorway for ExitDoor (width 3.6m at X=-1.8..1.8)
        CreateBox("Hub_South_L", root.transform, new Vector3(-3.9f, halfH, -6f), new Vector3(4.2f, h, wallT), matWall);
        CreateBox("Hub_South_R", root.transform, new Vector3(3.9f, halfH, -6f), new Vector3(4.2f, h, wallT), matWall);
        // ElevatorBay side walls (X: -2.2..2.2, Z: -11.5..-6)
        CreateBox("Elevator_W", root.transform, new Vector3(-2.3f, halfH, -8.75f), new Vector3(wallT, h, 5.5f), matIron);
        CreateBox("Elevator_E", root.transform, new Vector3(2.3f, halfH, -8.75f), new Vector3(wallT, h, 5.5f), matIron);

        // Hub West wall with wide 4m corridor opening (Z: -2..2)
        CreateBox("Hub_West_S", root.transform, new Vector3(-6f, halfH, -4f), new Vector3(wallT, h, 4f), matWall);
        CreateBox("Hub_West_N", root.transform, new Vector3(-6f, halfH, 4f), new Vector3(wallT, h, 4f), matWall);

        // Hub East wall with wide 4m corridor opening (Z: -2..2)
        CreateBox("Hub_East_S", root.transform, new Vector3(6f, halfH, -4f), new Vector3(wallT, h, 4f), matWall);
        CreateBox("Hub_East_N", root.transform, new Vector3(6f, halfH, 4f), new Vector3(wallT, h, 4f), matWall);

        // Hub North wall with wide 4m corridor opening (X: -2..2)
        CreateBox("Hub_North_W", root.transform, new Vector3(-4f, halfH, 6f), new Vector3(4f, h, wallT), matWall);
        CreateBox("Hub_North_E", root.transform, new Vector3(4f, halfH, 6f), new Vector3(4f, h, wallT), matWall);

        // --- Corridor West (X: -10..-6, Z: -2..2) ---
        CreateBox("Corr_West_S", root.transform, new Vector3(-8f, halfH, -2.25f), new Vector3(4f, h, wallT), matWall);
        CreateBox("Corr_West_N", root.transform, new Vector3(-8f, halfH, 2.25f), new Vector3(4f, h, wallT), matWall);

        // --- Sayap Barat: Ruang Generator (X: -20..-10, Z: -8..8) ---
        CreateBox("West_Div_S", root.transform, new Vector3(-10f, halfH, -5f), new Vector3(wallT, h, 6f), matWall);
        CreateBox("West_Div_N", root.transform, new Vector3(-10f, halfH, 5f), new Vector3(wallT, h, 6f), matWall);
        CreateBox("West_Bound_S", root.transform, new Vector3(-15f, halfH, -8f), new Vector3(10f, h, wallT), matWall);
        CreateBox("West_Bound_N", root.transform, new Vector3(-15f, halfH, 8f), new Vector3(10f, h, wallT), matWall);
        // Pillars / partitions inside Generator Room
        CreateBox("Gen_Pillar_1", root.transform, new Vector3(-14f, halfH, -3.5f), new Vector3(1.4f, h, 1.4f), matIron);
        CreateBox("Gen_Pillar_2", root.transform, new Vector3(-14f, halfH, 3.5f), new Vector3(1.4f, h, 1.4f), matIron);
        CreateBox("Gen_Machine", root.transform, new Vector3(-17.8f, 1.2f, 0f), new Vector3(2.2f, 2.4f, 4.5f), matIron);

        // --- Corridor East (X: 6..10, Z: -2..2) ---
        CreateBox("Corr_East_S", root.transform, new Vector3(8f, halfH, -2.25f), new Vector3(4f, h, wallT), matWall);
        CreateBox("Corr_East_N", root.transform, new Vector3(8f, halfH, 2.25f), new Vector3(4f, h, wallT), matWall);

        // --- Sayap Timur: Ruang Arsip (X: 10..20, Z: -8..8) ---
        CreateBox("East_Div_S", root.transform, new Vector3(10f, halfH, -5f), new Vector3(wallT, h, 6f), matWall);
        CreateBox("East_Div_N", root.transform, new Vector3(10f, halfH, 5f), new Vector3(wallT, h, 6f), matWall);
        CreateBox("East_Bound_S", root.transform, new Vector3(15f, halfH, -8f), new Vector3(10f, h, wallT), matWall);
        CreateBox("East_Bound_N", root.transform, new Vector3(15f, halfH, 8f), new Vector3(10f, h, wallT), matWall);
        // Archive shelves
        CreateBox("Archive_Shelf_1", root.transform, new Vector3(14f, 1.3f, -4.5f), new Vector3(4f, 2.6f, 0.8f), matIron);
        CreateBox("Archive_Shelf_2", root.transform, new Vector3(14f, 1.3f, 4.5f), new Vector3(4f, 2.6f, 0.8f), matIron);

        // --- Corridor North (X: -2..2, Z: 6..12) ---
        CreateBox("Corr_North_W", root.transform, new Vector3(-2.25f, halfH, 9f), new Vector3(wallT, h, 6f), matWall);
        CreateBox("Corr_North_E", root.transform, new Vector3(2.25f, halfH, 9f), new Vector3(wallT, h, 6f), matWall);

        // --- Sayap Utara: Gudang Gelap (X: -12..12, Z: 12..24) ---
        CreateBox("North_Div_W", root.transform, new Vector3(-7f, halfH, 12f), new Vector3(10f, h, wallT), matWall);
        CreateBox("North_Div_E", root.transform, new Vector3(7f, halfH, 12f), new Vector3(10f, h, wallT), matWall);
        CreateBox("North_Bound_W", root.transform, new Vector3(-12f, halfH, 18f), new Vector3(wallT, h, 12f), matWall);
        CreateBox("North_Bound_E", root.transform, new Vector3(12f, halfH, 18f), new Vector3(wallT, h, 12f), matWall);
        // Dark warehouse crates/pillars
        CreateBox("Storage_Pillar_1", root.transform, new Vector3(-5.5f, halfH, 17f), new Vector3(1.5f, h, 1.5f), matIron);
        CreateBox("Storage_Pillar_2", root.transform, new Vector3(5.5f, halfH, 17f), new Vector3(1.5f, h, 1.5f), matIron);

        return root.transform;
    }

    private static GameObject CreateSupportTable(string name, Transform parent, Vector3 floorCenterPos, Vector3 size, Material matTop, Material matLegs)
    {
        GameObject table = new GameObject(name);
        table.transform.SetParent(parent, false);
        table.transform.position = new Vector3(floorCenterPos.x, 0f, floorCenterPos.z);
        table.transform.rotation = Quaternion.identity;

        // Solid collider covering full table bounds, resting flush on y = 0
        BoxCollider col = table.AddComponent<BoxCollider>();
        col.size = size;
        col.center = new Vector3(0f, size.y * 0.5f, 0f);

        float topThickness = 0.08f;
        float legHeight = Mathf.Max(0.1f, size.y - topThickness);
        float legThick = 0.08f;

        // Tabletop slab (top face exactly at y = size.y)
        GameObject top = GameObject.CreatePrimitive(PrimitiveType.Cube);
        top.name = "TableTop";
        top.transform.SetParent(table.transform, false);
        top.transform.localPosition = new Vector3(0f, size.y - topThickness * 0.5f, 0f);
        top.transform.localScale = new Vector3(size.x, topThickness, size.z);
        Object.DestroyImmediate(top.GetComponent<Collider>());
        MeshRenderer topMr = top.GetComponent<MeshRenderer>();
        if (topMr != null && matTop != null) topMr.sharedMaterial = matTop;

        // 4 sturdy iron legs reaching exactly y = 0
        float xOff = size.x * 0.5f - legThick * 0.6f;
        float zOff = size.z * 0.5f - legThick * 0.6f;
        Vector3[] legOffsets =
        {
            new Vector3(-xOff, legHeight * 0.5f, -zOff),
            new Vector3( xOff, legHeight * 0.5f, -zOff),
            new Vector3(-xOff, legHeight * 0.5f,  zOff),
            new Vector3( xOff, legHeight * 0.5f,  zOff)
        };
        for (int i = 0; i < legOffsets.Length; i++)
        {
            GameObject leg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leg.name = $"Leg_{i + 1}";
            leg.transform.SetParent(table.transform, false);
            leg.transform.localPosition = legOffsets[i];
            leg.transform.localScale = new Vector3(legThick, legHeight, legThick);
            Object.DestroyImmediate(leg.GetComponent<Collider>());
            MeshRenderer legMr = leg.GetComponent<MeshRenderer>();
            if (legMr != null && matLegs != null) legMr.sharedMaterial = matLegs;
        }

        return table;
    }

    private static void PlaceObjectOnSurface(GameObject obj, float worldX, float worldZ, float surfaceY)
    {
        if (obj == null) return;

        obj.transform.position = new Vector3(worldX, surfaceY, worldZ);

        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);
        if (TryCalculateCombinedBounds(renderers, out Bounds bounds))
        {
            float yOffset = surfaceY - bounds.min.y;
            obj.transform.position += new Vector3(0f, yOffset, 0f);
            return;
        }

        Collider col = obj.GetComponentInChildren<Collider>(true);
        if (col != null)
        {
            float yOffset = surfaceY - col.bounds.min.y;
            obj.transform.position += new Vector3(0f, yOffset, 0f);
            return;
        }

        float halfH = Mathf.Abs(obj.transform.lossyScale.y) * 0.5f;
        obj.transform.position = new Vector3(worldX, surfaceY + halfH, worldZ);
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;
        return go;
    }

    private static void IntegrateWilliamAfton(ObserverAI observer)
    {
        // 1. Remove any previous generated model instances before touching placeholder renderers
        string[] generatedNames = { "VisualRoot", "WilliamAftonModel", "ObserverFallbackModel" };
        foreach (string genName in generatedNames)
        {
            Transform existing = observer.transform.Find(genName);
            while (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
                existing = observer.transform.Find(genName);
            }
        }

        // 2. Disable ONLY old placeholder MeshRenderers (capsule body / old eyes) on TheObserver.
        //    Do NOT touch Colliders, ObserverAI, or any future WilliamAfton child renderers.
        foreach (MeshRenderer placeholderMr in observer.GetComponentsInChildren<MeshRenderer>(true))
        {
            placeholderMr.enabled = false;
        }

        // Update eyeTarget local height to match ~2.0m humanoid standing on y = 0
        SerializedObject obsSo = new SerializedObject(observer);
        SerializedProperty eyeTargetProp = obsSo.FindProperty("eyeTarget");
        if (eyeTargetProp != null && eyeTargetProp.objectReferenceValue is Transform eyeTr && eyeTr.IsChildOf(observer.transform))
        {
            eyeTr.localPosition = new Vector3(0f, 1.65f, 0f);
        }

        // 3. Locate William Afton prefab or GLB
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WilliamPrefabPath);
        if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WilliamPrefabAltPath);
        if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WilliamGlbPath);
        if (prefab == null) prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WilliamGlbAltPath);
        if (prefab == null)
        {
            string[] guids = AssetDatabase.FindAssets("william_afton");
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject candidate = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (candidate != null)
                {
                    prefab = candidate;
                    break;
                }
            }
        }

        Renderer primaryBodyRenderer = null;

        if (prefab != null)
        {
            // Wrap William Afton in an empty VisualRoot so prefab's built-in upright X rotation is preserved
            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(observer.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;
            visualRoot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            visualRoot.transform.localScale = Vector3.one;

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, visualRoot.transform) as GameObject;
            if (instance == null)
            {
                instance = Object.Instantiate(prefab, visualRoot.transform);
            }
            instance.name = "WilliamAftonModel";
            instance.transform.localPosition = Vector3.zero;
            // Preserve prefab's original localRotation & localScale so the .glb model stays upright

            // Ensure entire hierarchy is active
            foreach (Transform t in instance.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.SetActive(true);
            }

            // Collect all valid renderers (MeshRenderer + SkinnedMeshRenderer) and force enabled
            Renderer[] allRenderers = instance.GetComponentsInChildren<Renderer>(true);
            System.Collections.Generic.List<Renderer> validRenderers = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer r in allRenderers)
            {
                if (!HasValidMesh(r)) continue;
                r.gameObject.SetActive(true);
                r.enabled = true;
                if (r is SkinnedMeshRenderer smr)
                {
                    smr.updateWhenOffscreen = true;
                }
                validRenderers.Add(r);
            }

            if (validRenderers.Count > 0)
            {
                Renderer[] validArray = validRenderers.ToArray();

                // Normalize VisualRoot scale based on upright bounds.size.y so total height is ~2.0m (clamped to prevent giant scaling)
                if (TryCalculateCombinedBounds(validArray, out Bounds initialBounds) && initialBounds.size.y > 1e-5f)
                {
                    float scaleFactor = Mathf.Clamp(2.0f / initialBounds.size.y, 0.0001f, 5.0f);
                    visualRoot.transform.localScale = Vector3.one * scaleFactor;
                }

                // Recompute bounds after scaling; shift VisualRoot so feet rest flush on floor (y = 0) and XZ is centered
                if (TryCalculateCombinedBounds(validArray, out Bounds scaledBounds))
                {
                    Vector3 worldOffset = new Vector3(
                        observer.transform.position.x - scaledBounds.center.x,
                        0f - scaledBounds.min.y,
                        observer.transform.position.z - scaledBounds.center.z
                    );
                    visualRoot.transform.position += worldOffset;
                }

                // Ensure all materials are valid opaque URP/Lit assets
                EnsureFolder($"{MaterialsDir}/WilliamAfton");
                Material defaultDarkMat = CreateLitMaterial("WilliamAfton/Mat_WA_Fallback", null, new Color(0.22f, 0.16f, 0.24f, 1f), 0.25f, 0.1f, Vector2.one);

                float largestVolume = -1f;
                foreach (Renderer r in validArray)
                {
                    EnsureRendererURPLitMaterials(r, $"{MaterialsDir}/WilliamAfton", defaultDarkMat);
                    r.enabled = true;

                    Vector3 sz = r.bounds.size;
                    float vol = sz.x * sz.y * sz.z;
                    if (vol > largestVolume)
                    {
                        largestVolume = vol;
                        primaryBodyRenderer = r;
                    }
                }

                if (TryCalculateCombinedBounds(validArray, out Bounds finalBounds))
                {
                    Debug.Log($"[Milestone3SceneBuilder] WilliamAftonModel ready: {validArray.Length} renderer(s), height={finalBounds.size.y:F2}m, minY={finalBounds.min.y:F3}, center={finalBounds.center}");
                }
            }
            else
            {
                Debug.LogWarning("[Milestone3SceneBuilder] WilliamAfton prefab has no valid Renderers; destroying and creating dark humanoid fallback.");
                Object.DestroyImmediate(visualRoot);
            }
        }
        else
        {
            Debug.LogWarning("[Milestone3SceneBuilder] William Afton prefab/glb not found; creating dark humanoid fallback.");
        }

        // 4. Fallback dark humanoid silhouette with glowing red eyes so TheObserver is NEVER invisible
        if (primaryBodyRenderer == null)
        {
            primaryBodyRenderer = BuildObserverFallbackHumanoid(observer.transform);
        }

        // 5. Wire bodyRenderer and escalating chaseSpeed (3.8 / 4.4 / 5.0 / 5.5) on ObserverAI
        obsSo.FindProperty("bodyRenderer").objectReferenceValue = primaryBodyRenderer;
        SerializedProperty chaseProp = obsSo.FindProperty("chaseSpeed");
        if (chaseProp != null) chaseProp.floatValue = 3.8f;
        SerializedProperty sp0 = obsSo.FindProperty("speedAt0Fuses");
        if (sp0 != null) sp0.floatValue = 3.8f;
        SerializedProperty sp1 = obsSo.FindProperty("speedAt1Fuse");
        if (sp1 != null) sp1.floatValue = 4.4f;
        SerializedProperty sp2 = obsSo.FindProperty("speedAt2Fuses");
        if (sp2 != null) sp2.floatValue = 5.0f;
        SerializedProperty sp3 = obsSo.FindProperty("speedAt3Fuses");
        if (sp3 != null) sp3.floatValue = 5.5f;
        obsSo.ApplyModifiedPropertiesWithoutUndo();
    }

    private static bool HasValidMesh(Renderer r)
    {
        if (r == null) return false;
        if (r is SkinnedMeshRenderer smr) return smr.sharedMesh != null;
        if (r is MeshRenderer)
        {
            MeshFilter mf = r.GetComponent<MeshFilter>();
            return mf != null && mf.sharedMesh != null;
        }
        return true;
    }

    private static bool TryCalculateCombinedBounds(Renderer[] renderers, out Bounds combined)
    {
        combined = default;
        if (renderers == null || renderers.Length == 0) return false;

        bool initialized = false;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Bounds rb = r.bounds;

            // Fallback to transforming sharedMesh.bounds if renderer.bounds is degenerate in Edit Mode
            if (rb.size.sqrMagnitude < 1e-10f)
            {
                Mesh mesh = null;
                if (r is SkinnedMeshRenderer smr) mesh = smr.sharedMesh;
                else if (r is MeshRenderer)
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>();
                    if (mf != null) mesh = mf.sharedMesh;
                }

                if (mesh == null) continue;
                rb = TransformBounds(r.localToWorldMatrix, mesh.bounds);
            }

            if (!initialized)
            {
                combined = rb;
                initialized = true;
            }
            else
            {
                combined.Encapsulate(rb);
            }
        }

        return initialized;
    }

    private static Bounds TransformBounds(Matrix4x4 matrix, Bounds localBounds)
    {
        Vector3 center = matrix.MultiplyPoint3x4(localBounds.center);
        Vector3 ext = localBounds.extents;
        Vector3 axisX = matrix.MultiplyVector(new Vector3(ext.x, 0f, 0f));
        Vector3 axisY = matrix.MultiplyVector(new Vector3(0f, ext.y, 0f));
        Vector3 axisZ = matrix.MultiplyVector(new Vector3(0f, 0f, ext.z));
        Vector3 worldExt = new Vector3(
            Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
            Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
            Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z)
        );
        return new Bounds(center, worldExt * 2f);
    }

    private static void EnsureRendererURPLitMaterials(Renderer r, string matFolder, Material fallbackMat)
    {
        Shader urpLit = GetURPLitShader();
        if (urpLit == null) return;

        Material[] mats = r.sharedMaterials;
        if (mats == null || mats.Length == 0)
        {
            r.sharedMaterials = new[] { fallbackMat };
            return;
        }

        bool changed = false;
        for (int i = 0; i < mats.Length; i++)
        {
            Material src = mats[i];
            if (src == null)
            {
                mats[i] = fallbackMat;
                changed = true;
                continue;
            }

            string assetPath = AssetDatabase.GetAssetPath(src);
            bool isEditableMatAsset = !string.IsNullOrEmpty(assetPath) && assetPath.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase);
            string sn = src.shader != null ? src.shader.name : "";
            bool isAlreadyValidURPOpaque =
                isEditableMatAsset &&
                sn == "Universal Render Pipeline/Lit" &&
                (!src.HasProperty("_Surface") || src.GetFloat("_Surface") < 0.5f) &&
                (!src.HasProperty("_BaseColor") || src.GetColor("_BaseColor").a > 0.9f);

            if (isAlreadyValidURPOpaque) continue;

            // Create/update a dedicated persistent URP/Lit material asset so embedded .glb sub-assets are never mutated in-place
            string safeName = SanitizeAssetName(string.IsNullOrEmpty(src.name) ? $"{r.gameObject.name}_{i}" : src.name);
            string targetPath = $"{matFolder}/Mat_WA_{safeName}.mat";
            Material dst = AssetDatabase.LoadAssetAtPath<Material>(targetPath);
            if (dst == null)
            {
                dst = new Material(urpLit);
                AssetDatabase.CreateAsset(dst, targetPath);
            }
            else
            {
                dst.shader = urpLit;
            }

            // Read base color from URP, Standard, or glTFast properties
            Color baseColor = Color.white;
            if (src.HasProperty("_BaseColor")) baseColor = src.GetColor("_BaseColor");
            else if (src.HasProperty("baseColorFactor")) baseColor = src.GetColor("baseColorFactor");
            else if (src.HasProperty("_Color")) baseColor = src.GetColor("_Color");
            baseColor.a = 1f;

            // Read albedo texture from URP, glTFast, or Standard properties
            Texture baseMap = null;
            Vector2 texScale = Vector2.one;
            Vector2 texOffset = Vector2.zero;
            string[] albedoProps = { "_BaseMap", "baseColorTexture", "_MainTex" };
            foreach (string propName in albedoProps)
            {
                if (src.HasProperty(propName) && src.GetTexture(propName) != null)
                {
                    baseMap = src.GetTexture(propName);
                    texScale = src.GetTextureScale(propName);
                    texOffset = src.GetTextureOffset(propName);
                    break;
                }
            }

            // Prevent completely black untextured silhouette
            if (baseMap == null && baseColor.maxColorComponent < 0.05f)
            {
                baseColor = new Color(0.22f, 0.18f, 0.24f, 1f);
            }

            Texture normalMap = null;
            if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null) normalMap = src.GetTexture("_BumpMap");
            else if (src.HasProperty("normalTexture") && src.GetTexture("normalTexture") != null) normalMap = src.GetTexture("normalTexture");

            float metallic = src.HasProperty("_Metallic") ? src.GetFloat("_Metallic")
                : (src.HasProperty("metallicFactor") ? src.GetFloat("metallicFactor") : 0.1f);
            float smoothness = src.HasProperty("_Smoothness") ? src.GetFloat("_Smoothness")
                : (src.HasProperty("_Glossiness") ? src.GetFloat("_Glossiness")
                : (src.HasProperty("roughnessFactor") ? Mathf.Clamp01(1f - src.GetFloat("roughnessFactor")) : 0.25f));

            dst.SetColor("_BaseColor", baseColor);
            if (baseMap != null)
            {
                dst.SetTexture("_BaseMap", baseMap);
                dst.SetTextureScale("_BaseMap", texScale);
                dst.SetTextureOffset("_BaseMap", texOffset);
            }
            if (normalMap != null)
            {
                dst.SetTexture("_BumpMap", normalMap);
                dst.EnableKeyword("_NORMALMAP");
            }
            dst.SetFloat("_Metallic", Mathf.Clamp01(metallic));
            dst.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));

            // Force opaque URP/Lit rendering so the mesh is never invisible/transparent
            dst.SetFloat("_Surface", 0f);
            dst.SetFloat("_Blend", 0f);
            dst.SetFloat("_AlphaClip", 0f);
            dst.SetInt("_SrcBlend", (int)BlendMode.One);
            dst.SetInt("_DstBlend", (int)BlendMode.Zero);
            dst.SetInt("_ZWrite", 1);
            dst.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            dst.DisableKeyword("_ALPHATEST_ON");
            dst.renderQueue = (int)RenderQueue.Geometry;

            EditorUtility.SetDirty(dst);
            mats[i] = dst;
            changed = true;
        }

        if (changed)
        {
            r.sharedMaterials = mats;
        }
    }

    private static string SanitizeAssetName(string raw)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        string result = raw;
        foreach (char c in invalid) result = result.Replace(c, '_');
        return result.Replace(' ', '_').Replace('/', '_').Replace('\\', '_');
    }

    private static Renderer BuildObserverFallbackHumanoid(Transform observerParent)
    {
        Material bodyMat = CreateLitMaterial("Mat_ObserverFallback_Body", null, new Color(0.11f, 0.09f, 0.12f, 1f), 0.25f, 0.15f, Vector2.one);
        Material eyeMat = CreateLitMaterial("Mat_ObserverFallback_RedEye", null, new Color(1f, 0.08f, 0.08f, 1f), 0.8f, 0f, Vector2.one);
        eyeMat.EnableKeyword("_EMISSION");
        eyeMat.SetColor("_EmissionColor", new Color(4f, 0.25f, 0.2f, 1f));
        EditorUtility.SetDirty(eyeMat);

        GameObject root = new GameObject("ObserverFallbackModel");
        root.transform.SetParent(observerParent, false);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;

        Renderer CreatePart(string partName, PrimitiveType type, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = partName;
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            MeshRenderer mr = part.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return mr;
        }

        // ~2.0m tall humanoid silhouette standing with feet on local y = 0
        CreatePart("Leg_L", PrimitiveType.Cube, new Vector3(-0.14f, 0.44f, 0f), new Vector3(0.18f, 0.88f, 0.20f), bodyMat);
        CreatePart("Leg_R", PrimitiveType.Cube, new Vector3( 0.14f, 0.44f, 0f), new Vector3(0.18f, 0.88f, 0.20f), bodyMat);
        Renderer torso = CreatePart("Torso", PrimitiveType.Cube, new Vector3(0f, 1.24f, 0f), new Vector3(0.54f, 0.74f, 0.28f), bodyMat);
        CreatePart("Arm_L", PrimitiveType.Cube, new Vector3(-0.36f, 1.18f, 0f), new Vector3(0.15f, 0.72f, 0.16f), bodyMat);
        CreatePart("Arm_R", PrimitiveType.Cube, new Vector3( 0.36f, 1.18f, 0f), new Vector3(0.15f, 0.72f, 0.16f), bodyMat);
        CreatePart("Head", PrimitiveType.Sphere, new Vector3(0f, 1.80f, 0f), new Vector3(0.36f, 0.40f, 0.36f), bodyMat);
        CreatePart("Eye_L", PrimitiveType.Sphere, new Vector3(-0.07f, 1.83f, 0.16f), new Vector3(0.06f, 0.05f, 0.05f), eyeMat);
        CreatePart("Eye_R", PrimitiveType.Sphere, new Vector3( 0.07f, 1.83f, 0.16f), new Vector3(0.06f, 0.05f, 0.05f), eyeMat);

        return torso;
    }

    private static Volume SetupGlobalVolume()
    {
        Volume vol = Object.FindFirstObjectByType<Volume>();
        if (vol == null)
        {
            GameObject go = new GameObject("Global Volume");
            vol = go.AddComponent<Volume>();
        }
        vol.isGlobal = true;
        vol.priority = 1f;

        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, VolumeProfilePath);
        }

        // Tonemapping ACES
        if (!profile.TryGet(out Tonemapping tone)) tone = profile.Add<Tonemapping>(true);
        tone.active = true;
        tone.mode.Override(TonemappingMode.ACES);

        // Subtle Bloom
        if (!profile.TryGet(out Bloom bloom)) bloom = profile.Add<Bloom>(true);
        bloom.active = true;
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(0.25f);

        // Subtle FilmGrain
        if (!profile.TryGet(out FilmGrain grain)) grain = profile.Add<FilmGrain>(true);
        grain.active = true;
        grain.intensity.Override(0.18f);
        grain.response.Override(0.75f);

        // Vignette
        if (!profile.TryGet(out Vignette vig)) vig = profile.Add<Vignette>(true);
        vig.active = true;
        vig.intensity.Override(0.25f);
        vig.smoothness.Override(0.45f);

        // Chromatic Aberration
        if (!profile.TryGet(out ChromaticAberration ca)) ca = profile.Add<ChromaticAberration>(true);
        ca.active = true;
        ca.intensity.Override(0.0f);

        // Remove DepthOfField and MotionBlur if present
        if (profile.TryGet(out DepthOfField _)) profile.Remove<DepthOfField>();
        if (profile.TryGet(out MotionBlur _)) profile.Remove<MotionBlur>();

        EditorUtility.SetDirty(profile);
        vol.sharedProfile = profile;
        return vol;
    }

    private static Canvas EnsureHUDCanvas()
    {
        GameObject go = GameObject.Find("HUDCanvas");
        if (go == null)
        {
            go = new GameObject("HUDCanvas");
            Canvas c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler cs = go.AddComponent<CanvasScaler>();
            cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1920, 1080);
            go.AddComponent<GraphicRaycaster>();
        }
        else
        {
            Canvas c = go.GetComponent<Canvas>();
            if (c != null) c.renderMode = RenderMode.ScreenSpaceOverlay;
        }
        return go.GetComponent<Canvas>();
    }

    private static void SetupBatteryHUD(Canvas canvas, FirstPersonController player)
    {
        Transform old = canvas.transform.Find("BatteryHUD");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject root = new GameObject("BatteryHUD", typeof(RectTransform), typeof(BatteryHUD));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(25f, 25f);
        rt.sizeDelta = new Vector2(360f, 70f);

        // Slider
        GameObject sliderGo = new GameObject("BatterySlider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(root.transform, false);
        RectTransform srt = sliderGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 6f);
        srt.sizeDelta = new Vector2(0f, 18f);

        Image bg = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bg.transform.SetParent(sliderGo.transform, false);
        bg.color = new Color(0.12f, 0.14f, 0.14f, 0.85f);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.sizeDelta = Vector2.zero;

        Image fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(sliderGo.transform, false);
        fill.color = new Color(0.85f, 0.92f, 0.55f, 1f);
        RectTransform fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.sizeDelta = Vector2.zero;

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.fillRect = fillRt;
        slider.targetGraphic = fill;

        // Text
        TMP_Text text = CreateTMP(root.transform, "BatteryText", "BATERAI: 100% | MODE: NORMAL", 20, TextAlignmentOptions.Left);
        RectTransform trt = text.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0f, 1f); trt.anchoredPosition = Vector2.zero; trt.sizeDelta = new Vector2(0f, 36f);

        BatteryHUD hud = root.GetComponent<BatteryHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("batterySlider").objectReferenceValue = slider;
        so.FindProperty("batteryText").objectReferenceValue = text;
        so.FindProperty("playerController").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TMP_Text SetupObjectiveTrackerHUD(Canvas canvas)
    {
        Transform old = canvas.transform.Find("ObjectiveText");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        TMP_Text objText = CreateTMP(canvas.transform, "ObjectiveText", "MISI: Cari ID Card Teknisi di Sayap Barat (Ruang Generator)", 22, TextAlignmentOptions.Center);
        objText.color = new Color(1.0f, 0.92f, 0.62f, 1f);
        objText.fontStyle = FontStyles.Bold;
        objText.textWrappingMode = TextWrappingModes.Normal;

        RectTransform rt = objText.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -25f);
        rt.sizeDelta = new Vector2(1060f, 40f);

        // Posisikan StatusText (notifikasi/feedback) tepat di bawah ObjectiveText agar tidak menumpuk
        Transform statusTr = canvas.transform.Find("StatusText");
        if (statusTr != null)
        {
            RectTransform statusRt = statusTr.GetComponent<RectTransform>();
            if (statusRt != null)
            {
                statusRt.anchorMin = new Vector2(0.5f, 1f);
                statusRt.anchorMax = new Vector2(0.5f, 1f);
                statusRt.pivot = new Vector2(0.5f, 1f);
                statusRt.anchoredPosition = new Vector2(0f, -65f);
                EditorUtility.SetDirty(statusRt);
            }
        }

        return objText;
    }

    private static void SetupStaminaHUD(Canvas canvas, FirstPersonController player)
    {
        Transform old = canvas.transform.Find("StaminaHUD");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        GameObject root = new GameObject("StaminaHUD", typeof(RectTransform), typeof(StaminaHUD));
        root.transform.SetParent(canvas.transform, false);
        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(25f, 105f); // Tepat di atas BatteryHUD (pojok kiri bawah)
        rt.sizeDelta = new Vector2(360f, 56f);

        GameObject sliderGo = new GameObject("StaminaSlider", typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(root.transform, false);
        RectTransform srt = sliderGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0f, 0f);
        srt.anchorMax = new Vector2(1f, 0f);
        srt.pivot = new Vector2(0.5f, 0f);
        srt.anchoredPosition = new Vector2(0f, 4f);
        srt.sizeDelta = new Vector2(0f, 16f);

        Image bg = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bg.transform.SetParent(sliderGo.transform, false);
        bg.color = new Color(0.10f, 0.14f, 0.16f, 0.85f);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one; bgRt.sizeDelta = Vector2.zero;

        Image fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(sliderGo.transform, false);
        fill.color = new Color(0.32f, 0.85f, 0.92f, 1f);
        RectTransform fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.sizeDelta = Vector2.zero;

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;
        slider.interactable = false;
        slider.fillRect = fillRt;
        slider.targetGraphic = fill;

        TMP_Text text = CreateTMP(root.transform, "StaminaText", "STAMINA: 100% (Shift: Lari)", 18, TextAlignmentOptions.Left);
        text.color = new Color(0.76f, 0.94f, 0.98f, 1f);
        RectTransform trt = text.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0f, 1f); trt.anchoredPosition = Vector2.zero; trt.sizeDelta = new Vector2(0f, 30f);

        StaminaHUD hud = root.GetComponent<StaminaHUD>();
        SerializedObject so = new SerializedObject(hud);
        so.FindProperty("staminaSlider").objectReferenceValue = slider;
        so.FindProperty("fillImage").objectReferenceValue = fill;
        so.FindProperty("staminaText").objectReferenceValue = text;
        so.FindProperty("playerController").objectReferenceValue = player;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static PauseMenuUI SetupPauseMenuUI(Canvas canvas, FirstPersonController player, KeypadUI keypadUI, NoteReaderUI noteReaderUI)
    {
        PauseMenuUI existing = canvas.GetComponentInChildren<PauseMenuUI>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        Transform oldPanel = canvas.transform.Find("PausePanel");
        if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);

        GameObject holder = new GameObject("PauseMenuSystem", typeof(RectTransform), typeof(PauseMenuUI));
        holder.transform.SetParent(canvas.transform, false);
        PauseMenuUI ui = holder.GetComponent<PauseMenuUI>();

        GameObject panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = Vector2.zero;
        prt.anchorMax = Vector2.one;
        prt.sizeDelta = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0.03f, 0.04f, 0.05f, 0.82f);

        GameObject card = new GameObject("PauseCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(panel.transform, false);
        RectTransform crt = card.GetComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.5f);
        crt.anchorMax = new Vector2(0.5f, 0.5f);
        crt.sizeDelta = new Vector2(520f, 440f);
        card.GetComponent<Image>().color = new Color(0.08f, 0.10f, 0.11f, 0.96f);

        TMP_Text title = CreateTMP(card.transform, "PauseTitle", "GAME PAUSED", 34, TextAlignmentOptions.Center);
        title.fontStyle = FontStyles.Bold;
        RectTransform trt = title.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 1f); trt.anchorMax = new Vector2(0.5f, 1f);
        trt.pivot = new Vector2(0.5f, 1f); trt.anchoredPosition = new Vector2(0f, -26f); trt.sizeDelta = new Vector2(460f, 50f);

        // Mouse Sensitivity Slider
        TMP_Text sensLabel = CreateTMP(card.transform, "SensitivityLabel", "Sensitivitas Mouse: 0.15", 20, TextAlignmentOptions.Left);
        RectTransform slrt = sensLabel.GetComponent<RectTransform>();
        slrt.anchorMin = new Vector2(0.5f, 0.5f); slrt.anchorMax = new Vector2(0.5f, 0.5f);
        slrt.anchoredPosition = new Vector2(0f, 95f); slrt.sizeDelta = new Vector2(420f, 32f);

        Slider sensSlider = CreateInteractiveSlider(card.transform, "SensitivitySlider", new Vector2(0f, 58f), new Vector2(420f, 24f), 0.03f, 0.50f, 0.15f);

        // Master Volume Slider
        TMP_Text volLabel = CreateTMP(card.transform, "VolumeLabel", "Master Volume: 85%", 20, TextAlignmentOptions.Left);
        RectTransform vlrt = volLabel.GetComponent<RectTransform>();
        vlrt.anchorMin = new Vector2(0.5f, 0.5f); vlrt.anchorMax = new Vector2(0.5f, 0.5f);
        vlrt.anchoredPosition = new Vector2(0f, 6f); vlrt.sizeDelta = new Vector2(420f, 32f);

        Slider volSlider = CreateInteractiveSlider(card.transform, "VolumeSlider", new Vector2(0f, -31f), new Vector2(420f, 24f), 0f, 1f, 0.85f);

        // Buttons: Resume & Main Menu
        Button btnResume = CreateButton(card.transform, "Btn_Resume", "RESUME", new Vector2(0f, -108f), new Vector2(300f, 52f));
        btnResume.GetComponent<Image>().color = new Color(0.16f, 0.44f, 0.30f, 1f);
        UnityEventTools.AddVoidPersistentListener(btnResume.onClick, ui.ResumeGame);

        Button btnMainMenu = CreateButton(card.transform, "Btn_MainMenu", "MAIN MENU", new Vector2(0f, -172f), new Vector2(300f, 48f));
        btnMainMenu.GetComponent<Image>().color = new Color(0.45f, 0.16f, 0.16f, 1f);
        UnityEventTools.AddVoidPersistentListener(btnMainMenu.onClick, ui.ReturnToMainMenu);

        panel.SetActive(false);

        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("pausePanel").objectReferenceValue = panel;
        so.FindProperty("playerController").objectReferenceValue = player;
        so.FindProperty("keypadUI").objectReferenceValue = keypadUI;
        so.FindProperty("noteReaderUI").objectReferenceValue = noteReaderUI;
        so.FindProperty("sensitivitySlider").objectReferenceValue = sensSlider;
        so.FindProperty("sensitivityValueText").objectReferenceValue = sensLabel;
        so.FindProperty("volumeSlider").objectReferenceValue = volSlider;
        so.FindProperty("volumeValueText").objectReferenceValue = volLabel;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    private static Slider CreateInteractiveSlider(Transform parent, string name, Vector2 anchoredPos, Vector2 size, float minVal, float maxVal, float defaultVal)
    {
        GameObject sliderGo = new GameObject(name, typeof(RectTransform), typeof(Slider));
        sliderGo.transform.SetParent(parent, false);
        RectTransform srt = sliderGo.GetComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, 0.5f);
        srt.anchorMax = new Vector2(0.5f, 0.5f);
        srt.anchoredPosition = anchoredPos;
        srt.sizeDelta = size;

        Image bg = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bg.transform.SetParent(sliderGo.transform, false);
        bg.color = new Color(0.18f, 0.21f, 0.23f, 1f);
        RectTransform bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0f, 0.25f); bgRt.anchorMax = new Vector2(1f, 0.75f); bgRt.sizeDelta = Vector2.zero;

        GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
        fillArea.transform.SetParent(sliderGo.transform, false);
        RectTransform faRt = fillArea.GetComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0f, 0.25f); faRt.anchorMax = new Vector2(1f, 0.75f); faRt.sizeDelta = Vector2.zero;

        Image fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(fillArea.transform, false);
        fill.color = new Color(0.32f, 0.78f, 0.88f, 1f);
        RectTransform fillRt = fill.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one; fillRt.sizeDelta = Vector2.zero;

        GameObject handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleArea.transform.SetParent(sliderGo.transform, false);
        RectTransform haRt = handleArea.GetComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one; haRt.sizeDelta = Vector2.zero;

        Image handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        handle.transform.SetParent(handleArea.transform, false);
        handle.color = new Color(0.92f, 0.96f, 0.98f, 1f);
        RectTransform handleRt = handle.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(20f, 28f);

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.minValue = minVal;
        slider.maxValue = maxVal;
        slider.value = defaultVal;
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handle;
        return slider;
    }

    private static NoteReaderUI SetupNoteReaderUI(Canvas canvas, FirstPersonController player)
    {
        NoteReaderUI existing = canvas.GetComponentInChildren<NoteReaderUI>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject holder = new GameObject("NoteReaderSystem", typeof(RectTransform), typeof(NoteReaderUI));
        holder.transform.SetParent(canvas.transform, false);

        GameObject panel = new GameObject("NotePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(720f, 440f);
        panel.GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.08f, 0.94f);

        TMP_Text title = CreateTMP(panel.transform, "NoteTitle", "JUDUL CATATAN", 28, TextAlignmentOptions.Center);
        RectTransform trt = title.GetComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.05f, 0.78f); trt.anchorMax = new Vector2(0.95f, 0.95f); trt.sizeDelta = Vector2.zero;

        TMP_Text body = CreateTMP(panel.transform, "NoteContent", "", 20, TextAlignmentOptions.TopLeft);
        body.textWrappingMode = TextWrappingModes.Normal;
        RectTransform brt = body.GetComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.08f, 0.16f); brt.anchorMax = new Vector2(0.92f, 0.74f); brt.sizeDelta = Vector2.zero;

        TMP_Text hint = CreateTMP(panel.transform, "CloseHint", "[E] atau [Esc] untuk menutup", 16, TextAlignmentOptions.Center);
        hint.color = new Color(0.7f, 0.75f, 0.72f, 1f);
        RectTransform hrt = hint.GetComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0.1f, 0.04f); hrt.anchorMax = new Vector2(0.9f, 0.12f); hrt.sizeDelta = Vector2.zero;

        panel.SetActive(false);

        NoteReaderUI ui = holder.GetComponent<NoteReaderUI>();
        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("notePanel").objectReferenceValue = panel;
        so.FindProperty("playerController").objectReferenceValue = player;
        so.FindProperty("noteTitleText").objectReferenceValue = title;
        so.FindProperty("noteContentText").objectReferenceValue = body;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    private static KeypadUI SetupKeypadUI(Canvas canvas, FirstPersonController player)
    {
        KeypadUI existing = canvas.GetComponentInChildren<KeypadUI>(true);
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        GameObject holder = new GameObject("KeypadSystem", typeof(RectTransform), typeof(KeypadUI));
        holder.transform.SetParent(canvas.transform, false);
        KeypadUI ui = holder.GetComponent<KeypadUI>();

        GameObject panel = new GameObject("KeypadPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        RectTransform prt = panel.GetComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0.5f); prt.anchorMax = new Vector2(0.5f, 0.5f);
        prt.sizeDelta = new Vector2(360f, 480f);
        panel.GetComponent<Image>().color = new Color(0.06f, 0.08f, 0.09f, 0.96f);

        TMP_Text display = CreateTMP(panel.transform, "CodeDisplay", "_ _ _ _", 36, TextAlignmentOptions.Center);
        RectTransform drt = display.GetComponent<RectTransform>();
        drt.anchorMin = new Vector2(0.08f, 0.80f); drt.anchorMax = new Vector2(0.92f, 0.94f); drt.sizeDelta = Vector2.zero;

        TMP_Text feedback = CreateTMP(panel.transform, "FeedbackText", "MASUKKAN 4 DIGIT KODE UV", 16, TextAlignmentOptions.Center);
        RectTransform frt = feedback.GetComponent<RectTransform>();
        frt.anchorMin = new Vector2(0.05f, 0.72f); frt.anchorMax = new Vector2(0.95f, 0.80f); frt.sizeDelta = Vector2.zero;

        // Number grid 1-9, CLEAR, 0, ENTER, CLOSE
        int[] digits = { 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        for (int i = 0; i < digits.Length; i++)
        {
            int d = digits[i];
            int row = i / 3;
            int col = i % 3;
            float x = -95f + col * 95f;
            float y = 75f - row * 72f;
            Button b = CreateButton(panel.transform, $"Btn_{d}", d.ToString(), new Vector2(x, y), new Vector2(82f, 60f));
            UnityEventTools.AddIntPersistentListener(b.onClick, ui.PressDigit, d);
        }

        Button btnClear = CreateButton(panel.transform, "Btn_CLEAR", "CLEAR", new Vector2(-95f, -141f), new Vector2(82f, 60f));
        UnityEventTools.AddVoidPersistentListener(btnClear.onClick, ui.PressClear);

        Button btn0 = CreateButton(panel.transform, "Btn_0", "0", new Vector2(0f, -141f), new Vector2(82f, 60f));
        UnityEventTools.AddIntPersistentListener(btn0.onClick, ui.PressDigit, 0);

        Button btnEnter = CreateButton(panel.transform, "Btn_ENTER", "ENTER", new Vector2(95f, -141f), new Vector2(82f, 60f));
        UnityEventTools.AddVoidPersistentListener(btnEnter.onClick, ui.PressEnter);

        Button btnClose = CreateButton(panel.transform, "Btn_CLOSE", "CLOSE", new Vector2(0f, -205f), new Vector2(180f, 44f));
        UnityEventTools.AddVoidPersistentListener(btnClose.onClick, ui.ClosePanel);

        panel.SetActive(false);

        SerializedObject so = new SerializedObject(ui);
        so.FindProperty("keypadPanel").objectReferenceValue = panel;
        so.FindProperty("playerController").objectReferenceValue = player;
        so.FindProperty("codeDisplayText").objectReferenceValue = display;
        so.FindProperty("feedbackText").objectReferenceValue = feedback;
        so.ApplyModifiedPropertiesWithoutUndo();
        return ui;
    }

    private static TMP_Text CreateTMP(Transform parent, string name, string text, int fontSize, TextAlignmentOptions align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        return tmp;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        go.GetComponent<Image>().color = new Color(0.18f, 0.22f, 0.24f, 1f);

        TMP_Text t = CreateTMP(go.transform, "Label", label, 18, TextAlignmentOptions.Center);
        RectTransform trt = t.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.sizeDelta = Vector2.zero;
        return go.GetComponent<Button>();
    }

    private static void CreateOrUpdateStoryNote(string name, Vector3 tableFloorPos, float surfaceY, NoteData data, NoteReaderUI reader, Material mat)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        GameObject note = GameObject.CreatePrimitive(PrimitiveType.Cube);
        note.name = name;
        note.transform.localScale = new Vector3(0.45f, 0.04f, 0.6f);
        PlaceObjectOnSurface(note, tableFloorPos.x, tableFloorPos.z, surfaceY);
        MeshRenderer mr = note.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        StoryNote sn = note.AddComponent<StoryNote>();
        SerializedObject so = new SerializedObject(sn);
        so.FindProperty("noteData").objectReferenceValue = data;
        so.FindProperty("noteReaderUI").objectReferenceValue = reader;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateOrUpdateKeycard(string name, Vector3 tableFloorPos, float surfaceY, Material mat, TMP_Text statusText)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        GameObject card = GameObject.CreatePrimitive(PrimitiveType.Cube);
        card.name = name;
        card.transform.localScale = new Vector3(0.32f, 0.03f, 0.22f);
        PlaceObjectOnSurface(card, tableFloorPos.x, tableFloorPos.z, surfaceY);
        MeshRenderer mr = card.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        // Perbesar sedikit BoxCollider agar mudah dibidik Raycast
        BoxCollider col = card.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.isTrigger = false;
            col.size = new Vector3(1.5f, 4.0f, 1.5f);
        }

        KeycardItem kc = card.AddComponent<KeycardItem>();
        SerializedObject so = new SerializedObject(kc);
        so.FindProperty("itemDisplayName").stringValue = "ID Card Teknisi";
        if (statusText != null) so.FindProperty("statusText").objectReferenceValue = statusText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetupNorthLockedDoor(Material matDoor, TMP_Text statusText)
    {
        GameObject old = GameObject.Find("NorthLockedDoor");
        if (old != null) Object.DestroyImmediate(old);

        GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "NorthLockedDoor";
        // Menutup rapat bukaan menuju Sayap Utara (Gudang Gelap) di Z = 12.0 (lebar bukaan X: -2..2)
        door.transform.position = new Vector3(0f, 2.1f, 12.0f);
        door.transform.rotation = Quaternion.identity;
        door.transform.localScale = new Vector3(4.0f, 4.2f, 0.35f);
        door.isStatic = false;
        GameObjectUtility.SetStaticEditorFlags(door, 0);

        MeshRenderer mr = door.GetComponent<MeshRenderer>();
        if (mr != null && matDoor != null) mr.sharedMaterial = matDoor;

        BoxCollider col = door.GetComponent<BoxCollider>();
        if (col != null)
        {
            col.enabled = true;
            col.isTrigger = false;
        }

        LockedDoor ld = door.AddComponent<LockedDoor>();
        SerializedObject so = new SerializedObject(ld);
        so.FindProperty("requiredItemName").stringValue = "ID Card Teknisi";
        so.FindProperty("doorOpenOffset").vector3Value = new Vector3(0f, 3.8f, 0f);
        if (statusText != null) so.FindProperty("statusText").objectReferenceValue = statusText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateOrUpdateBatteryPickup(string name, Vector3 tableFloorPos, float surfaceY, Material mat, TMP_Text statusText)
    {
        GameObject old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);

        GameObject bat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        bat.name = name;
        bat.transform.localScale = new Vector3(0.18f, 0.16f, 0.18f);
        PlaceObjectOnSurface(bat, tableFloorPos.x, tableFloorPos.z, surfaceY);
        MeshRenderer mr = bat.GetComponent<MeshRenderer>();
        if (mr != null && mat != null) mr.sharedMaterial = mat;

        // Ganti CapsuleCollider bawaan silinder dengan BoxCollider yang mudah dibidik
        Collider oldCol = bat.GetComponent<Collider>();
        if (oldCol != null) Object.DestroyImmediate(oldCol);
        BoxCollider col = bat.AddComponent<BoxCollider>();
        col.isTrigger = false;
        col.size = new Vector3(1.6f, 2.2f, 1.6f);

        BatteryPickup bp = bat.AddComponent<BatteryPickup>();
        SerializedObject so = new SerializedObject(bp);
        so.FindProperty("batteryRestoreAmount").floatValue = 45f;
        if (statusText != null) so.FindProperty("statusText").objectReferenceValue = statusText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static UVClueText[] SetupSplitUVClueTexts(FirstPersonController player)
    {
        string[] oldNames = { "UVClueText", "UVClueText_Part1", "UVClueText_Part2" };
        foreach (string oldName in oldNames)
        {
            GameObject old = GameObject.Find(oldName);
            while (old != null)
            {
                Object.DestroyImmediate(old);
                old = GameObject.Find(oldName);
            }
        }

        // Bagian 1 (2 digit pertama): Dinding utara koridor Sayap Timur, menghadap -Z ke dalam koridor
        UVClueText part1 = CreateSingleUVClue(
            "UVClueText_Part1",
            new Vector3(8.0f, 1.6f, 1.95f),
            Quaternion.Euler(0f, 0f, 0f),
            1,
            "KODE BAG. 1: 73--",
            player
        );

        // Bagian 2 (2 digit terakhir): Dinding utara Sayap Utara (Gudang Gelap, Outer_North face = 23.75), menghadap -Z
        UVClueText part2 = CreateSingleUVClue(
            "UVClueText_Part2",
            new Vector3(0.0f, 1.6f, 23.70f),
            Quaternion.Euler(0f, 0f, 0f),
            2,
            "KODE BAG. 2: --39",
            player
        );

        return new[] { part1, part2 };
    }

    private static UVClueText CreateSingleUVClue(string name, Vector3 pos, Quaternion rot, int partIndex, string previewText, FirstPersonController player)
    {
        GameObject go = new GameObject(name, typeof(TextMeshPro), typeof(UVClueText));
        go.transform.position = pos;
        go.transform.rotation = rot;

        TextMeshPro tmp = go.GetComponent<TextMeshPro>();
        tmp.text = previewText;
        tmp.fontSize = 5.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.color = new Color(0.62f, 0.78f, 1f, 0f);
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(5.2f, 1.8f);

        UVClueText uv = go.GetComponent<UVClueText>();
        SerializedObject so = new SerializedObject(uv);
        so.FindProperty("playerController").objectReferenceValue = player;
        so.FindProperty("clueText").objectReferenceValue = tmp;
        so.FindProperty("partIndex").intValue = partIndex;
        so.ApplyModifiedPropertiesWithoutUndo();
        return uv;
    }

    private static void BuildCorridorLights()
    {
        GameObject old = GameObject.Find("CorridorLights_M3");
        if (old != null) Object.DestroyImmediate(old);

        GameObject root = new GameObject("CorridorLights_M3");
        (string name, Vector3 pos, Color color, float intensity, float range, bool flicker)[] lights =
        {
            ("Light_Hub", new Vector3(0f, 3.8f, 0f), new Color(0.85f, 0.92f, 0.85f), 2.2f, 14f, true),
            ("Light_WestCorr", new Vector3(-8f, 3.8f, 0f), new Color(0.9f, 0.78f, 0.6f), 1.8f, 11f, true),
            ("Light_WestRoom", new Vector3(-15f, 3.8f, 0f), new Color(0.95f, 0.7f, 0.45f), 2.0f, 14f, false),
            ("Light_EastCorr", new Vector3(8f, 3.8f, 0f), new Color(0.72f, 0.85f, 0.95f), 1.8f, 11f, false),
            ("Light_EastRoom", new Vector3(15f, 3.8f, 0f), new Color(0.7f, 0.85f, 0.95f), 2.0f, 14f, true),
            ("Light_NorthCorr", new Vector3(0f, 3.8f, 9f), new Color(0.85f, 0.45f, 0.42f), 1.5f, 11f, true),
            ("Light_NorthRoom", new Vector3(0f, 3.8f, 18f), new Color(0.75f, 0.35f, 0.35f), 1.4f, 15f, false),
            ("Light_Elevator", new Vector3(0f, 3.8f, -9f), new Color(0.4f, 0.95f, 0.55f), 2.2f, 10f, false)
        };

        foreach (var l in lights)
        {
            GameObject go = new GameObject(l.name);
            go.transform.SetParent(root.transform, false);
            go.transform.position = l.pos;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = l.color;
            light.intensity = l.intensity;
            light.range = l.range;
            light.shadows = LightShadows.None;

            // Semua lampu koridor & ruangan memasang FlickeringRoomLight agar semuanya berkedip saat OnObserverAwakened
            FlickeringRoomLight frl = go.AddComponent<FlickeringRoomLight>();
            SerializedObject frlSo = new SerializedObject(frl);
            SerializedProperty periodicProp = frlSo.FindProperty("enablePeriodicFlicker");
            if (periodicProp != null) periodicProp.boolValue = l.flicker;
            frlSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
