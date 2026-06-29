using HomeSpaceApi.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HomeSpaceApi.Data;

public sealed class HomeSpaceDbContext(DbContextOptions<HomeSpaceDbContext> options) : DbContext(options)
{
    public DbSet<UserEntity> Users => Set<UserEntity>();

    public DbSet<ListingEntity> Listings => Set<ListingEntity>();

    public DbSet<ListingImageEntity> ListingImages => Set<ListingImageEntity>();

    public DbSet<ListingAmenityEntity> ListingAmenities => Set<ListingAmenityEntity>();

    public DbSet<FavoriteEntity> Favorites => Set<FavoriteEntity>();

    public DbSet<ChatEntity> Chats => Set<ChatEntity>();

    public DbSet<MessageEntity> Messages => Set<MessageEntity>();

    public DbSet<AssistantMessageEntity> AssistantMessages => Set<AssistantMessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserEntity>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.FullName).HasColumnName("full_name").HasMaxLength(160).IsRequired();
            entity.Property(user => user.Email).HasColumnName("email").HasMaxLength(255).IsRequired();
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash").IsRequired();
            entity.Property(user => user.Phone).HasColumnName("phone").HasMaxLength(64).IsRequired();
            entity.Property(user => user.City).HasColumnName("city").HasMaxLength(120).IsRequired();
            entity.Property(user => user.AvatarUrl).HasColumnName("avatar_url").IsRequired();
            entity.Property(user => user.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<ListingEntity>(entity =>
        {
            entity.ToTable("listings");
            entity.HasKey(listing => listing.Id);
            entity.Property(listing => listing.Id).HasColumnName("id");
            entity.Property(listing => listing.OwnerId).HasColumnName("owner_id");
            entity.Property(listing => listing.DealType).HasColumnName("deal_type").HasMaxLength(32).IsRequired();
            entity.Property(listing => listing.ObjectType).HasColumnName("object_type").HasMaxLength(32).IsRequired();
            entity.Property(listing => listing.Title).HasColumnName("title").HasMaxLength(220).IsRequired();
            entity.Property(listing => listing.City).HasColumnName("city").HasMaxLength(120).IsRequired();
            entity.Property(listing => listing.Address).HasColumnName("address").HasMaxLength(255).IsRequired();
            entity.Property(listing => listing.District).HasColumnName("district").HasMaxLength(120).IsRequired();
            entity.Property(listing => listing.MetroStation).HasColumnName("metro_station").HasMaxLength(120).IsRequired();
            entity.Property(listing => listing.MetroMinutes).HasColumnName("metro_minutes");
            entity.Property(listing => listing.Price).HasColumnName("price").HasColumnType("numeric(14,2)");
            entity.Property(listing => listing.Rooms).HasColumnName("rooms");
            entity.Property(listing => listing.Area).HasColumnName("area").HasColumnType("numeric(8,2)");
            entity.Property(listing => listing.Floor).HasColumnName("floor");
            entity.Property(listing => listing.TotalFloors).HasColumnName("total_floors");
            entity.Property(listing => listing.YearBuilt).HasColumnName("year_built");
            entity.Property(listing => listing.Description).HasColumnName("description").IsRequired();
            entity.Property(listing => listing.Latitude).HasColumnName("latitude").HasColumnType("numeric(10,7)");
            entity.Property(listing => listing.Longitude).HasColumnName("longitude").HasColumnType("numeric(10,7)");
            entity.Property(listing => listing.IsVerified).HasColumnName("is_verified");
            entity.Property(listing => listing.IsDeleted).HasColumnName("is_deleted");
            entity.Property(listing => listing.PublishedAt).HasColumnName("published_at");
            entity.Property(listing => listing.UpdatedAt).HasColumnName("updated_at");
            entity.HasOne(listing => listing.Owner)
                .WithMany(user => user.Listings)
                .HasForeignKey(listing => listing.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(listing => new { listing.City, listing.District, listing.MetroStation, listing.DealType, listing.ObjectType });
            entity.HasIndex(listing => listing.Price);
            entity.HasIndex(listing => listing.PublishedAt);
        });

        modelBuilder.Entity<ListingImageEntity>(entity =>
        {
            entity.ToTable("listing_images");
            entity.HasKey(image => image.Id);
            entity.Property(image => image.Id).HasColumnName("id");
            entity.Property(image => image.ListingId).HasColumnName("listing_id");
            entity.Property(image => image.ImageUrl).HasColumnName("image_url").IsRequired();
            entity.Property(image => image.SortOrder).HasColumnName("sort_order");
            entity.HasOne(image => image.Listing)
                .WithMany(listing => listing.Images)
                .HasForeignKey(image => image.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ListingAmenityEntity>(entity =>
        {
            entity.ToTable("listing_amenities");
            entity.HasKey(amenity => amenity.Id);
            entity.Property(amenity => amenity.Id).HasColumnName("id");
            entity.Property(amenity => amenity.ListingId).HasColumnName("listing_id");
            entity.Property(amenity => amenity.Name).HasColumnName("name").HasMaxLength(120).IsRequired();
            entity.HasOne(amenity => amenity.Listing)
                .WithMany(listing => listing.Amenities)
                .HasForeignKey(amenity => amenity.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FavoriteEntity>(entity =>
        {
            entity.ToTable("favorites");
            entity.HasKey(favorite => new { favorite.UserId, favorite.ListingId });
            entity.Property(favorite => favorite.UserId).HasColumnName("user_id");
            entity.Property(favorite => favorite.ListingId).HasColumnName("listing_id");
            entity.Property(favorite => favorite.CreatedAt).HasColumnName("created_at");
            entity.HasOne(favorite => favorite.User)
                .WithMany(user => user.Favorites)
                .HasForeignKey(favorite => favorite.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(favorite => favorite.Listing)
                .WithMany(listing => listing.Favorites)
                .HasForeignKey(favorite => favorite.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ChatEntity>(entity =>
        {
            entity.ToTable("chats");
            entity.HasKey(chat => chat.Id);
            entity.Property(chat => chat.Id).HasColumnName("id");
            entity.Property(chat => chat.ListingId).HasColumnName("listing_id");
            entity.Property(chat => chat.BuyerId).HasColumnName("buyer_id");
            entity.Property(chat => chat.SellerId).HasColumnName("seller_id");
            entity.Property(chat => chat.CreatedAt).HasColumnName("created_at");
            entity.Property(chat => chat.LastMessageAt).HasColumnName("last_message_at");
            entity.HasOne(chat => chat.Listing)
                .WithMany(listing => listing.Chats)
                .HasForeignKey(chat => chat.ListingId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(chat => chat.Buyer)
                .WithMany(user => user.BuyerChats)
                .HasForeignKey(chat => chat.BuyerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(chat => chat.Seller)
                .WithMany(user => user.SellerChats)
                .HasForeignKey(chat => chat.SellerId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(chat => new { chat.ListingId, chat.BuyerId, chat.SellerId }).IsUnique();
        });

        modelBuilder.Entity<MessageEntity>(entity =>
        {
            entity.ToTable("messages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Id).HasColumnName("id");
            entity.Property(message => message.ChatId).HasColumnName("chat_id");
            entity.Property(message => message.SenderId).HasColumnName("sender_id");
            entity.Property(message => message.Text).HasColumnName("text").IsRequired();
            entity.Property(message => message.SentAt).HasColumnName("sent_at");
            entity.Property(message => message.ReadAt).HasColumnName("read_at");
            entity.HasOne(message => message.Chat)
                .WithMany(chat => chat.Messages)
                .HasForeignKey(message => message.ChatId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(message => message.Sender)
                .WithMany(user => user.Messages)
                .HasForeignKey(message => message.SenderId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(message => new { message.ChatId, message.SentAt });
        });

        modelBuilder.Entity<AssistantMessageEntity>(entity =>
        {
            entity.ToTable("assistant_messages");
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Id).HasColumnName("id");
            entity.Property(message => message.UserId).HasColumnName("user_id");
            entity.Property(message => message.Role).HasColumnName("role").HasMaxLength(32).IsRequired();
            entity.Property(message => message.Content).HasColumnName("content").IsRequired();
            entity.Property(message => message.ListingIds).HasColumnName("listing_ids").IsRequired();
            entity.Property(message => message.CreatedAt).HasColumnName("created_at").IsRequired();
            entity.HasOne(message => message.User)
                .WithMany(user => user.AssistantMessages)
                .HasForeignKey(message => message.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(message => new { message.UserId, message.CreatedAt });
        });
    }
}
