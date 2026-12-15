using UnityEditor;
using UnityEditor.SceneManagement;

namespace Razef.Editor
{
    /// <summary>Play in the Editor starts from the main menu, as a build does, whatever scene is open. The open scene comes
    /// back after Play. Toggle with Razef/Play From Main Menu (saved per machine); scripted checks that need the Game scene
    /// directly turn it off through <see cref="Enabled"/>.</summary>
    [InitializeOnLoad]
    public static class PlayFromMainMenu
    {
        const string Pref = "Razef.PlayFromMainMenu";
        const string MenuPath = "Razef/Play From Main Menu";

        static PlayFromMainMenu()
        {
            // Right away when the asset database is ready, and again next tick in case it wasn't during this reload.
            if (!EditorApplication.isUpdating) Apply();
            EditorApplication.delayCall += Apply;
        }

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(Pref, true);
            set
            {
                EditorPrefs.SetBool(Pref, value);
                Apply();
            }
        }

        [MenuItem(MenuPath)]
        static void Toggle() => Enabled = !Enabled;

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return true;
        }

        public static void Apply() =>
            EditorSceneManager.playModeStartScene = Enabled ? AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneBuilder.MainMenuPath) : null;
    }
}
