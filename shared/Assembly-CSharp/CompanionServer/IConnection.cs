using CompanionServer.Cameras;
using ProtoBuf;

namespace CompanionServer;

public interface IConnection
{
	long ConnectionId { get; }

	ulong SteamId { get; }

	IRemoteControllable CurrentCamera { get; }

	bool IsControllingCamera { get; }

	ulong ControllingSteamId { get; }

	InputState InputState { get; set; }

	CameraTrees.Viewer TreeCells { get; }

	uint CameraViewVersion { get; set; }

	bool SkipCameraRays { get; set; }

	void Send(AppResponse response);

	void Subscribe(PlayerTarget target);

	void Subscribe(EntityTarget target);

	void Subscribe(ClanTarget target);

	void Unsubscribe(ClanTarget target);

	bool BeginViewing(IRemoteControllable camera);

	void EndViewing();
}
