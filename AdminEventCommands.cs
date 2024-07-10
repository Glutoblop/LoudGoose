using Discord;
using Discord.Interactions;
using LoudGoose.Data;
using LoudGoose.Service;
using Microsoft.Extensions.DependencyInjection;

namespace LoudGoose
{
    [RequireContext(ContextType.Guild)]
    public class AdminEventCommands : InteractionModuleBase<InteractionContext>
    {
        private readonly IServiceProvider _Services;

        public AdminEventCommands(IServiceProvider services)
        {
            _Services = services;
        }

        [EnabledInDm(false)]
        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("add_twitch_notification", "Add notification for this twitch channel going live.", runMode: RunMode.Async)]
        public async Task AddTwitchNotification(ITextChannel channel, string twitchChannelName, string customDescription)
        {
            await DeferAsync(true);

            TwitchLiveService twitchService = _Services.GetRequiredService<TwitchLiveService>();
            await twitchService.AddTwitchChannel(channel.Id, twitchChannelName, Context.Guild.Id, customDescription);

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"When {twitchChannelName} goes live, a notification will be put in {channel.Mention}.";
            });
        }

        [EnabledInDm(false)]
        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("remove_twitch_notification", "Remove twitch username notification from this channel.", runMode: RunMode.Async)]
        public async Task RemoveTwitchNotification(ITextChannel channel, string twitchChannelName)
        {
            await DeferAsync(true);

            var guildId = Context.Guild.Id;
            var channelId = channel.Id;

            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchChannelName);

            if (config.Guilds.ContainsKey(guildId))
            {
                if (config.Guilds[guildId].Channels.ContainsKey(channelId))
                {
                    TwitchChannelData channelData = config.Guilds[guildId].Channels[channelId];

                    foreach (ulong msgId in channelData.Messages)
                    {
                        var msg = await channel.GetMessageAsync(msgId);
                        if(msg == null) continue;
                        await msg.DeleteAsync();
                    }

                    config.Guilds[guildId].Channels.Remove(channelId);
                    await TwitchConfigData.Update(_Services, config);

                }
            }

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"{twitchChannelName} removed notification from {channel.Mention}.";
            });
        }
    }
}
