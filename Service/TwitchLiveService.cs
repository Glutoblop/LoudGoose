using Discord;
using Discord.WebSocket;
using LoudGoose.Core.Interfaces;
using LoudGoose.Data;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using TwitchLib.Api;
using TwitchLib.Api.Helix.Models.Users.GetUsers;
using TwitchLib.Api.Services;
using TwitchLib.Api.Services.Events;
using TwitchLib.Api.Services.Events.LiveStreamMonitor;
using TwitchStream = TwitchLib.Api.Helix.Models.Streams.GetStreams.Stream;

namespace LoudGoose.Service
{
    public class TwitchLiveService
    {
        private class AuthResponse
        {
            public string access_token;
        }

        private readonly IServiceProvider _Services;

        private string _ClientId;
        private string _Secret;
        private string _AccessToken;

        private LiveStreamMonitorService _Monitor;
        private TwitchAPI _API;

        private List<TwitchConfigData> _Configs = new();

        public TwitchLiveService(IServiceProvider services)
        {
            _Services = services;
        }

        public async Task Init(string clientId, string secret)
        {
            _ClientId = clientId;
            _Secret = secret;
        }

        public async Task<List<User>> GetUserFromName(List<string> twitchUserName)
        {
            GetUsersResponse? userResponse = await _API.Helix.Users.GetUsersAsync(null, twitchUserName, _AccessToken);
            return userResponse.Users.ToList();
        }

        public async Task RefreshAuthToken()
        {
            if (_Monitor != null)
            {
                _Monitor.Stop();
                _Monitor = null;
            }

            var url = "https://id.twitch.tv/oauth2/token?" + $"client_id={_ClientId}&client_secret={_Secret}&grant_type=client_credentials";

            var values = new Dictionary<string, string>
              {
                  { "client_id", _ClientId },
                  { "client_secret", _Secret },
                  { "grant_type", "client_credentials" }
              };

            var content = new FormUrlEncodedContent(values);

            using var client = new HttpClient();
            var request = client.PostAsync(url, content);
            var response = await request;

            if (response.StatusCode == System.Net.HttpStatusCode.OK)
            {
                try
                {
                    var responseJson = await response.Content.ReadAsStringAsync();

                    var jsonAuth = JsonConvert.DeserializeObject<AuthResponse>(responseJson);
                    _AccessToken = jsonAuth.access_token;

                    _API = new TwitchAPI
                    {
                        Settings =
                        {
                            ClientId = _ClientId,
                            AccessToken = _AccessToken
                        }
                    };

                    _Monitor = new LiveStreamMonitorService(_API, 30, 100);

                    _Monitor.OnStreamOnline += Monitor_OnStreamOnline;
                    _Monitor.OnStreamUpdate += GetMonitor_OnStreamUpdated;
                    _Monitor.OnStreamOffline += Monitor_OnStreamOffline;

                    _Monitor.OnServiceStarted += Monitor_OnServiceStarted;
                    _Monitor.OnChannelsSet += Monitor_OnChannelsSet;
                }
                catch (Exception e)
                {
                    _Services.GetRequiredService<ILogger>()?.Log($"TWITCH AUTH FAILED");
                }
            }
        }

        public void Start()
        {
            Restart();
        }

        private async void Restart()
        {
            if (_Monitor == null)
            {
                Console.WriteLine("Monitor is null, likely twitch auth issue");
                return;
            }

            if (_Monitor.Enabled)
            {
                _Monitor.Stop();
            }

            var db = _Services.GetRequiredService<IDatabase>();
            _Configs = new();
            await db.GetAllAsync<TwitchConfigData>("TwitchStreamers", (path, data) =>
            {
                _Configs.Add(data);
                return false;
            });

            if (_Configs.Count == 0)
            {
                return;
            }

            List<string> ids = _Configs.Select(s => s.TwitchId).ToList();
            _Monitor.SetChannelsById(ids);

            _Monitor.Start();
        }

        public async Task AddTwitchChannel(ulong discordChannelId, string twitchChannelName, ulong guildId, string customDescription)
        {
            var db = _Services.GetRequiredService<IDatabase>();
            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchChannelName);

            if (!config.Guilds.ContainsKey(guildId))
            {
                config.Guilds.Add(guildId, new TwitchGuildData()
                {
                    GuildId = guildId
                });
            }

            if (config.Guilds[guildId].Channels.ContainsKey(discordChannelId))
            {
                config.Guilds[guildId].Channels[discordChannelId].DescriptionOverride = customDescription;
            }
            else
            {
                config.Guilds[guildId].Channels.Add(discordChannelId, new TwitchAnouncementData()
                {
                    DescriptionOverride = customDescription
                });
            }
            await TwitchConfigData.Update(_Services, config);

            Restart();
        }

        private void Monitor_OnStreamOnline(object? sender, OnStreamOnlineArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamOnline: {e.Stream.UserName}");

            TwitchStream streamData = e.Stream;
            Task.Run(() => Task_StreamOnline(streamData));
        }

        private void GetMonitor_OnStreamUpdated(object? sender, OnStreamUpdateArgs e)
        {
            Console.WriteLine($"GetMonitor_OnStreamUpdated: {e.Stream.UserName}");

            TwitchStream streamData = e.Stream;
            Task.Run(() => Task_StreamOnline(streamData));
        }

        private void Monitor_OnStreamOffline(object? sender, OnStreamOfflineArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamOffline: {e.Stream.UserName}");
            TwitchLib.Api.Helix.Models.Streams.GetStreams.Stream? streamData = e.Stream;
            Task.Run(() => Task_StreamOffline(streamData));
        }

        private void Monitor_OnChannelsSet(object? sender, OnChannelsSetArgs e)
        {
            string channels = _Configs.Aggregate("", (current, config) => current + $"* {config.TwitchChannelName} [{config.TwitchId}]\n");
            Console.WriteLine($"Monitor_OnChannelsSet:\n{channels}");
        }

        private void Monitor_OnServiceStarted(object? sender, OnServiceStartedArgs e)
        {
            Console.WriteLine($"Monitor_OnServiceStarted");

            var streams = _Monitor.LiveStreams.Select(s => s.Value).ToList();
            Task.Run(async () => await Task_CatchupOnlineCheck(streams));
        }

        private async Task Task_CatchupOnlineCheck(List<TwitchStream> twitchUserNames)
        {
            foreach (var user in twitchUserNames)
            {
                await Task_StreamOnline(user);
            }
        }

        private async Task Task_StreamOnline(TwitchStream twitchStream)
        {
            var twitchUsername = twitchStream.UserName;

            try
            {
                DiscordSocketClient socketClient = _Services.GetRequiredService<DiscordSocketClient>();
                IDiscordClient client = socketClient as IDiscordClient;
                if (client == null)
                {
                    Console.WriteLine($"{twitchStream} failed because client is null.");
                    return;
                }

                TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchUsername);

                //Check each guild.
                foreach (KeyValuePair<ulong, TwitchGuildData> guildConfig in config.Guilds)
                {
                    ulong guildId = guildConfig.Key;
                    var guild = await client.GetGuildAsync(guildId);
                    if (guild == null)
                    {
                        Console.WriteLine($"StreamOnline - Guild {guildId} missing.");
                        continue;
                    }

                    TwitchGuildData guildData = guildConfig.Value;

                    //Check the channels of this guild that have been configured for a message.
                    foreach (KeyValuePair<ulong, TwitchAnouncementData> channelConfig in guildData.Channels)
                    {
                        ulong channelId = channelConfig.Key;
                        ITextChannel? channel = await guild.GetChannelAsync(channelId) as ITextChannel;
                        if (channel == null)
                        {
                            Console.WriteLine($"StreamOnline - Channel {channelId} not found.");
                            continue;
                        }

                        TwitchAnouncementData channelData = channelConfig.Value;

                        //Before checking to resend the message, make sure the stream coming online has a valid category
                        var categoryData = await CategoryData.GetOrCreate(_Services, channel);
                        var playedGame = twitchStream.GameName.ToLowerInvariant();
                        //If there are no configured games, then let everything through, otherwise the game title has to be in the list to announce the stream.
                        if (categoryData.SupportedCategories.Count != 0 && !categoryData.SupportedCategories.Contains(playedGame))
                        {
                            Console.WriteLine($"Dofus Category not set - {playedGame} instead.");

                            await Task_StreamOffline(twitchStream);
                            return;
                        }

                        bool resendMessage = true;
                        IMessage? msg = null;

                        for (int i = channelData.Messages.Count - 1; i >= 0; i--)
                        {
                            ulong msgId = channelData.Messages[i];
                            msg = await channel.GetMessageAsync(msgId);
                            if (msg == null)
                            {
                                //Remove messages that dont exist
                                channelData.Messages.RemoveAt(i);
                                continue;
                            }

                            //If there is only 1 message left, and it exists, then you don't need to resend the message again.
                            if (i == channelData.Messages.Count - 1)
                            {
                                resendMessage = false;
                                break;
                            }

                            await msg.DeleteAsync();
                            msg = null;
                        }

                        var description = twitchStream.Title;
                        if (!string.IsNullOrEmpty(channelData.DescriptionOverride))
                        {
                            description = channelData.DescriptionOverride;
                        }

                        //The content that the next message content COULD be.
                        var nextMsgContent = $"{description}\nhttps://twitch.tv/{twitchUsername}";

                        if (resendMessage)
                        {
                            config.Guilds[guildId].Channels[channelId].Messages.Clear();

                            try
                            {
                                var msgSent = await channel.SendMessageAsync(
                                nextMsgContent
                            );
                                config.Guilds[guildId].Channels[channelId].Messages.Add(msgSent.Id);
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"Resent message failure: {ex}");
                            }
                        }
                        //Update message instead
                        else if (msg is IUserMessage userMessage && userMessage != null)
                        {
                            //If the description isn't the same, then refresh the data + message.
                            if (nextMsgContent != msg.Content)
                            {
                                try
                                {
                                    //Don't update here, it gets updated below and that would cause double updates. 

                                    await userMessage.ModifyAsync(s =>
                                    {
                                        s.Content = nextMsgContent;
                                    });
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Update msg failure - {ex}");
                                }
                            }
                        }

                        await TwitchConfigData.Update(_Services, config);
                    }
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
            }
        }

        private async Task Task_StreamOffline(TwitchStream twitchStream)
        {
            string twitchUsername = twitchStream.UserName;

            DiscordSocketClient client = _Services.GetRequiredService<DiscordSocketClient>();

            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchUsername);

            foreach (KeyValuePair<ulong, TwitchGuildData> guildConfig in config.Guilds)
            {
                ulong guildId = guildConfig.Key;
                SocketGuild? guild = client.GetGuild(guildId);
                if (guild == null) continue;

                TwitchGuildData guildData = guildConfig.Value;

                foreach (KeyValuePair<ulong, TwitchAnouncementData> channelConfig in guildData.Channels)
                {
                    ulong channelId = channelConfig.Key;
                    ITextChannel? channel = guild.GetChannel(channelId) as ITextChannel;
                    if (channel == null) continue;

                    TwitchAnouncementData channelData = channelConfig.Value;

                    foreach (ulong msgId in channelData.Messages)
                    {
                        var msg = await channel.GetMessageAsync(msgId);
                        if (msg == null) continue;
                        await msg.DeleteAsync();
                    }

                    config.Guilds[guildId].Channels[channelId].Messages.Clear();
                    await TwitchConfigData.Update(_Services, config);
                }
            }
        }
    }
}
