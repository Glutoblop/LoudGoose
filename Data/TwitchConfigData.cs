using LoudGoose.Core.Interfaces;
using LoudGoose.Service;
using Microsoft.Extensions.DependencyInjection;

namespace LoudGoose.Data
{
    //Each TwitchUserName can have multiple Guilds
    //Each Guild can have multiple channels
    //Each Channel can have multiple messages


    public class TwitchConfigData
    {

        /// <summary>The username of this twitch streamer</summary>
        public string TwitchChannelName { get; set; }

        /// <summary>The ID that the username gets converted to.</summary>
        public string TwitchId { get; set; }

        public Dictionary<ulong, TwitchGuildData> Guilds { get; set; } = new();

        public static async Task<TwitchConfigData> GetOrCreate(IServiceProvider services, string twitchUserName)
        {
            var twitchService = services.GetRequiredService<TwitchLiveService>();
            var twitchUser = (await twitchService.GetUserFromName(new List<string>(){twitchUserName})).First();

            var db = services.GetRequiredService<IDatabase>();
            TwitchConfigData twitchConfig = await db.GetAsync<TwitchConfigData>($"TwitchStreamers/{twitchUser.Id}");
            if (twitchConfig == null)
            {
                twitchConfig = new TwitchConfigData();
                twitchConfig.TwitchId = twitchUser.Id;
                twitchConfig.TwitchChannelName = twitchUser.Login;

                await db.PutAsync($"TwitchStreamers/{twitchUser.Id}", twitchConfig);
            }
            return twitchConfig;
        }

        public static async Task<TwitchConfigData> Update(IServiceProvider services, TwitchConfigData data)
        {
            var db = services.GetRequiredService<IDatabase>();

            int channels = data.Guilds.Sum(s => s.Value.Channels.Count);
            if (channels == 0)
            {
                await db.DeleteAsync($"TwitchStreamers/{data.TwitchId}");
                return data;
            }

            await db.PutAsync($"TwitchStreamers/{data.TwitchId}", data);
            return data;
        }
    }

    public class TwitchGuildData
    {
        public ulong GuildId { get; set; }

        public Dictionary<ulong, TwitchChannelData> Channels { get; set; } = new();
    }

    public class TwitchChannelData
    {
        /// <summary>The message to send when they go live.</summary>
        public string CustomDescription { get; set; }

        public List<ulong> Messages { get; set; } = new();
    }
}
