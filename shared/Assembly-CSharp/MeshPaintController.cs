using System;
using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class MeshPaintController : MonoBehaviour, IClientComponent
{
	public enum Tool
	{
		Brush,
		Eraser,
		ColorPicker
	}

	public enum RotateMode
	{
		None,
		Movement,
		Random
	}

	public enum DialogType
	{
		Standard,
		Neon,
		Pumpkin,
		Tattoo
	}

	public Camera pickerCamera;

	public Tool currentTool;

	public Texture2D brushTexture;

	public Vector2 brushScale = new Vector2(8f, 8f);

	public Color brushColor = Color.white;

	public Action onBrushColorChanged;

	public float brushSpacing = 2f;

	public float brushSpacingFactor = 0.25f;

	public RawImage brushImage;

	public float brushPreviewScaleMultiplier = 1f;

	public Texture2D stampTexture;

	[Tooltip("Stamp in the stamp texture's own colours instead of tinting it with the brush colour")]
	public bool stampInTextureColors;

	public RotateMode brushRotation;

	[Tooltip("Degrees the brush is turned by while brushRotation is None")]
	public float fixedRotation;

	public bool applyDefaults;

	public Texture2D defaltBrushTexture;

	public float defaultBrushSize = 16f;

	public Color defaultBrushColor = Color.black;

	public float defaultBrushAlpha = 0.5f;

	public float maxBrushScale = 32f;

	public RustButton UndoButton;

	public RustButton RedoButton;

	public GameObject BackgroundBlocker;

	public FlexibleColorPicker ColourPicker;

	public DialogType dialogType;

	[NonSerialized]
	public bool usingLineTool;

	[NonSerialized]
	public bool isDrawingLine;

	[NonSerialized]
	public Vector3 startLinePosition;

	[NonSerialized]
	public Vector3 endLinePosition;

	[NonSerialized]
	public Nullable lineDirection;

	public MeshPaintController()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
	}
}
