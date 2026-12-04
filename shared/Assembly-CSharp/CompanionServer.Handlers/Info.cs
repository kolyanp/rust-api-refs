using System.Threading.Tasks;
using CompanionServer.Cameras;
using ConVar;
using Facepunch;
using Facepunch.Math;
using ProtoBuf;

namespace CompanionServer.Handlers;

public class Info : BasePlayerHandler<AppEmpty>
{
	public override ValueTask Execute()
	{
		AppInfo val = Pool.Get<AppInfo>();
		val.name = ConVar.Server.hostname;
		val.headerImage = ConVar.Server.headerimage;
		val.logoImage = ConVar.Server.logoimage;
		val.url = ConVar.Server.url;
		val.map = World.Name;
		val.mapSize = World.Size;
		val.wipeTime = (uint)Epoch.FromDateTime(SaveRestore.SaveCreatedTime.ToUniversalTime());
		val.players = (uint)BasePlayer.activePlayerList.Count;
		val.maxPlayers = (uint)ConVar.Server.maxplayers;
		val.queuedPlayers = (uint)SingletonComponent<ServerMgr>.Instance.connectionQueue.Queued;
		val.camerasEnabled = CameraRenderer.enabled;
		BuildInfo current = BuildInfo.Current;
		object obj;
		if (current == null)
		{
			obj = null;
		}
		else
		{
			ScmInfo scm = current.Scm;
			obj = ((scm != null) ? scm.ChangeId : null);
		}
		if (obj == null)
		{
			obj = "";
		}
		val.changeset = (string)obj;
		BuildInfo current2 = BuildInfo.Current;
		object obj2;
		if (current2 == null)
		{
			obj2 = null;
		}
		else
		{
			ScmInfo scm2 = current2.Scm;
			obj2 = ((scm2 != null) ? scm2.Branch : null);
		}
		if (obj2 == null)
		{
			obj2 = "";
		}
		val.branch = (string)obj2;
		BuildInfo current3 = BuildInfo.Current;
		val.buildDate = ((current3 != null) ? current3.Date : 0);
		bool flag = !ConVar.Server.mapenabled || ConVar.Server.fogofwar;
		val.levelUrl = (flag ? "" : ConVar.Server.levelurl);
		val.mapImageUrl = (flag ? "" : (MapUploader.ImageUrl ?? ""));
		val.seed = ((!flag) ? World.Seed : 0u);
		if (NexusServer.Started)
		{
			int? nexusId = NexusServer.NexusId;
			string zoneKey = NexusServer.ZoneKey;
			if (nexusId.HasValue && zoneKey != null)
			{
				val.nexus = Nexus.endpoint;
				val.nexusId = nexusId.Value;
				val.nexusZone = zoneKey;
			}
		}
		AppResponse val2 = Pool.Get<AppResponse>();
		val2.info = val;
		Send(val2);
		return default;
	}
}
