using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using HomeSpaceApi.Data;
using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Services;

public sealed partial class AiAssistantService(
    HomeSpaceDbContext db,
    HttpClient httpClient,
    IConfiguration configuration,
    ILogger<AiAssistantService> logger)
{
    private const string SystemPrompt = """
        Ты ИИ-асистент HomeSpace. Помогай пользователю с приложением, подготовкой
        объявления и вопросами по сделке. Не придумывай объявления, адреса, цены,
        районы и внешние ссылки: подбор жилья выполняет backend HomeSpace отдельными
        карточками из базы данных. Отвечай на русском языке, дружелюбно и коротко.
        """;

    public async Task<IReadOnlyList<AssistantChatMessageDto>> GetHistoryAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var messages = await db.AssistantMessages
            .Where(message => message.UserId == userId)
            .OrderBy(message => message.CreatedAt)
            .ToArrayAsync(cancellationToken);

        return await MapMessagesAsync(messages, cancellationToken);
    }

    public async Task<ServiceResult<AssistantChatResponse>> ReplyAsync(
        Guid userId,
        AssistantChatRequest request,
        CancellationToken cancellationToken)
    {
        var text = request.Message.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return ServiceResult<AssistantChatResponse>.Fail(ServiceError.Validation, "Сообщение не может быть пустым.");
        }

        var criteria = SearchCriteria.FromMessage(text);
        var listingCandidates = await FindListingsAsync(criteria, cancellationToken);
        var usesCatalogSearch = criteria.ShouldSearchListings;
        var apiKey = usesCatalogSearch ? null : configuration["Groq:ApiKey"];
        if (!usesCatalogSearch && string.IsNullOrWhiteSpace(apiKey))
        {
            apiKey = Environment.GetEnvironmentVariable("GROQ_API_KEY");
        }

        if (!usesCatalogSearch && string.IsNullOrWhiteSpace(apiKey))
        {
            return ServiceResult<AssistantChatResponse>.Fail(
                ServiceError.Validation,
                "ИИ-асистент не настроен: добавьте GROQ_API_KEY в переменные окружения API.");
        }

        var now = DateTimeOffset.UtcNow;
        db.AssistantMessages.Add(new AssistantMessageEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Role = "user",
            Content = text,
            ListingIds = "",
            CreatedAt = now
        });
        await db.SaveChangesAsync(cancellationToken);

        var history = await db.AssistantMessages
            .Where(message => message.UserId == userId)
            .OrderByDescending(message => message.CreatedAt)
            .Take(12)
            .OrderBy(message => message.CreatedAt)
            .ToArrayAsync(cancellationToken);

        if (usesCatalogSearch)
        {
            var catalogMessage = new AssistantMessageEntity
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Role = "assistant",
                Content = BuildCatalogSearchAnswer(listingCandidates),
                ListingIds = string.Join(",", listingCandidates.Select(listing => listing.Id)),
                CreatedAt = DateTimeOffset.UtcNow
            };
            db.AssistantMessages.Add(catalogMessage);
            await db.SaveChangesAsync(cancellationToken);

            var catalogDto = await MapMessageAsync(catalogMessage, cancellationToken);
            return ServiceResult<AssistantChatResponse>.Success(new AssistantChatResponse(catalogDto, "homespace-catalog"));
        }

        var listingContext =
            "Пользователь сейчас не делает поиск объявлений. Не предлагай квартиры без запроса на подбор; отвечай как консультант HomeSpace по приложению, сделке или подготовке объявления.";
        var messages = BuildMessages(history, text, listingContext);
        var model = configuration["Groq:Model"] ?? "qwen/qwen3-32b";
        var payload = new GroqChatRequest(
            model,
            messages,
            configuration.GetValue("Groq:Temperature", 0.25),
            configuration.GetValue("Groq:MaxCompletionTokens", 700),
            ReasoningEffort: "none");

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        httpRequest.Content = JsonContent.Create(payload);

        using var response = await httpClient.SendAsync(httpRequest, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            logger.LogWarning(
                "Groq assistant request failed with status {StatusCode}: {Body}",
                response.StatusCode,
                body);

            return ServiceResult<AssistantChatResponse>.Fail(
                ServiceError.Validation,
                "ИИ-асистент временно недоступен. Проверьте GROQ_API_KEY и лимиты Groq.");
        }

        var completion = await response.Content.ReadFromJsonAsync<GroqChatResponse>(cancellationToken);
        var answer = completion?.Choices.FirstOrDefault()?.Message.Content?.Trim();
        if (string.IsNullOrWhiteSpace(answer))
        {
            return ServiceResult<AssistantChatResponse>.Fail(
                ServiceError.Validation,
                "ИИ-асистент вернул пустой ответ. Попробуйте еще раз.");
        }

        var assistantMessage = new AssistantMessageEntity
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Role = "assistant",
            Content = answer,
            ListingIds = string.Join(",", listingCandidates.Select(listing => listing.Id)),
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.AssistantMessages.Add(assistantMessage);
        await db.SaveChangesAsync(cancellationToken);

        var dto = await MapMessageAsync(assistantMessage, cancellationToken);
        return ServiceResult<AssistantChatResponse>.Success(new AssistantChatResponse(dto, model));
    }

    private async Task<IReadOnlyList<ListingEntity>> FindListingsAsync(
        SearchCriteria criteria,
        CancellationToken cancellationToken)
    {
        if (!criteria.ShouldSearchListings)
        {
            return [];
        }

        var query = db.Listings
            .Include(listing => listing.Images)
            .Where(listing => !listing.IsDeleted);

        if (criteria.DealType is not null)
        {
            query = query.Where(listing => listing.DealType == criteria.DealType);
        }

        if (criteria.Rooms is not null)
        {
            query = query.Where(listing => listing.Rooms == criteria.Rooms);
        }

        if (criteria.ObjectTypes.Count > 0)
        {
            query = query.Where(listing => criteria.ObjectTypes.Contains(listing.ObjectType));
        }

        if (criteria.MaxPrice is not null)
        {
            query = query.Where(listing => listing.Price <= criteria.MaxPrice);
        }

        var listings = await query.AsSplitQuery().ToArrayAsync(cancellationToken);
        if (criteria.LocationTerms.Count > 0)
        {
            listings = listings
                .Where(listing => MatchesLocationTerms(listing, criteria.LocationTerms))
                .ToArray();
        }

        return listings
            .GroupBy(CatalogDuplicateKey)
            .Select(group => group.OrderByDescending(listing => listing.PublishedAt).First())
            .OrderBy(listing => criteria.MaxPrice == null ? 0 : Math.Abs(listing.Price - criteria.MaxPrice.Value))
            .ThenByDescending(listing => listing.PublishedAt)
            .Take(5)
            .ToArray();
    }

    private static string CatalogDuplicateKey(ListingEntity listing)
    {
        return string.Join('|',
            listing.DealType.Trim().ToLowerInvariant(),
            listing.Title.Trim().ToLowerInvariant(),
            listing.Address.Trim().ToLowerInvariant(),
            listing.Rooms,
            listing.Area,
            listing.Floor,
            listing.TotalFloors,
            listing.Price);
    }

    private static bool MatchesLocationTerms(ListingEntity listing, IReadOnlyList<string> terms)
    {
        var searchableTokens = BuildSearchTokens(
            listing.City,
            listing.Address,
            listing.District,
            listing.MetroStation,
            listing.Title,
            listing.Description);

        return terms.All(term => searchableTokens.Any(token =>
            token == term || token.StartsWith(term, StringComparison.Ordinal) || term.StartsWith(token, StringComparison.Ordinal)));
    }

    private static IReadOnlySet<string> BuildSearchTokens(params string[] values)
    {
        return values
            .SelectMany(Tokenize)
            .Select(NormalizeToken)
            .Where(token => token.Length >= 3)
            .ToHashSet(StringComparer.Ordinal);
    }

    private static string BuildCatalogSearchAnswer(IReadOnlyList<ListingEntity> listings)
    {
        if (listings.Count == 0)
        {
            return "В HomeSpace сейчас нет подходящих объявлений под этот запрос. Попробуйте изменить город, район, бюджет или количество комнат.";
        }

        var word = listings.Count switch
        {
            1 => "вариант",
            >= 2 and <= 4 => "варианта",
            _ => "вариантов"
        };

        return $"Нашел {listings.Count} {word} в HomeSpace. Прикрепил карточки ниже — нажмите на любую, чтобы открыть объявление.";
    }

    private static IReadOnlyList<GroqMessage> BuildMessages(
        IReadOnlyList<AssistantMessageEntity> history,
        string userMessage,
        string listingContext)
    {
        var messages = new List<GroqMessage>
        {
            new("system", SystemPrompt),
            new("system", listingContext)
        };

        foreach (var message in history)
        {
            if (message.Role is not ("user" or "assistant"))
            {
                continue;
            }

            messages.Add(new GroqMessage(message.Role, message.Content));
        }

        if (history.LastOrDefault()?.Content != userMessage)
        {
            messages.Add(new GroqMessage("user", userMessage));
        }

        return messages;
    }

    private async Task<IReadOnlyList<AssistantChatMessageDto>> MapMessagesAsync(
        IReadOnlyList<AssistantMessageEntity> messages,
        CancellationToken cancellationToken)
    {
        var allListingIds = messages
            .SelectMany(message => ParseListingIds(message.ListingIds))
            .Distinct()
            .ToArray();

        var listings = await LoadListingPreviewsAsync(allListingIds, cancellationToken);
        return messages.Select(message => MapMessage(message, listings)).ToArray();
    }

    private async Task<AssistantChatMessageDto> MapMessageAsync(
        AssistantMessageEntity message,
        CancellationToken cancellationToken)
    {
        var listings = await LoadListingPreviewsAsync(ParseListingIds(message.ListingIds), cancellationToken);
        return MapMessage(message, listings);
    }

    private static AssistantChatMessageDto MapMessage(
        AssistantMessageEntity message,
        IReadOnlyDictionary<Guid, AssistantListingPreview> listings)
    {
        var messageListings = ParseListingIds(message.ListingIds)
            .Select(id => listings.TryGetValue(id, out var listing) ? listing : null)
            .OfType<AssistantListingPreview>()
            .ToArray();

        return new AssistantChatMessageDto(
            message.Id.ToString(),
            message.Role,
            message.Content,
            message.CreatedAt,
            messageListings);
    }

    private async Task<IReadOnlyDictionary<Guid, AssistantListingPreview>> LoadListingPreviewsAsync(
        IEnumerable<Guid> ids,
        CancellationToken cancellationToken)
    {
        var listingIds = ids.Distinct().ToArray();
        if (listingIds.Length == 0)
        {
            return new Dictionary<Guid, AssistantListingPreview>();
        }

        var listings = await db.Listings
            .Include(listing => listing.Images)
            .Where(listing => listingIds.Contains(listing.Id) && !listing.IsDeleted)
            .ToArrayAsync(cancellationToken);

        return listings.ToDictionary(listing => listing.Id, ToPreview);
    }

    private static AssistantListingPreview ToPreview(ListingEntity listing)
    {
        var cover = listing.Images
            .OrderBy(image => image.SortOrder)
            .Select(image => image.ImageUrl)
            .FirstOrDefault() ?? "";

        return new AssistantListingPreview(
            listing.Id.ToString(),
            listing.Title,
            listing.Price,
            cover,
            listing.Address,
            listing.DealType,
            listing.Rooms,
            listing.Area,
            listing.Floor,
            listing.TotalFloors,
            listing.MetroStation,
            listing.MetroMinutes);
    }

    private static IReadOnlyList<Guid> ParseListingIds(string value)
    {
        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => Guid.TryParse(item, out var id) ? id : (Guid?)null)
            .OfType<Guid>()
            .ToArray();
    }

    private sealed record SearchCriteria(
        bool ShouldSearchListings,
        IReadOnlyList<string> LocationTerms,
        string? DealType,
        IReadOnlyList<string> ObjectTypes,
        int? Rooms,
        decimal? MaxPrice)
    {
        public static SearchCriteria FromMessage(string message)
        {
            var text = message.ToLowerInvariant();
            var dealType = text.Contains("аренд") || text.Contains("снять") ? "rent" :
                text.Contains("куп") || text.Contains("продаж") ? "buy" : null;
            var objectTypes = ExtractObjectTypes(text);
            var rooms = ExtractRooms(text);
            var maxPrice = ExtractMaxPrice(text);
            var locationTerms = ExtractLocationTerms(text);
            var shouldSearchListings = dealType is not null
                || objectTypes.Count > 0
                || rooms is not null
                || maxPrice is not null
                || locationTerms.Count > 0
                || text.Contains("квартир")
                || text.Contains("дом")
                || text.Contains("студ")
                || text.Contains("жиль")
                || text.Contains("вариант")
                || text.Contains("подбер")
                || text.Contains("найд")
                || text.Contains("ищи")
                || text.Contains("поищ")
                || text.Contains("покаж")
                || text.Contains("метро")
                || text.Contains("район");

            return new SearchCriteria(shouldSearchListings, locationTerms, dealType, objectTypes, rooms, maxPrice);
        }

        private static IReadOnlyList<string> ExtractObjectTypes(string text)
        {
            if (text.Contains("студ"))
            {
                return ["studio"];
            }

            if (text.Contains("пентхаус"))
            {
                return ["penthouse"];
            }

            if (text.Contains("квартир") || text.Contains("двушк") || text.Contains("однушк") || text.Contains("трешк") || text.Contains("трёшк"))
            {
                return ["apartment"];
            }

            if (text.Contains("дом") || text.Contains("коттедж"))
            {
                return ["house"];
            }

            return [];
        }

        private static int? ExtractRooms(string text)
        {
            if (text.Contains("двухкомнат") || text.Contains("двушка") || text.Contains("2-комн") || text.Contains("2 комнат") || text.Contains("2к"))
            {
                return 2;
            }

            if (text.Contains("однокомнат") || text.Contains("однушка") || text.Contains("1-комн") || text.Contains("1 комнат") || text.Contains("1к"))
            {
                return 1;
            }

            if (text.Contains("трехкомнат") || text.Contains("трёхкомнат") || text.Contains("трешка") || text.Contains("трёшка") || text.Contains("3-комн") || text.Contains("3 комнат") || text.Contains("3к"))
            {
                return 3;
            }

            if (text.Contains("четырехкомнат") || text.Contains("четырёхкомнат") || text.Contains("4-комн") || text.Contains("4 комнат") || text.Contains("4к"))
            {
                return 4;
            }

            var match = RoomsRegex().Match(text);
            return match.Success && int.TryParse(match.Groups[1].Value, out var rooms) ? rooms : null;
        }

        private static decimal? ExtractMaxPrice(string text)
        {
            var match = MaxPriceRegex().Match(text);
            if (!match.Success)
            {
                return null;
            }

            var rawNumber = match.Groups[1].Value.Replace(" ", "").Replace(',', '.');
            if (!decimal.TryParse(rawNumber, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var value))
            {
                return null;
            }

            var unit = match.Groups[2].Value;
            if (unit.Contains("млн") || unit.Contains("миллион"))
            {
                value *= 1_000_000;
            }
            else if (unit.Contains("тыс"))
            {
                value *= 1_000;
            }

            return value;
        }

        private static IReadOnlyList<string> ExtractLocationTerms(string text)
        {
            return Tokenize(text)
                .Where(token => token.Length >= 3)
                .Where(token => token.Any(char.IsLetter))
                .Where(token => !IsSearchStopWord(token))
                .Select(NormalizeToken)
                .Where(token => token.Length >= 3)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }
    }

    private static IEnumerable<string> Tokenize(string value)
    {
        return value
            .ToLowerInvariant()
            .Replace('ё', 'е')
            .Split([' ', ',', '.', ';', ':', '!', '?', '\n', '\r', '\t', '(', ')', '[', ']', '"', '«', '»'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(token => token.Trim('-', '/', '\\', '_'))
            .Where(token => token.Length > 0);
    }

    private static bool IsSearchStopWord(string token)
    {
        if (token.Any(char.IsDigit) || token.Contains("комнат") || token.StartsWith("комн", StringComparison.Ordinal))
        {
            return true;
        }

        return token is
            "привет" or "здравствуй" or "здравствуйте" or "добрый" or "день" or
            "мне" or "нам" or "нужна" or "нужен" or "нужно" or "нужны" or "хочу" or "ищу" or
            "есть" or "естьь" or "поищи" or "ищи" or "найди" or "найти" or "подбери" or "покажи" or
            "квартира" or "квартиру" or "квартиры" or "квартир" or "квартире" or
            "дом" or "дома" or "доме" or "жилье" or "жилье" or "апартаменты" or "апартамент" or
            "студия" or "студию" or "вариант" or "варианты" or "объявление" or "объявления" or
            "купить" or "куплю" or "покупка" or "продажа" or "аренда" or "аренду" or "снять" or
            "район" or "районе" or "метро" or "город" or "городе" or
            "до" or "от" or "для" or "или" or "под" or "над" or "возле" or "рядом" or "около" or
            "с" or "со" or "в" or "во" or "на" or "у" or "по" or "и" or "а" or "но" or "же" or "то" or
            "пожалуйста" or "плиз" or "можно";
    }

    private static string NormalizeToken(string token)
    {
        token = token.ToLowerInvariant().Replace('ё', 'е');
        if (token.StartsWith("моск", StringComparison.Ordinal))
        {
            return "моск";
        }

        if (token.StartsWith("санкт", StringComparison.Ordinal))
        {
            return "санкт";
        }

        if (token.StartsWith("питер", StringComparison.Ordinal))
        {
            return "питер";
        }

        if (token.StartsWith("петербург", StringComparison.Ordinal))
        {
            return "петербург";
        }

        var suffixes = new[]
        {
            "ыми", "ими", "ого", "ему", "ами", "ями", "иях", "ах", "ях",
            "ой", "ый", "ий", "ая", "яя", "ое", "ее", "ые", "ие", "ую", "юю",
            "ом", "ем", "ов", "ев", "ин", "а", "я", "ы", "и", "е", "у", "ю", "о"
        };

        foreach (var suffix in suffixes)
        {
            if (token.Length > suffix.Length + 3 && token.EndsWith(suffix, StringComparison.Ordinal))
            {
                return token[..^suffix.Length];
            }
        }

        return token;
    }

    [GeneratedRegex(@"(\d+)\s*[- ]?\s*(?:к|комн|комнат)", RegexOptions.Compiled)]
    private static partial Regex RoomsRegex();

    [GeneratedRegex(@"(?:до|не дороже|максимум|<=)\s*([\d\s]+(?:[,.]\d+)?)\s*(млн|миллион|миллионов|тыс|руб|₽)?", RegexOptions.Compiled)]
    private static partial Regex MaxPriceRegex();

    private sealed record GroqChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<GroqMessage> Messages,
        [property: JsonPropertyName("temperature")] double Temperature,
        [property: JsonPropertyName("max_completion_tokens")] int MaxCompletionTokens,
        [property: JsonPropertyName("reasoning_effort")] string ReasoningEffort);

    private sealed record GroqMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record GroqChatResponse(
        [property: JsonPropertyName("choices")] IReadOnlyList<GroqChoice> Choices);

    private sealed record GroqChoice(
        [property: JsonPropertyName("message")] GroqMessage Message);
}
