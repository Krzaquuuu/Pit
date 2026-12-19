using System.Linq;
using Pit.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Pit.EditorTools
{
    /// <summary>
    /// Generator prostego obszaru testowego (greybox) w aktualnie otwartej scenie.
    /// Nie modyfikuje plików .unity ani .meta na dysku — operuje wyłącznie na otwartej scenie w edytorze.
    /// </summary>
    public static class TestAreaBuilder
    {
        private const string MenuPath = "Tools/Pit/Build Test Area";
        private const string RootName = "TestArea_Greybox";
        private const string PlayerName = "Player";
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

            // Wyczyść poprzedni obszar testowy, jeśli istnieje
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

            // Kontener na geometrię greybox
            GameObject root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Create Test Area Root");

            // 1. Podłoga 20x1x20 (górna powierzchnia na Y = 0)
            CreateBox("Floor", root.transform, new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));

            // 2. Proste platformy / schodki na różnych wysokościach do testowania skoków
            CreateBox("Step_01", root.transform, new Vector3(-4f, 0.3f, 2f), new Vector3(2.5f, 0.6f, 2.5f));
            CreateBox("Step_02", root.transform, new Vector3(-4f, 0.6f, 5f), new Vector3(2.5f, 1.2f, 2.5f));
            CreateBox("Platform_01", root.transform, new Vector3(4f, 0.6f, 2f), new Vector3(3f, 1.2f, 3f));
            CreateBox("Platform_02", root.transform, new Vector3(4f, 1.15f, 5.5f), new Vector3(3f, 0.5f, 3f));
            CreateBox("Platform_03", root.transform, new Vector3(0f, 1.9f, 5.5f), new Vector3(3.5f, 0.5f, 2.5f));

            // 3. Wysoka pionowa ściana (do testowania wspinaczki)
            GameObject climbWall = CreateBox("ClimbWall", root.transform, new Vector3(0f, 4f, 8.5f), new Vector3(5f, 8f, 0.6f));
            if (InternalEditorUtility.tags.Contains(ClimbableTag))
            {
                climbWall.tag = ClimbableTag;
            }
            else
            {
                Debug.LogWarning(
                    $"Tag '{ClimbableTag}' nie istnieje jeszcze w projekcie — ściana '{climbWall.name}' została utworzona z tagiem 'Untagged'. " +
                    "Dodaj tag 'Climbable' w Unity i przypisz go do ściany.");
            }

            // 4. Obiekt gracza (Capsule na Y = 1.5) z CharacterController i SimplePlayerController
            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = PlayerName;
            player.transform.position = new Vector3(0f, 1.5f, 0f);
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
            TryAssignDefaultInputActions(moveScript);

            // 5. Podpięcie Main Camera jako dziecka gracza (0, 0.6, 0)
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

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = player;

            Debug.Log("Obszar testowy (greybox) został wygenerowany.");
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

        private static void TryAssignDefaultInputActions(SimplePlayerController controller)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            if (assets == null || assets.Length == 0)
            {
                return;
            }

            InputActionReference moveRef = FindActionReference(assets, "Player/Move");
            InputActionReference jumpRef = FindActionReference(assets, "Player/Jump");

            SerializedObject serializedController = new SerializedObject(controller);
            SerializedProperty moveProp = serializedController.FindProperty("moveAction");
            SerializedProperty jumpProp = serializedController.FindProperty("jumpAction");

            if (moveProp != null && moveRef != null)
            {
                moveProp.objectReferenceValue = moveRef;
            }

            if (jumpProp != null && jumpRef != null)
            {
                jumpProp.objectReferenceValue = jumpRef;
            }

            serializedController.ApplyModifiedPropertiesWithoutUndo();
        }

        private static InputActionReference FindActionReference(Object[] assets, string actionPath)
        {
            return assets
                .OfType<InputActionReference>()
                .FirstOrDefault(r => r.action != null && r.name == actionPath);
        }
    }
}
