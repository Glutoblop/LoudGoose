using Discord;
using Discord.Interactions;
using LoudGoose.Core.Interfaces;
using LoudGoose.Data;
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
        [SlashCommand("giveaway_role", "Assign user role required to perform giveaways", runMode: RunMode.Async)]
        public async Task AddReactionRoleToMessage(
            [Summary(name: "Role", description: "The role required to perform giveaways")] IRole role)
        {
            await DeferAsync(true);

            var db = _Services.GetRequiredService<IDatabase>();
            RoleData roleData = await db.GetAsync<RoleData>($"RoleData/{Context.Guild.Id}");
            if (roleData == null)
            {
                roleData = new RoleData()
                {
                    RoleId = role.Id
                };
            }

            await db.PutAsync($"RoleData/{Context.Guild.Id}", roleData);

            await ModifyOriginalResponseAsync(properties =>
            {
                properties.Content = $"{role.Mention} is required to perform Giveaways";
            });
        }
    }
}
