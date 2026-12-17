using TMPro;
using UnityEngine;
using UnityEngine.Video;

public class SkinViewerEmojiPreview : MonoBehaviour, IClientComponent
{
	[SerializeField]
	private EmojiController emoji;

	[Tooltip("Shows the code players type in chat")]
	[SerializeField]
	private TMP_Text title;

	[Tooltip("Plays an emoji's preview video at its own size")]
	[SerializeField]
	private VideoPlayer previewPlayer;
}
