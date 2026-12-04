using System;
using Rust.UI;
using UnityEngine;
using UnityEngine.UI;

public class ContactsEntry : MonoBehaviour
{
	public RustText nameText;

	public RustText reputationText;

	public RawImage smallMugshot;

	[NonSerialized]
	public RelationshipManager.PlayerRelationshipInfo info;
}
