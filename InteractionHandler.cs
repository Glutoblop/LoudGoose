using System.Reflection;
using Discord;
using Discord.Interactions;
using Discord.WebSocket;
using LoudGoose.Core.Interfaces;
using LoudGoose.Data;
using Microsoft.Extensions.DependencyInjection;

namespace LoudGoose
{
    public class InteractionHandler
    {
        private readonly DiscordSocketClient _client;
        private readonly InteractionService _commands;
        private readonly IServiceProvider _Services;

        private ILogger _Logger;

        public InteractionHandler(DiscordSocketClient client, InteractionService commands, IServiceProvider services)
        {
            _client = client;
            _commands = commands;
            _Services = services;

            _Logger = services.GetRequiredService<ILogger>();
        }

        public async Task InitialiseAsync()
        {
            await _commands.AddModulesAsync(Assembly.GetEntryAssembly(), _Services);
            _client.InteractionCreated += HandleInteraction;

            _client.ReactionAdded += HandleReactionAdded;

            _client.MessageReceived += HandleMessageReceived;

            _client.UserVoiceStateUpdated += HandleVoiceChannelUpdated;
        }

        private async Task HandleMessageReceived(SocketMessage msg)
        {
            _Logger?.Log($"[HandleMessageReceived]", ELogType.Log);
            if (msg.Author.IsBot) return;

            if (msg.Reference == null)
            {
                await TrackedData.UpdateMsgSent(_Services, msg.Author.Id);
            }
            else
            {
                await TrackedData.UpdateMsgReplied(_Services, msg.Author.Id);
            }
        }

        private async Task HandleVoiceChannelUpdated(SocketUser user, SocketVoiceState oldState, SocketVoiceState newState)
        {
            _Logger?.Log($"[HandleVoiceChannelUpdated]", ELogType.Log);

            if (user.IsBot) return;

            //You have joined a voice channel
            if (oldState.VoiceChannel == null && newState.VoiceChannel != null)
            {
                var userData = await UserData.GetOrCreate(_Services, user.Id);
                userData.JoinedVoice = DateTime.UtcNow;
                await UserData.Update(_Services, userData);
            }
            //You have left a voice channel
            else if(oldState.VoiceChannel != null && newState.VoiceChannel == null)
            {
                var userData = await UserData.GetOrCreate(_Services, user.Id);
                if (userData.JoinedVoice == null) return;

                TimeSpan elapsed = DateTime.UtcNow - userData.JoinedVoice.Value;
                double seconds = elapsed.TotalSeconds;
                await TrackedData.UpdateVoiceUpdated(_Services, userData.UserId, seconds);

                userData.JoinedVoice = null;
                await UserData.Update(_Services, userData);
            }
        }

        private async Task HandleReactionAdded(Cacheable<IUserMessage, ulong> msgCache,
            Cacheable<IMessageChannel, ulong> channelCache, SocketReaction reaction)
        {
            _Logger?.Log($"[HandleReactionAdded]", ELogType.Log);

            if (reaction.User.IsSpecified && reaction.User.Value.IsBot) return;
            await TrackedData.UpdateReaction(_Services, reaction.UserId);
        }

        private async Task HandleInteraction(SocketInteraction arg)
        {
            if (!arg.User.IsBot)
            {
                await TrackedData.UpdateInteraction(_Services, arg.User.Id);
            }

            _Logger?.Log($"[HandleInteraction]", ELogType.Log);
            var dialogueContext = new InteractionContext(_client, arg);
            await _commands.ExecuteCommandAsync(dialogueContext, _Services);
        }
    }
}
