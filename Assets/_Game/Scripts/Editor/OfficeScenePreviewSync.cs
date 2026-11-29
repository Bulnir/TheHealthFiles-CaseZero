#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HealthFiles.Editor
{
    /// <summary>
    /// Keeps Unity Scene View (Edit Mode) automatically in sync with the final runtime 3D office layout:
    /// - Flipped PC Tower (front facing player) + Matte ATX Rear I/O Panel & bundled cables
    /// - Redesigned OfficeBookcase (un-stretched spine typography, zero clipping, succulent & framed landscape)
    /// - Cabinet Drawer B-01 & B-03 unique 3D interiors
    /// Play Mode cleanly takes over without ever duplicating objects or double-flipping the PC Tower.
    /// </summary>
    [InitializeOnLoad]
    public static class OfficeScenePreviewSync
    {
        private const string SyncVersionMarker = "OfficePreviewSynced_v6";

        static OfficeScenePreviewSync()
        {
            EditorApplication.delayCall += TryAutoSyncCurrentScene;
            EditorSceneManager.sceneOpened += OnSceneOpened;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            EditorApplication.delayCall += TryAutoSyncCurrentScene;
        }

        private static void TryAutoSyncCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;

            GameObject pcTower = GameObject.Find("PCTower");
            GameObject bookcase = GameObject.Find("OfficeBookcase");
            if (pcTower == null && bookcase == null) return;

            // Only auto-sync once per version tag so we never repeatedly dirty the scene
            if (pcTower != null && pcTower.transform.Find(SyncVersionMarker) != null) return;

            SyncFinalOfficeToScene(markDirty: true);
        }

        [MenuItem("HealthFiles/Sync Final Office Visuals to Scene")]
        public static void SyncFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[HealthFiles] Exit Play Mode before syncing Scene View visuals.");
                return;
            }
            SyncFinalOfficeToScene(markDirty: true);
        }

        private static void SyncFinalOfficeToScene(bool markDirty)
        {
            GameObject pcTower = GameObject.Find("PCTower");
            if (pcTower != null)
            {
                Case01HardwarePanel.BuildEditorPreviewOnTower(pcTower);

                // Refresh version marker
                for (int i = pcTower.transform.childCount - 1; i >= 0; i--)
                {
                    Transform ch = pcTower.transform.GetChild(i);
                    if (ch.name.StartsWith("OfficePreviewSynced_"))
                    {
                        Object.DestroyImmediate(ch.gameObject);
                    }
                }
                GameObject marker = new GameObject(SyncVersionMarker);
                marker.transform.SetParent(pcTower.transform, false);
            }

            OfficeWorldEnricher.BuildEditorPreviewInScene();

            if (markDirty)
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(active);
                }
            }
            SceneView.RepaintAll();
            Debug.Log("[HealthFiles] Scene View synced with final 3D PC Rear I/O, Bookcase, and Cabinet Drawer visuals.");
        }
    }
}
#endif
