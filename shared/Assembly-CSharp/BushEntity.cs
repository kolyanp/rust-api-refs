using CompanionServer.Cameras;
using ConVar;
using UnityEngine;

public class BushEntity : BaseEntity, IPrefabPreProcess
{
	public GameObjectRef prefab;

	public bool globalBillboard = true;

	public override void InitShared()
	{
		base.InitShared();
		if (isServer)
		{
			DecorComponent[] components = PrefabAttribute.server.FindAll<DecorComponent>(prefabID);
			((Component)this).transform.ApplyDecorComponentsScaleOnly(components);
		}
	}

	public override void ServerInit()
	{
		base.ServerInit();
		if (globalBillboard)
		{
			TreeManager.OnTreeSpawned(this);
		}
		else
		{
			CameraTrees.OnBushSpawned(this);
		}
	}

	internal override void DoServerDestroy()
	{
		base.DoServerDestroy();
		if (globalBillboard)
		{
			TreeManager.OnTreeDestroyed(this);
		}
		else
		{
			CameraTrees.OnBushDestroyed(this);
		}
	}

	public override void PreProcess(IPrefabProcessor preProcess, GameObject rootObj, string name, bool serverside, bool clientside, bool bundling)
	{
		base.PreProcess(preProcess, rootObj, name, serverside, clientside, bundling);
		if (serverside)
		{
			globalBroadcast = Tree.global_broadcast;
		}
	}
}
