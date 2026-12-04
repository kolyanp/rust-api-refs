using System;
using UnityEngine;

public class TriggerBoatDock : TriggerBase, IServerComponent
{
	[Tooltip("m/s² per metre off the dock's centre line")]
	public float sidewaysPull = 0.5f;

	[Tooltip("m/s² per metre along the dock")]
	public float lengthwaysPull = 0.15f;

	[Tooltip("rad/s² per radian off the dock's axis")]
	public float turnPull = 0.5f;

	[Tooltip("Per second, for both movement and turning")]
	public float damping = 1.5f;

	[Tooltip("m/s², movement only")]
	public float maxAcceleration = 1.5f;

	[Tooltip("Metres")]
	public float settledDistance = 0.25f;

	[Tooltip("Degrees")]
	public float settledAngle = 5f;

	private Action pullTick;

	internal override GameObject InterestedInObject(GameObject obj)
	{
		obj = base.InterestedInObject(obj);
		if ((Object)(object)obj == (Object)null)
		{
			return null;
		}
		BaseEntity baseEntity = GameObjectEx.ToBaseEntity(obj);
		if ((Object)(object)baseEntity == (Object)null || baseEntity.isClient)
		{
			return null;
		}
		if (!(baseEntity is BaseBoat) && !(baseEntity is BaseSubmarine))
		{
			return null;
		}
		return ((Component)baseEntity).gameObject;
	}

	internal override void OnObjects()
	{
		base.OnObjects();
		if (pullTick == null)
		{
			pullTick = PullTick;
		}
		InvokeRepeatingFixedTime(pullTick);
	}

	internal override void OnEmpty()
	{
		base.OnEmpty();
		CancelInvokeFixedTime(pullTick);
	}

	private void PullTick()
	{
		BaseVehicle nearestPullableVehicle = GetNearestPullableVehicle();
		if ((Object)(object)nearestPullableVehicle != (Object)null)
		{
			Pull(nearestPullableVehicle);
		}
	}

	private BaseVehicle GetNearestPullableVehicle()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		if (entityContents == null)
		{
			return null;
		}
		BaseVehicle result = null;
		float num = float.MaxValue;
		Vector3 position = ((Component)this).transform.position;
		foreach (BaseEntity entityContent in entityContents)
		{
			if (entityContent is BaseVehicle baseVehicle && CanPull(baseVehicle))
			{
				Vector3 val = ((Component)baseVehicle).transform.position - position;
				float sqrMagnitude = val.sqrMagnitude;
				if (!(sqrMagnitude >= num))
				{
					num = sqrMagnitude;
					result = baseVehicle;
				}
			}
		}
		return result;
	}

	private static bool CanPull(BaseVehicle vehicle)
	{
		if (!vehicle.IsValid() || vehicle.IsDead() || vehicle.IsFlipped() || vehicle.HasDriver())
		{
			return false;
		}
		Rigidbody rigidBody = vehicle.rigidBody;
		if ((Object)(object)rigidBody != (Object)null && !rigidBody.isKinematic)
		{
			return !rigidBody.IsSleeping();
		}
		return false;
	}

	private void Pull(BaseVehicle vehicle)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		Rigidbody rigidBody = vehicle.rigidBody;
		Vector3 val = ((Component)this).transform.InverseTransformPoint(((Component)vehicle).transform.position);
		Vector3 val2 = ((Component)this).transform.InverseTransformDirection(((Component)vehicle).transform.forward);
		float num = Mathf.Atan2(val2.x, val2.z) * 57.29578f;
		if (num > 90f)
		{
			num -= 180f;
		}
		else if (num < -90f)
		{
			num += 180f;
		}
		if (!(Mathf.Abs(val.x) < settledDistance) || !(Mathf.Abs(val.z) < settledDistance) || !(Mathf.Abs(num) < settledAngle))
		{
			Vector3 val3 = ((Component)this).transform.InverseTransformDirection(rigidBody.linearVelocity);
			Vector3 val4 = new Vector3((0f - val.x) * sidewaysPull - val3.x * damping, 0f, (0f - val.z) * lengthwaysPull - val3.z * damping);
			rigidBody.AddForce(((Component)this).transform.TransformDirection(Vector3.ClampMagnitude(val4, maxAcceleration)), (ForceMode)5);
			float num2 = Vector3.Dot(rigidBody.angularVelocity, ((Component)this).transform.up);
			rigidBody.AddTorque(((Component)this).transform.up * ((0f - num) * (MathF.PI / 180f) * turnPull - num2 * damping), (ForceMode)5);
		}
	}
}
