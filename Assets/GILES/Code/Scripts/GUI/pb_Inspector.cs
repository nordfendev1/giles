using System;
using UnityEngine;
using System.Reflection;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Linq;
using System.Collections.Generic;
using GILES.Serialization;

namespace GILES.Interface
{
	/**
	 * A generic gameobject inspector, with support for editing basic types.
	 */
	public class pb_Inspector : MonoBehaviour
	{
		/// A reference to the inspector GUI scroll panel.  All new UI elements will be 
		/// instantiated as children of this GameObject.
		public GameObject inspectorScrollPanel;

		/// The currently inspected gameobject.
		private GameObject currentSelection;

		/// By default don't show the Unity components.
		public bool showUnityComponents = false;

		/// A cache of the currently active component editors in the inspector.
		private List<pb_ComponentEditor> componentEditors = new List<pb_ComponentEditor>();

		/// A collection of types to ignore in the inspector (in addition to the pre-defined ones in pb_Config).
		private static HashSet<System.Type> userIgnoredTypes = new HashSet<System.Type>();

		/**
		 *	Add a type to be ignored by the pb_Inspector.
		 */
		public static void AddIgnoredType(System.Type type)
		{
			userIgnoredTypes.Add(type);
		}

		/**
		 *	Remove a previously ignored type from the collection of types to skip when building an inspector.
		 */
		public static void RemoveIgnoredType(System.Type type)
		{
			userIgnoredTypes.Remove(type);
		}

		void Start()
		{
			pb_Selection.AddOnSelectionChangeListener(OnSelectionChange);
			Undo.AddUndoPerformedListener( UndoRedoPerformed );
			Undo.AddRedoPerformedListener( UndoRedoPerformed );
		}

		void UndoRedoPerformed()
		{
			foreach(pb_ComponentEditor editor in componentEditors)
			{
				editor.UpdateGUI();
			}
		}

		void OnSelectionChange(IEnumerable<GameObject> selection)
		{
			// build inspector queue
			if(currentSelection != pb_Selection.activeGameObject)
			{
				RebuildInspector( pb_Selection.activeGameObject );
				currentSelection = pb_Selection.activeGameObject;
			}
		}

		public void RebuildInspector(GameObject go)
		{
			ClearInspector();

			if (go == null)
				return;

			foreach (Component component in go.GetComponents<Component>())
			{
				if (component == null ||
					userIgnoredTypes.Contains(component.GetType()) ||
					pb_Reflection.HasIgnoredAttribute(component.GetType()) ||
					System.Attribute.GetCustomAttribute(component.GetType(), typeof(pb_InspectorIgnoreAttribute)) != null ||
					(!showUnityComponents && pb_Config.IgnoredComponentsInInspector.Contains(component.GetType())))
					continue;

				string panelLabelTitleString = component.GetType().ToString();

				//check if the component has the custom inspector name attribute
				var attrs = component.GetType().GetCustomAttributes(typeof(pb_InspectorNameAttribute), true);
				if (attrs.Length > 0)
				{
					pb_InspectorNameAttribute attr = (pb_InspectorNameAttribute)attrs[0];
					if (!string.IsNullOrEmpty(attr.name))
						panelLabelTitleString = attr.name;
				}

				// create panel
				GameObject panel = pb_GUIUtility.CreateLabeledVerticalPanel(panelLabelTitleString);
				panel.transform.SetParent(inspectorScrollPanel.transform, false); // keep world scale
				panel.transform.localScale = Vector3.one; // ensure local scale 1

				pb_ComponentEditor inspector = null;

				if (typeof(pb_ICustomEditor).IsAssignableFrom(component.GetType()))
					inspector = ((pb_ICustomEditor)component).InstantiateInspector(component);
				else
					inspector = pb_ComponentEditorResolver.GetEditor(component);

				// set parent and local scale for inspector
				inspector.transform.SetParent(panel.transform, false); // keep world scale
				inspector.transform.localScale = Vector3.one;           // ensure local scale 1

				componentEditors.Add(inspector);
			}
		}



		void ClearInspector()
		{
			foreach(Transform go in inspectorScrollPanel.transform)
				pb_ObjectUtility.Destroy(go.gameObject);

			componentEditors.Clear();
		}

		/**
		 * Callback for visibility toggle.
		 */
		public void ToggleInspector(bool show)
		{
			// GetComponent<RectTransform>().bottom = show ? 0f : 200f;
		}
	}
}
