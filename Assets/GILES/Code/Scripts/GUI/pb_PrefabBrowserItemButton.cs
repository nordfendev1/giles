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
		const int PreviewWidth = 256;
		const int PreviewHeight = 256;
		public string prefabId = "";
		private static readonly Quaternion CAMERA_VIEW_ANGLE = Quaternion.Euler(30f, -30f, 0f);
		public GameObject asset;


		private static Camera _previewCamera = null;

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

		
		protected override void Start()
		{
			base.Start();
			onClick.AddListener( Instantiate );
		}

		public void Initialize()
		{
			prefabId = asset.DemandComponent<pb_MetaDataComponent>().GetFileId();


			gameObject.AddComponent<Mask>();
			gameObject.AddComponent<VerticalLayoutGroup>();
			Image image = gameObject.DemandComponent<Image>();
			image.color = pb_GUIUtility.ITEM_BACKGROUND_COLOR;
			image.sprite = null;

			GameObject description = gameObject.AddChild();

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

			Undo.RegisterStates(new List<IUndo>() { new UndoInstantiate(go), new UndoSelection() }, "Create new object");
			
			pb_Selection.SetSelection(go);
			
			bool curSelection = pb_Selection.activeGameObject != null;

			if(!curSelection)
				pb_SceneCamera.Focus(go);
		}

		// ... (the rest of the script is identical and correct) ...
		public override void OnPointerEnter(PointerEventData eventData)
		{
		}

		public override void OnPointerExit(PointerEventData eventData)
		{
		}
	}
}