namespace MySqlConnector;

public enum MySqlConnectionProtocol
{
	Sockets = 1,
	Socket = Sockets,
	Tcp = Sockets,
	Pipe = 2,
	NamedPipe = Pipe,
	UnixSocket = 3,
	Unix = UnixSocket,
	SharedMemory = 4,
	Memory = SharedMemory
}
