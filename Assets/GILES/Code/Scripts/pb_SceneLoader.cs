using UnityEngine;
using System.Collections;
using GILES;
using UnityEngine.SceneManagement;

namespace GILES.Example
{
    /**
     * Simple example of a scene loading script.
     */
    public class pb_SceneLoader : pb_MonoBehaviourSingleton<pb_SceneLoader>
    {
        /// Make this object persistent between scene loads.
        public override bool dontDestroyOnLoad { get { return true; } }

        /// The scene that will be opened and loaded into.
        public string sceneToLoadLevelInto = "Empty Scene";

        [HideInInspector] [SerializeField] private string json = null;

        /**
         * Call this to load level.
         */
        public static void LoadScene(string path)
        {
            string san = pb_FileUtility.SanitizePath(path, ".json");

            if(!pb_FileUtility.IsValidPath(san, ".json"))
            {
                Debug.LogWarning(san + " not found, or file is not a JSON scene.");
                return;
            }
            else
            {
                instance.json = pb_FileUtility.ReadFile(san);
            }

            SceneManager.LoadScene(instance.sceneToLoadLevelInto);
        }

        // Subscribe to the sceneLoaded event when the object is enabled.
        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        //  Unsubscribe from the event when the object is disabled.
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
        //  This is the new handler method that runs when a scene is loaded.
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == sceneToLoadLevelInto && !string.IsNullOrEmpty(json))
            {
                pb_Scene.LoadLevel(json);
            }
        }
    }
}