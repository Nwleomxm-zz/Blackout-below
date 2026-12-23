using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public static class BatTestBuilder
{
    private const string ScenePath = "Assets/_Project/Scenes/BatTest.unity";

    [MenuItem("Blackout Below/Bats/Build Bat Test Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        GameObject marco = new GameObject("Marco");
        marco.transform.position = new Vector3(-8f, 0f, 0f);
        Rigidbody2D body = marco.AddComponent<Rigidbody2D>();
        body.gravityScale = 0f;
        body.freezeRotation = true;
        marco.AddComponent<BoxCollider2D>().size = new Vector2(0.6f, 0.6f);
        PlayerMovement movement = marco.AddComponent<PlayerMovement>();
        InputActionReference move = AssetDatabase
            .LoadAllAssetsAtPath("Assets/_Project/PlayerControls.inputactions")
            .OfType<InputActionReference>()
            .FirstOrDefault(r => r.name == "Player/move");
        SerializedObject serialized = new SerializedObject(movement);
        serialized.FindProperty("moveAction").objectReferenceValue = move;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        marco.AddComponent<NoiseEmitter>();
        marco.AddComponent<NoiseDebugView>();
        marco.AddComponent<PlayerHealth>();
        marco.AddComponent<BatTestSetup>().SetLook(Color.green, new Vector2Int(20, 20));

        Camera camera = Camera.main;
        camera.orthographic = true;
        camera.orthographicSize = 7f;
        camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.gameObject.AddComponent<CameraFollow>().SetTarget(marco.transform);

        Wall("Top", 0f, 6f, 22f, 1f);
        Wall("Bottom", 0f, -6f, 22f, 1f);
        Wall("Left", -11f, 0f, 1f, 13f);
        Wall("Right", 11f, 0f, 1f, 13f);
        Wall("Middle", -2f, 1.5f, 1f, 5f);

        Bat(BatAI.Kind.Swarm, 3f, 2f);
        Bat(BatAI.Kind.Swarm, 4f, 2.8f);
        Bat(BatAI.Kind.Swarm, 4f, 1.4f);
        Bat(BatAI.Kind.Carrier, 6f, -3f);

        EditorSceneManager.SaveScene(scene, ScenePath);
        if (move == null) Debug.LogError("Hindi nakita ang Player/move. I-drag sa PlayerMovement ni Marco.");
    }

    private static void Wall(string name, float x, float y, float width, float height)
    {
        GameObject wall = new GameObject("Wall_" + name);
        wall.transform.position = new Vector3(x, y, 0f);
        int layer = LayerMask.NameToLayer("Obstacle");
        if (layer >= 0) wall.layer = layer;
        else Debug.LogWarning("Walang 'Obstacle' layer: tatagos ang bats sa pader.");
        wall.AddComponent<BoxCollider2D>().size = new Vector2(width, height);
        wall.AddComponent<BatTestSetup>().SetLook(Color.gray,
            new Vector2Int(Mathf.RoundToInt(width * 32), Mathf.RoundToInt(height * 32)));
    }

    private static void Bat(BatAI.Kind kind, float x, float y)
    {
        GameObject bat = new GameObject("Bat_" + kind);
        bat.transform.position = new Vector3(x, y, 0f);
        bat.AddComponent<BatAI>().Configure(kind);
    }
}
