using IdleIdle.App;
using UnityEditor;

namespace IdleIdle.EditorTools
{
    /// <summary>
    /// Menu do editor que liga e desliga "começar do zero ao dar Play" (<see cref="TestLaunchOptions"/>).
    /// A opção fica no EditorPrefs: vale para esta máquina, não vai para o Git.
    /// </summary>
    public static class TestLaunchMenu
    {
        private const string MenuPath = "IdleIdle/Teste/Começar do zero ao dar Play";

        /// <summary>Inverte a opção.</summary>
        [MenuItem(MenuPath, priority = 100)]
        public static void ToggleFreshStart()
        {
            EditorPrefs.SetBool(TestLaunchOptions.FreshStartEditorPrefKey, !IsFreshStart());
        }

        /// <summary>Mostra o "✓" no menu quando a opção está ligada.</summary>
        [MenuItem(MenuPath, true)]
        public static bool ToggleFreshStartValidate()
        {
            Menu.SetChecked(MenuPath, IsFreshStart());
            return true;
        }

        private static bool IsFreshStart()
        {
            return EditorPrefs.GetBool(TestLaunchOptions.FreshStartEditorPrefKey, TestLaunchOptions.FreshStartEditorDefault);
        }
    }
}
