using HomeSpaceApi.Data.Entities;
using HomeSpaceApi.Services;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Data;

public static class DataSeeder
{
    private const string LegacyDefaultAvatarUrl =
        "https://images.unsplash.com/photo-1535713875002-d1d0cf377fde?auto=format&fit=crop&w=240&q=80";

    public static readonly Guid DemoUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid AlexanderId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid ElenaId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    public static readonly Guid MikhailId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    public static async Task SeedAsync(HomeSpaceDbContext db, CancellationToken cancellationToken = default)
    {
        await NormalizeLegacyDefaultAvatarsAsync(db, cancellationToken);
        await CleanupSmokeListingsAsync(db, cancellationToken);

        if (await db.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var demoUser = new UserEntity
        {
            Id = DemoUserId,
            FullName = "Рамазан Ахметов",
            Email = "ramazan@example.com",
            PasswordHash = PasswordHasher.Hash("123456"),
            Phone = "+7 900 000-00-00",
            City = "Москва",
            AvatarUrl = "",
            CreatedAt = now.AddMonths(-3)
        };

        var alexander = AgentUser(AlexanderId, "Александр Иванов", "alexander@homespace.ru", "+7 901 111-11-11", "https://images.unsplash.com/photo-1500648767791-00dcc994a43e?auto=format&fit=crop&w=240&q=80", now.AddYears(-2));
        var elena = AgentUser(ElenaId, "Елена Смирнова", "elena@homespace.ru", "+7 902 222-22-22", "https://images.unsplash.com/photo-1494790108377-be9c29b29330?auto=format&fit=crop&w=240&q=80", now.AddYears(-1));
        var mikhail = AgentUser(MikhailId, "Михаил Котов", "mikhail@homespace.ru", "+7 903 333-33-33", "https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=crop&w=240&q=80", now.AddMonths(-9));

        var tverskaya = Listing(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1"),
            AlexanderId,
            "buy",
            "apartment",
            "2-комн. квартира, 62 м²",
            "Москва",
            "Москва, ул. Тверская, 12",
            "Тверской",
            "Охотный ряд",
            5,
            15_500_000,
            2,
            62,
            8,
            12,
            2018,
            "Светлая и просторная квартира с панорамным видом на центр города. Дизайнерский ремонт выполнен с использованием премиальных материалов. Высокие потолки и продуманное зонирование создают ощущение неограниченного пространства.",
            55.7609000m,
            37.6173000m,
            true,
            now.AddDays(-1),
            [
                "https://images.unsplash.com/photo-1600210492486-724fe5c67fb0?auto=format&fit=crop&w=1200&q=85",
                "https://images.unsplash.com/photo-1600607687939-ce8a6c25118c?auto=format&fit=crop&w=1200&q=85",
                "https://images.unsplash.com/photo-1600566753190-17f0baa2a6c3?auto=format&fit=crop&w=1200&q=85"
            ],
            ["Панорамные окна", "Консьерж", "Подземный паркинг", "Умный дом"]);

        var presnya = Listing(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2"),
            ElenaId,
            "buy",
            "apartment",
            "3-комн. квартира, 85 м²",
            "Москва",
            "Москва, Пресненская наб., 8 стр. 1",
            "Пресненский",
            "Деловой центр",
            3,
            24_900_000,
            3,
            85,
            15,
            24,
            2021,
            "Апартаменты в деловом кластере с открытой гостиной, мастер-спальней и видом на Москва-Сити. Подойдет для семьи, которая хочет жить близко к работе и вечерней инфраструктуре.",
            55.7495000m,
            37.5396000m,
            false,
            now.AddDays(-2),
            [
                "https://images.unsplash.com/photo-1600607687920-4e2a09cf159d?auto=format&fit=crop&w=1200&q=85",
                "https://images.unsplash.com/photo-1600585154340-be6161a56a0c?auto=format&fit=crop&w=1200&q=85"
            ],
            ["Вид на реку", "Фитнес", "Охрана 24/7", "Лобби"]);

        var ostozhenka = Listing(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3"),
            MikhailId,
            "buy",
            "studio",
            "1-комн. квартира, 42 м²",
            "Москва",
            "Москва, ул. Остоженка, 12",
            "Хамовники",
            "Парк Культуры",
            8,
            11_200_000,
            1,
            42,
            4,
            9,
            2016,
            "Компактная квартира для жизни в историческом центре. Тихий двор, аккуратная входная группа и быстрый доступ к набережной.",
            55.7372000m,
            37.6004000m,
            false,
            now.AddDays(-5),
            [
                "https://images.unsplash.com/photo-1600607688969-a5bfcd646154?auto=format&fit=crop&w=1200&q=85",
                "https://images.unsplash.com/photo-1600566752355-35792bedcfea?auto=format&fit=crop&w=1200&q=85"
            ],
            ["Тихий двор", "Исторический центр", "Готова к въезду"]);

        var riviera = Listing(
            Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa4"),
            ElenaId,
            "rent",
            "penthouse",
            "Пентхаус, 118 м²",
            "Москва",
            "Москва, ЖК «Ривьера»",
            "Даниловский",
            "Автозаводская",
            6,
            380_000,
            4,
            118,
            22,
            23,
            2022,
            "Пентхаус с террасой и сервисом клубного дома. Доступна долгосрочная аренда с мебелью, техникой и двумя парковочными местами.",
            55.7047000m,
            37.6475000m,
            true,
            now.AddDays(-3),
            [
                "https://images.unsplash.com/photo-1616046229478-9901c5536a45?auto=format&fit=crop&w=1200&q=85",
                "https://images.unsplash.com/photo-1616486338812-3dadae4b4ace?auto=format&fit=crop&w=1200&q=85"
            ],
            ["Терраса", "Две парковки", "Сервис 24/7", "Можно с питомцем"]);

        var chatElena = Chat(
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb1"),
            tverskaya.Id,
            DemoUserId,
            ElenaId,
            now.AddHours(-2),
            [
                Message(Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc1"), DemoUserId, "Здравствуйте! Интересует квартира на Тверской.", now.AddHours(-2), now.AddHours(-1)),
                Message(Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc2"), ElenaId, "Добрый день! Когда удобно посмотреть?", now.AddMinutes(-25), null)
            ]);

        var chatMikhail = Chat(
            Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbb2"),
            riviera.Id,
            DemoUserId,
            MikhailId,
            now.AddDays(-1),
            [
                Message(Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc3"), DemoUserId, "Готовы обсудить договор.", now.AddDays(-1).AddHours(-1), now.AddDays(-1)),
                Message(Guid.Parse("cccccccc-cccc-cccc-cccc-ccccccccccc4"), MikhailId, "Договор подготовлен, жду вас завтра.", now.AddDays(-1), now.AddHours(-12))
            ]);

        db.Users.AddRange(demoUser, alexander, elena, mikhail);
        db.Listings.AddRange(tverskaya, presnya, ostozhenka, riviera);
        db.Favorites.AddRange(
            new FavoriteEntity { UserId = DemoUserId, ListingId = tverskaya.Id, CreatedAt = now.AddDays(-1) },
            new FavoriteEntity { UserId = DemoUserId, ListingId = riviera.Id, CreatedAt = now.AddDays(-2) });
        db.Chats.AddRange(chatElena, chatMikhail);

        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task NormalizeLegacyDefaultAvatarsAsync(HomeSpaceDbContext db, CancellationToken cancellationToken)
    {
        await db.Users
            .Where(user => user.AvatarUrl == LegacyDefaultAvatarUrl)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(user => user.AvatarUrl, ""),
                cancellationToken);
    }

    private static async Task CleanupSmokeListingsAsync(HomeSpaceDbContext db, CancellationToken cancellationToken)
    {
        await db.Listings
            .Where(listing => listing.Title.StartsWith("Codex smoke"))
            .ExecuteDeleteAsync(cancellationToken);
    }

    private static UserEntity AgentUser(Guid id, string name, string email, string phone, string avatarUrl, DateTimeOffset createdAt)
    {
        return new UserEntity
        {
            Id = id,
            FullName = name,
            Email = email,
            PasswordHash = PasswordHasher.Hash("123456"),
            Phone = phone,
            City = "Москва",
            AvatarUrl = avatarUrl,
            CreatedAt = createdAt
        };
    }

    private static ListingEntity Listing(
        Guid id,
        Guid ownerId,
        string dealType,
        string objectType,
        string title,
        string city,
        string address,
        string district,
        string metroStation,
        int metroMinutes,
        decimal price,
        int rooms,
        decimal area,
        int floor,
        int totalFloors,
        int yearBuilt,
        string description,
        decimal latitude,
        decimal longitude,
        bool isVerified,
        DateTimeOffset publishedAt,
        IReadOnlyList<string> imageUrls,
        IReadOnlyList<string> amenities)
    {
        return new ListingEntity
        {
            Id = id,
            OwnerId = ownerId,
            DealType = dealType,
            ObjectType = objectType,
            Title = title,
            City = city,
            Address = address,
            District = district,
            MetroStation = metroStation,
            MetroMinutes = metroMinutes,
            Price = price,
            Rooms = rooms,
            Area = area,
            Floor = floor,
            TotalFloors = totalFloors,
            YearBuilt = yearBuilt,
            Description = description,
            Latitude = latitude,
            Longitude = longitude,
            IsVerified = isVerified,
            PublishedAt = publishedAt,
            UpdatedAt = publishedAt,
            Images = imageUrls.Select((url, index) => new ListingImageEntity
            {
                Id = Guid.NewGuid(),
                ListingId = id,
                ImageUrl = url,
                SortOrder = index
            }).ToArray(),
            Amenities = amenities.Select(name => new ListingAmenityEntity
            {
                Id = Guid.NewGuid(),
                ListingId = id,
                Name = name
            }).ToArray()
        };
    }

    private static ChatEntity Chat(Guid id, Guid listingId, Guid buyerId, Guid sellerId, DateTimeOffset createdAt, IReadOnlyList<MessageEntity> messages)
    {
        return new ChatEntity
        {
            Id = id,
            ListingId = listingId,
            BuyerId = buyerId,
            SellerId = sellerId,
            CreatedAt = createdAt,
            LastMessageAt = messages.Max(message => message.SentAt),
            Messages = messages.ToArray()
        };
    }

    private static MessageEntity Message(Guid id, Guid senderId, string text, DateTimeOffset sentAt, DateTimeOffset? readAt)
    {
        return new MessageEntity
        {
            Id = id,
            SenderId = senderId,
            Text = text,
            SentAt = sentAt,
            ReadAt = readAt
        };
    }
}
