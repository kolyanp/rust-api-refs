using System;
using UnityEngine;

public class BlockEdgeDefinition : PrefabAttribute
{
	public EdgeSocket[] Sockets;

	[NonSerialized]
	public Vector3 LocalCenter;

	protected override Type GetIndexedType()
	{
		return typeof(BlockEdgeDefinition);
	}

	public override void PreProcess(IPrefabProcessor preProcess, GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		base.PreProcess(preProcess, rootObj, name, serverside, clientside, bundling);
		LocalCenter = rootObj.transform.InverseTransformPoint(((Component)this).transform.position);
		if (Sockets == null)
		{
			return;
		}
		EdgeSocket[] sockets = Sockets;
		foreach (EdgeSocket edgeSocket in sockets)
		{
			if (!((Object)(object)edgeSocket.SocketObject == (Object)null))
			{
				edgeSocket.SocketBase = edgeSocket.SocketObject.GetComponent<Socket_Base>();
			}
		}
	}
}
