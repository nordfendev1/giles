using UnityEngine;

namespace GILES
{
	/// <summary>
	/// A modernized, more performant singleton implementation for MonoBehaviours.
	/// </summary>
	public class pb_MonoBehaviourSingleton<T> : MonoBehaviour where T : MonoBehaviour
	{
		// The single, static instance of this class, correctly typed.
		private static T _instance;

		/// <summary>
		/// Gets the singleton instance. It's safer to ensure this object exists in your scene.
		/// </summary>
		public static T instance
		{
			get
			{
				if (_instance == null)
				{
					// Find the instance in the scene only if it hasn't been set yet.
					// This avoids the performance hit of searching every time.
					_instance = FindAnyObjectByType<T>();

					if (_instance == null)
					{
						// Auto-creating is kept for functionality but logs a warning
						// because it's better to place singletons in the scene manually.
						Debug.LogWarning($"[Singleton] No instance of {typeof(T).Name} found, creating one automatically. Consider adding it to the scene manually.");
						GameObject go = new GameObject(typeof(T).Name + " (Auto-created Singleton)");
						_instance = go.AddComponent<T>();
					}
				}
				return _instance;
			}
		}

		/// <summary>
		/// Gets the singleton instance if it exists, otherwise returns null.
		/// </summary>
		public static T nullableInstance => _instance;

		/// <summary>
		/// Override to maintain an instance of this object across scene loads.
		/// </summary>
		public virtual bool dontDestroyOnLoad => false;

		/// <summary>
		/// Called when an instance is initialized.
		/// </summary>
		protected virtual void Initialize() { }

		/// <summary>
		/// The Awake method handles the core singleton logic to ensure only one instance exists.
		/// </summary>
		protected virtual void Awake()
		{
			if (_instance == null)
			{
				// This is the first and only instance.
				_instance = this as T;

				if (dontDestroyOnLoad)
				{
					DontDestroyOnLoad(gameObject);
				}

				// Call the custom initialization hook.
				Initialize();
			}
			else if (_instance != this)
			{
				// If an instance already exists and it's not this one, destroy this duplicate.
				Debug.LogWarning($"[Singleton] Another instance of {typeof(T).Name} exists. Destroying this duplicate.");
				// Note: Using the original project's Destroy utility if available.
				// If pb_ObjectUtility is not available, replace with Destroy(gameObject).
				pb_ObjectUtility.Destroy(gameObject);
			}
		}
	}
}