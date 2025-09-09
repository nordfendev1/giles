using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using TMPro; // Added for modern UI text

// The 'Undo' class here refers to GILES.Undo, not UnityEditor.Undo
using GILES;

namespace GILES.Interface
{
	public class pb_PrefabBrowserItemButton : Button
	{
		// ... (all the other code remains the same as the last version) ...
		const int PREVIEW_LAYER = 31;
		const int PreviewWidth = 256;
		const int PreviewHeight = 256;
		public string prefabId = "";
		private static readonly Quaternion CAMERA_VIEW_ANGLE = Quaternion.Euler(30f, -30f, 0f);
		public GameObject asset;

		public float cameraRotateSpeed = 50f;
		private Quaternion cameraRotation = CAMERA_VIEW_ANGLE;
		private RawImage previewComponent;
		private bool doSpin = false;
		private Texture2D previewImage;
		private GameObject instance;
		private Light[] sceneLights;
		private bool[] lightWasEnabled = null;

		private static Camera _previewCamera = null;
		private static Camera previewCamera
		{
			get
			{
				if(_previewCamera == null)
				{
					_previewCamera = new GameObject().AddComponent<Camera>();
					_previewCamera.gameObject.name = "Prefab Browser Asset Preview Camera";
					_previewCamera.cullingMask = 1 << PREVIEW_LAYER;
					_previewCamera.transform.localRotation = CAMERA_VIEW_ANGLE;
					_previewCamera.gameObject.SetActive(false);
				}

				return _previewCamera;
			}
		}

		private static RenderTexture _renderTexture;
		private static RenderTexture renderTexture
		{
			get
			{
				if(_renderTexture == null)
				{
					_renderTexture = new RenderTexture(PreviewWidth, PreviewHeight, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Default);
					_renderTexture.autoGenerateMips = false;
					_renderTexture.useMipMap = false;
				}

				return _renderTexture;
			}
		}

		private static Light _previewLightA = null;
		private static Light previewLightA
		{
			get
			{
				if(_previewLightA == null)
				{
					GameObject go = new GameObject();
					go.name = "Asset Preview Lighting";
					go.transform.localRotation = Quaternion.Euler(15f, 330f, 0f);
					_previewLightA = go.AddComponent<Light>();
					_previewLightA.type = LightType.Directional;
					_previewLightA.intensity = .5f;
				}

				return _previewLightA;
			}
		}

		private static Light _previewLightB = null;
		private static Light previewLightB
		{
			get
			{
				if(_previewLightB == null)
				{
					GameObject go = new GameObject();
					go.name = "Asset Preview Lighting";
					go.transform.localRotation = Quaternion.Euler(15f, 150f, 0f);
					_previewLightB = go.AddComponent<Light>();
					_previewLightB.type = LightType.Directional;
					_previewLightB.intensity = .5f;
				}

				return _previewLightB;
			}
		}
		
		protected override void Start()
		{
			base.Start();
			onClick.AddListener( Instantiate );
		}

		public void Initialize()
		{
			prefabId = asset.DemandComponent<pb_MetaDataComponent>().GetFileId();

			previewImage = new Texture2D(PreviewWidth, PreviewHeight);

			if(!SetupAndRenderPreview(previewImage))
			{
				pb_ObjectUtility.Destroy(previewImage);
				previewImage = null;
			}

			gameObject.AddComponent<Mask>();
			gameObject.AddComponent<VerticalLayoutGroup>();
			Image image = gameObject.DemandComponent<Image>();
			image.color = pb_GUIUtility.ITEM_BACKGROUND_COLOR;
			image.sprite = null;

			GameObject description = gameObject.AddChild();

			if(previewImage != null)
			{
				previewComponent = description.AddComponent<RawImage>();
				previewComponent.texture = previewImage;
			}
			else
			{
				TextMeshProUGUI text = description.AddComponent<TextMeshProUGUI>();
				text.alignment = TextAlignmentOptions.Center;
				text.text = asset.name;
			}
		}

		void Update()
		{
			if(doSpin)
			{
				previewCamera.transform.RotateAround(Vector3.zero, Vector3.up, cameraRotateSpeed * Time.deltaTime);
				RenderPreview();
			}
		}
		
		void Instantiate()
		{
			Camera cam = Camera.main;
			GameObject go;

			Vector3 org = pb_Selection.activeGameObject == null ? Vector3.zero : pb_Selection.activeGameObject.transform.position;
			Vector3 nrm = pb_Selection.activeGameObject == null ? Vector3.up : pb_Selection.activeGameObject.transform.localRotation * Vector3.up;

			Plane plane = new Plane(nrm, org);

			Ray ray = new Ray(cam.transform.position, cam.transform.forward);

			float hit = 0f;

			if( plane.Raycast(ray, out hit))
				go = (GameObject) pb_Scene.Instantiate(asset, pb_Snap.Snap(ray.GetPoint(hit), .25f), Quaternion.identity);
			else
				go = (GameObject) pb_Scene.Instantiate(asset, pb_Snap.Snap(ray.GetPoint(10f), .25f), Quaternion.identity);  

			// REVERTED: This line is restored to use GILES's own custom Undo system.
			Undo.RegisterStates(new List<IUndo>() { new UndoInstantiate(go), new UndoSelection() }, "Create new object");
			
			pb_Selection.SetSelection(go);
			
			bool curSelection = pb_Selection.activeGameObject != null;

			if(!curSelection)
				pb_SceneCamera.Focus(go);
		}

		// ... (the rest of the script is identical and correct) ...
		public override void OnPointerEnter(PointerEventData eventData)
		{
			if(previewComponent == null)
				return;

			if(!SetupPreviewRender())
				return;

			previewComponent.texture = renderTexture;

			doSpin = true;
		}

		public override void OnPointerExit(PointerEventData eventData)
		{
			if(previewComponent == null)
				return;

			doSpin = false;

			cameraRotation = previewCamera.transform.localRotation;

			RenderPreview();

			previewImage.ReadPixels(new Rect(0,0,renderTexture.width,renderTexture.height), 0, 0);
			previewImage.Apply();

			previewComponent.texture = previewImage;

			RenderTexture.active = null;

			renderTexture.DiscardContents();
			renderTexture.Release();

			pb_ObjectUtility.Destroy(instance);
		}

		bool SetupAndRenderPreview(Texture2D texture)
		{
			if(!SetupPreviewRender())
				return false;

			RenderPreview();

			texture.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
			texture.Apply();

			RenderTexture.active = null;

			renderTexture.DiscardContents();
			renderTexture.Release();

			pb_ObjectUtility.Destroy(instance);

			return true;
		}

		bool SetupPreviewRender()
		{
			if(asset.GetComponent<Renderer>() == null) return false;

			sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
			lightWasEnabled = new bool[sceneLights.Length];

			instance = (GameObject) GameObject.Instantiate(asset, Vector3.zero, Quaternion.identity);

			Renderer renderer = instance.GetComponent<Renderer>();

			instance.transform.position = -renderer.bounds.center;
			
			instance.layer = PREVIEW_LAYER;

			previewCamera.transform.localRotation = cameraRotation;

			pb_AssetPreview.PrepareCamera(previewCamera, instance, PreviewWidth, PreviewHeight);

			previewCamera.targetTexture = renderTexture;

			return true;
		}

		void RenderPreview()
		{
			for(int i = 0; i < sceneLights.Length; i++)
			{
				lightWasEnabled[i] = sceneLights[i].enabled;
				sceneLights[i].enabled = false;
			}

			RenderTexture.active = renderTexture;

			instance.SetActive(true);

			previewLightA.gameObject.SetActive(true);
			previewLightB.gameObject.SetActive(true);

			previewCamera.Render();

			instance.SetActive(false);

			previewLightA.gameObject.SetActive(false);
			previewLightB.gameObject.SetActive(false);

			for(int i = 0; i < sceneLights.Length; i++)
			{
				sceneLights[i].enabled = lightWasEnabled[i];
			}
		}
	}
}