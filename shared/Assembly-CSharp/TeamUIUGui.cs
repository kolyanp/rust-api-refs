using Rust.UI;
using UnityEngine;

public class TeamUIUGui : MonoBehaviour
{
	public static Phrase invitePhrase = new Phrase("team.invited", "{0} has invited you to join a team");

	public Canvas canvas;

	public RectTransform MemberPanel;

	public GameObject memberEntryPrefab;

	public GameObjectRef InviteFriendDialog;

	public TeamMemberElement[] elements;

	public GameObject NoTeamPanel;

	public GameObject TeamPanel;

	public GameObject LeaveTeamButton;

	public GameObject InviteAcceptPanel;

	public GameObject InviteButton;

	public RustText inviteText;

	public GameObject teamMemberDetailsPanel;

	public RustText selectedTeamMemberNameText;

	static TeamUIUGui()
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Expected Obj, but got Unknown
	}
}
