using System.Linq;
using Pit.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Pit.EditorTools
{
    /// <summary>
    /// Generator obszaru testowego (greybox) pod schodzenie w dół szybu.
    /// Nie modyfikuje plików .unity ani .meta na dysku — operuje wyłącznie na otwartej scenie w edytorze.
    /// </summary>
    public static class TestAreaBuilder
    {
        private const string MenuPath = "Tools/Pit/Build Test Area";
        private const string StaminaUiMenuPath = "Tools/Pit/Build Stamina Bar UI";
        private const string RootName = "TestArea_Greybox";
        private const string PlayerName = "Player";
        private const string StaminaBgName = "StaminaBar_BG";
        private const string StaminaFillName = "StaminaBar_Fill";
        private const string StaminaVignetteName = "StaminaVignette_Overlay";
        private const string ClimbableTag = "Climbable";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";

        [MenuItem(MenuPath)]
        public static void BuildTestArea()
        {
            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.transform.parent != null && mainCamera.transform.parent.name == PlayerName)
            {
                Undo.SetTransformParent(mainCamera.transform, null, "Detach Main Camera before rebuild");
            }

            // Wyczyść poprzedni obszar testowy i gracza, jeśli istnieją
            GameObject existingRoot = GameObject.Find(RootName);
            if (existingRoot != null)
            {
                Undo.DestroyObjectImmediate(existingRoot);
            }

            GameObject existingPlayer = GameObject.Find(PlayerName);
            if (existingPlayer != null)
            {
                Undo.DestroyObjectImmediate(existingPlayer);
            }

            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Test Area Root");

            // 1. Szeroka podłoga na dole szybu (30x1x30, górna powierzchnia na Y = 0)
            CreateBox("Floor_Bottom", root.transform, new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 30f));

            // 2. Wysoka wieża / platforma startowa (górna powierzchnia na Y = 20)
            CreateBox("StartPlatform", root.transform, new Vector3(0f, 19.5f, -4f), new Vector3(6f, 1f, 6f));
            CreateBox("StartTower_Pillar", root.transform, new Vector3(0f, 9.5f, -6f), new Vector3(6f, 19f, 2f));

            // 3. Pionowy szyb z 3 wysokimi ścianami do wspinaczki / opuszczania się
            bool hasClimbableTag = InternalEditorUtility.tags.Contains(ClimbableTag);
            GameObject wallFront = CreateBox("ClimbWall_Front", root.transform, new Vector3(0f, 11f, 5.5f), new Vector3(9f, 22f, 0.8f));
            GameObject wallLeft = CreateBox("ClimbWall_Left", root.transform, new Vector3(-4.9f, 11f, 1.5f), new Vector3(0.8f, 22f, 8f));
            GameObject wallRight = CreateBox("ClimbWall_Right", root.transform, new Vector3(4.9f, 11f, 1.5f), new Vector3(0.8f, 22f, 8f));

            if (hasClimbableTag)
            {
                wallFront.tag = ClimbableTag;
                wallLeft.tag = ClimbableTag;
                wallRight.tag = ClimbableTag;
            }
            else
            {
                Debug.LogWarning(
                    $"Tag '{ClimbableTag}' nie istnieje jeszcze w projekcie — ściany szybu utworzono z tagiem 'Untagged'. " +
                    "Dodaj tag 'Climbable' w Unity i przypisz go do obiektów ClimbWall_Front, ClimbWall_Left i ClimbWall_Right.");
            }

            // 4. Naprzemienne półki skalne w szybie (5 półek na różnych wysokościach i odległościach)
            CreateBox("Ledge_01", root.transform, new Vector3(0f, 16.5f, 0.8f), new Vector3(4f, 0.6f, 2.5f));
            CreateBox("Ledge_02", root.transform, new Vector3(-2.5f, 13.0f, 2.8f), new Vector3(3.2f, 0.6f, 2.5f));
            CreateBox("Ledge_03", root.transform, new Vector3(2.4f, 9.2f, 2.2f), new Vector3(3.2f, 0.6f, 2.8f));
            CreateBox("Ledge_04", root.transform, new Vector3(-1.8f, 5.5f, 1.2f), new Vector3(3.5f, 0.6f, 2.5f));
            CreateBox("Ledge_05", root.transform, new Vector3(1.5f, 2.5f, 3.0f), new Vector3(3.5f, 0.6f, 2.5f));

            // 5. Gracz na szczycie platformy startowej (Y = 21.5)
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = PlayerName;
            player.transform.position = new Vector3(0f, 21.5f, -3f);
            player.transform.rotation = Quaternion.identity;
            Undo.RegisterCreatedObjectUndo(player, "Create Player");

            CapsuleCollider defaultCollider = player.GetComponent<CapsuleCollider>();
            if (defaultCollider != null)
            {
                Object.DestroyImmediate(defaultCollider);
            }

            CharacterController controller = player.AddComponent<CharacterController>();
            controller.height = 2f;
            controller.radius = 0.5f;
            controller.center = Vector3.zero;

            SimplePlayerController moveScript = player.AddComponent<SimplePlayerController>();

            // 6. Podpięcie Main Camera jako dziecka gracza (0, 0.6, 0)
            if (mainCamera != null)
            {
                Undo.SetTransformParent(mainCamera.transform, player.transform, "Parent Main Camera to Player");
                mainCamera.transform.localPosition = new Vector3(0f, 0.6f, 0f);
                mainCamera.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Debug.LogWarning("Nie znaleziono obiektu Main Camera w aktualnej scenie — pominięto podpięcie kamery.");
            }

            TryAssignDefaultReferences(moveScript, mainCamera != null ? mainCamera.transform : null);

            // 7. Placeholderowe dłonie i ClimbFeedback na obiekcie Player
            if (mainCamera != null)
            {
                AttachClimbFeedback(player, moveScript, mainCamera.transform);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = player;

            Debug.Log("Obszar testowy szybu (greybox) został wygenerowany.");
        }

        [MenuItem(StaminaUiMenuPath)]
        public static void BuildStaminaBarUI()
        {
            // 1. Canvas (utwórz tylko jeśli nie istnieje w scenie)
            Canvas canvas = Object.FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGo = new GameObject("Canvas");
                Undo.RegisterCreatedObjectUndo(canvasGo, "Create Canvas");

                canvas = canvasGo.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvasGo.AddComponent<CanvasScaler>();
                canvasGo.AddComponent<GraphicRaycaster>();
            }

            // Usuń poprzedni pasek staminy i overlay pod tym Canvasem, jeśli istnieją
            Transform existingBg = canvas.transform.Find(StaminaBgName);
            if (existingBg != null)
            {
                Undo.DestroyObjectImmediate(existingBg.gameObject);
            }

            Transform existingVignette = canvas.transform.Find(StaminaVignetteName);
            if (existingVignette != null)
            {
                Undo.DestroyObjectImmediate(existingVignette.gameObject);
            }

            // 1b. Pełnoekranowy overlay przyciemnienia przy niskiej staminie (pod spodem paska)
            GameObject vignetteGo = new GameObject(StaminaVignetteName, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(vignetteGo, "Create StaminaVignette_Overlay");
            vignetteGo.transform.SetParent(canvas.transform, false);
            vignetteGo.transform.SetAsFirstSibling();

            RectTransform vignetteRect = vignetteGo.GetComponent<RectTransform>();
            vignetteRect.anchorMin = Vector2.zero;
            vignetteRect.anchorMax = Vector2.one;
            vignetteRect.offsetMin = Vector2.zero;
            vignetteRect.offsetMax = Vector2.zero;

            Image vignetteImage = vignetteGo.GetComponent<Image>();
            vignetteImage.color = new Color(0f, 0f, 0f, 0f);
            vignetteImage.raycastTarget = false;

            // 2. StaminaBar_BG (ciemnoszary, 260x18, wyśrodkowany u dołu ekranu) + CanvasGroup
            GameObject bgGo = new GameObject(StaminaBgName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            Undo.RegisterCreatedObjectUndo(bgGo, "Create StaminaBar_BG");
            bgGo.transform.SetParent(canvas.transform, false);

            RectTransform bgRect = bgGo.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0.5f, 0f);
            bgRect.anchorMax = new Vector2(0.5f, 0f);
            bgRect.pivot = new Vector2(0.5f, 0f);
            bgRect.sizeDelta = new Vector2(260f, 18f);
            bgRect.anchoredPosition = new Vector2(0f, 36f);

            Image bgImage = bgGo.GetComponent<Image>();
            bgImage.color = new Color(0.12f, 0.12f, 0.12f, 0.85f);

            CanvasGroup canvasGroup = bgGo.GetComponent<CanvasGroup>();

            // 3. StaminaBar_Fill (rozciągnięty na całe BG, Filled Horizontal Left)
            GameObject fillGo = new GameObject(StaminaFillName, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(fillGo, "Create StaminaBar_Fill");
            fillGo.transform.SetParent(bgGo.transform, false);

            RectTransform fillRect = fillGo.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Image fillImage = fillGo.GetComponent<Image>();
            Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            if (uiSprite != null)
            {
                fillImage.sprite = uiSprite;
            }
            else
            {
                Debug.LogWarning("Nie udało się wczytać wbudowanego sprite'a 'UI/Skin/UISprite.psd'.");
            }

            fillImage.color = new Color(0.25f, 0.85f, 0.35f, 1f);
            fillImage.type = Image.Type.Filled;
            fillImage.fillMethod = Image.FillMethod.Horizontal;
            fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImage.fillAmount = 1f;

            // 4. Podpięcie skryptu StaminaBarUI i automatycznych referencji
            StaminaBarUI staminaBarUI = bgGo.AddComponent<StaminaBarUI>();
            SimplePlayerController playerController = Object.FindFirstObjectByType<SimplePlayerController>();

            SerializedObject serializedUI = new SerializedObject(staminaBarUI);
            serializedUI.FindProperty("playerController").objectReferenceValue = playerController;
            serializedUI.FindProperty("fillImage").objectReferenceValue = fillImage;
            serializedUI.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
            serializedUI.FindProperty("vignetteOverlay").objectReferenceValue = vignetteImage;
            serializedUI.ApplyModifiedPropertiesWithoutUndo();

            if (playerController == null)
            {
                Debug.LogWarning(
                    "Nie znaleziono SimplePlayerController w scenie — uruchom najpierw Build Test Area lub przypisz gracza ręcznie w StaminaBarUI.");
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = bgGo;

            Debug.Log("Pasek staminy (UI) został wygenerowany.");
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 position, Vector3 scale)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent);
            box.transform.localPosition = position;
            box.transform.localScale = scale;
            Undo.RegisterCreatedObjectUndo(box, $"Create {name}");
            return box;
        }

        private static void TryAssignDefaultReferences(SimplePlayerController controller, Transform cameraPivot)
        {
            SerializedObject serializedController = new SerializedObject(controller);

            if (cameraPivot != null)
            {
                SerializedProperty pivotProp = serializedController.FindProperty("cameraPivot");
                if (pivotProp != null)
                {
                    pivotProp.objectReferenceValue = cameraPivot;
                }
            }

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            if (assets != null && assets.Length > 0)
            {
                AssignAction(serializedController, assets, "moveAction", "Player/Move");
                AssignAction(serializedController, assets, "jumpAction", "Player/Jump");
                AssignAction(serializedController, assets, "sprintAction", "Player/Sprint");
                AssignAction(serializedController, assets, "climbInteractAction", "Player/Interact");
                AssignAction(serializedController, assets, "climbGrabAction", "Player/Attack");
                AssignAction(serializedController, assets, "lookAction", "Player/Look");
            }

            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignAction(SerializedObject serializedController, Object[] assets, string propertyName, string actionPath)
        {
            SerializedProperty prop = serializedController.FindProperty(propertyName);
            InputActionReference actionRef = assets
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.name == actionPath);

            if (prop != null && actionRef != null)
            {
                prop.objectReferenceValue = actionRef;
            }
        }

        private static void AttachClimbFeedback(GameObject player, SimplePlayerController controller, Transform cameraPivot)
        {
            Transform leftHand = CreateHandPlaceholder("LeftHand_Placeholder", cameraPivot, new Vector3(-0.35f, -0.58f, 0.32f));
            Transform rightHand = CreateHandPlaceholder("RightHand_Placeholder", cameraPivot, new Vector3(0.35f, -0.58f, 0.32f));

            ClimbFeedback feedback = player.AddComponent<ClimbFeedback>();
            SerializedObject serializedFeedback = new SerializedObject(feedback);
            serializedFeedback.FindProperty("playerController").objectReferenceValue = controller;
            serializedFeedback.FindProperty("cameraPivot").objectReferenceValue = cameraPivot;
            serializedFeedback.FindProperty("leftHand").objectReferenceValue = leftHand;
            serializedFeedback.FindProperty("rightHand").objectReferenceValue = rightHand;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform CreateHandPlaceholder(string name, Transform parent, Vector3 localPosition)
        {
            GameObject hand = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hand.name = name;
            hand.transform.SetParent(parent, false);
            hand.transform.localPosition = localPosition;
            hand.transform.localScale = new Vector3(0.11f, 0.11f, 0.16f);

            Collider col = hand.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }

            Renderer renderer = hand.GetComponent<Renderer>();
            if (renderer != null && renderer.sharedMaterial != null)
            {
                Material grayMat = new Material(renderer.sharedMaterial);
                grayMat.color = new Color(0.55f, 0.55f, 0.55f, 1f);
                renderer.sharedMaterial = grayMat;
            }

            Undo.RegisterCreatedObjectUndo(hand, $"Create {name}");
            return hand.transform;
        }
    }
}
