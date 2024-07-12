using Discord;
using Discord.WebSocket;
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

        public void Init(string clientId, string accessToken)
        {
            _LiveMonitor = new LiveMonitor(clientId, accessToken);

            _LiveMonitor.OnStreamOnline += LiveMonitorOnOnStreamOnline;
            _LiveMonitor.OnStreamOffline += _LiveMonitor_OnStreamOffline;
        }

        public async Task Start()
        {
            var db = _Services.GetRequiredService<IDatabase>();
            var userNames = new List<string>();
            await db.GetAllAsync<TwitchConfigData>("TwitchStreamers", (path, data) =>
            {
                userNames.Add(data.TwitchChannelName);
                return false;
            });

            _LiveMonitor.Start(userNames.ToArray());
        }

        public async Task AddTwitchChannel(ulong discordChannelId, string twitchChannelName, ulong guildId, string customDescription)
        {
            var db = _Services.GetRequiredService<IDatabase>();
            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchChannelName);

            config.Guilds.TryAdd(guildId, new TwitchGuildData()
            {
                GuildId = guildId
            });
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
            DiscordSocketClient client = _Services.GetRequiredService<DiscordSocketClient>();

            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchUsername);

            foreach (KeyValuePair<ulong, TwitchGuildData> guildConfig in config.Guilds)
            {
                ulong guildId = guildConfig.Key;
                SocketGuild? guild = client.GetGuild(guildId);
                if (guild == null) continue;

                TwitchGuildData guildData = guildConfig.Value;

                foreach (KeyValuePair<ulong, TwitchChannelData> channelConfig in guildData.Channels)
                {
                    ulong channelId = channelConfig.Key;
                    ITextChannel? channel = guild.GetChannel(channelId) as ITextChannel;
                    if (channel == null) continue;

                    TwitchChannelData channelData = channelConfig.Value;

                    foreach (ulong msgId in channelData.Messages)
                    {
                        var msg = await channel.GetMessageAsync(msgId);
                        if(msg == null) continue;
                        await msg.DeleteAsync();
                    }
                    config.Guilds[guildId].Channels[channelId].Messages.Clear();
                    
                    var msgSent = await channel.SendMessageAsync(
                        $"{channelData.CustomDescription}\nhttps://twitch.tv/{twitchUsername}"
                    );
                    config.Guilds[guildId].Channels[channelId].Messages.Add(msgSent.Id);
                    await TwitchConfigData.Update(_Services, config);
                }
            }

        }

        private void _LiveMonitor_OnStreamOffline(OnStreamOfflineArgs obj)
        {
            Stream? streamData = obj.Stream;
            Task.Run(() => Task_StreamOffline(streamData.UserName));
        }

        private async Task Task_StreamOffline(string twitchUsername)
        {
            DiscordSocketClient client = _Services.GetRequiredService<DiscordSocketClient>();

            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchUsername);

            foreach (KeyValuePair<ulong, TwitchGuildData> guildConfig in config.Guilds)
            {
                ulong guildId = guildConfig.Key;
                SocketGuild? guild = client.GetGuild(guildId);
                if (guild == null) continue;

                TwitchGuildData guildData = guildConfig.Value;

                foreach (KeyValuePair<ulong, TwitchChannelData> channelConfig in guildData.Channels)
                {
                    ulong channelId = channelConfig.Key;
                    ITextChannel? channel = guild.GetChannel(channelId) as ITextChannel;
                    if (channel == null) continue;

                    TwitchChannelData channelData = channelConfig.Value;

                    foreach (ulong msgId in channelData.Messages)
                    {
                        var msg = await channel.GetMessageAsync(msgId);
                        if(msg == null) continue;
                        await msg.DeleteAsync();
                    }
                }
            }
        }
    }
}
