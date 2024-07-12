using TwitchLib.Api;
using TwitchLib.Api.Helix.Models.Users.GetUsers;
using TwitchLib.Api.Services;
using TwitchLib.Api.Services.Events;
using TwitchLib.Api.Services.Events.LiveStreamMonitor;

namespace LoudGoose.TwitchLive
{
    public class LiveMonitor
    {
        private readonly string _ClientId;
        private readonly string _AccessToken;

        private LiveStreamMonitorService Monitor;
        private TwitchAPI API;

        private List<string> _Usernames = new List<string>();

        public event Action<OnStreamOnlineArgs> OnStreamOnline;
        public event Action<OnStreamOfflineArgs> OnStreamOffline;

        public LiveMonitor(string clientId, string accessToken)
        {
            _ClientId = clientId;
            _AccessToken = accessToken;

            API = new TwitchAPI
            {
                Settings =
                {
                    ClientId = _ClientId,
                    AccessToken = _AccessToken
                }
            };

            Monitor = new LiveStreamMonitorService(API, 30, 100);

            Monitor.OnStreamOnline += Monitor_OnStreamOnline;
            Monitor.OnStreamOffline += Monitor_OnStreamOffline;

            Monitor.OnServiceStarted += Monitor_OnServiceStarted;
            Monitor.OnChannelsSet += Monitor_OnChannelsSet;
        }

        public void Start(params string[] userNames)
        {
            _Usernames = userNames.ToList();
            Restart();
        }

        private async void Restart()
        {
            if (Monitor.Enabled)
            {
                Monitor.Stop();
            }

            GetUsersResponse? userResponse = await API.Helix.Users.GetUsersAsync(null, _Usernames, null);

            if (!userResponse.Users.Any())
            {
                return;
            }

            List<string> lst = userResponse.Users.Select(s => s.Id).ToList();
            Monitor.SetChannelsById(lst);

            Monitor.Start(); //Keep at the end!

            await Task.Delay(-1);
        }

        private void Monitor_OnStreamOnline(object? sender, OnStreamOnlineArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamOnline: {e.Stream.UserName}");
            OnStreamOnline?.Invoke(e);
        }

        private void Monitor_OnStreamOffline(object? sender, OnStreamOfflineArgs e)
        {
            Console.WriteLine($"Monitor_OnStreamOffline: {e.Stream.UserName}");
            OnStreamOffline?.Invoke(e);
        }

        private void Monitor_OnChannelsSet(object? sender, OnChannelsSetArgs e)
        {
            string channels = _Usernames.Aggregate("", (current, eChannel) => current + $"* {eChannel}\n");
            Console.WriteLine($"Monitor_OnChannelsSet:\n{channels}");
        }

        private void Monitor_OnServiceStarted(object? sender, OnServiceStartedArgs e)
        {
            Console.WriteLine($"Monitor_OnServiceStarted");
        }
    }
}