using Avalonia;
using OpenUtau.Core.Util;

namespace OpenUtau.App {
    /// <summary>
    /// Simple mode hides the advanced menus and tools. Controls opt in with
    /// IsVisible="{DynamicResource AdvancedVisible}".
    /// </summary>
    static class SimpleModeSwitch {
        public static void Apply() {
            if (Application.Current != null) {
                Application.Current.Resources["AdvancedVisible"] = !Preferences.Default.SimpleMode;
            }
        }
    }
}
