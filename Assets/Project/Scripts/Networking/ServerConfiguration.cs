using System;
using System.Collections.Generic;
using System.Globalization;

namespace Afterlight.Networking
{
    /// <summary>
    /// Transport-independent process configuration. FishNet bootstrap code consumes this model;
    /// authoritative gameplay services receive the validated settings, not command-line strings.
    /// </summary>
    [Serializable]
    public sealed class ServerConfiguration
    {
        public const ushort DefaultPort = 7777;

        public NetworkRunMode RunMode { get; private set; } = NetworkRunMode.Client;
        public string Address { get; private set; } = "127.0.0.1";
        public ushort Port { get; private set; } = DefaultPort;
        public string ServerName { get; private set; } = "Afterlight Server";
        public string SavePath { get; private set; } = "Saves/default";
        /// <summary>Zero means no product capacity has been selected yet; production servers must set a profiled value.</summary>
        public int MaxPlayers { get; private set; }

        public bool RunsServer() => RunMode.RunsServer();
        public bool RunsClient() => RunMode.RunsClient();

        /// <summary>Headless Unity server builds never start a local FishNet client.</summary>
        public void ForceDedicatedServer()
        {
            RunMode = NetworkRunMode.DedicatedServer;
        }

        public static bool TryParse(IReadOnlyList<string> arguments, out ServerConfiguration configuration, out string error)
        {
            configuration = new ServerConfiguration();
            error = string.Empty;

            if (arguments == null)
            {
                error = "Arguments must not be null.";
                return false;
            }

            bool hasExplicitRunMode = false;

            for (int i = 0; i < arguments.Count; i++)
            {
                string argument = arguments[i];
                switch (argument)
                {
                    case "--server":
                        if (hasExplicitRunMode && configuration.RunMode != NetworkRunMode.DedicatedServer)
                        {
                            error = "Options '--server' and '--host' are mutually exclusive.";
                            return false;
                        }
                        configuration.RunMode = NetworkRunMode.DedicatedServer;
                        hasExplicitRunMode = true;
                        break;
                    case "--host":
                        if (hasExplicitRunMode && configuration.RunMode != NetworkRunMode.LocalHost)
                        {
                            error = "Options '--server' and '--host' are mutually exclusive.";
                            return false;
                        }
                        configuration.RunMode = NetworkRunMode.LocalHost;
                        hasExplicitRunMode = true;
                        break;
                    case "--address":
                        if (!TryReadValue(arguments, ref i, argument, out string address, out error)) return false;
                        configuration.Address = address;
                        break;
                    case "--port":
                        if (!TryReadValue(arguments, ref i, argument, out string portText, out error)) return false;
                        if (!ushort.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out ushort port) || port == 0)
                        {
                            error = $"Invalid port '{portText}'. Expected 1-65535.";
                            return false;
                        }
                        configuration.Port = port;
                        break;
                    case "--server-name":
                        if (!TryReadValue(arguments, ref i, argument, out string serverName, out error)) return false;
                        configuration.ServerName = serverName;
                        break;
                    case "--save-path":
                        if (!TryReadValue(arguments, ref i, argument, out string savePath, out error)) return false;
                        configuration.SavePath = savePath;
                        break;
                    case "--max-players":
                        if (!TryReadValue(arguments, ref i, argument, out string playerText, out error)) return false;
                        if (!int.TryParse(playerText, NumberStyles.None, CultureInfo.InvariantCulture, out int maxPlayers) || maxPlayers < 1)
                        {
                            error = $"Invalid max player count '{playerText}'.";
                            return false;
                        }
                        configuration.MaxPlayers = maxPlayers;
                        break;
                    default:
                        if (argument.StartsWith("--", StringComparison.Ordinal))
                        {
                            error = $"Unknown Afterlight argument '{argument}'.";
                            return false;
                        }
                        break;
                }
            }

            if (string.IsNullOrWhiteSpace(configuration.Address) ||
                string.IsNullOrWhiteSpace(configuration.ServerName) ||
                string.IsNullOrWhiteSpace(configuration.SavePath))
            {
                error = "Address, server name and save path must not be empty.";
                return false;
            }

            return true;
        }

        private static bool TryReadValue(IReadOnlyList<string> arguments, ref int index, string option, out string value, out string error)
        {
            if (++index >= arguments.Count || string.IsNullOrWhiteSpace(arguments[index]))
            {
                value = string.Empty;
                error = $"Missing value for '{option}'.";
                return false;
            }

            value = arguments[index];
            error = string.Empty;
            return true;
        }
    }
}
