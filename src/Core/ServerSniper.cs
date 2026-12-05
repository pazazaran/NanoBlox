using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace NanoBlox.Core
{
    public sealed class GameServerEntry
    {
        public string Id { get; set; }
        public int Playing { get; set; }
        public int MaxPlayers { get; set; }
        public double Fps { get; set; }
        public double Ping { get; set; }

        public GameServerEntry()
        {
            Id = string.Empty;
        }
    }

    public sealed class ServerQueryResult
    {
        public bool Success { get; set; }
        public string PlaceId { get; set; }
        public List<GameServerEntry> Servers { get; set; }
        public string ErrorMessage { get; set; }

        public ServerQueryResult()
        {
            PlaceId = string.Empty;
            Servers = new List<GameServerEntry>();
            ErrorMessage = string.Empty;
        }
    }

    public sealed class IpGeoResult
    {
        public string City { get; set; }
        public string Region { get; set; }
        public string CountryCode { get; set; }
        public string DisplayLabel { get; set; }

        public IpGeoResult()
        {
            City = string.Empty;
            Region = string.Empty;
            CountryCode = string.Empty;
            DisplayLabel = "Unknown";
        }
    }

    public sealed class ActiveServerInfo
    {
        public bool Found { get; set; }
        public string PlaceId { get; set; }
        public string JobId { get; set; }
        public string ServerIp { get; set; }
        public string ServerPort { get; set; }
        public string CountryCode { get; set; }
        public string RegionLabel { get; set; }
        public string LogFileName { get; set; }

        public ActiveServerInfo()
        {
            PlaceId = string.Empty;
            JobId = string.Empty;
            ServerIp = string.Empty;
            ServerPort = string.Empty;
            CountryCode = string.Empty;
            RegionLabel = string.Empty;
            LogFileName = string.Empty;
        }
    }

    public static class ServerSniper
    {
        private static readonly object GeoLock = new object();
        private static readonly Dictionary<string, IpGeoResult> GeoCache = new Dictionary<string, IpGeoResult>(StringComparer.Ordinal);

        private static readonly HashSet<string> NaCountries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "US", "CA", "MX"
        };

        private static readonly HashSet<string> EuCountries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "GB", "DE", "NL", "FR", "PL", "IE", "SE", "ES", "IT", "FI", "NO", "DK", "BE", "AT", "CH", "CZ", "PT"
        };

        private static readonly HashSet<string> SaCountries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "BR", "CL", "AR", "CO", "PE", "UY"
        };

        private static readonly HashSet<string> ApacCountries = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "SG", "JP", "AU", "KR", "HK", "IN", "TW", "NZ", "ID", "MY", "PH", "TH"
        };

        private static readonly Regex JoinGameRegex = new Regex(
            @"! Joining game '([^']+)' place (\d+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex UdmuxRegex = new Regex(
            @"UDMUX Address = ([0-9\.]+), Port = (\d+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex ConnAcceptedRegex = new Regex(
            @"Connection accepted from ([0-9\.]+)\|(\d+)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static bool MatchesPreferredRegion(string countryCode, string preferredRegion)
        {
            if (string.IsNullOrEmpty(preferredRegion) ||
                string.Equals(preferredRegion, "Any", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.IsNullOrEmpty(countryCode))
            {
                return false;
            }

            if (string.Equals(preferredRegion, "NA", StringComparison.OrdinalIgnoreCase))
            {
                return NaCountries.Contains(countryCode);
            }
            if (string.Equals(preferredRegion, "EU", StringComparison.OrdinalIgnoreCase))
            {
                return EuCountries.Contains(countryCode);
            }
            if (string.Equals(preferredRegion, "SA", StringComparison.OrdinalIgnoreCase))
            {
                return SaCountries.Contains(countryCode);
            }
            if (string.Equals(preferredRegion, "APAC", StringComparison.OrdinalIgnoreCase))
            {
                return ApacCountries.Contains(countryCode);
            }

            return string.Equals(countryCode, preferredRegion, StringComparison.OrdinalIgnoreCase);
        }

        public static ServerQueryResult FetchPublicServers(string placeId, bool preferActiveLobby, int limit, int timeoutMs)
        {
            ServerQueryResult result = new ServerQueryResult();
            result.PlaceId = placeId != null ? placeId.Trim() : string.Empty;

            if (string.IsNullOrEmpty(result.PlaceId))
            {
                result.ErrorMessage = "Place ID is empty.";
                return result;
            }

            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
            string sortOrder = preferActiveLobby ? "Desc" : "Asc";
            string url = string.Format(
                "https://games.roblox.com/v1/games/{0}/servers/Public?sortOrder={1}&excludeFullGames=true&limit={2}",
                Uri.EscapeDataString(result.PlaceId),
                sortOrder,
                limit);

            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.UserAgent = "NanoBlox/1.0";

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string body = reader.ReadToEnd();
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> root = ser.Deserialize<Dictionary<string, object>>(body);
                    if (root != null)
                    {
                        object dataObj;
                        if (root.TryGetValue("data", out dataObj) && dataObj is IEnumerable)
                        {
                            foreach (object itemObj in (IEnumerable)dataObj)
                            {
                                Dictionary<string, object> row = itemObj as Dictionary<string, object>;
                                if (row == null)
                                {
                                    continue;
                                }

                                GameServerEntry entry = new GameServerEntry();
                                entry.Id = GetString(row, "id");
                                entry.Playing = GetInt(row, "playing");
                                entry.MaxPlayers = GetInt(row, "maxPlayers");
                                entry.Fps = GetDouble(row, "fps");
                                entry.Ping = GetDouble(row, "ping");

                                if (!string.IsNullOrEmpty(entry.Id))
                                {
                                    result.Servers.Add(entry);
                                }
                            }
                        }
                    }

                    result.Success = true;
                    return result;
                }
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        public static GameServerEntry PickBestServer(List<GameServerEntry> servers, int minPlayers, double minFps)
        {
            if (servers == null || servers.Count == 0)
            {
                return null;
            }

            List<GameServerEntry> candidates = FilterServers(servers, minPlayers, minFps, true, null);
            if (candidates.Count == 0 && minPlayers > 1)
            {
                candidates = FilterServers(servers, 1, minFps, true, null);
            }
            if (candidates.Count == 0 && minFps > 0)
            {
                candidates = FilterServers(servers, 0, 0, true, null);
            }
            if (candidates.Count == 0)
            {
                candidates = FilterServers(servers, 0, 0, false, null);
            }
            if (candidates.Count == 0)
            {
                return null;
            }

            candidates.Sort(delegate(GameServerEntry a, GameServerEntry b)
            {
                double pingA = a.Ping > 0 ? a.Ping : 99999.0;
                double pingB = b.Ping > 0 ? b.Ping : 99999.0;
                int pingCmp = pingA.CompareTo(pingB);
                if (pingCmp != 0) return pingCmp;

                int fpsCmp = b.Fps.CompareTo(a.Fps);
                if (fpsCmp != 0) return fpsCmp;

                return b.Playing.CompareTo(a.Playing);
            });

            return candidates[0];
        }

        public static GameServerEntry PickHealthyServer(
            List<GameServerEntry> servers,
            int minPlayers,
            double minFps,
            HashSet<string> excludedJobIds)
        {
            if (servers == null || servers.Count == 0)
            {
                return null;
            }

            List<GameServerEntry> candidates = FilterServers(servers, minPlayers, minFps, false, excludedJobIds);
            if (candidates.Count == 0 && minPlayers > 1)
            {
                candidates = FilterServers(servers, 1, minFps, false, excludedJobIds);
            }
            if (candidates.Count == 0 && minFps > 0)
            {
                candidates = FilterServers(servers, 0, 0, false, excludedJobIds);
            }
            if (candidates.Count == 0)
            {
                return null;
            }

            candidates.Sort(delegate(GameServerEntry a, GameServerEntry b)
            {
                int fpsCmp = Math.Round(b.Fps, 1).CompareTo(Math.Round(a.Fps, 1));
                if (fpsCmp != 0) return fpsCmp;

                int distA = Math.Abs(a.Playing - 8);
                int distB = Math.Abs(b.Playing - 8);
                int popCmp = distA.CompareTo(distB);
                if (popCmp != 0) return popCmp;

                return b.Playing.CompareTo(a.Playing);
            });

            return candidates[0];
        }

        private static List<GameServerEntry> FilterServers(
            List<GameServerEntry> servers,
            int minPlayers,
            double minFps,
            bool requirePositivePing,
            HashSet<string> excludedJobIds)
        {
            List<GameServerEntry> list = new List<GameServerEntry>();
            for (int i = 0; i < servers.Count; i++)
            {
                GameServerEntry s = servers[i];
                if (s == null || string.IsNullOrEmpty(s.Id))
                {
                    continue;
                }
                if (excludedJobIds != null && excludedJobIds.Contains(s.Id))
                {
                    continue;
                }
                if (s.MaxPlayers > 0 && s.Playing >= s.MaxPlayers)
                {
                    continue;
                }
                if (requirePositivePing && s.Ping <= 0)
                {
                    continue;
                }
                if (s.Fps < minFps)
                {
                    continue;
                }
                if (s.Playing < minPlayers)
                {
                    continue;
                }
                list.Add(s);
            }
            return list;
        }

        public static string BuildDirectServerUri(string placeId, string jobId)
        {
            return string.Format(
                "roblox://experiences/start?placeId={0}&gameInstanceId={1}",
                placeId != null ? placeId.Trim() : string.Empty,
                jobId != null ? jobId.Trim() : string.Empty);
        }

        public static ActiveServerInfo ParseLatestRobloxLog()
        {
            string logsDir = Path.Combine(RobloxLocator.DefaultRobloxRoot, "logs");
            return ParseLatestRobloxLog(logsDir);
        }

        public static ActiveServerInfo ParseLatestRobloxLog(string logsDirectory)
        {
            ActiveServerInfo info = new ActiveServerInfo();
            if (string.IsNullOrEmpty(logsDirectory) || !Directory.Exists(logsDirectory))
            {
                return info;
            }

            FileInfo[] files;
            try
            {
                DirectoryInfo di = new DirectoryInfo(logsDirectory);
                files = di.GetFiles("*_Player_*_last.log");
            }
            catch
            {
                return info;
            }

            List<FileInfo> playerLogs = new List<FileInfo>();
            for (int i = 0; i < files.Length; i++)
            {
                if (files[i].Name.IndexOf("CrashHandler", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }
                playerLogs.Add(files[i]);
            }

            playerLogs.Sort(delegate(FileInfo a, FileInfo b)
            {
                return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
            });

            int maxLogsToCheck = Math.Min(playerLogs.Count, 3);
            for (int i = 0; i < maxLogsToCheck; i++)
            {
                ActiveServerInfo parsed = ParseSingleLogFile(playerLogs[i].FullName, playerLogs[i].Name);
                if (parsed.Found)
                {
                    return parsed;
                }
            }

            return info;
        }

        private static ActiveServerInfo ParseSingleLogFile(string fullPath, string fileName)
        {
            ActiveServerInfo info = new ActiveServerInfo();
            info.LogFileName = fileName;

            try
            {
                using (FileStream fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader reader = new StreamReader(fs, Encoding.UTF8))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        if (line.IndexOf("! Joining game '", StringComparison.Ordinal) >= 0)
                        {
                            Match jm = JoinGameRegex.Match(line);
                            if (jm.Success)
                            {
                                info.JobId = jm.Groups[1].Value;
                                info.PlaceId = jm.Groups[2].Value;
                                info.Found = true;
                            }
                        }
                        else if (line.IndexOf("UDMUX Address =", StringComparison.Ordinal) >= 0)
                        {
                            Match um = UdmuxRegex.Match(line);
                            if (um.Success)
                            {
                                info.ServerIp = um.Groups[1].Value;
                                info.ServerPort = um.Groups[2].Value;
                                info.Found = true;
                            }
                        }
                        else if (line.IndexOf("Connection accepted from ", StringComparison.Ordinal) >= 0)
                        {
                            Match cm = ConnAcceptedRegex.Match(line);
                            if (cm.Success)
                            {
                                info.ServerIp = cm.Groups[1].Value;
                                info.ServerPort = cm.Groups[2].Value;
                                info.Found = true;
                            }
                        }
                    }
                }
            }
            catch
            {
            }

            return info;
        }

        public static string ResolveIpRegion(string ip, int timeoutMs)
        {
            return ResolveIpGeo(ip, timeoutMs).DisplayLabel;
        }

        public static IpGeoResult ResolveIpGeo(string ip, int timeoutMs)
        {
            IpGeoResult empty = new IpGeoResult();
            if (string.IsNullOrEmpty(ip))
            {
                return empty;
            }

            lock (GeoLock)
            {
                IpGeoResult cached;
                if (GeoCache.TryGetValue(ip, out cached))
                {
                    return cached;
                }
            }

            IpGeoResult resolved = new IpGeoResult();
            resolved.DisplayLabel = ip;

            try
            {
                ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | SecurityProtocolType.Tls12;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(string.Format("https://ipinfo.io/{0}/json", Uri.EscapeDataString(ip)));
                req.Method = "GET";
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                req.UserAgent = "NanoBlox/1.0";

                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream stream = resp.GetResponseStream())
                using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string body = reader.ReadToEnd();
                    JavaScriptSerializer ser = new JavaScriptSerializer();
                    Dictionary<string, object> data = ser.Deserialize<Dictionary<string, object>>(body);
                    if (data != null)
                    {
                        resolved.City = GetString(data, "city");
                        resolved.Region = GetString(data, "region");
                        resolved.CountryCode = GetString(data, "country");

                        List<string> parts = new List<string>();
                        if (!string.IsNullOrEmpty(resolved.City)) parts.Add(resolved.City);
                        if (!string.IsNullOrEmpty(resolved.Region)) parts.Add(resolved.Region);
                        if (!string.IsNullOrEmpty(resolved.CountryCode)) parts.Add(resolved.CountryCode);

                        if (parts.Count > 0)
                        {
                            resolved.DisplayLabel = string.Join(", ", parts.ToArray());
                        }
                    }
                }
            }
            catch
            {
            }

            lock (GeoLock)
            {
                GeoCache[ip] = resolved;
            }
            return resolved;
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                return val.ToString();
            }
            return string.Empty;
        }

        private static int GetInt(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                try { return Convert.ToInt32(val); } catch { }
            }
            return 0;
        }

        private static double GetDouble(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                try { return Convert.ToDouble(val); } catch { }
            }
            return 0.0;
        }
    }
}
