using System.IO;
using UnityEditor;
using UnityEngine;

namespace ReelWords.Editor
{
    /// <summary>
    /// Imports the TMP Essential Resources unitypackage (LiberationSans SDF font,
    /// TMP Settings, shaders, materials) into <c>Assets/TextMesh Pro/</c>.
    ///
    /// Run via menu: ReelWords → Import TMP Essentials.
    /// Idempotent — if <c>Assets/TextMesh Pro/</c> already exists the import is
    /// skipped and the method returns cleanly.
    ///
    /// Can also be invoked from Unity batch mode:
    /// <code>
    /// unity -batchmode -quit -projectPath "$PROJECT" \
    ///       -executeMethod ReelWords.Editor.ImportTMPEssentials.ImportEssentials
    /// </code>
    /// </summary>
    public static class ImportTMPEssentials
    {
        private const string TmpDestinationDir = "Assets/TextMesh Pro";
        private const string PackagePath =
            "Library/PackageCache/com.unity.ugui@3dd2fbd8c1f1/Package Resources/TMP Essential Resources.unitypackage";

        [MenuItem("ReelWords/Import TMP Essentials")]
        public static void ImportEssentials()
        {
            // Idempotency guard: skip if already imported.
            if (Directory.Exists(TmpDestinationDir))
            {
                Debug.Log("[ImportTMPEssentials] 'Assets/TextMesh Pro/' already exists — skipping import.");
                return;
            }

            string fullPackagePath = Path.GetFullPath(PackagePath);
            if (!File.Exists(fullPackagePath))
            {
                Debug.LogError(
                    $"[ImportTMPEssentials] TMP Essential Resources package not found at '{fullPackagePath}'. " +
                    "Ensure com.unity.ugui is in your project's package manifest.");
                return;
            }

            Debug.Log($"[ImportTMPEssentials] Importing TMP Essential Resources from '{fullPackagePath}' …");

            // interactive: false — no dialog in batch mode or during automated runs.
            AssetDatabase.ImportPackage(fullPackagePath, false);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (Directory.Exists(TmpDestinationDir))
            {
                Debug.Log("[ImportTMPEssentials] TMP Essential Resources imported successfully.");
            }
            else
            {
                Debug.LogWarning(
                    "[ImportTMPEssentials] Import call completed but 'Assets/TextMesh Pro/' was not created. " +
                    "This can happen in batch mode if the import is deferred — a subsequent editor refresh " +
                    "should populate the directory.");
            }
        }
    }
}
