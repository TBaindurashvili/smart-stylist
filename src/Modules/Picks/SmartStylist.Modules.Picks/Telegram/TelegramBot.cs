using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmartStylist.Modules.Picks.Domain;
using SmartStylist.Modules.Picks.Persistence;

namespace SmartStylist.Modules.Picks.Telegram;

/// <summary>
/// The Telegram side of picks: each person gets a link to the bot with their own code; pressing Start there links
/// their chat to their profile, and /stop unlinks it. Uses the Bot API's getUpdates, so no public web address is needed.
/// </summary>
public sealed class TelegramBot(HttpClient http, IOptions<PicksOptions> options, PicksDbContext db, TimeProvider time, ILogger<TelegramBot> logger)
{
    private TelegramOptions Settings => options.Value.Telegram;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Settings.BotToken);

    /// <summary>The t.me link that links a person's Telegram chat to their profile. Null until the bot name is set.</summary>
    public async Task<string?> LinkAsync(long profileId, CancellationToken cancellationToken)
    {
        var subscriber = await db.Subscribers.FirstOrDefaultAsync(s => s.ProfileId == profileId, cancellationToken);
        if (subscriber is null)
        {
            subscriber = db.Subscribers.Add(new Subscriber { ProfileId = profileId, LinkCode = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)) }).Entity;
            await db.SaveChangesAsync(cancellationToken);
        }

        return string.IsNullOrWhiteSpace(Settings.BotName) ? null : $"https://t.me/{Settings.BotName.TrimStart('@')}?start={subscriber.LinkCode}";
    }

    /// <summary>Reads what people sent the bot since the last call: links chats on /start CODE, unlinks on /stop.</summary>
    /// <returns>How many chats were linked or unlinked.</returns>
    public async Task<int> SyncLinksAsync(CancellationToken cancellationToken)
    {
        var updates = await CallAsync<Update[]>("getUpdates", new { timeout = 0, allowed_updates = new[] { "message" } }, cancellationToken) ?? [];
        var changed = 0;
        var replies = new List<(long ChatId, string Text)>();
        foreach (var message in updates.Select(u => u.Message).OfType<Message>())
        {
            var words = (message.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var command = words.FirstOrDefault()?.Split('@')[0];
            if (command == "/start" && words.Length > 1
                && await db.Subscribers.FirstOrDefaultAsync(s => s.LinkCode == words[1], cancellationToken) is { } subscriber)
            {
                subscriber.TelegramChatId = message.Chat.Id;
                subscriber.LinkedAt = time.GetUtcNow();
                changed++;
                replies.Add((message.Chat.Id, "You're in. I'll message you only when something is really worth buying for you: your style, in a size we think fits you, at a price near its real low."));
            }
            else if (command == "/stop")
            {
                foreach (var linked in await db.Subscribers.Where(s => s.TelegramChatId == message.Chat.Id).ToListAsync(cancellationToken))
                {
                    linked.TelegramChatId = null;
                    changed++;
                }

                replies.Add((message.Chat.Id, "Stopped. Open your link again to get picks back."));
            }
        }

        // Save and confirm the updates before replying: a reply that fails (someone blocked the bot right after /stop)
        // must not leave the update unconfirmed, or it would be read and fail again on every run.
        await db.SaveChangesAsync(cancellationToken);
        if (updates.Length > 0)
        {
            await CallAsync<Update[]>("getUpdates", new { offset = updates.Max(u => u.UpdateId) + 1, limit = 1, timeout = 0 }, cancellationToken);
        }

        foreach (var (chatId, text) in replies)
        {
            try
            {
                await SendAsync(chatId, text, cancellationToken);
            }
            catch (Exception ex) when (IsFailure(ex))
            {
                logger.LogWarning("Telegram reply to chat {Chat} not sent: {Error}", chatId, ex.Message);
            }
        }

        return changed;
    }

    /// <summary>The ways a Telegram call fails that are worth logging and moving past, not crashing on.</summary>
    public static bool IsFailure(Exception ex) => ex is InvalidOperationException or HttpRequestException or System.Text.Json.JsonException;

    /// <summary>Sends one message (Telegram HTML), without link previews.</summary>
    public Task SendAsync(long chatId, string html, CancellationToken cancellationToken) =>
        CallAsync<Message>("sendMessage", new
        {
            chat_id = chatId,
            text = html,
            parse_mode = "HTML",
            link_preview_options = new { is_disabled = true },
        }, cancellationToken);

    /// <summary>
    /// Sends one pick: its photo with the caption and a "View at shop" button, or the caption alone when there is no
    /// photo or Telegram can't fetch it.
    /// </summary>
    public async Task SendPickAsync(long chatId, string caption, string? imageUrl, string shopUrl, CancellationToken cancellationToken)
    {
        var buttons = new { inline_keyboard = new[] { new[] { new { text = "View at shop", url = shopUrl } } } };
        if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var photo) && photo.Scheme is "http" or "https")
        {
            try
            {
                await CallAsync<Message>("sendPhoto", new { chat_id = chatId, photo = photo.ToString(), caption, parse_mode = "HTML", reply_markup = buttons },
                    cancellationToken);
                return;
            }
            catch (InvalidOperationException ex)
            {
                // Most often the shop's image server refused Telegram; the words still go out.
                logger.LogWarning("Telegram photo not sent, sending the text instead: {Error}", ex.Message);
            }
        }

        await CallAsync<Message>("sendMessage", new
        {
            chat_id = chatId,
            text = caption,
            parse_mode = "HTML",
            link_preview_options = new { is_disabled = true },
            reply_markup = buttons,
        }, cancellationToken);
    }

    private async Task<T?> CallAsync<T>(string method, object body, CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Telegram is not set up: set Picks:Telegram:BotToken with dotnet user-secrets (see README).");
        }

        using var response = await http.PostAsJsonAsync($"https://api.telegram.org/bot{Settings.BotToken}/{method}", body, cancellationToken);
        var reply = await response.Content.ReadFromJsonAsync<Reply<T>>(cancellationToken);
        if (reply is not { Ok: true })
        {
            // Never log the request URL: it holds the token.
            logger.LogWarning("Telegram {Method} failed: {Status} {Description}", method, (int)response.StatusCode, reply?.Description);
            throw new InvalidOperationException($"Telegram {method} failed: {reply?.Description ?? response.StatusCode.ToString()}");
        }

        return reply.Result;
    }

    private sealed record Reply<T>([property: JsonPropertyName("ok")] bool Ok, [property: JsonPropertyName("result")] T? Result,
        [property: JsonPropertyName("description")] string? Description);

    private sealed record Update([property: JsonPropertyName("update_id")] long UpdateId, [property: JsonPropertyName("message")] Message? Message);

    private sealed record Message([property: JsonPropertyName("chat")] Chat Chat, [property: JsonPropertyName("text")] string? Text);

    private sealed record Chat([property: JsonPropertyName("id")] long Id);
}
