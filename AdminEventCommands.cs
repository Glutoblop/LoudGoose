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
        [SlashCommand("set_twitch_notification", "Add notification for this twitch channel going live.", runMode: RunMode.Async)]
        public async Task SetTwitchNotification(string twitchChannelName, string customDescription = "")
        {
            await DeferAsync(true);

            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel)
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in Text Channel.";
                });
                return;
            }

            TwitchLiveService twitchService = _Services.GetRequiredService<TwitchLiveService>();
            await twitchService.AddTwitchChannel(channel.Id, twitchChannelName, Context.Guild.Id, customDescription);

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"When {twitchChannelName} goes live, a notification will be put in {textChannel.Mention}.";
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("list_twitch_notification", "List all configured TwitchChannels inside this DiscordChannel.", runMode: RunMode.Async)]
        public async Task ListTwitchNotification()
        {
            await DeferAsync(true);

            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel)
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in Text Channel.";
                });
                return;
            }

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
                    if (guildData.Channels.TryGetValue(channel.Id, out TwitchAnouncementData? channelData))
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
                    properties.Content = $"No TwitchChannels configured for {textChannel.Mention}";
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
        public async Task GetTwitchData(string twitchChannelName)
        {
            await DeferAsync(true);

            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel)
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in Text Channel.";
                });
                return;
            }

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

            if (!guildData.Channels.TryGetValue(channel.Id, out TwitchAnouncementData? channelData))
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"{twitchChannelName} is not added.";
                });
                return;
            }

            var content = $"# {twitchChannelName}\n";
            content += $"```{channelData.DescriptionOverride}```";

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = content;
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("remove_twitch_notification", "Remove twitch username notification from this channel.", runMode: RunMode.Async)]
        public async Task RemoveTwitchNotification(string twitchChannelName)
        {
            await DeferAsync(true);

            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel)
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in Text Channel.";
                });
                return;
            }

            var guildId = Context.Guild.Id;
            var channelId = channel.Id;

            TwitchConfigData config = await TwitchConfigData.GetOrCreate(_Services, twitchChannelName);

            if (config.Guilds.ContainsKey(guildId))
            {
                if (config.Guilds[guildId].Channels.ContainsKey(channelId))
                {
                    TwitchAnouncementData channelData = config.Guilds[guildId].Channels[channelId];

                    foreach (ulong msgId in channelData.Messages)
                    {
                        var msg = await textChannel.GetMessageAsync(msgId);
                        if (msg == null) continue;
                        await msg.DeleteAsync();
                    }

                    config.Guilds[guildId].Channels.Remove(channelId);
                    await TwitchConfigData.Update(_Services, config);

                }
            }

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"{twitchChannelName} removed notification from {textChannel.Mention}.";
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("remove_all_twitch_notifications", "Remove twitch username notification from this channel.", runMode: RunMode.Async)]
        public async Task RemoveAllTwitchNotification()
        {
            await DeferAsync(true);

            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel)
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in Text Channel.";
                });
                return;
            }

            var guildId = Context.Guild.Id;
            var channelId = channel.Id;

            var db = _Services.GetRequiredService<IDatabase>();

            List<TwitchConfigData> configs = new();
            await db.GetAllAsync<TwitchConfigData>($"TwitchStreamers", (path, data) =>
            {
                configs.Add(data);
                return false;
            });

            foreach (var config in configs)
            {
                if (config.Guilds.ContainsKey(guildId))
                {
                    if (config.Guilds[guildId].Channels.ContainsKey(channelId))
                    {
                        TwitchAnouncementData channelData = config.Guilds[guildId].Channels[channelId];

                        foreach (ulong msgId in channelData.Messages)
                        {
                            var msg = await textChannel.GetMessageAsync(msgId);
                            if (msg == null) continue;
                            await msg.DeleteAsync();
                        }

                        config.Guilds[guildId].Channels.Remove(channelId);
                        await TwitchConfigData.Update(_Services, config);
                    }
                }
            }

            TwitchLiveService twitchService = _Services.GetRequiredService<TwitchLiveService>();
            twitchService.Start();

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"Removed all notifications from {textChannel.Mention}.";
            });
        }


        #region CATEGORY RESTRICTION

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("add_twitch_category_restriction", "Only show notifications in this channel if containing category name.", runMode: RunMode.Async)]
        public async Task RestrictCategoryName(string categoryName)
        {
            await DeferAsync(true);
            categoryName = categoryName.ToLowerInvariant();

            var db = _Services.GetRequiredService<IDatabase>();

            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel || !await TwitchConfigData.IsConfiguredOn(_Services, channel))
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in configured Text Channel.";
                });
                return;
            }

            var categoryData = await CategoryData.Add(_Services, textChannel, categoryName);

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
                properties.Content = $"Notifications inside {textChannel.Mention} will only appear if being streamed under the categories:\n{categories}";
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("list_twitch_category_restriction", "Show the category restrictions for this given channel.", runMode: RunMode.Async)]
        public async Task ListRestrictCategoryName()
        {
            await DeferAsync(true);

            var db = _Services.GetRequiredService<IDatabase>();
            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel || !await TwitchConfigData.IsConfiguredOn(_Services, channel))
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in configured Text Channel.";
                });
                return;
            }

            var categoryData = await CategoryData.GetOrCreate(_Services, textChannel);

            var categories = "";
            for (int i = categoryData.SupportedCategories.Count - 1; i >= 0; i--)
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
                properties.Content = $"Notifications inside {textChannel.Mention} will only appear if being streamed under the categories:\n{categories}";
            });
        }

        [DefaultMemberPermissions(GuildPermission.Administrator)]
        [SlashCommand("remove_twitch_game_restriction", "Only show notifications in this channel if containing Game name.", runMode: RunMode.Async)]
        public async Task RemoveRestrictCategoryName(string gameName)
        {
            await DeferAsync(true);
            gameName = gameName.ToLowerInvariant();

            var db = _Services.GetRequiredService<IDatabase>();
            IChannel channel = await Context.Client.GetChannelAsync(Context.Interaction.ChannelId.Value);
            if (channel is not ITextChannel textChannel || !await TwitchConfigData.IsConfiguredOn(_Services, channel))
            {
                await ModifyOriginalResponseAsync(properties =>
                {
                    properties.Content = $"Can only use command in configured Text Channel.";
                });
                return;
            }

            var categoryData = await CategoryData.GetOrCreate(_Services, textChannel);

            bool removed = false;

            for (int i = categoryData.SupportedCategories.Count - 1; i >= 0; i--)
            {
                if (categoryData.SupportedCategories[i] == gameName)
                {
                    categoryData.SupportedCategories.RemoveAt(i);
                    removed = true;
                    break;
                }
            }

            var content = "";

            if (removed)
            {
                content = $"Failed, could not remove category name: {gameName}\n";
            }
            else
            {
                content = $"Success, removed category name: {gameName}\n";
            }


            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = content;
            });
        }

        #endregion

    }
}
