# LoudGoose — Twitch Live Notifier

A Discord bot that monitors Twitch channels and posts a notification message when a streamer goes live. The message is automatically deleted when the stream ends, and updated if the stream title changes.

## How it works

1. The bot polls the Twitch API every 30 seconds using TwitchLib's `LiveStreamMonitorService`.
2. When a monitored streamer goes live, it posts a message in every configured Discord channel containing the stream title and a link to the stream.
3. When the stream goes offline, the notification message is automatically deleted.
4. If the stream title changes while live, the existing message is edited in-place.
5. You can optionally restrict notifications per Discord channel to only fire when the streamer is playing a specific game/category.

Configuration is managed entirely through Discord slash commands — no manual config file edits needed after initial setup.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download) (or Docker)
- A Discord bot token
- A Twitch application (Client ID + Secret)

## Setup

### 1. Create a Discord bot

1. Go to the [Discord Developer Portal](https://discord.com/developers/applications) and create a new application.
2. Under **Bot**, create a bot and copy the token.
3. Under **OAuth2 → URL Generator**, select the `bot` and `applications.commands` scopes, and the `Administrator` permission (or at minimum: Send Messages, Manage Messages, Read Message History).
4. Use the generated URL to invite the bot to your server.

### 2. Create a Twitch application

1. Go to the [Twitch Developer Console](https://dev.twitch.tv/console) and register a new application.
2. Set the OAuth Redirect URL to anything (e.g. `http://localhost`).
3. Copy the **Client ID** and generate a **Client Secret**.

### 3. Configure `config.json`

Create (or edit) `config.json` in the project root:

```json
{
  "discordtoken": "YOUR_DISCORD_BOT_TOKEN",
  "ClientId": "YOUR_TWITCH_CLIENT_ID",
  "Secret": "YOUR_TWITCH_CLIENT_SECRET"
}
```

## Running

### With Docker (recommended)

```bash
docker-compose up -d
```

The bot data is persisted in a Docker volume (`cached_db`).

### Without Docker

```bash
dotnet run
```

## Discord slash commands

All commands require **Administrator** permission and must be run inside a text channel.

### Notification management

| Command | Description |
|---|---|
| `/set_twitch_notification <twitchChannelName> [customDescription]` | Post a notification in the current channel when this streamer goes live. Optionally override the message text. |
| `/list_twitch_notification` | List all Twitch channels configured for the current Discord channel. |
| `/get_twitch_notification <twitchChannelName>` | Show the current notification config for a specific streamer. |
| `/remove_twitch_notification <twitchChannelName>` | Remove notifications for a specific streamer from the current channel. |
| `/remove_all_twitch_notifications` | Remove all streamer notifications from the current channel. |

### Category (game) restrictions

Restrict a channel so it only shows notifications when the streamer is playing a specific game. If no categories are set, all games are allowed.

| Command | Description |
|---|---|
| `/add_twitch_category_restriction <categoryName>` | Only notify in this channel if the streamer is playing this game/category. |
| `/list_twitch_category_restriction` | List all category restrictions for the current channel. |
| `/remove_twitch_game_restriction <gameName>` | Remove a category restriction from the current channel. |
