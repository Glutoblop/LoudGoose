using Discord;
using Discord.Interactions;
using LoudGoose.Core.Interfaces;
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
        [SlashCommand("add_twitch_channel", "Add notification for this twitch channel going live.", runMode: RunMode.Async)]
        public async Task AddTwitchChannel(ITextChannel channel, string twitchUsername, string customDescription)
        {
            await DeferAsync(true);

            TwitchLiveService twitchService = _Services.GetRequiredService<TwitchLiveService>();
            await twitchService.AddTwitchChannel(channel.Id, twitchUsername, Context.Guild.Id, customDescription);

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"When {twitchUsername} goes live, a notification will be put in {channel.Mention}.";
            });
        }
    }
}
