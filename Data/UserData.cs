using LoudGoose.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace LoudGoose.Data
{
    public class UserData
    {
        public ulong UserId { get; set; }

        public DateTime? JoinedVoice { get; set; }

        public static async Task<UserData> GetOrCreate(IServiceProvider services, ulong userId)
        {
            var db = services.GetRequiredService<IDatabase>();
            var userData = await db.GetAsync<UserData>($"User/{userId}");
            if (userData == null)
            {
                userData = new UserData()
                {
                    UserId = userId
                };
                await db.PutAsync($"User/{userId}", userData);
            }
            return userData;
        }

        public static async Task<UserData> Update(IServiceProvider services, UserData userData)
        {
            var db = services.GetRequiredService<IDatabase>();
            await db.PutAsync($"User/{userData.UserId}", userData);
            return userData;
        }
    }
}
