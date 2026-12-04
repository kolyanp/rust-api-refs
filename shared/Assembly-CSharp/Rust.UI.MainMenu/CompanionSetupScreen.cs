using Facepunch.Flexbox;
using UnityEngine;

namespace Rust.UI.MainMenu;

public class CompanionSetupScreen : UI_Window
{
	public enum ScreenState
	{
		Loading,
		Error,
		NoServer,
		NotSupported,
		NotInstalled,
		Disabled,
		Enabled,
		ShowHelp
	}

	public const string PairedKey = "companionPaired";

	public static readonly Phrase PairSent = new Phrase("rustplus.pairsent", "Sent a pairing notification to your device.");

	public static readonly Phrase PushDisabled = new Phrase("rustplus.pushdisabled", "Push notifications aren't enabled on any of your devices.");

	public GameObject pleaseSignInMessage;

	public GameObject loadingMessage;

	public GameObject errorMessage;

	public GameObject notSupportedMessage;

	public GameObject disabledMessage;

	public GameObject enabledMessage;

	public GameObject pairInfoMessage;

	public RustText pairInfoText;

	public GameObject pairFailedMessage;

	public RustText pairFailedText;

	public GameObject refreshButton;

	public GameObject enableButton;

	public GameObject disableButton;

	public GameObject pairButton;

	public RustText serverName;

	public FlexTransition removeFooterTransition;

	static CompanionSetupScreen()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Expected Obj, but got Unknown
	}
}
