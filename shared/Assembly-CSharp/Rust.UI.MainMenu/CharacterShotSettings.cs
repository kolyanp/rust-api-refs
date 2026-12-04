using System;
using UnityEngine;

namespace Rust.UI.MainMenu;

[CreateAssetMenu(menuName = "Rust/Character Shot Settings")]
public class CharacterShotSettings : ScriptableObject
{
	[Serializable]
	public class Framing
	{
		[Tooltip("Focus point relative to the bone, in model space.")]
		public Vector3 FocusOffset = Vector3.zero;

		public float Distance = 1.5f;

		[Tooltip("Degrees around the character. 0 = straight in front.")]
		public float Yaw;

		[Tooltip("Degrees above the focus point. Positive looks down at the character.")]
		public float Pitch = 10f;

		public Framing()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		}
	}

	[Serializable]
	public class PreviewFraming : Framing
	{
		[Tooltip("Field of view the preview camera eases to. 0 = the stage camera's own.")]
		public float FieldOfView;
	}

	[Serializable]
	public class Shot
	{
		public string Name = "head";

		[Tooltip("Bone both framings anchor to, e.g. head. Falls back to the model root.")]
		public string Bone = "head";

		[Tooltip("Framing for the rendered icons and thumbnails.")]
		public Framing Render = new Framing();

		[Tooltip("Framing the orbit camera eases to when this tab opens.")]
		public PreviewFraming Preview = new PreviewFraming();

		[Tooltip("Field of view for the icon render. The preview uses Preview's own.")]
		public float FieldOfView = 30f;

		public int Resolution = 512;

		[Range(1f, 4f)]
		public int SuperSample = 2;

		[Tooltip("On: eyes track the shot camera. Off: eyes look straight ahead.")]
		public bool EyesLookAtCamera = true;
	}

	[Tooltip("Tuning aid, while playing: shows a frozen square icon capture of the current character in Game and Scene views. Updates when the shot or appearance changes.")]
	public bool ViewRenderFraming;

	[Tooltip("Preview framing when no tab is focused, including as the page opens. Focus Offset is from the model root; Distance 0 fits the whole body.")]
	public PreviewFraming DefaultView = CreateDefaultView();

	public string OutputFolder = "Assets/bundled/Prefabs/ui/menu2/_pages/Character Creator/Icons";

	[Tooltip("SteamID used for every field the shot doesn't override, so icons are identical on every machine.")]
	public ulong Seed = 76561197960265728uL;

	public Shot[] Shots = new Shot[1]
	{
		new Shot()
	};

	[Tooltip("Which shot each batch uses, by shot name.")]
	public string SlotShot = "body";

	public string BodyTypeShot = "bodytype";

	public string FaceShot = "head";

	public string HairShot = "head";

	public string FacialHairShot = "head";

	public string EyebrowShot = "head";

	public string UnderwearShot = "underwear";

	public static PreviewFraming CreateDefaultView()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		return new PreviewFraming
		{
			FocusOffset = new Vector3(0f, 0.925f, 0f),
			Distance = 0f,
			Yaw = 0f,
			Pitch = -5f
		};
	}

	public Shot FindShot(string name)
	{
		Shot[] shots = Shots;
		foreach (Shot shot in shots)
		{
			if (string.Equals(shot.Name, name, StringComparison.OrdinalIgnoreCase))
			{
				return shot;
			}
		}
		if (Shots.Length == 0)
		{
			return null;
		}
		return Shots[0];
	}
}
