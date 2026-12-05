using System.Threading.Tasks;
using CompanionServer.Cameras;
using Facepunch;
using ProtoBuf;
using UnityEngine;

namespace CompanionServer.Handlers;

public class CameraSubscribe : BasePlayerHandler<AppCameraSubscribe>
{
	public override async ValueTask Execute()
	{
		if (!CameraRenderer.enabled)
		{
			SendError("not_enabled");
			return;
		}
		if (Proto.version < 1)
		{
			SendError("update_app");
			return;
		}
		int request = ++Client.CameraRequests;
		uint version = (uint)Mathf.Clamp(Mathf.Min((int)Proto.version, CameraRenderer.version), 1, 2);
		if (version >= 2)
		{
			await PremiumSubscription.RefreshIfStale(UserId);
			if (!PremiumSubscription.IsSubscribed(UserId))
			{
				version = 1u;
			}
		}
		if (request < Client.AppliedCameraRequest)
		{
			SendError("superseded");
			return;
		}
		Client.AppliedCameraRequest = request;
		CameraRendererManager instance = SingletonComponent<CameraRendererManager>.Instance;
		if ((Object)(object)instance == (Object)null)
		{
			SendError("server_error");
			return;
		}
		if (string.IsNullOrEmpty(Proto.cameraId))
		{
			Client.EndViewing();
			SendError("invalid_id");
			return;
		}
		bool flag = CameraRenderer.developerPermissions && DeveloperList.Contains(UserId);
		if (!Player.IsValid())
		{
			Client.EndViewing();
			SendError("no_player");
			return;
		}
		if (!flag && Player.IsConnected)
		{
			Client.EndViewing();
			SendError("player_online");
			return;
		}
		IRemoteControllable remoteControllable = RemoteControlEntity.FindByID(Proto.cameraId);
		if (remoteControllable == null || !remoteControllable.CanControl(UserId))
		{
			Client.EndViewing();
			SendError("not_found");
			return;
		}
		if (!flag && remoteControllable is CCTV_RC cCTV_RC && cCTV_RC.IsStatic())
		{
			Client.EndViewing();
			SendError("access_denied");
			return;
		}
		BaseEntity ent = remoteControllable.GetEnt();
		if (!ent.IsValid())
		{
			Client.EndViewing();
			SendError("not_found");
			return;
		}
		float num = Vector3.Distance(((Component)Player).transform.position, ((Component)ent).transform.position);
		if (!flag && num >= remoteControllable.MaxRange)
		{
			Client.EndViewing();
			SendError("not_found");
			return;
		}
		if (!Client.BeginViewing(remoteControllable))
		{
			Client.EndViewing();
			SendError("not_found");
			return;
		}
		Client.CameraViewVersion = version;
		Client.SkipCameraRays = Proto.skipRays;
		instance.StartRendering(remoteControllable);
		AppResponse val = Pool.Get<AppResponse>();
		AppCameraInfo val2 = Pool.Get<AppCameraInfo>();
		val2.width = CameraRenderer.width;
		val2.height = CameraRenderer.height;
		val2.nearPlane = CameraRenderer.nearPlane;
		val2.farPlane = CameraRenderer.farPlane;
		val2.controlFlags = (int)(Client.IsControllingCamera ? remoteControllable.RequiredControls : RemoteControllableControls.None);
		val2.version = Client.CameraViewVersion;
		val.cameraSubscribeInfo = val2;
		Send(val);
	}
}
