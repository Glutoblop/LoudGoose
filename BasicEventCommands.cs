using Discord.Interactions;

namespace LoudGoose
{
    [RequireContext(ContextType.Guild)]
    public class BasicEventCommands : InteractionModuleBase<InteractionContext>
    {
        private readonly IServiceProvider _Services;

        public BasicEventCommands(IServiceProvider services)
        {
            _Services = services;
        }

        //[EnabledInDm(false)]
        //[SlashCommand("start_giveaway", "Starts a giveaway", runMode: RunMode.Async)]
        //public async Task StartGiveaway(
        //    [Summary("Use engagement data in Discord, from here until now as random weighting.")] DateOnly? startDate = null
        //    )
        //{
        //    await DeferAsync(true);
        //
        //    var db = _Services.GetRequiredService<IDatabase>();
        //    RoleData roleData = await db.GetAsync<RoleData>($"RoleData/{Context.Guild.Id}");
        //    if (roleData != null)
        //    {
        //        var guildUser = await Context.Guild.GetUserAsync(Context.Interaction.User.Id);
        //        if (guildUser == null)
        //        {
        //            await ModifyOriginalResponseAsync(properties =>
        //            {
        //                properties.Content = $"Cannot find user {Context.Interaction.User.Mention} in {Context.Guild.Name}.";
        //            });
        //            return;
        //        }
        //
        //        if (guildUser.RoleIds.All(s => s != roleData.RoleId))
        //        {
        //            await ModifyOriginalResponseAsync(properties =>
        //            {
        //                properties.Content = $"<@&{roleData.RoleId}> is required to perform Giveaways";
        //            });
        //            return;
        //        }
        //    }
        //
        //    Dictionary<string, List<TrackedData>> trackedData = new Dictionary<string, List<TrackedData>>();
        //
        //    var date = DateOnly.ParseExact("2024-07-09", "yyyy-MM-dd");
        //
        //    await db.GetAllAsync<TrackedData>($"Tracked/{TrackedData.DatePath(date)}", (path, data) =>
        //    {
        //        if (!trackedData.ContainsKey(path))
        //        {
        //            trackedData.Add(path, new List<TrackedData>());
        //        }
        //        trackedData[path].Add(data);
        //        return false;
        //    });
        //
        //    await ModifyOriginalResponseAsync(properties =>
        //    {
        //        properties.Content = "Giveaway's are currently a WIP feature please try again later.";
        //    });
        //}
    }
}
