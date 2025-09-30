namespace GILES.Interface
{
    using UnityEngine;
    using UnityEngine.UI;
	using System;

    /**
     * Resize grid element width and height to best fit the available space.
     * Each row will have a fixed number of elements.
     */
	public class pb_GridLayoutGroup : GridLayoutGroup, pb_IOnResizeHandler
	{
		private int elementsPerRow = 5; 
		public float elementHeight = 100f;              // base height if not keeping aspect
		public bool maintainAspectRatio = true;         // keep height proportional to width
		public float aspectRatio = 1f;                  // width / height ratio if aspect is kept
		private float maxHeight;

		protected override void Start()
		{
			base.Start();
			maxHeight = rectTransform.rect.height; // set this before the rect gets resized
			OnResize();
		}


		public void OnResize()
		{
			if (elementsPerRow <= 0)
				return;


			float totalWidth = rectTransform.rect.width;

			float totalSpacing = spacing.x * (elementsPerRow - 1) + padding.left + padding.right;

			float cellWidth = (totalWidth - totalSpacing) / elementsPerRow;

			float cellHeight = maintainAspectRatio
				? cellWidth / aspectRatio
				: elementHeight;

			cellHeight = Mathf.Min(cellHeight, maxHeight);

			cellSize = new Vector2(cellWidth, cellHeight);
		}
	}
}
