using System;
using UnityEngine;

public class JunkPileWater : JunkPile, IBudgetedFloatingEntity, IDestroyableOnPlayerBoatCollision
{
	public class JunkpileWaterWorkQueue : PersistentObjectWorkQueue<IBudgetedFloatingEntity>
	{
		protected override double MinLapInterval => 0.5;

		protected override void RunJob(IBudgetedFloatingEntity entity)
		{
			if (((PersistentObjectWorkQueue<IBudgetedFloatingEntity>)this).ShouldAdd(entity))
			{
				entity.UpdateNearbyPlayers();
			}
		}

		protected override bool ShouldAdd(IBudgetedFloatingEntity entity)
		{
			if (base.ShouldAdd(entity))
			{
				return entity.Entity.IsValid();
			}
			return false;
		}
	}

	public static JunkpileWaterWorkQueue junkpileWaterWorkQueue = new JunkpileWaterWorkQueue();

	[ServerVar]
	[Help("How many milliseconds to budget for processing junk pile updates per frame")]
	public static float framebudgetms = 0.05f;

	public Transform[] buoyancyPoints;

	public bool debugDraw;

	public float updateCullRange = 16f;

	public float VehicleCheckRadius = 5f;

	public Rigidbody Body;

	[Range(0f, 1f)]
	public float buoyancyAmplitude = 1f;

	[ServerVar]
	public static bool DestroyableByPlayerBoats = true;

	[ServerVar]
	public static float MinimumPlayerBoatMassToBeDestroyed = 2000f;

	[ServerVar]
	public static float MinimumPlayerBoatVelocityToBeDestroyed = 5f;

	private Action updateMovementFixedTick;

	private Quaternion baseRotation = Quaternion.identity;

	private bool first = true;

	private bool hasPlayersNearby;

	private TimeUntil nextPlayerCheck;

	public BaseEntity Entity => this;

	public override void Spawn()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		Vector3 position = ((Component)this).transform.position;
		position.y = WaterLevel.GetWaterLevel(((Component)this).transform.position, waves: false);
		((Component)this).transform.position = position;
		base.Spawn();
		Quaternion rotation = ((Component)this).transform.rotation;
		baseRotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
		if (Physics.CheckSphere(((Component)this).transform.position, VehicleCheckRadius, 134217728))
		{
			Kill();
		}
		else
		{
			KillIfInMonument();
		}
	}

	private void KillIfInMonument()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)TerrainMeta.TopologyMap != (Object)null && (TerrainMeta.TopologyMap.GetTopology(((Component)this).transform.position) & 0x400) != 0 && (Object)(object)TerrainMeta.Path != (Object)null)
		{
			Kill();
		}
	}

	public override void ServerInit()
	{
		base.ServerInit();
		InvokeRandomized(EnqueueNearPlayersCheck, 0f, 0.75f, 0.25f);
	}

	public void EnqueueNearPlayersCheck()
	{
		((PersistentObjectWorkQueue<IBudgetedFloatingEntity>)junkpileWaterWorkQueue).Add((IBudgetedFloatingEntity)this);
	}

	internal override void DoServerDestroy()
	{
		base.DoServerDestroy();
		((PersistentObjectWorkQueue<IBudgetedFloatingEntity>)junkpileWaterWorkQueue).Remove((IBudgetedFloatingEntity)this);
	}

	public void UpdateMovementFixedTick()
	{
		if (!isSinking)
		{
			SimpleBuoyancyUpdate(buoyancyPoints, ((Component)this).transform, ref baseRotation, Body, ref first, debugDraw, 1f, buoyancyAmplitude);
		}
	}

	public static void SimpleBuoyancyUpdate(Transform[] buoyancyPoints, Transform forTransform, ref Quaternion baseRotation, Rigidbody body, ref bool first, bool debugDraw, float movementMultiplier = 1f, float buoyancyAmplitude = 1f)
	{
		//IL_01b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01da: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		if (buoyancyPoints != null && buoyancyPoints.Length >= 3)
		{
			Vector3 position = forTransform.position;
			Vector3 localPosition = buoyancyPoints[0].localPosition;
			Vector3 localPosition2 = buoyancyPoints[1].localPosition;
			Vector3 localPosition3 = buoyancyPoints[2].localPosition;
			Vector3 val = localPosition + position;
			Vector3 val2 = localPosition2 + position;
			Vector3 val3 = localPosition3 + position;
			val.y = WaterLevel.GetWaterLevel(val, waves: true);
			val2.y = WaterLevel.GetWaterLevel(val2, waves: true);
			val3.y = WaterLevel.GetWaterLevel(val3, waves: true);
			Vector3 val4 = new Vector3(position.x, val.y - localPosition.y, position.z);
			Vector3 val5 = val2 - val;
			Vector3 val6 = Vector3.Cross(val3 - val, val5);
			Quaternion val7 = Quaternion.LookRotation(new Vector3(val6.x, val6.z, val6.y));
			Vector3 eulerAngles = val7.eulerAngles;
			val7 = Quaternion.Euler(0f - eulerAngles.x, 0f, 0f - eulerAngles.y);
			if (first)
			{
				Quaternion rotation = forTransform.rotation;
				baseRotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
				first = false;
			}
			Vector3 val8 = Vector3.Lerp(forTransform.position, val4, movementMultiplier);
			Quaternion val9 = Quaternion.Lerp(forTransform.rotation, val7 * baseRotation, movementMultiplier);
			if (!Mathf.Approximately(buoyancyAmplitude, 1f))
			{
				float waterLevel = WaterLevel.GetWaterLevel(val, waves: false);
				val8 = Vector3.Lerp(Vector3Ex.WithY(val4, waterLevel), val4, buoyancyAmplitude);
				val9 = Quaternion.Slerp(baseRotation, val9, buoyancyAmplitude);
			}
			if (!Object.op_Implicit((Object)(object)body))
			{
				forTransform.SetPositionAndRotation(val8, val9);
				return;
			}
			body.MovePosition(val8);
			body.MoveRotation(val9);
		}
		else
		{
			float waterLevel2 = WaterLevel.GetWaterLevel(forTransform.position, waves: true);
			if (!Object.op_Implicit((Object)(object)body))
			{
				forTransform.position = new Vector3(forTransform.position.x, waterLevel2, forTransform.position.z);
			}
			else
			{
				body.MovePosition(new Vector3(body.position.x, waterLevel2, body.position.z));
			}
		}
	}

	public void UpdateNearbyPlayers()
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		if (TimeUntil.op_Implicit(nextPlayerCheck) > 0f)
		{
			return;
		}
		nextPlayerCheck = TimeUntil.op_Implicit(Random.Range(0.5f, 1f));
		hasPlayersNearby = BaseNetworkable.HasCloseConnections(((Component)this).transform.position, updateCullRange);
		ToggleNetworkPositionTick(hasPlayersNearby);
		if (updateMovementFixedTick == null)
		{
			updateMovementFixedTick = UpdateMovementFixedTick;
		}
		if (hasPlayersNearby)
		{
			if (!IsInvokingFixedTime(updateMovementFixedTick))
			{
				InvokeRepeatingFixedTime(updateMovementFixedTick);
			}
		}
		else
		{
			CancelInvokeFixedTime(updateMovementFixedTick);
		}
	}

	public bool ShouldBeDestroyedBy(PlayerBoat boat)
	{
		return ShouldJunkpileBeDestroyedBy(boat);
	}

	public virtual bool ShouldJunkpileBeDestroyedBy(PlayerBoat boat)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)boat == (Object)null)
		{
			return false;
		}
		if (!DestroyableByPlayerBoats)
		{
			return false;
		}
		if (boat.rigidBody.mass >= MinimumPlayerBoatMassToBeDestroyed)
		{
			Vector3 linearVelocity = boat.rigidBody.linearVelocity;
			return linearVelocity.magnitude >= MinimumPlayerBoatVelocityToBeDestroyed;
		}
		return false;
	}

	public JunkPileWater()
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
	}
}
