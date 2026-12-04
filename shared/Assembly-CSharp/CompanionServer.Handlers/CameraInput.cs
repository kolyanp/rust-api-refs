using System.Threading.Tasks;
using CompanionServer.Cameras;
using Facepunch;
using ProtoBuf;
using UnityEngine;

namespace CompanionServer.Handlers;

public class CameraInput : BaseHandler<AppCameraInput>
{
	protected override double TokenCost => 0.01;

	public override ValueTask Execute()
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		if (!CameraRenderer.enabled)
		{
			SendError("not_enabled");
			return default;
		}
		if (Client.CurrentCamera == null)
		{
			Client.EndViewing();
			SendError("no_camera");
			return default;
		}
		if (!Client.IsControllingCamera)
		{
			SendError("no_camera");
			return default;
		}
		Vector3 val = Sanitize(Vector2.op_Implicit(Proto.mouseDelta));
		Apply(Client, Proto.buttons, val);
		Server.Listener?.NoteCameraInput(Client, Proto.buttons != 0 || val != Vector3.zero);
		SendSuccess();
		return default;
	}

	public static void Apply(IConnection client, int buttons, Vector3 mouseDelta)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		InputState inputState = client.InputState;
		if (inputState == null)
		{
			inputState = (client.InputState = new InputState());
		}
		InputMessage val = Pool.Get<InputMessage>();
		val.buttons = buttons;
		val.mouseDelta = mouseDelta;
		val.aimAngles = Vector3.zero;
		inputState.Flip(val);
		val.Dispose();
		client.CurrentCamera.UserInput(inputState, new CameraViewerId(client.ControllingSteamId, client.ConnectionId));
	}

	private static Vector3 Sanitize(Vector3 value)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		return new Vector3(Sanitize(value.x), Sanitize(value.y), Sanitize(value.z));
	}

	private static float Sanitize(float value)
	{
		if (float.IsNaN(value) || float.IsInfinity(value))
		{
			return 0f;
		}
		return Mathf.Clamp(value, -100f, 100f);
	}
}
