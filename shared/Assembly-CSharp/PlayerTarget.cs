using System;
using UnityEngine;

public sealed class PlayerTarget : IAITarget
{
	public bool StayClose;

	public bool KeepOffshore;

	private readonly BasePlayer _player;

	private readonly float _acquiredAt;

	private readonly Transform _boat;

	private const float CLOSE_DIST = 15f;

	private const float FAR_DIST = 55f;

	public const float LOS_DROP_TIME = 45f;

	private const float SEARCH_DELAY = 3f;

	private const float SEARCH_ANGLE = 30f;

	public BasePlayer Player => _player;

	public float LastSeen { get; set; }

	public Nullable Position
	{
		get
		{
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_0061: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Unknown result type (might be due to invalid IL or missing references)
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			//IL_006c: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0092: Unknown result type (might be due to invalid IL or missing references)
			//IL_0097: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_009d: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00db: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00da: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)_player == (Object)null || _player.IsDead())
			{
				return null;
			}
			Vector3 val = ((!_player.HasParent()) ? ((Component)_player).transform.position : ((Component)_player.GetParentEntity()).transform.position);
			Vector3 val2 = _boat.position - val;
			Vector3 val3 = val2.normalized;
			if (Time.time - LastSeen > 3f)
			{
				val3 = Quaternion.AngleAxis(30f, Vector3.up) * val3;
			}
			val = ((!StayClose) ? (val + val3 * 55f) : (val + val3 * 15f));
			if (KeepOffshore)
			{
				val = BoatAI.PushOffshore(val);
			}
			return val;
		}
	}

	public PlayerTarget(BasePlayer player, float acquiredAt, Transform boat)
	{
		_player = player;
		_acquiredAt = acquiredAt;
		_boat = boat;
		LastSeen = Time.time;
	}

	public bool IsValid(BoatAI self)
	{
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		if (!Position.HasValue)
		{
			return false;
		}
		BasePlayer player = _player;
		if (!self.IsPlayerTargetValid(player))
		{
			if (BoatAI.PRINT_DEBUGS)
			{
				Debug.Log((object)"Leaving seek state - not a valid target anymore.");
			}
			return false;
		}
		if (!self.IsPlayerInRange(player, self.SearchRange * 1.5f))
		{
			if (BoatAI.PRINT_DEBUGS)
			{
				Debug.Log((object)"Leaving seek state - not in range anymore.");
			}
			return false;
		}
		if (BoatAI.IsTooDeepToChase(player))
		{
			if (BoatAI.PRINT_DEBUGS)
			{
				Debug.Log((object)$"Leaving seek state - {player.displayName} dove {BoatAI.GetHeadDepth(player):F1}m under, too deep to chase.");
			}
			return false;
		}
		if (Vector3Ex.Distance2D(((Component)player).transform.position, ((Component)self).transform.position) >= self.SearchRange)
		{
			return false;
		}
		if (self.HasLineOfSightToPlayer(_player))
		{
			LastSeen = Time.time;
		}
		else if (Time.time - LastSeen > 45f)
		{
			if (BoatAI.PRINT_DEBUGS)
			{
				Debug.Log((object)$"Leaving seek state - lost line of sight for {45f}s.");
			}
			return false;
		}
		return true;
	}

	public bool IsReached(BoatAI self)
	{
		return false;
	}
}
