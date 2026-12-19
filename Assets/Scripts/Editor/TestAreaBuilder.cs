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
    /// Generator obszaru testowego (greybox) pod schodzenie w dół szybu.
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

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = player;

            Debug.Log("Obszar testowy szybu (greybox) został wygenerowany.");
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
    }
}
