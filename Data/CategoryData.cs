using Discord;
using LoudGoose.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace LoudGoose.Data
{
    public class CategoryData
    {
        public ulong ChannelId { get; set; }

        public List<string> SupportedCategories { get; set; } = new();

        public static async Task<CategoryData> GetOrCreate(IServiceProvider services, ITextChannel channel)
        {
            var db = services.GetRequiredService<IDatabase>();
            var categoryData = await db.GetAsync<CategoryData>($"SupportedCategories/{channel.Id}");

            if (categoryData == null)
            {
                categoryData = new CategoryData();
                categoryData.ChannelId = channel.Id;
                categoryData.SupportedCategories = new();
            }

            await db.PutAsync($"SupportedCategories/{channel.Id}", categoryData);

            return categoryData;
        }

        public static async Task<CategoryData> Add(IServiceProvider services, ITextChannel channel, string categoryName)
        {
            var db = services.GetRequiredService<IDatabase>();
            var categoryData = await db.GetAsync<CategoryData>($"SupportedCategories/{channel.Id}");

            if (categoryData == null)
            {
                categoryData = new CategoryData();
                categoryData.ChannelId = channel.Id;
                categoryData.SupportedCategories = new();
            }

            if (categoryName != null && !categoryData.SupportedCategories.Contains(categoryName))
            {
                categoryData.SupportedCategories.Add(categoryName);
            }

            await db.PutAsync($"SupportedCategories/{channel.Id}", categoryData);

            return categoryData;
        }
    }
}
