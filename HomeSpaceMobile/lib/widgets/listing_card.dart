import 'package:flutter/material.dart';

import '../models.dart';
import '../theme/app_theme.dart';

class ListingCard extends StatelessWidget {
  const ListingCard({
    super.key,
    required this.listing,
    required this.onTap,
    this.onFavoriteTap,
    this.showFavoriteButton = true,
  });

  final Listing listing;
  final VoidCallback onTap;
  final VoidCallback? onFavoriteTap;
  final bool showFavoriteButton;

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        margin: const EdgeInsets.only(bottom: 18),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(28),
          boxShadow: [
            BoxShadow(
              color: Colors.black.withValues(alpha: 0.05),
              blurRadius: 26,
              offset: const Offset(0, 12),
            ),
          ],
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            ClipRRect(
              borderRadius:
                  const BorderRadius.vertical(top: Radius.circular(28)),
              child: Stack(
                children: [
                  AspectRatio(
                    aspectRatio: 1.45,
                    child: listing.coverImageUrl.trim().isEmpty
                        ? const _ImagePlaceholder()
                        : Image.network(
                            listing.coverImageUrl,
                            fit: BoxFit.cover,
                            errorBuilder: (_, __, ___) =>
                                const _ImagePlaceholder(),
                          ),
                  ),
                  Positioned(
                    left: 16,
                    top: 16,
                    child: _Badge(
                        text:
                            listing.dealType == 'rent' ? 'Аренда' : 'Покупка'),
                  ),
                  if (listing.isVerified)
                    const Positioned(
                      left: 16,
                      bottom: 16,
                      child: _Badge(
                          text: 'Проверено', icon: Icons.verified_rounded),
                    ),
                  if (showFavoriteButton)
                    Positioned(
                      right: 12,
                      top: 12,
                      child: IconButton.filled(
                        onPressed: onFavoriteTap,
                        style:
                            IconButton.styleFrom(backgroundColor: Colors.white),
                        icon: Icon(
                          listing.isFavorite
                              ? Icons.favorite_rounded
                              : Icons.favorite_border_rounded,
                          color:
                              listing.isFavorite ? AppTheme.blue : AppTheme.ink,
                        ),
                      ),
                    ),
                ],
              ),
            ),
            Padding(
              padding: const EdgeInsets.all(18),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    listing.formattedPrice,
                    style: Theme.of(context)
                        .textTheme
                        .headlineSmall
                        ?.copyWith(fontWeight: FontWeight.w900),
                  ),
                  const SizedBox(height: 8),
                  Text(listing.title,
                      style: const TextStyle(
                          fontSize: 17, fontWeight: FontWeight.w700)),
                  const SizedBox(height: 6),
                  Text(listing.facts,
                      style: const TextStyle(color: AppTheme.muted)),
                  const SizedBox(height: 6),
                  Row(
                    children: [
                      const Icon(Icons.place_rounded,
                          size: 18, color: AppTheme.blue),
                      const SizedBox(width: 6),
                      Expanded(
                        child: Text(
                          '${listing.metroStation}, ${listing.metroMinutes} мин · ${listing.address}',
                          maxLines: 1,
                          overflow: TextOverflow.ellipsis,
                          style: const TextStyle(color: AppTheme.muted),
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _ImagePlaceholder extends StatelessWidget {
  const _ImagePlaceholder();

  @override
  Widget build(BuildContext context) {
    return Container(
      color: const Color(0xFFE8EAF2),
    );
  }
}

class _Badge extends StatelessWidget {
  const _Badge({required this.text, this.icon});

  final String text;
  final IconData? icon;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
      decoration: BoxDecoration(
        color: Colors.white.withValues(alpha: 0.92),
        borderRadius: BorderRadius.circular(999),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (icon != null) ...[
            Icon(icon, size: 16, color: AppTheme.blue),
            const SizedBox(width: 4),
          ],
          Text(text, style: const TextStyle(fontWeight: FontWeight.w700)),
        ],
      ),
    );
  }
}
