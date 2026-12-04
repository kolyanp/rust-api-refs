using System;
using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public abstract class BasePaintingDialog : UIDialog
{
	public Action<int, Texture2D> onUpdateTexture;

	public Action onClose;

	public Transform panTransform;

	public Transform rotateTransform;

	public Canvas canvas;

	public RectTransform rightPanelRect;

	public GameObject currentFrameSection;

	public GameObject[] frameOptions;

	public Light previewLight;

	[Tooltip("Cubemap source for neutral lighting. Only its texture and intensity are read - the probe is never rendered")]
	public ReflectionProbe neutralLightingProbe;

	public Vector3 homeRotation;

	public RectTransform toolsContainer;

	public RectTransform brushesContainer;

	public RustSlider brushSizeSlider;

	public RustSlider brushSpacingSlider;

	public RustSlider brushOpacitySlider;

	[Tooltip("Optional, for tools that stamp at a fixed angle")]
	public RustSlider brushRotationSlider;

	public GameObject objectContainer;

	public Camera cameraPreview;

	public Camera camera3D;

	public RustButton hideObjectButton;

	public Transform rotationVisualizerTransform;

	public ObjectRotation objectRotator;

	public Toggle autoSaveToggle;

	[Header("Censor Save Warning")]
	public GameObject censorSaveWarningPopup;
}
