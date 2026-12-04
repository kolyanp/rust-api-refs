using Rust.UI;
using Rust.UI.MainMenu;
using UnityEngine;

public class UI_NetInfo : UI_Window
{
	[Space]
	[SerializeField]
	private RustText pingText;

	[SerializeField]
	private UI_HistoryGraph pingGraph;

	[SerializeField]
	private RustText receivedText;

	[SerializeField]
	private UI_HistoryGraph receivedGraph;

	[SerializeField]
	private RustText sentText;

	[SerializeField]
	private UI_HistoryGraph sentGraph;

	[SerializeField]
	private GameObject clientGroup;

	[SerializeField]
	private RustText clientText;
}
