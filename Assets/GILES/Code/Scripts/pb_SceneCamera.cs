/**
 * This script controls camera movement.
 * 
 * Partially derived from FlyThrough.js available on the Unify Wiki
 * 	- http://wiki.unity3d.com/index.php/FlyThrough
 */

// #define CONTROLLER
// #define USE_DELTA_TIME

using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace GILES
{
	/**
	 * Requires InputSettings to have:
	 * - "Horizontal", "Vertical", "CameraUp", with Gravity and Sensitivity set to 3.
	 */
	[RequireComponent(typeof(Camera))]
	public class pb_SceneCamera : MonoBehaviour
	{
		private static pb_SceneCamera instance;

		private pb_SceneEditor editor { get { return pb_InputManager.GetCurrentEditor(); } }

		public delegate void OnCameraMoveEvent(pb_SceneCamera cam);
		public event OnCameraMoveEvent OnCameraMove;

		public delegate void OnCameraFinishMoveEvent(pb_SceneCamera cam);
		public event OnCameraFinishMoveEvent OnCameraFinishMove;

		public static void AddOnCameraMoveDelegate(OnCameraMoveEvent del)
		{
			if(instance == null)
			{
				Debug.LogWarning("No pb_SceneCamera found, but someone is trying to subscribe to events!");
				return;
			}

			if(instance.OnCameraMove == null)
				instance.OnCameraMove = del;
			else
				instance.OnCameraMove += del;
		}

		public ViewTool cameraState { get; private set; }

		public Texture2D PanCursor;
		public Texture2D OrbitCursor;
		public Texture2D DollyCursor;
		public Texture2D LookCursor;
		private Texture2D currentCursor;

		const int CURSOR_ICON_SIZE = 64;

		const float MIN_CAM_DISTANCE = 1f;
		const float MAX_CAM_DISTANCE = 100f;

	#if USE_DELTA_TIME
		public float moveSpeed = 15f;		///< How fast the camera position moves.
		public float lookSpeed = 1f;		///< How fast the camera rotation adjusts.
		public float orbitSpeed = 1f;		///< How fast the camera rotation adjusts.
		public float scrollModifier = 100f; ///< How fast the mouse scroll wheel affects distance from pivot.
		public float zoomSpeed = .05f;
	#else
		public float moveSpeed = 15f;		///< How fast the camera position moves.
		public float lookSpeed = 1f;		///< How fast the camera rotation adjusts.
		public float orbitSpeed = 1f;		///< How fast the camera rotation adjusts.
		public float scrollModifier = 1f; ///< How fast the mouse scroll wheel affects distance from pivot.
		public float zoomSpeed = .01f;
	#endif

		private bool eatMouse = false;

		public Camera cam;

		private Vector3 pivot = Vector3.zero;
		public Vector3 GetPivot() { return pivot; }
		private float distanceToCamera = 10f;

		private Vector2 prev_mousePosition = Vector2.zero;	///< Store the mouse position from the last frame.  Used in calculating deltas for mouse movement.
		
		private Rect mouseCursorRect = new Rect(0,0,CURSOR_ICON_SIZE,CURSOR_ICON_SIZE);
		private Rect screenCenterRect = new Rect(0,0,CURSOR_ICON_SIZE,CURSOR_ICON_SIZE);

		private bool currentActionValid = true;

		Vector3 CamTarget()
		{
			return transform.position + transform.forward * distanceToCamera;
		}

		void Awake()
		{
			instance = this;
		}

		void Start()
		{
			pb_InputManager.AddMouseInUseDelegate( IsUsingMouse );
			pb_InputManager.AddKeyInUseDelegate( IsUsingKey );
			
			cam = GetComponent<Camera>();

			distanceToCamera = Vector3.Distance(pivot, Camera.main.transform.position);
		}

		public GameObject plane;

		void OnGUI()
		{
			float screenHeight = Screen.height;

			mouseCursorRect.x = Input.mousePosition.x - 16;
			mouseCursorRect.y = (screenHeight - Input.mousePosition.y) - 16;

			screenCenterRect.x = Screen.width/2-32;
			screenCenterRect.y = screenHeight/2-32;

			Cursor.visible = cameraState == ViewTool.None;	/// THIS FLICKERS IN EDITOR, BUT NOT BUILD

			if(cameraState != ViewTool.None)
			{	
				switch(cameraState)
				{
					case ViewTool.Orbit:
						GUI.Label(mouseCursorRect, OrbitCursor);
						break;
					case ViewTool.Pan:
						GUI.Label(mouseCursorRect, PanCursor);
						break;
					case ViewTool.Dolly:
						GUI.Label(mouseCursorRect, DollyCursor);
						break;
					case ViewTool.Look:
						GUI.Label(mouseCursorRect, LookCursor);
						break;
				}
			}
		}

		/**
		 * If the scene camera controls are currently using the mouse for navigation, returns false.
		 */
		public bool IsUsingMouse(Vector2 mousePosition)
		{
			return cameraState != ViewTool.None || eatMouse || Input.GetKey(KeyCode.LeftAlt);
		}

		public bool IsUsingKey()
		{
			return Input.GetKey(KeyCode.LeftAlt);
		}

		bool CheckMouseOverGUI()
		{
			return EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject();
		}

		void LateUpdate()
		{

			if (Mouse.current.leftButton.wasReleasedThisFrame ||
				Mouse.current.rightButton.wasReleasedThisFrame ||
				Mouse.current.middleButton.wasReleasedThisFrame)
			{
				if (cameraState != ViewTool.None && OnCameraFinishMove != null)
					OnCameraFinishMove(this);

				currentActionValid = true;
				eatMouse = false;
			}

			else if (Mouse.current.leftButton.wasPressedThisFrame ||
					 Mouse.current.rightButton.wasPressedThisFrame ||
					 Mouse.current.middleButton.wasPressedThisFrame)
			{
				currentActionValid = CheckMouseOverGUI();
			}

			else
			{
				if (transform.hasChanged && OnCameraMove != null)
				{
					OnCameraMove(this);
					transform.hasChanged = false;
				}
			}

			cameraState = ViewTool.None;

			/**
			 * Camera is flying itself to a target
			 */
			if(zooming)
			{
				transform.position = Vector3.Lerp(previousPosition, targetPosition, (zoomProgress += Time.deltaTime)/zoomSpeed);
				if( Vector3.Distance(transform.position, targetPosition) < .1f) zooming = false;
			}

			float scroll = Mouse.current.scroll.ReadValue().y;

			if ((scroll != 0f ||
				 (Mouse.current.rightButton.isPressed && Keyboard.current.leftAltKey.isPressed))
				&& CheckMouseOverGUI())
			{
				float delta = scroll;

				if (Mathf.Approximately(delta, 0f))
				{
					cameraState = ViewTool.Dolly;
					delta = pb_HandleUtility.CalcSignedMouseDelta(Mouse.current.position.ReadValue(), prev_mousePosition);
				}

				distanceToCamera -= delta * (distanceToCamera / MAX_CAM_DISTANCE) * scrollModifier;
				distanceToCamera = Mathf.Clamp(distanceToCamera, MIN_CAM_DISTANCE, MAX_CAM_DISTANCE);
				transform.position = transform.localRotation * (Vector3.forward * -distanceToCamera) + pivot;
			}


			bool viewTool = editor == null || editor.EnableCameraControls();

			/**
			 * If the current tool isn't View, or no mouse button is pressed, record the mouse position then early exit.
			 */

			if (!currentActionValid || (viewTool
#if !CONTROLLER
				&& !Mouse.current.leftButton.isPressed
				&& !Mouse.current.rightButton.isPressed
				&& !Mouse.current.middleButton.isPressed
				&& !Keyboard.current.leftAltKey.isPressed
#endif
				))
			{
				Rect screen = new Rect(0, 0, Screen.width, Screen.height);

				Vector2 mousePos = Mouse.current.position.ReadValue();
				if (screen.Contains(mousePos))
					prev_mousePosition = mousePos;

				return;
			}


			// ==========================
			// Look (Flying Hammer Style)
			// ==========================
			if (Mouse.current.rightButton.isPressed && !Keyboard.current.leftAltKey.isPressed)
			{
				cameraState = ViewTool.Look;
				eatMouse = true;

				Vector2 mouseDelta = Mouse.current.delta.ReadValue();
				float rotX = mouseDelta.y * lookSpeed * Time.deltaTime; // pitch
				float rotY = mouseDelta.x * lookSpeed * Time.deltaTime; // yaw

				// Use quaternions to avoid gimbal lock
				Quaternion yaw = Quaternion.AngleAxis(rotY, Vector3.up);
				Quaternion pitch = Quaternion.AngleAxis(-rotX, transform.right);

				transform.rotation = yaw * transform.rotation;  // apply yaw first
				transform.rotation = transform.rotation * pitch; // then pitch

				// Movement
				float speed = moveSpeed * Time.deltaTime;
				Vector2 move = new Vector2(
					(Keyboard.current.dKey.isPressed ? 1 : 0) - (Keyboard.current.aKey.isPressed ? 1 : 0),
					(Keyboard.current.wKey.isPressed ? 1 : 0) - (Keyboard.current.sKey.isPressed ? 1 : 0)
				);

				transform.position += transform.forward * speed * move.y;
				transform.position += transform.right * speed * move.x;

				float verticalMove = 0f;
				if (Keyboard.current.qKey.isPressed) verticalMove -= 1f;
				if (Keyboard.current.eKey.isPressed) verticalMove += 1f;
				transform.position += transform.up * speed * verticalMove;

				pivot = transform.position + transform.forward * distanceToCamera;
			}


			// ========
			// Orbit
			// ========
			if (Keyboard.current.leftAltKey.isPressed && Mouse.current.leftButton.isPressed)
			{
				cameraState = ViewTool.Orbit;
				eatMouse = true;

				Vector2 mouseDelta = Mouse.current.delta.ReadValue();
				float rotX = -mouseDelta.y * orbitSpeed * Time.deltaTime; // pitch
				float rotY = mouseDelta.x * orbitSpeed * Time.deltaTime;   // yaw

				// Rotate camera around pivot
				Quaternion yaw = Quaternion.AngleAxis(rotY, Vector3.up);
				Quaternion pitch = Quaternion.AngleAxis(rotX, transform.right);

				transform.rotation = yaw * transform.rotation;
				transform.rotation = transform.rotation * pitch;

				transform.position = pivot - transform.forward * distanceToCamera;
			}


			// ======
			// Pan
			// ======
			else if (Mouse.current.middleButton.isPressed || (Mouse.current.leftButton.isPressed && viewTool))
			{
				cameraState = ViewTool.Pan;

				Vector2 mousePos = Mouse.current.position.ReadValue();
				Vector2 delta = mousePos - prev_mousePosition;

				delta.x = ScreenToWorldDistance(delta.x, distanceToCamera);
				delta.y = ScreenToWorldDistance(delta.y, distanceToCamera);

				transform.position -= transform.right * delta.x;
				transform.position -= transform.up * delta.y;

				pivot = transform.position + transform.forward * distanceToCamera;
			}


			// Update previous mouse position
			prev_mousePosition = Mouse.current.position.ReadValue();

		}

		Vector3 CalculateCameraPosition(Vector3 target)
		{
			return transform.localRotation * (Vector3.forward * -distanceToCamera) + target;
		}

		bool zooming = false;
		float zoomProgress = 0f;
		Vector3 previousPosition = Vector3.zero, targetPosition = Vector3.zero;

		/**
		 * Lerp the camera to the current selection
		 */
		public static void Focus(Vector3 target)
		{
			instance.ZoomInternal(target, 10f);
		}

		public static void Focus(Vector3 target, float distance)
		{
			instance.ZoomInternal(target, distance);
		}

		public static void Focus(GameObject target)
		{
			instance.ZoomInternal(target);
		}

		private void ZoomInternal( Vector3 target, float distance )
		{
			pivot = target;
			distanceToCamera = distance;
			previousPosition = transform.position;
			targetPosition = CalculateCameraPosition( pivot );
			zoomProgress = 0f;
			zooming = true;
		}

		/**
		 * Lerp the camera to the current selection
		 */
		private void ZoomInternal( GameObject target )
		{
			Vector3 center = target.transform.position;
			Renderer renderer = target.GetComponent<Renderer>();
			Bounds bounds = renderer != null ? renderer.bounds : new Bounds(center, Vector3.one * 10f);

			distanceToCamera = pb_ObjectUtility.CalcMinDistanceToBounds(cam, bounds);
			distanceToCamera += distanceToCamera;
			center = bounds.center;

			ZoomInternal( center, distanceToCamera );
		}

		private float ScreenToWorldDistance(float screenDistance, float distanceFromCamera)
		{
			Vector3 start = cam.ScreenToWorldPoint(Vector3.forward * distanceFromCamera);
			Vector3 end = cam.ScreenToWorldPoint( new Vector3(screenDistance, 0f, distanceFromCamera));
			return CopySign(Vector3.Distance(start, end), screenDistance);
		}

		/**
		 * Return the magnitude of X with the sign of Y.
		 */
		private float CopySign(float x, float y)
		{
			if(x < 0f && y < 0f || x > 0f && y > 0f || x == 0f || y == 0f)
				return x;
			else
				return -x;
		}
	}
}
