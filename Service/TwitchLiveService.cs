using LoudGoose.Core.Interfaces;
using LoudGoose.Data;
using LoudGoose.TwitchLive;
using Microsoft.Extensions.DependencyInjection;
using TwitchLib.Api.Services.Events.LiveStreamMonitor;
using Stream = TwitchLib.Api.Helix.Models.Streams.GetStreams.Stream;

namespace LoudGoose.Service
{
    public class TwitchLiveService
    {
        private readonly IServiceProvider _Services;

        private LiveMonitor _LiveMonitor;

        public TwitchLiveService(IServiceProvider services)
        {
            _Services = services;
        }

        public void Start(string clientId, string accessToken)
        {
            _LiveMonitor = new LiveMonitor(clientId, accessToken);

            _LiveMonitor.OnStreamOnline += LiveMonitorOnOnStreamOnline;
            _LiveMonitor.OnStreamOffline += _LiveMonitor_OnStreamOffline;

            _LiveMonitor.Start();
        }

        public async Task AddTwitchChannel(ulong discordChannelId, string twitchChannelName, ulong guildId, string customDescription)
        {
            var db = _Services.GetRequiredService<IDatabase>();
            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchChannelName);

            config.Guilds.TryAdd(guildId, new TwitchGuildData());
            config.Guilds[guildId].Channels.TryAdd(discordChannelId, new TwitchChannelData()
            {
                CustomDescription = customDescription
            });
            await TwitchConfigData.Update(_Services, config);

            var userNames = new List<string>();
            await db.GetAllAsync<TwitchConfigData>("TwitchStreamers", (path, data) =>
            {
                userNames.Add(data.TwitchChannelName);
                return false;
            });

            _LiveMonitor.Start(userNames.ToArray());
        }

        private void LiveMonitorOnOnStreamOnline(OnStreamOnlineArgs obj)
        {
            Stream? streamData = obj.Stream;
            Task.Run(() => Task_StreamOnline(streamData.UserName));
        }

        private async Task Task_StreamOnline(string twitchUsername)
        {
            TwitchConfigData channels = await TwitchConfigData.GetOrCreate(_Services, twitchUsername);
        }

        private void _LiveMonitor_OnStreamOffline(OnStreamOfflineArgs obj)
        {
            Stream? streamData = obj.Stream;
        }
    }
}
