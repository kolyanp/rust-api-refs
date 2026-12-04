using UnityEngine;

public interface IChildIOEntityProvider
{
	GameObjectRef ChildIOEntityPrefab { get; }

	Transform ChildIOEntityAnchor { get; }
}
