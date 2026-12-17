using System;
using Facepunch;
using ProtoBuf;
using UnityEngine;

public class Composter : BaseOven
{
	[Header("Composter")]
	public ItemDefinition FertilizerDef;

	[Tooltip("If enabled, entire item stacks will be composted each tick, instead of a single item of a stack.")]
	public bool CompostEntireStack;

	private float fertilizerProgress;

	protected override bool AutomaticallyStartCooking => true;

	public float FertilizerProgress => fertilizerProgress;

	public override bool CanRunWithNoFuel
	{
		protected get
		{
			return true;
		}
	}

	public override bool ShowFuelInLootPanel => false;

	public override string TitleItemShortname => "composter";

	public int AddFertilizerProgress(float amount)
	{
		fertilizerProgress += amount;
		int num = Mathf.FloorToInt(fertilizerProgress);
		fertilizerProgress -= num;
		SendNetworkUpdateImmediate();
		SendLootUpdateNow();
		return num;
	}

	private void SendLootUpdateNow()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		if (!IsOpen())
		{
			return;
		}
		Enumerator<BasePlayer> enumerator = BasePlayer.activePlayerList.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				BasePlayer current = enumerator.Current;
				if ((Object)(object)current.inventory.loot.entitySource == (Object)(object)this)
				{
					current.inventory.loot.SendImmediate();
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
	}

	public override void Save(SaveInfo info)
	{
		base.Save(info);
		info.msg.composter = Pool.Get<Composter>();
		info.msg.composter.fertilizerProductionProgress = fertilizerProgress;
	}

	public override void Load(LoadInfo info)
	{
		base.Load(info);
		if (info.msg.composter != null)
		{
			fertilizerProgress = info.msg.composter.fertilizerProductionProgress;
		}
	}
}
