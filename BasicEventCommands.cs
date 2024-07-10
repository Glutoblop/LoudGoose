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
    }
}
