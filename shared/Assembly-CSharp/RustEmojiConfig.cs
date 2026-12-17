using UnityEngine;
using UnityEngine.Video;

[CreateAssetMenu(menuName = "Rust/Emoji Config")]
public class RustEmojiConfig : ScriptableObject
{
	public bool Hide;

	public RustEmojiLibrary.EmojiSource Source;

	public VideoClip SkinViewerVideo;
}
