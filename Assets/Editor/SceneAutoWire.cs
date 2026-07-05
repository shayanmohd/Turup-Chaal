using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TurupChaal.Ads;
using TurupChaal.Bootstrap;
using TurupChaal.Config;
using TurupChaal.Core;
using TurupChaal.Local;
using TurupChaal.Networking;
using TurupChaal.UI;

namespace TurupChaal.EditorTools
{
    public static class SceneAutoWire
    {
        private const string ScenePath = "Assets/Scenes/MainGame.unity";
        private const string LogoSourcePath = "logo-icon/logo-icon.png";
        private const string LogoResourcesPath = "Assets/Resources/UI/Logo.png";
        private const string IconResourcesPath = "Assets/Resources/UI/AppIcon.png";

        private static readonly Color FeltDeep = new Color(0.04f, 0.16f, 0.10f, 1f);
        private static readonly Color FeltMid = new Color(0.07f, 0.24f, 0.14f, 1f);
        private static readonly Color FeltLight = new Color(0.10f, 0.32f, 0.18f, 1f);
        private static readonly Color Cream = new Color(0.96f, 0.93f, 0.85f, 1f);
        private static readonly Color CreamSoft = new Color(0.92f, 0.89f, 0.78f, 1f);
        private static readonly Color Gold = new Color(0.91f, 0.71f, 0.30f, 1f);
        private static readonly Color GoldDeep = new Color(0.78f, 0.55f, 0.18f, 1f);
        private static readonly Color Ink = new Color(0.07f, 0.10f, 0.08f, 1f);
        private static readonly Color SoftInk = new Color(0.18f, 0.20f, 0.18f, 1f);
        private static readonly Color Crimson = new Color(0.78f, 0.18f, 0.18f, 1f);

        [MenuItem("Turup Chaal/2. Build Main Scene")]
        public static void BuildMainScene()
        {
            UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            ImportLogoAsset();

            UnityEngine.SceneManagement.Scene scene;
            if (System.IO.File.Exists(ScenePath))
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }

            ClearScene(scene);

            CreateCamera();
            CreateEventSystem();
            Canvas canvas = CreateCanvas();
            GameObject systems = CreateSystemsObject();

            BuildUI(canvas, systems);

            EnsureScenesFolder();
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings();

            ApplyAppIcon();

            Debug.Log("[Turup Chaal] Main scene built and saved.");
        }

        private static void ImportLogoAsset()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string sourceAbsolute = Path.Combine(projectRoot, LogoSourcePath);
            if (!File.Exists(sourceAbsolute))
            {
                Debug.LogWarning("[Turup Chaal] logo-icon/logo-icon.png not found, skipping logo import.");
                return;
            }

            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/UI");

            string logoTarget = Path.Combine(projectRoot, LogoResourcesPath);
            string iconTarget = Path.Combine(projectRoot, IconResourcesPath);

            File.Copy(sourceAbsolute, logoTarget, true);
            File.Copy(sourceAbsolute, iconTarget, true);

            AssetDatabase.ImportAsset(LogoResourcesPath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(IconResourcesPath, ImportAssetOptions.ForceUpdate);

            TextureImporter logoImporter = AssetImporter.GetAtPath(LogoResourcesPath) as TextureImporter;
            if (logoImporter != null)
            {
                logoImporter.textureType = TextureImporterType.Sprite;
                logoImporter.spriteImportMode = SpriteImportMode.Single;
                logoImporter.alphaIsTransparency = true;
                logoImporter.mipmapEnabled = false;
                logoImporter.SaveAndReimport();
            }

            TextureImporter iconImporter = AssetImporter.GetAtPath(IconResourcesPath) as TextureImporter;
            if (iconImporter != null)
            {
                iconImporter.textureType = TextureImporterType.Default;
                iconImporter.alphaIsTransparency = true;
                iconImporter.mipmapEnabled = true;
                iconImporter.maxTextureSize = 1024;
                iconImporter.isReadable = true;
                iconImporter.SaveAndReimport();
            }
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace("\\", "/");
            string leaf = Path.GetFileName(folder);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        private static void ApplyAppIcon()
        {
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconResourcesPath);
            if (iconTex == null)
            {
                return;
            }

            Texture2D[] icons = { iconTex };
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, icons);
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android, icons);
        }

        private static void ClearScene(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Object.DestroyImmediate(roots[i]);
            }
        }

        private static void CreateCamera()
        {
            GameObject cameraGo = new GameObject("Main Camera");
            Camera cam = cameraGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FeltDeep;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cameraGo.AddComponent<AudioListener>();
            cameraGo.tag = "MainCamera";
        }

        private static void CreateEventSystem()
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        private static Canvas CreateCanvas()
        {
            GameObject canvasGo = new GameObject("Canvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static GameObject CreateSystemsObject()
        {
            GameObject systems = new GameObject("Systems");
            systems.AddComponent<TurupGameManager>();
            systems.AddComponent<LocalPassAndPlayBootstrap>();
            systems.AddComponent<PhotonRoomGateway>();
            systems.AddComponent<TurupOnlineOrchestrator>();
            AdMobService adMob = systems.AddComponent<AdMobService>();
            systems.AddComponent<AppBootstrap>();
            systems.AddComponent<LowMemoryGuard>();
            systems.AddComponent<GameSystemsAutoInstaller>();
            systems.AddComponent<CardSpriteCatalog>();

            SerializedObject adMobSO = new SerializedObject(adMob);
            adMobSO.FindProperty("initializeOnAwake").boolValue = false;
            // Google's public AdMob test unit IDs. Swap in your own real unit IDs to serve live ads.
            adMobSO.FindProperty("bannerUnitIdAndroid").stringValue = "ca-app-pub-3940256099942544/6300978111";
            adMobSO.FindProperty("interstitialUnitIdAndroid").stringValue = "ca-app-pub-3940256099942544/1033173712";
            adMobSO.FindProperty("rewardedUnitIdAndroid").stringValue = "ca-app-pub-3940256099942544/5224354917";
            adMobSO.FindProperty("rewardedInterstitialUnitIdAndroid").stringValue = "ca-app-pub-3940256099942544/5354046379";
            adMobSO.FindProperty("enableTestMode").boolValue = false;
            adMobSO.FindProperty("preloadFullScreenAds").boolValue = false;
            adMobSO.ApplyModifiedPropertiesWithoutUndo();

            return systems;
        }

        private static void BuildUI(Canvas canvas, GameObject systemsObject)
        {
            RectTransform canvasRT = canvas.GetComponent<RectTransform>();

            RectTransform background = AddImage(canvasRT, "Background", FeltDeep);
            Stretch(background);

            RectTransform feltVignette = AddImage(canvasRT, "FeltVignette", new Color(0, 0, 0, 0.20f));
            Stretch(feltVignette);

            GameObject toastPanel = BuildToast(canvasRT, out Text toastText);

            RectTransform gamePanel = AddRect(canvasRT, "GamePanel");
            Stretch(gamePanel);
            gamePanel.gameObject.SetActive(false);

            BuildGameView(gamePanel, systemsObject, out GameObject gameMenuPanel, out Button gameMenuBtn,
                out Button gameMenuResume, out Button gameMenuLeave,
                out RectTransform handBottom, out RectTransform handLeft, out RectTransform handTop, out RectTransform handRight,
                out RectTransform trickArea, out CardVisualPool pool,
                out Text statusText, out Text scoreText, out Text roomCodeText, out Text turnText, out Text trumpBadgeText,
                out GameObject trumpOverlay, out RectTransform trumpChoices,
                out Button btnClubs, out Button btnDiamonds, out Button btnHearts, out Button btnSpades,
                out GameObject finishedOverlay, out Text finishedText, out Button playAgainBtn, out Button watchAdBtn, out Button leaveMatchBtn);

            RectTransform mainMenuPanel = BuildMainMenu(canvasRT, out Button playOnlineBtn, out Button playLocalBtn, out InputField playerNameInput);
            RectTransform onlineModePanel = BuildOnlineModePanel(canvasRT, out Button onlineHostBtn, out Button onlineJoinBtn, out Button onlineBackBtn);
            RectTransform hostWaitingPanel = BuildHostWaitingPanel(canvasRT, out Text hostRoomCodeText, out Text hostStatusText, out Button hostCopyBtn, out Button hostCancelBtn);
            RectTransform joinEntryPanel = BuildJoinEntryPanel(canvasRT, out InputField joinCodeInput, out Text joinStatusText, out Button joinSubmitBtn, out Button joinBackBtn);
            RectTransform onlineLobbyPanel = BuildOnlineLobbyPanel(canvasRT, out Text lobbyRoomCodeText, out Text[] lobbySeatLabels, out Text lobbyHintText, out Button lobbyStartBtn, out Button lobbyLeaveBtn);

            // Wire GameUIManager
            GameUIManager gameUI = systemsObject.AddComponent<GameUIManager>();
            SerializedObject so = new SerializedObject(gameUI);
            so.FindProperty("gameManager").objectReferenceValue = systemsObject.GetComponent<TurupGameManager>();
            so.FindProperty("localBootstrap").objectReferenceValue = systemsObject.GetComponent<LocalPassAndPlayBootstrap>();
            so.FindProperty("onlineOrchestrator").objectReferenceValue = systemsObject.GetComponent<TurupOnlineOrchestrator>();
            so.FindProperty("adService").objectReferenceValue = systemsObject.GetComponent<AdMobService>();
            so.FindProperty("catalog").objectReferenceValue = systemsObject.GetComponent<CardSpriteCatalog>();
            so.FindProperty("cardPool").objectReferenceValue = pool;
            so.FindProperty("handBottom").objectReferenceValue = handBottom;
            so.FindProperty("handLeft").objectReferenceValue = handLeft;
            so.FindProperty("handTop").objectReferenceValue = handTop;
            so.FindProperty("handRight").objectReferenceValue = handRight;
            so.FindProperty("trickArea").objectReferenceValue = trickArea;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.FindProperty("scoreText").objectReferenceValue = scoreText;
            so.FindProperty("roomCodeText").objectReferenceValue = roomCodeText;
            so.FindProperty("turnText").objectReferenceValue = turnText;
            so.FindProperty("trumpBadgeText").objectReferenceValue = trumpBadgeText;
            so.FindProperty("trumpOverlayRoot").objectReferenceValue = trumpOverlay;
            so.FindProperty("trumpChoicesContainer").objectReferenceValue = trumpChoices;
            so.FindProperty("trumpClubsButton").objectReferenceValue = btnClubs;
            so.FindProperty("trumpDiamondsButton").objectReferenceValue = btnDiamonds;
            so.FindProperty("trumpHeartsButton").objectReferenceValue = btnHearts;
            so.FindProperty("trumpSpadesButton").objectReferenceValue = btnSpades;
            so.FindProperty("finishedOverlayRoot").objectReferenceValue = finishedOverlay;
            so.FindProperty("finishedText").objectReferenceValue = finishedText;
            so.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
            so.FindProperty("watchAdRewardButton").objectReferenceValue = watchAdBtn;
            so.FindProperty("leaveMatchButton").objectReferenceValue = leaveMatchBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            trumpOverlay.SetActive(false);
            finishedOverlay.SetActive(false);

            // Wire TurupAppController
            TurupAppController app = systemsObject.AddComponent<TurupAppController>();
            SerializedObject appSo = new SerializedObject(app);
            appSo.FindProperty("gameManager").objectReferenceValue = systemsObject.GetComponent<TurupGameManager>();
            appSo.FindProperty("localBootstrap").objectReferenceValue = systemsObject.GetComponent<LocalPassAndPlayBootstrap>();
            appSo.FindProperty("onlineOrchestrator").objectReferenceValue = systemsObject.GetComponent<TurupOnlineOrchestrator>();
            appSo.FindProperty("gameUI").objectReferenceValue = gameUI;
            appSo.FindProperty("adService").objectReferenceValue = systemsObject.GetComponent<AdMobService>();
            appSo.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel.gameObject;
            appSo.FindProperty("onlineModePanel").objectReferenceValue = onlineModePanel.gameObject;
            appSo.FindProperty("hostWaitingPanel").objectReferenceValue = hostWaitingPanel.gameObject;
            appSo.FindProperty("joinEntryPanel").objectReferenceValue = joinEntryPanel.gameObject;
            appSo.FindProperty("onlineLobbyPanel").objectReferenceValue = onlineLobbyPanel.gameObject;
            appSo.FindProperty("gamePanel").objectReferenceValue = gamePanel.gameObject;
            appSo.FindProperty("toastPanel").objectReferenceValue = toastPanel;
            appSo.FindProperty("toastText").objectReferenceValue = toastText;
            appSo.FindProperty("playOnlineButton").objectReferenceValue = playOnlineBtn;
            appSo.FindProperty("playLocalButton").objectReferenceValue = playLocalBtn;
            appSo.FindProperty("onlineHostButton").objectReferenceValue = onlineHostBtn;
            appSo.FindProperty("onlineJoinButton").objectReferenceValue = onlineJoinBtn;
            appSo.FindProperty("onlineBackButton").objectReferenceValue = onlineBackBtn;
            appSo.FindProperty("playerNameInput").objectReferenceValue = playerNameInput;
            appSo.FindProperty("hostRoomCodeText").objectReferenceValue = hostRoomCodeText;
            appSo.FindProperty("hostStatusText").objectReferenceValue = hostStatusText;
            appSo.FindProperty("hostCancelButton").objectReferenceValue = hostCancelBtn;
            appSo.FindProperty("hostCopyButton").objectReferenceValue = hostCopyBtn;
            appSo.FindProperty("joinCodeInput").objectReferenceValue = joinCodeInput;
            appSo.FindProperty("joinSubmitButton").objectReferenceValue = joinSubmitBtn;
            appSo.FindProperty("joinBackButton").objectReferenceValue = joinBackBtn;
            appSo.FindProperty("joinStatusText").objectReferenceValue = joinStatusText;
            appSo.FindProperty("lobbyRoomCodeText").objectReferenceValue = lobbyRoomCodeText;
            SerializedProperty seatProp = appSo.FindProperty("lobbySeatLabels");
            seatProp.arraySize = 4;
            for (int i = 0; i < 4; i++) seatProp.GetArrayElementAtIndex(i).objectReferenceValue = lobbySeatLabels[i];
            appSo.FindProperty("lobbyStartButton").objectReferenceValue = lobbyStartBtn;
            appSo.FindProperty("lobbyLeaveButton").objectReferenceValue = lobbyLeaveBtn;
            appSo.FindProperty("lobbyHintText").objectReferenceValue = lobbyHintText;
            appSo.FindProperty("gameMenuButton").objectReferenceValue = gameMenuBtn;
            appSo.FindProperty("gameMenuPanel").objectReferenceValue = gameMenuPanel;
            appSo.FindProperty("gameMenuResumeButton").objectReferenceValue = gameMenuResume;
            appSo.FindProperty("gameMenuLeaveButton").objectReferenceValue = gameMenuLeave;
            appSo.ApplyModifiedPropertiesWithoutUndo();

            // gamePanel stays active so the card pool prewarms at scene start.
            // Menu panels visually cover it via opaque backdrops.
            gamePanel.gameObject.SetActive(true);
            mainMenuPanel.gameObject.SetActive(true);
            onlineModePanel.gameObject.SetActive(false);
            hostWaitingPanel.gameObject.SetActive(false);
            joinEntryPanel.gameObject.SetActive(false);
            onlineLobbyPanel.gameObject.SetActive(false);

            // Ensure menu panels render on top of the gamePanel (it was created before them).
            mainMenuPanel.SetAsLastSibling();
            onlineModePanel.SetAsLastSibling();
            hostWaitingPanel.SetAsLastSibling();
            joinEntryPanel.SetAsLastSibling();
            onlineLobbyPanel.SetAsLastSibling();
            if (toastPanel != null) toastPanel.transform.SetAsLastSibling();
        }

        private static GameObject BuildToast(RectTransform parent, out Text toastText)
        {
            GameObject panel = new GameObject("Toast", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = (RectTransform)panel.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0);
            rt.anchorMax = new Vector2(0.5f, 0);
            rt.pivot = new Vector2(0.5f, 0);
            rt.anchoredPosition = new Vector2(0, 220);
            rt.sizeDelta = new Vector2(800, 100);
            Image img = panel.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0.78f);
            img.raycastTarget = false;

            toastText = AddText(rt, "Text", "", 32, TextAnchor.MiddleCenter);
            RectTransform ttRT = toastText.GetComponent<RectTransform>();
            Stretch(ttRT);
            toastText.color = Cream;

            panel.SetActive(false);
            return panel;
        }

        private static RectTransform BuildMainMenu(RectTransform parent,
            out Button playOnlineBtn, out Button playLocalBtn, out InputField nameInput)
        {
            RectTransform panel = AddRect(parent, "MainMenuPanel");
            Stretch(panel);

            RectTransform bg = AddImage(panel, "Backdrop", FeltMid);
            Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = true;

            RectTransform header = AddImage(panel, "HeaderGlow", new Color(1f, 1f, 1f, 0.04f));
            header.anchorMin = new Vector2(0, 1); header.anchorMax = new Vector2(1, 1);
            header.pivot = new Vector2(0.5f, 1);
            header.sizeDelta = new Vector2(0, 700);
            header.anchoredPosition = new Vector2(0, 0);

            RectTransform logoRT = AddImage(panel, "Logo", Color.white);
            logoRT.anchorMin = new Vector2(0.5f, 1); logoRT.anchorMax = new Vector2(0.5f, 1);
            logoRT.pivot = new Vector2(0.5f, 1);
            logoRT.sizeDelta = new Vector2(420, 420);
            logoRT.anchoredPosition = new Vector2(0, -180);
            Image logoImg = logoRT.GetComponent<Image>();
            Sprite logo = Resources.Load<Sprite>("UI/Logo");
            if (logo != null) logoImg.sprite = logo;
            logoImg.preserveAspect = true;
            logoImg.color = Color.white;

            Text title = AddText(panel, "Title", "TURUP CHAAL", 80, TextAnchor.MiddleCenter);
            RectTransform titleRT = title.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1); titleRT.anchorMax = new Vector2(0.5f, 1);
            titleRT.pivot = new Vector2(0.5f, 1);
            titleRT.sizeDelta = new Vector2(900, 110);
            titleRT.anchoredPosition = new Vector2(0, -640);
            title.color = Gold;
            title.fontStyle = FontStyle.Bold;
            AddTextShadow(title);

            Text subtitle = AddText(panel, "Subtitle", "Court Piece • 4 players • Trump card classic", 28, TextAnchor.MiddleCenter);
            RectTransform subRT = subtitle.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0.5f, 1); subRT.anchorMax = new Vector2(0.5f, 1);
            subRT.pivot = new Vector2(0.5f, 1);
            subRT.sizeDelta = new Vector2(1000, 50);
            subRT.anchoredPosition = new Vector2(0, -750);
            subtitle.color = CreamSoft;

            // Player name input
            Text nameLabel = AddText(panel, "NameLabel", "Your Name", 28, TextAnchor.MiddleLeft);
            RectTransform nameLblRT = nameLabel.GetComponent<RectTransform>();
            nameLblRT.anchorMin = new Vector2(0.5f, 0.5f); nameLblRT.anchorMax = new Vector2(0.5f, 0.5f);
            nameLblRT.pivot = new Vector2(0.5f, 0.5f);
            nameLblRT.sizeDelta = new Vector2(700, 40);
            nameLblRT.anchoredPosition = new Vector2(0, 110);
            nameLabel.color = CreamSoft;

            nameInput = AddInputField(panel, "NameInput", "Enter your name");
            RectTransform nameInRT = nameInput.GetComponent<RectTransform>();
            nameInRT.anchorMin = new Vector2(0.5f, 0.5f); nameInRT.anchorMax = new Vector2(0.5f, 0.5f);
            nameInRT.pivot = new Vector2(0.5f, 0.5f);
            nameInRT.sizeDelta = new Vector2(700, 95);
            nameInRT.anchoredPosition = new Vector2(0, 30);
            nameInput.characterLimit = 14;

            // Buttons
            playOnlineBtn = AddPrimaryButton(panel, "PlayOnlineBtn", "Play Online", new Vector2(0, -130), new Vector2(720, 130));
            playLocalBtn = AddSecondaryButton(panel, "PlayLocalBtn", "Practice Locally", new Vector2(0, -290), new Vector2(720, 110));

            Text version = AddText(panel, "Version", "v" + PlayerSettingsConfigurator.Version, 22, TextAnchor.MiddleCenter);
            RectTransform vRT = version.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.5f, 0); vRT.anchorMax = new Vector2(0.5f, 0);
            vRT.pivot = new Vector2(0.5f, 0);
            vRT.sizeDelta = new Vector2(400, 32);
            vRT.anchoredPosition = new Vector2(0, 200);
            version.color = new Color(1f, 1f, 1f, 0.35f);

            return panel;
        }

        private static RectTransform BuildOnlineModePanel(RectTransform parent,
            out Button hostBtn, out Button joinBtn, out Button backBtn)
        {
            RectTransform panel = AddRect(parent, "OnlineModePanel");
            Stretch(panel);

            RectTransform bg = AddImage(panel, "Backdrop", FeltMid);
            Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = true;

            Text title = AddText(panel, "Title", "PLAY ONLINE", 64, TextAnchor.MiddleCenter);
            RectTransform titleRT = title.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1); titleRT.anchorMax = new Vector2(0.5f, 1);
            titleRT.pivot = new Vector2(0.5f, 1);
            titleRT.sizeDelta = new Vector2(900, 100);
            titleRT.anchoredPosition = new Vector2(0, -200);
            title.color = Gold;
            title.fontStyle = FontStyle.Bold;
            AddTextShadow(title);

            Text subtitle = AddText(panel, "Subtitle", "Create a private room or join your friends", 26, TextAnchor.MiddleCenter);
            RectTransform subRT = subtitle.GetComponent<RectTransform>();
            subRT.anchorMin = new Vector2(0.5f, 1); subRT.anchorMax = new Vector2(0.5f, 1);
            subRT.pivot = new Vector2(0.5f, 1);
            subRT.sizeDelta = new Vector2(900, 40);
            subRT.anchoredPosition = new Vector2(0, -300);
            subtitle.color = CreamSoft;

            hostBtn = AddPrimaryButton(panel, "HostBtn", "Host a Game", new Vector2(0, 100), new Vector2(720, 140));
            joinBtn = AddSecondaryButton(panel, "JoinBtn", "Join with Code", new Vector2(0, -80), new Vector2(720, 140));
            backBtn = AddTertiaryButton(panel, "BackBtn", "← Back", new Vector2(0, -260), new Vector2(360, 90));
            return panel;
        }

        private static RectTransform BuildHostWaitingPanel(RectTransform parent,
            out Text codeText, out Text statusText, out Button copyBtn, out Button cancelBtn)
        {
            RectTransform panel = AddRect(parent, "HostWaitingPanel");
            Stretch(panel);

            RectTransform bg = AddImage(panel, "Backdrop", FeltMid);
            Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = true;

            Text title = AddText(panel, "Title", "ROOM CREATED", 56, TextAnchor.MiddleCenter);
            RectTransform titleRT = title.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1); titleRT.anchorMax = new Vector2(0.5f, 1);
            titleRT.pivot = new Vector2(0.5f, 1);
            titleRT.sizeDelta = new Vector2(900, 90);
            titleRT.anchoredPosition = new Vector2(0, -240);
            title.color = Gold;
            title.fontStyle = FontStyle.Bold;
            AddTextShadow(title);

            Text label = AddText(panel, "Label", "Share this code with your friends", 28, TextAnchor.MiddleCenter);
            RectTransform lblRT = label.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0.5f, 1); lblRT.anchorMax = new Vector2(0.5f, 1);
            lblRT.pivot = new Vector2(0.5f, 1);
            lblRT.sizeDelta = new Vector2(900, 40);
            lblRT.anchoredPosition = new Vector2(0, -340);
            label.color = CreamSoft;

            RectTransform plate = AddImage(panel, "CodePlate", Cream);
            plate.anchorMin = new Vector2(0.5f, 1); plate.anchorMax = new Vector2(0.5f, 1);
            plate.pivot = new Vector2(0.5f, 1);
            plate.sizeDelta = new Vector2(720, 200);
            plate.anchoredPosition = new Vector2(0, -400);

            RectTransform plateInner = AddImage(plate, "Inner", Ink);
            plateInner.anchorMin = Vector2.zero; plateInner.anchorMax = Vector2.one;
            plateInner.offsetMin = new Vector2(8, 8); plateInner.offsetMax = new Vector2(-8, -8);

            codeText = AddText(plateInner, "Code", "------", 110, TextAnchor.MiddleCenter);
            RectTransform codeRT = codeText.GetComponent<RectTransform>();
            Stretch(codeRT);
            codeText.color = Gold;
            codeText.fontStyle = FontStyle.Bold;

            statusText = AddText(panel, "Status", "Waiting for players...", 32, TextAnchor.MiddleCenter);
            RectTransform statRT = statusText.GetComponent<RectTransform>();
            statRT.anchorMin = new Vector2(0.5f, 1); statRT.anchorMax = new Vector2(0.5f, 1);
            statRT.pivot = new Vector2(0.5f, 1);
            statRT.sizeDelta = new Vector2(900, 50);
            statRT.anchoredPosition = new Vector2(0, -640);
            statusText.color = Cream;

            copyBtn = AddSecondaryButton(panel, "CopyBtn", "Copy Code", new Vector2(0, -100), new Vector2(420, 110));
            cancelBtn = AddTertiaryButton(panel, "CancelBtn", "Cancel", new Vector2(0, -260), new Vector2(360, 90));

            return panel;
        }

        private static RectTransform BuildJoinEntryPanel(RectTransform parent,
            out InputField codeInput, out Text statusText, out Button submitBtn, out Button backBtn)
        {
            RectTransform panel = AddRect(parent, "JoinEntryPanel");
            Stretch(panel);

            RectTransform bg = AddImage(panel, "Backdrop", FeltMid);
            Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = true;

            Text title = AddText(panel, "Title", "JOIN ROOM", 56, TextAnchor.MiddleCenter);
            RectTransform titleRT = title.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1); titleRT.anchorMax = new Vector2(0.5f, 1);
            titleRT.pivot = new Vector2(0.5f, 1);
            titleRT.sizeDelta = new Vector2(900, 90);
            titleRT.anchoredPosition = new Vector2(0, -240);
            title.color = Gold;
            title.fontStyle = FontStyle.Bold;
            AddTextShadow(title);

            Text label = AddText(panel, "Label", "Enter the 6-character room code", 28, TextAnchor.MiddleCenter);
            RectTransform lblRT = label.GetComponent<RectTransform>();
            lblRT.anchorMin = new Vector2(0.5f, 1); lblRT.anchorMax = new Vector2(0.5f, 1);
            lblRT.pivot = new Vector2(0.5f, 1);
            lblRT.sizeDelta = new Vector2(900, 40);
            lblRT.anchoredPosition = new Vector2(0, -340);
            label.color = CreamSoft;

            codeInput = AddInputField(panel, "CodeInput", "ABC123");
            RectTransform inRT = codeInput.GetComponent<RectTransform>();
            inRT.anchorMin = new Vector2(0.5f, 1); inRT.anchorMax = new Vector2(0.5f, 1);
            inRT.pivot = new Vector2(0.5f, 1);
            inRT.sizeDelta = new Vector2(720, 160);
            inRT.anchoredPosition = new Vector2(0, -420);
            codeInput.characterLimit = 6;
            codeInput.contentType = InputField.ContentType.Alphanumeric;

            // Style code input larger
            Text codeFieldText = codeInput.textComponent;
            codeFieldText.fontSize = 80;
            codeFieldText.alignment = TextAnchor.MiddleCenter;
            codeFieldText.color = Ink;
            codeFieldText.fontStyle = FontStyle.Bold;
            codeInput.placeholder.GetComponent<Text>().fontSize = 60;
            (codeInput.placeholder as Text).alignment = TextAnchor.MiddleCenter;

            statusText = AddText(panel, "Status", "", 28, TextAnchor.MiddleCenter);
            RectTransform statRT = statusText.GetComponent<RectTransform>();
            statRT.anchorMin = new Vector2(0.5f, 1); statRT.anchorMax = new Vector2(0.5f, 1);
            statRT.pivot = new Vector2(0.5f, 1);
            statRT.sizeDelta = new Vector2(900, 40);
            statRT.anchoredPosition = new Vector2(0, -610);
            statusText.color = Cream;

            submitBtn = AddPrimaryButton(panel, "SubmitBtn", "Join Room", new Vector2(0, -90), new Vector2(720, 130));
            backBtn = AddTertiaryButton(panel, "BackBtn", "← Back", new Vector2(0, -260), new Vector2(360, 90));

            return panel;
        }

        private static RectTransform BuildOnlineLobbyPanel(RectTransform parent,
            out Text codeText, out Text[] seatLabels, out Text hintText, out Button startBtn, out Button leaveBtn)
        {
            RectTransform panel = AddRect(parent, "OnlineLobbyPanel");
            Stretch(panel);

            RectTransform bg = AddImage(panel, "Backdrop", FeltMid);
            Stretch(bg);
            bg.GetComponent<Image>().raycastTarget = true;

            Text title = AddText(panel, "Title", "LOBBY", 56, TextAnchor.MiddleCenter);
            RectTransform titleRT = title.GetComponent<RectTransform>();
            titleRT.anchorMin = new Vector2(0.5f, 1); titleRT.anchorMax = new Vector2(0.5f, 1);
            titleRT.pivot = new Vector2(0.5f, 1);
            titleRT.sizeDelta = new Vector2(900, 80);
            titleRT.anchoredPosition = new Vector2(0, -160);
            title.color = Gold;
            title.fontStyle = FontStyle.Bold;
            AddTextShadow(title);

            Text codeLbl = AddText(panel, "CodeLbl", "ROOM CODE", 24, TextAnchor.MiddleCenter);
            RectTransform clRT = codeLbl.GetComponent<RectTransform>();
            clRT.anchorMin = new Vector2(0.5f, 1); clRT.anchorMax = new Vector2(0.5f, 1);
            clRT.pivot = new Vector2(0.5f, 1);
            clRT.sizeDelta = new Vector2(800, 36);
            clRT.anchoredPosition = new Vector2(0, -260);
            codeLbl.color = CreamSoft;

            codeText = AddText(panel, "Code", "------", 80, TextAnchor.MiddleCenter);
            RectTransform codeRT = codeText.GetComponent<RectTransform>();
            codeRT.anchorMin = new Vector2(0.5f, 1); codeRT.anchorMax = new Vector2(0.5f, 1);
            codeRT.pivot = new Vector2(0.5f, 1);
            codeRT.sizeDelta = new Vector2(800, 110);
            codeRT.anchoredPosition = new Vector2(0, -300);
            codeText.color = Gold;
            codeText.fontStyle = FontStyle.Bold;

            seatLabels = new Text[4];
            string[] seatNames = { "Seat 1 (Team A)", "Seat 2 (Team B)", "Seat 3 (Team A)", "Seat 4 (Team B)" };
            for (int i = 0; i < 4; i++)
            {
                RectTransform row = AddImage(panel, "Seat" + i, new Color(0, 0, 0, 0.30f));
                row.anchorMin = new Vector2(0.5f, 0.5f); row.anchorMax = new Vector2(0.5f, 0.5f);
                row.pivot = new Vector2(0.5f, 0.5f);
                row.sizeDelta = new Vector2(800, 100);
                row.anchoredPosition = new Vector2(0, 130 - (i * 110));

                Text accent = AddText(row, "Accent", seatNames[i], 22, TextAnchor.UpperLeft);
                RectTransform aRT = accent.GetComponent<RectTransform>();
                aRT.anchorMin = Vector2.zero; aRT.anchorMax = Vector2.one;
                aRT.offsetMin = new Vector2(28, 8); aRT.offsetMax = new Vector2(-20, -8);
                accent.color = Gold;

                Text seat = AddText(row, "Player", "P" + (i + 1) + " — waiting...", 32, TextAnchor.MiddleLeft);
                RectTransform sRT = seat.GetComponent<RectTransform>();
                sRT.anchorMin = Vector2.zero; sRT.anchorMax = Vector2.one;
                sRT.offsetMin = new Vector2(28, 4); sRT.offsetMax = new Vector2(-20, -22);
                seat.color = CreamSoft;
                seatLabels[i] = seat;
            }

            hintText = AddText(panel, "Hint", "Share the code. 1/4 joined.", 28, TextAnchor.MiddleCenter);
            RectTransform hintRT = hintText.GetComponent<RectTransform>();
            hintRT.anchorMin = new Vector2(0.5f, 0); hintRT.anchorMax = new Vector2(0.5f, 0);
            hintRT.pivot = new Vector2(0.5f, 0);
            hintRT.sizeDelta = new Vector2(900, 40);
            hintRT.anchoredPosition = new Vector2(0, 320);
            hintText.color = CreamSoft;

            startBtn = AddPrimaryButton(panel, "StartBtn", "Start Match", new Vector2(0, 220), new Vector2(560, 120));
            leaveBtn = AddTertiaryButton(panel, "LeaveBtn", "Leave Room", new Vector2(0, 110), new Vector2(360, 90));

            RectTransform leaveRT = leaveBtn.GetComponent<RectTransform>();
            leaveRT.anchorMin = new Vector2(0.5f, 0); leaveRT.anchorMax = new Vector2(0.5f, 0);
            leaveRT.pivot = new Vector2(0.5f, 0);

            RectTransform startRT = startBtn.GetComponent<RectTransform>();
            startRT.anchorMin = new Vector2(0.5f, 0); startRT.anchorMax = new Vector2(0.5f, 0);
            startRT.pivot = new Vector2(0.5f, 0);

            return panel;
        }

        private static void BuildGameView(RectTransform panel, GameObject systemsObject,
            out GameObject gameMenuPanel, out Button gameMenuBtn, out Button gameMenuResume, out Button gameMenuLeave,
            out RectTransform handBottom, out RectTransform handLeft, out RectTransform handTop, out RectTransform handRight,
            out RectTransform trickArea, out CardVisualPool pool,
            out Text statusText, out Text scoreText, out Text roomCodeText, out Text turnText, out Text trumpBadgeText,
            out GameObject trumpOverlay, out RectTransform trumpChoices,
            out Button btnClubs, out Button btnDiamonds, out Button btnHearts, out Button btnSpades,
            out GameObject finishedOverlay, out Text finishedText, out Button playAgainBtn, out Button watchAdBtn, out Button leaveMatchBtn)
        {
            // Felt
            RectTransform felt = AddImage(panel, "Felt", FeltMid);
            Stretch(felt);

            // Center oval table accent
            RectTransform table = AddImage(panel, "TableAccent", FeltLight);
            table.anchorMin = new Vector2(0.5f, 0.5f); table.anchorMax = new Vector2(0.5f, 0.5f);
            table.pivot = new Vector2(0.5f, 0.5f);
            table.sizeDelta = new Vector2(820, 1100);
            table.anchoredPosition = Vector2.zero;
            Image tableImg = table.GetComponent<Image>();
            tableImg.raycastTarget = false;

            // Top bar
            RectTransform topBar = AddImage(panel, "TopBar", new Color(0, 0, 0, 0.45f));
            topBar.anchorMin = new Vector2(0, 1); topBar.anchorMax = new Vector2(1, 1);
            topBar.pivot = new Vector2(0.5f, 1);
            topBar.anchoredPosition = new Vector2(0, 0);
            topBar.sizeDelta = new Vector2(0, 130);

            // Top bar gold underline
            RectTransform topUnderline = AddImage(panel, "TopUnderline", Gold);
            topUnderline.anchorMin = new Vector2(0, 1); topUnderline.anchorMax = new Vector2(1, 1);
            topUnderline.pivot = new Vector2(0.5f, 1);
            topUnderline.anchoredPosition = new Vector2(0, -130);
            topUnderline.sizeDelta = new Vector2(0, 4);

            roomCodeText = AddText(topBar, "RoomCode", "", 32, TextAnchor.MiddleLeft);
            RectTransform rcRT = roomCodeText.GetComponent<RectTransform>();
            rcRT.anchorMin = new Vector2(0, 0); rcRT.anchorMax = new Vector2(0.32f, 1);
            rcRT.offsetMin = new Vector2(28, 0); rcRT.offsetMax = Vector2.zero;
            roomCodeText.color = CreamSoft;

            scoreText = AddText(topBar, "Score", "Team A 0  -  0 Team B", 30, TextAnchor.MiddleCenter);
            RectTransform scRT = scoreText.GetComponent<RectTransform>();
            scRT.anchorMin = new Vector2(0.20f, 0); scRT.anchorMax = new Vector2(0.80f, 1);
            scRT.offsetMin = Vector2.zero; scRT.offsetMax = Vector2.zero;
            scoreText.color = Cream;

            turnText = AddText(topBar, "Turn", "", 30, TextAnchor.MiddleRight);
            RectTransform tnRT = turnText.GetComponent<RectTransform>();
            tnRT.anchorMin = new Vector2(0.68f, 0); tnRT.anchorMax = new Vector2(1, 1);
            tnRT.offsetMin = Vector2.zero; tnRT.offsetMax = new Vector2(-28, 0);
            turnText.color = Gold;
            turnText.fontStyle = FontStyle.Bold;

            // Status banner
            statusText = AddText(panel, "Status", "", 32, TextAnchor.UpperCenter);
            RectTransform stRT = statusText.GetComponent<RectTransform>();
            stRT.anchorMin = new Vector2(0, 1); stRT.anchorMax = new Vector2(1, 1);
            stRT.pivot = new Vector2(0.5f, 1);
            stRT.anchoredPosition = new Vector2(0, -150);
            stRT.sizeDelta = new Vector2(-60, 60);
            statusText.color = Cream;

            // Trump badge (under top bar)
            trumpBadgeText = AddText(panel, "TrumpBadge", "", 56, TextAnchor.MiddleCenter);
            RectTransform tbRT = trumpBadgeText.GetComponent<RectTransform>();
            tbRT.anchorMin = new Vector2(0.5f, 1); tbRT.anchorMax = new Vector2(0.5f, 1);
            tbRT.pivot = new Vector2(0.5f, 1);
            tbRT.anchoredPosition = new Vector2(0, -210);
            tbRT.sizeDelta = new Vector2(400, 70);
            trumpBadgeText.fontStyle = FontStyle.Bold;
            AddTextShadow(trumpBadgeText);

            // Hands
            handTop = AddRect(panel, "HandTop");
            handTop.anchorMin = new Vector2(0.5f, 1); handTop.anchorMax = new Vector2(0.5f, 1);
            handTop.pivot = new Vector2(0.5f, 1);
            handTop.anchoredPosition = new Vector2(0, -300);
            handTop.sizeDelta = new Vector2(900, 200);

            handLeft = AddRect(panel, "HandLeft");
            handLeft.anchorMin = new Vector2(0, 0.5f); handLeft.anchorMax = new Vector2(0, 0.5f);
            handLeft.pivot = new Vector2(0, 0.5f);
            handLeft.anchoredPosition = new Vector2(60, 60);
            handLeft.sizeDelta = new Vector2(200, 800);

            handRight = AddRect(panel, "HandRight");
            handRight.anchorMin = new Vector2(1, 0.5f); handRight.anchorMax = new Vector2(1, 0.5f);
            handRight.pivot = new Vector2(1, 0.5f);
            handRight.anchoredPosition = new Vector2(-60, 60);
            handRight.sizeDelta = new Vector2(200, 800);

            handBottom = AddRect(panel, "HandBottom");
            handBottom.anchorMin = new Vector2(0.5f, 0); handBottom.anchorMax = new Vector2(0.5f, 0);
            handBottom.pivot = new Vector2(0.5f, 0);
            handBottom.anchoredPosition = new Vector2(0, 280);
            handBottom.sizeDelta = new Vector2(1040, 240);

            // Trick area
            trickArea = AddRect(panel, "TrickArea");
            trickArea.anchorMin = new Vector2(0.5f, 0.5f); trickArea.anchorMax = new Vector2(0.5f, 0.5f);
            trickArea.pivot = new Vector2(0.5f, 0.5f);
            trickArea.anchoredPosition = Vector2.zero;
            trickArea.sizeDelta = new Vector2(500, 500);

            // Card pool
            RectTransform poolHolder = AddRect(panel, "CardPool");
            poolHolder.anchorMin = Vector2.zero;
            poolHolder.anchorMax = Vector2.zero;
            poolHolder.sizeDelta = Vector2.zero;
            poolHolder.gameObject.SetActive(false);
            pool = poolHolder.gameObject.AddComponent<CardVisualPool>();
            poolHolder.gameObject.SetActive(true);

            // Game menu button (top-right of game view)
            gameMenuBtn = AddIconButton(panel, "GameMenuBtn", "≡", new Vector2(-32, -32), new Vector2(72, 72));
            RectTransform gmRT = gameMenuBtn.GetComponent<RectTransform>();
            gmRT.anchorMin = new Vector2(1, 1); gmRT.anchorMax = new Vector2(1, 1);
            gmRT.pivot = new Vector2(1, 1);

            // Trump overlay
            trumpOverlay = AddOverlay(panel, "TrumpOverlay");

            RectTransform trumpCard = AddImage((RectTransform)trumpOverlay.transform, "Card", FeltMid);
            trumpCard.anchorMin = new Vector2(0.5f, 0.5f); trumpCard.anchorMax = new Vector2(0.5f, 0.5f);
            trumpCard.pivot = new Vector2(0.5f, 0.5f);
            trumpCard.sizeDelta = new Vector2(960, 1100);
            trumpCard.anchoredPosition = Vector2.zero;

            RectTransform trumpBorder = AddImage(trumpCard, "GoldBorder", Gold);
            trumpBorder.anchorMin = Vector2.zero; trumpBorder.anchorMax = Vector2.one;
            trumpBorder.offsetMin = new Vector2(-6, -6); trumpBorder.offsetMax = new Vector2(6, 6);
            trumpBorder.SetSiblingIndex(0);

            Text trumpTitle = AddText(trumpCard, "TrumpTitle", "CHOOSE TRUMP SUIT", 52, TextAnchor.MiddleCenter);
            RectTransform trumpTitleRT = trumpTitle.GetComponent<RectTransform>();
            trumpTitleRT.anchorMin = new Vector2(0.5f, 1); trumpTitleRT.anchorMax = new Vector2(0.5f, 1);
            trumpTitleRT.pivot = new Vector2(0.5f, 1);
            trumpTitleRT.anchoredPosition = new Vector2(0, -60);
            trumpTitleRT.sizeDelta = new Vector2(900, 80);
            trumpTitle.color = Gold;
            trumpTitle.fontStyle = FontStyle.Bold;
            AddTextShadow(trumpTitle);

            Text trumpHint = AddText(trumpCard, "Hint", "Pick from your first 5 cards", 26, TextAnchor.MiddleCenter);
            RectTransform thRT = trumpHint.GetComponent<RectTransform>();
            thRT.anchorMin = new Vector2(0.5f, 1); thRT.anchorMax = new Vector2(0.5f, 1);
            thRT.pivot = new Vector2(0.5f, 1);
            thRT.anchoredPosition = new Vector2(0, -150);
            thRT.sizeDelta = new Vector2(900, 40);
            trumpHint.color = CreamSoft;

            trumpChoices = AddRect(trumpCard, "TrumpChoices");
            trumpChoices.anchorMin = new Vector2(0.5f, 0.5f); trumpChoices.anchorMax = new Vector2(0.5f, 0.5f);
            trumpChoices.pivot = new Vector2(0.5f, 0.5f);
            trumpChoices.anchoredPosition = new Vector2(0, 70);
            trumpChoices.sizeDelta = new Vector2(900, 280);

            float btnW = 200f;
            float btnH = 130f;
            float gap = 24f;
            float totalW = (btnW * 4) + (gap * 3);
            float startX = -totalW / 2f + btnW / 2f;
            btnClubs = AddSuitButton(trumpCard, "BtnClubs", "♣", "CLUBS", new Vector2(startX + 0 * (btnW + gap), -260), new Vector2(btnW, btnH), Ink);
            btnDiamonds = AddSuitButton(trumpCard, "BtnDiamonds", "♦", "DIAMONDS", new Vector2(startX + 1 * (btnW + gap), -260), new Vector2(btnW, btnH), Crimson);
            btnHearts = AddSuitButton(trumpCard, "BtnHearts", "♥", "HEARTS", new Vector2(startX + 2 * (btnW + gap), -260), new Vector2(btnW, btnH), Crimson);
            btnSpades = AddSuitButton(trumpCard, "BtnSpades", "♠", "SPADES", new Vector2(startX + 3 * (btnW + gap), -260), new Vector2(btnW, btnH), Ink);

            // Finished overlay
            finishedOverlay = AddOverlay(panel, "FinishedOverlay");

            RectTransform finCard = AddImage((RectTransform)finishedOverlay.transform, "Card", FeltMid);
            finCard.anchorMin = new Vector2(0.5f, 0.5f); finCard.anchorMax = new Vector2(0.5f, 0.5f);
            finCard.pivot = new Vector2(0.5f, 0.5f);
            finCard.sizeDelta = new Vector2(900, 900);
            finCard.anchoredPosition = Vector2.zero;

            RectTransform finBorder = AddImage(finCard, "GoldBorder", Gold);
            finBorder.anchorMin = Vector2.zero; finBorder.anchorMax = Vector2.one;
            finBorder.offsetMin = new Vector2(-6, -6); finBorder.offsetMax = new Vector2(6, 6);
            finBorder.SetSiblingIndex(0);

            finishedText = AddText(finCard, "FinishedTitle", "Match Over", 64, TextAnchor.MiddleCenter);
            RectTransform finRT = finishedText.GetComponent<RectTransform>();
            finRT.anchorMin = new Vector2(0.5f, 0.5f); finRT.anchorMax = new Vector2(0.5f, 0.5f);
            finRT.pivot = new Vector2(0.5f, 0.5f);
            finRT.anchoredPosition = new Vector2(0, 200);
            finRT.sizeDelta = new Vector2(800, 220);
            finishedText.color = Gold;
            finishedText.fontStyle = FontStyle.Bold;
            AddTextShadow(finishedText);

            playAgainBtn = AddPrimaryButton(finCard, "PlayAgain", "Play Again", new Vector2(0, -20), new Vector2(640, 130));
            watchAdBtn = AddSecondaryButton(finCard, "WatchAd", "★ Watch Ad for Reward", new Vector2(0, -180), new Vector2(640, 110));
            leaveMatchBtn = AddTertiaryButton(finCard, "LeaveMatch", "Leave", new Vector2(0, -320), new Vector2(360, 90));

            // Game in-match menu
            gameMenuPanel = AddOverlay(panel, "GameMenuPanel");
            RectTransform gmCard = AddImage((RectTransform)gameMenuPanel.transform, "Card", FeltMid);
            gmCard.anchorMin = new Vector2(0.5f, 0.5f); gmCard.anchorMax = new Vector2(0.5f, 0.5f);
            gmCard.pivot = new Vector2(0.5f, 0.5f);
            gmCard.sizeDelta = new Vector2(720, 600);
            gmCard.anchoredPosition = Vector2.zero;
            RectTransform gmBorder = AddImage(gmCard, "GoldBorder", Gold);
            gmBorder.anchorMin = Vector2.zero; gmBorder.anchorMax = Vector2.one;
            gmBorder.offsetMin = new Vector2(-6, -6); gmBorder.offsetMax = new Vector2(6, 6);
            gmBorder.SetSiblingIndex(0);

            Text gmTitle = AddText(gmCard, "Title", "MENU", 56, TextAnchor.MiddleCenter);
            RectTransform gmtRT = gmTitle.GetComponent<RectTransform>();
            gmtRT.anchorMin = new Vector2(0.5f, 1); gmtRT.anchorMax = new Vector2(0.5f, 1);
            gmtRT.pivot = new Vector2(0.5f, 1);
            gmtRT.anchoredPosition = new Vector2(0, -50);
            gmtRT.sizeDelta = new Vector2(700, 80);
            gmTitle.color = Gold;
            gmTitle.fontStyle = FontStyle.Bold;
            AddTextShadow(gmTitle);

            gameMenuResume = AddPrimaryButton(gmCard, "Resume", "Resume", new Vector2(0, 60), new Vector2(560, 120));
            gameMenuLeave = AddTertiaryButton(gmCard, "Leave", "Leave Match", new Vector2(0, -100), new Vector2(560, 100));
            gameMenuPanel.SetActive(false);
        }

        // ---------- Helpers ----------

        private static RectTransform AddRect(RectTransform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static RectTransform AddImage(RectTransform parent, string name, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private static Text AddText(RectTransform parent, string name, string content, int fontSize, TextAnchor anchor)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.text = content;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = fontSize;
            t.alignment = anchor;
            t.color = Color.white;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static void AddTextShadow(Text t)
        {
            UnityEngine.UI.Shadow shadow = t.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.6f);
            shadow.effectDistance = new Vector2(3, -3);
        }

        private static Button AddPrimaryButton(RectTransform parent, string name, string label, Vector2 anchored, Vector2 size)
        {
            return AddStyledButton(parent, name, label, anchored, size, Gold, GoldDeep, Ink, 36, FontStyle.Bold);
        }

        private static Button AddSecondaryButton(RectTransform parent, string name, string label, Vector2 anchored, Vector2 size)
        {
            return AddStyledButton(parent, name, label, anchored, size, Cream, CreamSoft, Ink, 32, FontStyle.Normal);
        }

        private static Button AddTertiaryButton(RectTransform parent, string name, string label, Vector2 anchored, Vector2 size)
        {
            return AddStyledButton(parent, name, label, anchored, size, new Color(1, 1, 1, 0.10f), new Color(1, 1, 1, 0.20f), Cream, 28, FontStyle.Normal);
        }

        private static Button AddIconButton(RectTransform parent, string name, string label, Vector2 anchored, Vector2 size)
        {
            return AddStyledButton(parent, name, label, anchored, size, new Color(0, 0, 0, 0.45f), new Color(0, 0, 0, 0.65f), Cream, 36, FontStyle.Bold);
        }

        private static Button AddStyledButton(RectTransform parent, string name, string label, Vector2 anchored, Vector2 size, Color baseColor, Color highlightColor, Color labelColor, int fontSize, FontStyle style)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchored;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.color = baseColor;

            // Inner shadow plate
            RectTransform inner = AddImage(rt, "Inner", new Color(0, 0, 0, 0.10f));
            inner.anchorMin = new Vector2(0, 0); inner.anchorMax = new Vector2(1, 0);
            inner.pivot = new Vector2(0.5f, 0);
            inner.sizeDelta = new Vector2(0, 6);
            inner.offsetMin = new Vector2(0, 0); inner.offsetMax = new Vector2(0, 6);

            Button btn = go.GetComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(highlightColor.r, highlightColor.g, highlightColor.b, 1f);
            cb.pressedColor = new Color(highlightColor.r * 0.9f, highlightColor.g * 0.9f, highlightColor.b * 0.9f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.1f;
            btn.colors = cb;
            btn.transition = Selectable.Transition.ColorTint;

            GameObject lbl = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform lblRT = (RectTransform)lbl.transform;
            lblRT.SetParent(rt, false);
            lblRT.anchorMin = Vector2.zero;
            lblRT.anchorMax = Vector2.one;
            lblRT.offsetMin = Vector2.zero;
            lblRT.offsetMax = Vector2.zero;
            Text lblText = lbl.GetComponent<Text>();
            lblText.text = label;
            lblText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            lblText.fontSize = fontSize;
            lblText.alignment = TextAnchor.MiddleCenter;
            lblText.color = labelColor;
            lblText.raycastTarget = false;
            lblText.fontStyle = style;

            return btn;
        }

        private static Button AddSuitButton(RectTransform parent, string name, string glyph, string label, Vector2 anchored, Vector2 size, Color glyphColor)
        {
            Button btn = AddStyledButton(parent, name, label, anchored, size, Cream, CreamSoft, Ink, 22, FontStyle.Bold);
            // Replace label layout: glyph on top (big), label small underneath
            Text existingLabel = btn.GetComponentInChildren<Text>();
            if (existingLabel != null)
            {
                Object.DestroyImmediate(existingLabel.gameObject);
            }

            RectTransform btnRT = (RectTransform)btn.transform;

            Text glyphText = AddText(btnRT, "Glyph", glyph, 70, TextAnchor.MiddleCenter);
            RectTransform glyphRT = glyphText.GetComponent<RectTransform>();
            glyphRT.anchorMin = new Vector2(0, 0.35f); glyphRT.anchorMax = new Vector2(1, 1);
            glyphRT.offsetMin = Vector2.zero; glyphRT.offsetMax = Vector2.zero;
            glyphText.color = glyphColor;
            glyphText.fontStyle = FontStyle.Bold;

            Text smallLabel = AddText(btnRT, "Label", label, 22, TextAnchor.MiddleCenter);
            RectTransform smRT = smallLabel.GetComponent<RectTransform>();
            smRT.anchorMin = new Vector2(0, 0); smRT.anchorMax = new Vector2(1, 0.3f);
            smRT.offsetMin = Vector2.zero; smRT.offsetMax = Vector2.zero;
            smallLabel.color = Ink;
            smallLabel.fontStyle = FontStyle.Bold;

            return btn;
        }

        private static InputField AddInputField(RectTransform parent, string name, string placeholder)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(InputField));
            RectTransform rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(700, 100);
            Image img = go.GetComponent<Image>();
            img.color = Cream;

            // Inner contrast plate
            RectTransform inner = AddImage(rt, "Inner", Ink);
            inner.anchorMin = Vector2.zero; inner.anchorMax = Vector2.one;
            inner.offsetMin = new Vector2(8, 8); inner.offsetMax = new Vector2(-8, -8);

            // Text component
            GameObject textGo = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform textRT = (RectTransform)textGo.transform;
            textRT.SetParent(inner, false);
            textRT.anchorMin = Vector2.zero; textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(20, 8); textRT.offsetMax = new Vector2(-20, -8);
            Text txt = textGo.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 38;
            txt.alignment = TextAnchor.MiddleLeft;
            txt.color = Cream;
            txt.supportRichText = false;
            txt.raycastTarget = false;

            // Placeholder
            GameObject phGo = new GameObject("Placeholder", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            RectTransform phRT = (RectTransform)phGo.transform;
            phRT.SetParent(inner, false);
            phRT.anchorMin = Vector2.zero; phRT.anchorMax = Vector2.one;
            phRT.offsetMin = new Vector2(20, 8); phRT.offsetMax = new Vector2(-20, -8);
            Text ph = phGo.GetComponent<Text>();
            ph.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ph.fontSize = 32;
            ph.alignment = TextAnchor.MiddleLeft;
            ph.color = new Color(0.85f, 0.85f, 0.78f, 0.45f);
            ph.text = placeholder;
            ph.supportRichText = false;
            ph.raycastTarget = false;
            ph.fontStyle = FontStyle.Italic;

            InputField ifield = go.GetComponent<InputField>();
            ifield.targetGraphic = img;
            ifield.textComponent = txt;
            ifield.placeholder = ph;
            ifield.lineType = InputField.LineType.SingleLine;

            return ifield;
        }

        private static GameObject AddOverlay(RectTransform parent, string name)
        {
            GameObject overlay = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            RectTransform rt = (RectTransform)overlay.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            Image img = overlay.GetComponent<Image>();
            img.color = new Color(0, 0, 0, 0.78f);
            img.raycastTarget = true;
            return overlay;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void EnsureScenesFolder()
        {
            if (!System.IO.Directory.Exists("Assets/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/Scenes");
            }
        }

        private static void AddSceneToBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            bool already = false;
            for (int i = 0; i < EditorBuildSettings.scenes.Length; i++)
            {
                if (EditorBuildSettings.scenes[i].path == ScenePath) already = true;
                scenes.Add(EditorBuildSettings.scenes[i]);
            }
            if (!already)
            {
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
