using TwitchLib.Api;
using TwitchLib.Api.Services;
using TwitchLib.Api.Services.Events;
using TwitchLib.Api.Services.Events.LiveStreamMonitor;

namespace TwitchLiveNotifier
{
    public class LiveMonitor
    {
        private readonly string _ClientId;
        private readonly string _AccessToken;

        private LiveStreamMonitorService Monitor;
        private TwitchAPI API;

        public LiveMonitor(string clientId, string accessToken)
        {
            _ClientId = clientId;
            _AccessToken = accessToken;
        }

        public async Task ConfigLiveMonitorAsync()
        {
            API = new TwitchAPI
            {
                Settings =
                {
                    ClientId = _ClientId,
                    AccessToken = _AccessToken
                }
            };

            Monitor = new LiveStreamMonitorService(API, 30);

            Monitor.OnStreamOnline += Monitor_OnStreamOnline;
            Monitor.OnStreamOffline += Monitor_OnStreamOffline;
            Monitor.OnStreamUpdate += Monitor_OnStreamUpdate;

            Monitor.OnServiceStarted += Monitor_OnServiceStarted;
            Monitor.OnChannelsSet += Monitor_OnChannelsSet;

            var users = await API.Helix.Users.GetUsersAsync(null, new List<string>() { "gluto" }, null);

            List<string> lst = users.Users.Select(s => s.Id).ToList();
            Monitor.SetChannelsById(lst);

            Monitor.Start(); //Keep at the end!

            await Task.Delay(-1);

        }

        private void Monitor_OnStreamOnline(object sender, OnStreamOnlineArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamOnline");
        }

        private void Monitor_OnStreamUpdate(object sender, OnStreamUpdateArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamUpdate");
        }

        private void Monitor_OnStreamOffline(object sender, OnStreamOfflineArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamOffline");
        }

        private void Monitor_OnChannelsSet(object sender, OnChannelsSetArgs e)
        {
            Console.WriteLine($"Monitor_OnChannelsSet");
        }

        private void Monitor_OnServiceStarted(object sender, OnServiceStartedArgs e)
        {
            Console.WriteLine($"Monitor_OnServiceStarted");
        }
    }
}