using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Rust.Ai.Gen2;
using UnityEngine;

namespace CompanionServer.Cameras;

public static class CameraMotion
{
	public sealed class Drive
	{
		public Component Subsystem;

		public string Animator;

		public bool Rider;

		public string Param;

		public string Shape;

		public int Flags;

		public bool Invert;

		public int Value = -1;

		public int Bit = -1;

		public int Pivot = -1;

		public int Axis;

		public bool World;

		public int Event = -1;

		public Vector2 Range;

		public float Scale = 1f;

		public float Offset;

		public float Wrap;

		public AnimationCurve Curve;
	}

	public sealed class SubsystemCondition
	{
		public Component Subsystem;

		public int Flags;
	}

	private sealed class EventRecord
	{
		public int Event;

		public uint Count;
	}

	private static readonly string[] NoEvents = new string[0];

	private static readonly string[] MountedWeaponEvents = new string[1] { "Signal.Attack" };

	private static readonly string[] CatapultEvents = new string[1] { "CLIENT_Fire" };

	private static readonly string[] BatteringRamEvents = new string[1] { "CLIENT_Attack" };

	private static readonly string[] ReactiveTargetEvents = new string[1] { "HitEffect" };

	private static readonly string[] TinCanAlarmEvents = new string[1] { "RPC_TriggerAlarm" };

	private static readonly string[] GongEvents = new string[1] { "PlaySound" };

	private static readonly string[][] EventLists = new string[6][] { MountedWeaponEvents, CatapultEvents, BatteringRamEvents, ReactiveTargetEvents, TinCanAlarmEvents, GongEvents };

	private static readonly ConditionalWeakTable<BaseEntity, EventRecord> Events = new ConditionalWeakTable<BaseEntity, EventRecord>();

	private static HashSet<string> watched;

	private static string[] signalNames;

	public static void GetPivots(BaseEntity entity, List<Transform> pivots)
	{
		if (!(entity is BaseMountedUseable baseMountedUseable))
		{
			if (!(entity is AutoTurret autoTurret))
			{
				if (!(entity is MLRS mLRS))
				{
					if (!(entity is CCTV_RC cCTV_RC))
					{
						if (!(entity is SamSite samSite))
						{
							if (!(entity is SatelliteDish satelliteDish))
							{
								if (!(entity is SwingSeat swingSeat))
								{
									if (!(entity is OrientableLight orientableLight))
									{
										if (!(entity is AttackHelicopterTurret attackHelicopterTurret))
										{
											if (entity is BradleyAPC bradleyAPC)
											{
												pivots.Add(bradleyAPC.mainTurret);
												pivots.Add(bradleyAPC.CannonPitch);
												pivots.Add(bradleyAPC.coaxPitch);
												pivots.Add(bradleyAPC.topTurretYaw);
												pivots.Add(bradleyAPC.topTurretPitch);
											}
										}
										else
										{
											pivots.Add(attackHelicopterTurret.YawPivot);
											pivots.Add(attackHelicopterTurret.PitchPivot);
										}
									}
									else
									{
										pivots.Add(orientableLight.yaw);
										pivots.Add(orientableLight.pitch);
										pivots.Add(orientableLight.pivotOrigin);
									}
								}
								else
								{
									pivots.Add(swingSeat.pivot);
								}
							}
							else
							{
								pivots.Add(satelliteDish.yawPivot);
								pivots.Add(satelliteDish.pitchPivot);
							}
						}
						else
						{
							pivots.Add(((Object)(object)samSite.yaw != (Object)null) ? samSite.yaw.transform : null);
							pivots.Add(((Object)(object)samSite.gear != (Object)null) ? samSite.gear.transform : null);
						}
					}
					else
					{
						pivots.Add(cCTV_RC.yaw);
						pivots.Add(cCTV_RC.pitch);
					}
				}
				else
				{
					pivots.Add(mLRS.YawRotator);
					pivots.Add(mLRS.PitchRotator);
				}
			}
			else
			{
				pivots.Add(autoTurret.gun_yaw);
				pivots.Add(autoTurret.gun_pitch);
			}
		}
		else
		{
			pivots.Add(baseMountedUseable.yawTransform);
			pivots.Add(baseMountedUseable.PitchTransform);
		}
	}

	public static void GetValues(BaseEntity entity, List<float> values)
	{
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		if (!(entity is BaseMountedWeapon baseMountedWeapon))
		{
			if (!(entity is Catapult catapult))
			{
				if (!(entity is SwingSeat swingSeat))
				{
					if (!(entity is SamSite samSite))
					{
						if (entity is Sheep sheep)
						{
							values.Add(sheep.ShornQuadrants);
						}
					}
					else
					{
						Quaternion val = Quaternion.LookRotation(samSite.currentAimDir, ((Component)samSite).transform.up);
						Vector3 val2 = BaseMountable.ConvertVector(val.eulerAngles);
						values.Add(Mathf.InverseLerp(0f, 90f, 0f - val2.x));
					}
				}
				else
				{
					values.Add(swingSeat.SwingAngle);
				}
			}
			else
			{
				values.Add(catapult.reloadProgress);
			}
		}
		else
		{
			values.Add(baseMountedWeapon.reloadProgress);
		}
		if (entity is BaseMountedUseable baseMountedUseable)
		{
			values.Add((baseMountedUseable.AnyMounted() && baseMountedUseable.HasMuzzle) ? baseMountedUseable.MuzzleVerticalRatio : 0f);
		}
	}

	public static IReadOnlyList<string> GetEvents(BaseEntity entity)
	{
		if (!(entity is BaseMountedWeapon))
		{
			if (!(entity is Catapult))
			{
				if (!(entity is BatteringRam))
				{
					if (!(entity is ReactiveTarget))
					{
						if (!(entity is TinCanAlarm))
						{
							if (entity is NewYearGong)
							{
								return GongEvents;
							}
							return NoEvents;
						}
						return TinCanAlarmEvents;
					}
					return ReactiveTargetEvents;
				}
				return BatteringRamEvents;
			}
			return CatapultEvents;
		}
		return MountedWeaponEvents;
	}

	public static void GetDrives(BaseEntity entity, List<Drive> drives, List<SubsystemCondition> conditions)
	{
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d5: Unknown result type (might be due to invalid IL or missing references)
		if (entity is Cannon cannon && (Object)(object)cannon.reloadSubSystem != (Object)null)
		{
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)cannon.reloadSubSystem,
				Param = "Reload",
				Value = 0
			});
			conditions.Add(new SubsystemCondition
			{
				Subsystem = (Component)(object)cannon.reloadSubSystem,
				Flags = 1024
			});
		}
		if (entity is Mortar mortar && (Object)(object)mortar.mortarAnim != (Object)null)
		{
			ChildAnimatorSubSystem mortarAnim = mortar.mortarAnim;
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)mortarAnim,
				Param = "SweepTime",
				Pivot = 0,
				Axis = 1,
				World = true,
				Scale = -1f / 180f,
				Offset = 2f,
				Wrap = 1f
			});
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)mortarAnim,
				Param = "SweepPitch",
				Pivot = 1,
				Axis = 0,
				Range = mortar.pitchClamp
			});
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)mortarAnim,
				Param = "Pitch",
				Pivot = 1,
				Axis = 0,
				Range = mortar.pitchClamp
			});
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)mortarAnim,
				Param = "Reloading",
				Flags = 1024
			});
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)mortarAnim,
				Param = "Reload",
				Value = 0
			});
		}
		if (entity is SwingSeat swingSeat && (Object)(object)swingSeat.swingAnimator != (Object)null)
		{
			drives.Add(new Drive
			{
				Subsystem = (Component)(object)swingSeat.swingAnimator,
				Param = "SwingBlend",
				Value = 0,
				Range = new Vector2(swingSeat.minAngle, swingSeat.maxAngle),
				Curve = swingSeat.swingBlendCurve
			});
		}
		if (entity is BaseMountedUseable)
		{
			List<float> list = new List<float>();
			GetValues(entity, list);
			drives.Add(new Drive
			{
				Rider = true,
				Param = "up",
				Value = list.Count - 1
			});
		}
		if (entity is BaseMountedWeapon)
		{
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Fire",
				Event = 0
			});
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Reload",
				Value = 0
			});
		}
		if (entity is Mortar mortar2)
		{
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Pitch",
				Pivot = 1,
				Axis = 0,
				Range = mortar2.pitchClamp
			});
		}
		if (entity is Catapult)
		{
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Fire",
				Event = 0
			});
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Reload",
				Value = 0
			});
		}
		if (entity is SamSite)
		{
			drives.Add(new Drive
			{
				Animator = "pitchAnimator",
				Param = "pitch",
				Value = 0
			});
		}
		if (entity is BatteringRam)
		{
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Attack",
				Event = 0
			});
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "Broken",
				Flags = 4096
			});
		}
		if (entity is ReactiveTarget)
		{
			drives.Add(new Drive
			{
				Animator = "myAnimator",
				Param = "hit",
				Event = 0
			});
			drives.Add(new Drive
			{
				Animator = "myAnimator",
				Param = "knocked_down",
				Flags = 2,
				Invert = true
			});
		}
		if (entity is TinCanAlarm)
		{
			drives.Add(new Drive
			{
				Animator = "animator",
				Param = "trigger",
				Event = 0
			});
		}
		if (entity is NewYearGong)
		{
			drives.Add(new Drive
			{
				Animator = "gongAnimator",
				Param = "Hit",
				Event = 0
			});
		}
		if (entity is Sheep)
		{
			for (int i = 0; i < LivestockFleece.ShapeNames.Length; i++)
			{
				drives.Add(new Drive
				{
					Shape = LivestockFleece.ShapeNames[i],
					Value = 0,
					Bit = i
				});
			}
		}
	}

	public static (int Event, uint Count) LatestEvent(BaseEntity entity)
	{
		if (!Events.TryGetValue(entity, out var value))
		{
			return (Event: 0, Count: 0u);
		}
		return (Event: value.Event, Count: value.Count);
	}

	public static void NoteSignal(BaseEntity entity, BaseEntity.Signal signal)
	{
		if (signalNames == null)
		{
			BaseEntity.Signal[] array = (BaseEntity.Signal[])Enum.GetValues(typeof(BaseEntity.Signal));
			signalNames = new string[(int)(array.Max() + 1)];
			BaseEntity.Signal[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				BaseEntity.Signal signal2 = array2[i];
				signalNames[(int)signal2] = "Signal." + signal2;
			}
		}
		if (signal >= BaseEntity.Signal.Attack && (int)signal < signalNames.Length && signalNames[(int)signal] != null)
		{
			NoteEvent(entity, signalNames[(int)signal]);
		}
	}

	public static void NoteEvent(BaseEntity entity, string name)
	{
		if (watched == null)
		{
			watched = new HashSet<string>(EventLists.SelectMany((string[] list) => list));
		}
		if (!watched.Contains(name))
		{
			return;
		}
		IReadOnlyList<string> events = GetEvents(entity);
		for (int num = 0; num < events.Count; num++)
		{
			if (events[num] == name)
			{
				EventRecord orCreateValue = Events.GetOrCreateValue(entity);
				orCreateValue.Event = num + 1;
				orCreateValue.Count++;
				break;
			}
		}
	}

	public static void GetPivotRotations(BaseEntity entity, List<Transform> pivots, List<Quaternion> rotations)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		foreach (Transform pivot in pivots)
		{
			rotations.Add(((Object)(object)pivot != (Object)null) ? pivot.localRotation : Quaternion.identity);
		}
		Quaternion val;
		if (!(entity is AutoTurret autoTurret))
		{
			if (!(entity is SamSite samSite))
			{
				if (!(entity is CCTV_RC cCTV_RC))
				{
					if (entity is OrientableLight orientableLight)
					{
						rotations[0] = orientableLight.AimYawRotation;
						rotations[1] = orientableLight.AimPitchRotation;
					}
				}
				else
				{
					rotations[0] = cCTV_RC.AimYawRotation;
					rotations[1] = cCTV_RC.AimPitchRotation;
				}
			}
			else
			{
				val = Quaternion.LookRotation(samSite.currentAimDir, ((Component)samSite).transform.up);
				Vector3 val2 = BaseMountable.ConvertVector(val.eulerAngles);
				if ((Object)(object)pivots[0] != (Object)null)
				{
					rotations[0] = LocalOf(pivots[0], Quaternion.Euler(0f, val2.y, 0f));
				}
				rotations[1] = Quaternion.Euler(val2.y * samSite.gearEpislonDegrees, 0f, 0f);
			}
		}
		else if (autoTurret.aimDir != Vector3.zero && (Object)(object)pivots[0] != (Object)null && (Object)(object)pivots[1] != (Object)null)
		{
			val = Quaternion.LookRotation(autoTurret.aimDir);
			Vector3 eulerAngles = val.eulerAngles;
			rotations[0] = LocalOf(pivots[0], Quaternion.Euler(0f, eulerAngles.y, 0f));
			rotations[1] = Quaternion.Euler(eulerAngles.x, 0f, 0f);
		}
	}

	private static Quaternion LocalOf(Transform pivot, Quaternion world)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		if (!((Object)(object)pivot.parent != (Object)null))
		{
			return world;
		}
		return Quaternion.Inverse(pivot.parent.rotation) * world;
	}
}
