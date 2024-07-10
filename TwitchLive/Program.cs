

using LoudGoose.TwitchLive;
using Newtonsoft.Json;

ConfigData? config = JsonConvert.DeserializeObject<ConfigData>(File.ReadAllText("config.json"));

var liveMonitor = new LiveMonitor(config.ClientId, config.AccessToken);

await liveMonitor.ConfigLiveMonitorAsync();