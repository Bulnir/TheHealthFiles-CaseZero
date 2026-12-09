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
        private const string SyncVersionMarker = "OfficePreviewSynced_v10";

        static OfficeScenePreviewSync()
        {
            EditorApplication.delayCall += TryAutoSyncCurrentScene;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnSceneOpened(Scene scene, OpenSceneMode mode)
        {
            EditorApplication.delayCall += TryAutoSyncCurrentScene;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                // Clean up Edit-Mode Ferretti preview so runtime DirectorFerretti3D spawns cleanly with full animation
                DirectorFerretti3D.CleanupEditorPreviewInScene();
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                EditorApplication.delayCall += TryAutoSyncCurrentScene;
            }
        }

        private static void TryAutoSyncCurrentScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;

            GameObject pcTower = GameObject.Find("PCTower");
            GameObject bookcase = GameObject.Find("OfficeBookcase");
            if (pcTower == null && bookcase == null) return;

            bool needsVersionSync = pcTower != null && pcTower.transform.Find(SyncVersionMarker) == null;
            bool missingDecorPreview = GameObject.Find("CozyDecemberTree_504") == null || GameObject.Find("DirectorElenaFerretti_3D") == null;
            if (!needsVersionSync && !missingDecorPreview) return;

            SyncFinalOfficeToScene(markDirty: needsVersionSync);
        }

        // Auto-syncs on load/scene open via [InitializeOnLoad]; manual MenuItem removed to keep HealthFiles menu clean.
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
            DirectorFerretti3D.BuildEditorPreviewInScene();

            if (markDirty)
            {
                Scene active = SceneManager.GetActiveScene();
                if (active.IsValid())
                {
                    EditorSceneManager.MarkSceneDirty(active);
                }
            }
            SceneView.RepaintAll();
            Debug.Log("[HealthFiles] Scene View auto-synced with latest 3D office (Pine Tree, Room 505 Ferretti, World Map, Door Plaques, PC & Bookcase).");
        }
    }
}
#endif
