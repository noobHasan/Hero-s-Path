using UnityEditor; using UnityEditor.SceneManagement;
public static class DemoRunner { public static void Run() { EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity"); EditorApplication.EnterPlaymode(); } }
