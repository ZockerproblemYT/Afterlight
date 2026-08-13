namespace Afterlight.Networking
{
    /// <summary>
    /// Describes how this process participates in a game session. Gameplay authority must only
    /// depend on <see cref="RunsServer"/>, never on whether the session is local or remote.
    /// </summary>
    public enum NetworkRunMode
    {
        Client,
        LocalHost,
        DedicatedServer
    }

    public static class NetworkRunModeExtensions
    {
        public static bool RunsServer(this NetworkRunMode mode) =>
            mode == NetworkRunMode.LocalHost || mode == NetworkRunMode.DedicatedServer;

        public static bool RunsClient(this NetworkRunMode mode) =>
            mode == NetworkRunMode.Client || mode == NetworkRunMode.LocalHost;
    }
}
