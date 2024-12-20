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

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("add_twitch_category_restriction", "Only show notifications in this channel if containing category name.", runMode: RunMode.Async)]
        public async Task RestrictCategoryName(ITextChannel channel, string categoryName)
        {
            await DeferAsync(true);

            var db = _Services.GetRequiredService<IDatabase>();

            var categoryData = await db.GetAsync<CategoryData>($"SupportedCategories/{channel.Id}");

            if (categoryData == null)
            {
                categoryData = new CategoryData();
                categoryData.ChannelId = channel.Id;
                categoryData.SupportedCategories = new();
            }

            if (!categoryData.SupportedCategories.Contains(categoryName))
            {
                categoryData.SupportedCategories.Add(categoryName);
            }

            var categories = "";
            for (int i = 0; i < categoryData.SupportedCategories.Count; i++)
            {
                categories += $"* {categoryData.SupportedCategories[i]}";
                if (i != categoryData.SupportedCategories.Count - 1)
                {
                    categories += "\n";
                }
            }

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"Notifications inside {channel.Mention} will only appear if being streamed under the categories:\n{categories}";
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("list_twitch_category_restriction", "Only show notifications in this channel if containing category name.", runMode: RunMode.Async)]
        public async Task ListRestrictCategoryName(ITextChannel channel, string categoryName)
        {
            await DeferAsync(true);

            var db = _Services.GetRequiredService<IDatabase>();

            var categoryData = await db.GetAsync<CategoryData>($"SupportedCategories/{channel.Id}");

            if (categoryData == null)
            {
                categoryData = new CategoryData();
                categoryData.ChannelId = channel.Id;
                categoryData.SupportedCategories = new();
            }

            if (!categoryData.SupportedCategories.Contains(categoryName))
            {
                categoryData.SupportedCategories.Add(categoryName);
            }

            var categories = "";
            for (int i = 0; i < categoryData.SupportedCategories.Count; i++)
            {
                categories += $"* {categoryData.SupportedCategories[i]}";
                if (i != categoryData.SupportedCategories.Count - 1)
                {
                    categories += "\n";
                }
            }

            await db.PutAsync($"SupportedCategories/{channel.Id}", categoryData);

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"Notifications inside {channel.Mention} will only appear if being streamed under the categories:\n{categories}";
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("list_twitch_notification", "List all configured TwitchChannels inside this DiscordChannel.", runMode: RunMode.Async)]
        public async Task ListTwitchNotification(ITextChannel channel)
        {
            await DeferAsync(true);

            var db = _Services.GetRequiredService<IDatabase>();

            List<TwitchConfigData> configs = new List<TwitchConfigData>();
            await db.GetAllAsync<TwitchConfigData>("TwitchStreamers", (path, data) =>
            {
                configs.Add(data);
                return false;
            });

            for (int i = configs.Count - 1; i >= 0; i--)
            {
                var config = configs[i];

                if (config.Guilds.TryGetValue(Context.Guild.Id, out TwitchGuildData? guildData))
                {
                    if (guildData.Channels.TryGetValue(channel.Id, out TwitchChannelData? channelData))
                    {
                        continue;
                    }
                }

                configs.RemoveAt(i);
            }

            if (!configs.Any())
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"No TwitchChannels configured for {channel.Mention}";
                });
                return;
            }

            string content = "Streamers:\n\n";

            for (int i = 0; i < configs.Count; i++)
            {
                if (configs[i].Guilds.Any(s => s.Key == Context.Guild.Id))
                {
                    content += $"* {configs[i].TwitchChannelName}\n";
                }
            }

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = content;
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("get_twitch_notification", "Get info about twitch notification of TwitchChannel inside a DiscordChannel.", runMode: RunMode.Async)]
        public async Task GetTwitchData(ITextChannel channel, string twitchChannelName)
        {
            await DeferAsync(true);

            var db = _Services.GetRequiredService<IDatabase>();

            TwitchConfigData config = null;
            await db.GetAllAsync<TwitchConfigData>("TwitchStreamers", (path, data) =>
            {
                if (data.TwitchChannelName.ToLower().Equals(twitchChannelName.ToLower()))
                {
                    config = data;
                    return true;
                }
                return false;
            });

            if (config == null)
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"{twitchChannelName} is not added.";
                });
                return;
            }

            if (!config.Guilds.TryGetValue(Context.Guild.Id, out TwitchGuildData? guildData))
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"{twitchChannelName} is not added.";
                });
                return;
            }

            if (!guildData.Channels.TryGetValue(channel.Id, out TwitchChannelData? channelData))
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"{twitchChannelName} is not added.";
                });
                return;
            }

            var content = $"# {twitchChannelName}\n";
            content += $"```{channelData.CustomDescription}```";

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = content;
            });
        }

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
                        if (msg == null) continue;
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
