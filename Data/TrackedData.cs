using LoudGoose.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace LoudGoose.Data
{
    public class TrackedData
    {
        public ulong UserId { get; set; }

        public double SecondsInVoice { get; set; }

        public ulong MessagesSent { get; set; }

        public ulong MessagesReplied { get; set; }

        public ulong ReactionsAdded { get; set; }

        public ulong Interactions { get; set; }

        private static string NowPath => DatePath(DateOnly.FromDateTime(DateTime.UtcNow));

        public static string DatePath(DateOnly date)
        {
            return date.ToString("yyyy-MM-dd");
        }

        public static async Task<TrackedData> GetOrCreate(IServiceProvider services, ulong userId)
        {
            var db = services.GetRequiredService<IDatabase>();
            var trackedData = await db.GetAsync<TrackedData>($"Tracked/{NowPath}/{userId}");
            if (trackedData == null)
            {
                trackedData = new TrackedData()
                {
                    UserId = userId
                };
                await db.PutAsync($"Tracked/{NowPath}/{userId}", trackedData);
            }
            return trackedData;
        }

        public static async Task<TrackedData> UpdateReaction(IServiceProvider services, ulong userId)
        {
            var tracked = await GetOrCreate(services, userId);
            tracked.ReactionsAdded += 1;
            
            var db = services.GetRequiredService<IDatabase>();
            await db.PutAsync($"Tracked/{NowPath}/{userId}", tracked);
            return tracked;
        }

        public static async Task<TrackedData> UpdateMsgSent(IServiceProvider services, ulong userId)
        {
            var tracked = await GetOrCreate(services, userId);
            tracked.MessagesSent += 1;
            
            var db = services.GetRequiredService<IDatabase>();
            await db.PutAsync($"Tracked/{NowPath}/{userId}", tracked);
            return tracked;
        }

        public static async Task<TrackedData> UpdateMsgReplied(IServiceProvider services, ulong userId)
        {
            var tracked = await GetOrCreate(services, userId);
            tracked.MessagesReplied += 1;
            
            var db = services.GetRequiredService<IDatabase>();
            await db.PutAsync($"Tracked/{NowPath}/{userId}", tracked);
            return tracked;
        }

        public static async Task<TrackedData> UpdateVoiceUpdated(IServiceProvider services, ulong userId, double seconds)
        {
            var tracked = await GetOrCreate(services, userId);
            tracked.SecondsInVoice += seconds;
            
            var db = services.GetRequiredService<IDatabase>();
            await db.PutAsync($"Tracked/{NowPath}/{userId}", tracked);
            return tracked;
        }

        public static async Task<TrackedData> UpdateInteraction(IServiceProvider services, ulong userId)
        {
            var tracked = await GetOrCreate(services, userId);
            tracked.Interactions += 1;
            
            var db = services.GetRequiredService<IDatabase>();
            await db.PutAsync($"Tracked/{NowPath}/{userId}", tracked);
            return tracked;
        }
    }
}
