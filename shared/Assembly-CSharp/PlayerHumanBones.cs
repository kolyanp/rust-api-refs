using UnityEngine;

public static class PlayerHumanBones
{
	public struct GoalOffset
	{
		public Quaternion rotation;

		public Vector3 position;
	}

	public static readonly GoalOffset LeftHandGoal = new GoalOffset
	{
		rotation = new Quaternion(-0.045263f, 0.713802f, 0.166408f, 0.678783f),
		position = Vector3.zero
	};

	public static readonly GoalOffset RightHandGoal = new GoalOffset
	{
		rotation = new Quaternion(0.67882f, -0.166986f, 0.713667f, 0.044708f),
		position = Vector3.zero
	};

	public static readonly GoalOffset LeftFootGoal = new GoalOffset
	{
		rotation = new Quaternion(-0.568877f, -0.568877f, 0.419975f, 0.419975f),
		position = new Vector3(0f, 0.0022f, 0f)
	};

	public static readonly GoalOffset RightFootGoal = new GoalOffset
	{
		rotation = new Quaternion(0.420013f, -0.420013f, -0.568849f, 0.568849f),
		position = new Vector3(0f, 0.0022f, 0f)
	};

	public static readonly Vector3 HeadLookAxis = Vector3.up;

	public static readonly Vector3 HeadUpAxis = Vector3.left;

	public static string GetBoneName(HumanBodyBones bone)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected I4, but got Unknown
		return ((int)bone) switch
		{
			0 => "pelvis", 
			7 => "spine1", 
			8 => "spine2", 
			54 => "spine3", 
			9 => "neck", 
			10 => "head", 
			21 => "l_eye", 
			22 => "r_eye", 
			11 => "l_clavicle", 
			13 => "l_upperarm", 
			15 => "l_forearm", 
			17 => "l_hand", 
			12 => "r_clavicle", 
			14 => "r_upperarm", 
			16 => "r_forearm", 
			18 => "r_hand", 
			1 => "l_hip", 
			3 => "l_knee", 
			5 => "l_foot", 
			19 => "l_toe", 
			2 => "r_hip", 
			4 => "r_knee", 
			6 => "r_foot", 
			20 => "r_toe", 
			24 => "l_thumb1", 
			25 => "l_thumb2", 
			26 => "l_thumb3", 
			27 => "l_index1", 
			28 => "l_index2", 
			29 => "l_index3", 
			30 => "l_middle1", 
			31 => "l_middle2", 
			32 => "l_middle3", 
			33 => "l_ring1", 
			34 => "l_ring2", 
			35 => "l_ring3", 
			36 => "l_little1", 
			37 => "l_little2", 
			38 => "l_little3", 
			39 => "r_thumb1", 
			40 => "r_thumb2", 
			41 => "r_thumb3", 
			42 => "r_index1", 
			43 => "r_index2", 
			44 => "r_index3", 
			45 => "r_middle1", 
			46 => "r_middle2", 
			47 => "r_middle3", 
			48 => "r_ring1", 
			49 => "r_ring2", 
			50 => "r_ring3", 
			51 => "r_little1", 
			52 => "r_little2", 
			53 => "r_little3", 
			_ => null, 
		};
	}

	static PlayerHumanBones()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
	}
}
