using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace DoomsLauncher.Services
{
    public sealed class FabricGameVersion
    {
        [JsonProperty("version")]
        public string Version { get; set; }
        [JsonProperty("stable")]
        public bool Stable { get; set; }
        public override string ToString() { return Version; }
    }

    public sealed class FabricLoaderVersion
    {
        [JsonProperty("loader")]
        public FabricLoaderItem Loader { get; set; }
        public override string ToString() { return Loader == null ? "" : Loader.Version; }
    }

    public sealed class FabricLoaderItem
    {
        [JsonProperty("version")]
        public string Version { get; set; }
        [JsonProperty("stable")]
        public bool Stable { get; set; }
    }

    internal sealed class FabricInstallerVersion
    {
        [JsonProperty("version")]
        public string Version { get; set; }
        [JsonProperty("stable")]
        public bool Stable { get; set; }
    }

    public sealed class FabricMetaClient
    {
        private readonly HttpClient _http;
        private const string BaseUrl = "https://meta.fabricmc.net/v2";

        public FabricMetaClient(HttpClient http)
        {
            _http = http;
            _http.Timeout = TimeSpan.FromSeconds(35);
        }

        public async Task<List<FabricGameVersion>> GetGameVersionsAsync()
        {
            string json = await _http.GetStringAsync(BaseUrl + "/versions/game");
            List<FabricGameVersion> versions = JsonConvert.DeserializeObject<List<FabricGameVersion>>(json);
            return versions ?? new List<FabricGameVersion>();
        }

        public async Task<List<FabricLoaderVersion>> GetLoaderVersionsAsync(string gameVersion)
        {
            string url = BaseUrl + "/versions/loader/" + Uri.EscapeDataString(gameVersion);
            string json = await _http.GetStringAsync(url);
            List<FabricLoaderVersion> versions = JsonConvert.DeserializeObject<List<FabricLoaderVersion>>(json);
            return (versions ?? new List<FabricLoaderVersion>()).Where(v => v.Loader != null && !string.IsNullOrWhiteSpace(v.Loader.Version)).ToList();
        }

        public async Task<string> DownloadInstallerAsync(string destination)
        {
            string json = await _http.GetStringAsync(BaseUrl + "/versions/installer");
            List<FabricInstallerVersion> versions = JsonConvert.DeserializeObject<List<FabricInstallerVersion>>(json);
            FabricInstallerVersion latest = (versions ?? new List<FabricInstallerVersion>()).FirstOrDefault(v => v.Stable)
                ?? (versions ?? new List<FabricInstallerVersion>()).FirstOrDefault();
            if (latest == null || string.IsNullOrWhiteSpace(latest.Version))
                throw new InvalidOperationException("Fabric не вернул версию установщика.");

            string url = "https://maven.fabricmc.net/net/fabricmc/fabric-installer/" + latest.Version + "/fabric-installer-" + latest.Version + ".jar";
            byte[] data = await _http.GetByteArrayAsync(url);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(destination));
            System.IO.File.WriteAllBytes(destination, data);
            return latest.Version;
        }
    }
}
