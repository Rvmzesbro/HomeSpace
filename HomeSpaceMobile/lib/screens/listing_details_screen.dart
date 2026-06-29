import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../theme/app_theme.dart';
import '../widgets/avatar_view.dart';
import '../widgets/loading_state.dart';
import 'chat_screen.dart';

class ListingDetailsScreen extends StatefulWidget {
  const ListingDetailsScreen({
    super.key,
    required this.api,
    required this.listingId,
    this.isOwnerView = false,
  });

  final ApiClient api;
  final String listingId;
  final bool isOwnerView;

  @override
  State<ListingDetailsScreen> createState() => _ListingDetailsScreenState();
}

class _ListingDetailsScreenState extends State<ListingDetailsScreen> {
  Future<Listing>? _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.listing(widget.listingId);
  }

  Future<void> _toggleFavorite(Listing listing) async {
    if (listing.isFavorite) {
      await widget.api.removeFavorite(listing.id);
    } else {
      await widget.api.addFavorite(listing.id);
    }
    setState(() {
      _future = widget.api.listing(widget.listingId);
    });
  }

  Future<void> _openChat(Listing listing) async {
    final chat = await widget.api.createChat(listing.id);
    if (!mounted) return;
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => ChatScreen(api: widget.api, initialChat: chat),
    ));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: FutureBuilder<Listing>(
        future: _future,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const LoadingState();
          }
          if (snapshot.hasError) {
            return ErrorState(
              message: snapshot.error.toString(),
              onRetry: () {
                setState(() {
                  _future = widget.api.listing(widget.listingId);
                });
              },
            );
          }

          final listing = snapshot.data!;
          return CustomScrollView(
            slivers: [
              SliverAppBar(
                expandedHeight: 330,
                pinned: true,
                leading: IconButton(
                  onPressed: () => Navigator.pop(context),
                  style: _imageOverlayButtonStyle(),
                  icon: const Icon(Icons.arrow_back_rounded),
                ),
                actions: widget.isOwnerView
                    ? null
                    : [
                        IconButton(
                          onPressed: () => _toggleFavorite(listing),
                          style: _imageOverlayButtonStyle(),
                          icon: Icon(listing.isFavorite
                              ? Icons.favorite_rounded
                              : Icons.favorite_border_rounded),
                        ),
                        const SizedBox(width: 10),
                      ],
                flexibleSpace: FlexibleSpaceBar(
                  background: PageView(
                    children: [
                      if (listing.galleryImageUrls.isEmpty)
                        const _DetailsImagePlaceholder()
                      else
                        for (final imageUrl in listing.galleryImageUrls)
                          imageUrl.trim().isEmpty
                              ? const _DetailsImagePlaceholder()
                              : Image.network(
                                  imageUrl,
                                  fit: BoxFit.cover,
                                  errorBuilder: (_, __, ___) =>
                                      const _DetailsImagePlaceholder(),
                                ),
                    ],
                  ),
                ),
              ),
              SliverToBoxAdapter(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(22, 24, 22, 120),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: Text(
                              listing.formattedPrice,
                              style: Theme.of(context)
                                  .textTheme
                                  .headlineMedium
                                  ?.copyWith(fontWeight: FontWeight.w900),
                            ),
                          ),
                          if (listing.isVerified)
                            const Chip(
                              avatar: Icon(Icons.verified_rounded,
                                  color: AppTheme.blue, size: 18),
                              label: Text('Проверено'),
                              backgroundColor: Colors.white,
                              side: BorderSide.none,
                            ),
                        ],
                      ),
                      const SizedBox(height: 10),
                      Text(listing.title,
                          style: const TextStyle(
                              fontSize: 22, fontWeight: FontWeight.w800)),
                      const SizedBox(height: 8),
                      Text(listing.address,
                          style: const TextStyle(
                              color: AppTheme.muted, fontSize: 16)),
                      const SizedBox(height: 22),
                      Wrap(
                        spacing: 10,
                        runSpacing: 10,
                        children: [
                          _Fact(label: '${listing.rooms}', caption: 'комнат'),
                          _Fact(
                              label: '${listing.area.round()}', caption: 'м²'),
                          _Fact(
                              label: '${listing.floor}/${listing.totalFloors}',
                              caption: 'этаж'),
                          _Fact(label: '${listing.yearBuilt}', caption: 'год'),
                        ],
                      ),
                      const SizedBox(height: 26),
                      Text('Описание',
                          style: Theme.of(context)
                              .textTheme
                              .titleLarge
                              ?.copyWith(fontWeight: FontWeight.w900)),
                      const SizedBox(height: 10),
                      Text(listing.description,
                          style: const TextStyle(fontSize: 16, height: 1.45)),
                      const SizedBox(height: 26),
                      Text('Удобства',
                          style: Theme.of(context)
                              .textTheme
                              .titleLarge
                              ?.copyWith(fontWeight: FontWeight.w900)),
                      const SizedBox(height: 10),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: [
                          for (final item in listing.amenities)
                            Chip(
                                label: Text(item),
                                backgroundColor: Colors.white,
                                side: BorderSide.none),
                        ],
                      ),
                      const SizedBox(height: 26),
                      Container(
                        padding: const EdgeInsets.all(18),
                        decoration: BoxDecoration(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(24)),
                        child: Row(
                          children: [
                            AvatarView(
                              imageUrl: listing.agent.avatarUrl,
                              radius: 30,
                              showOnline: true,
                              isOnline: listing.agent.isOnline,
                            ),
                            const SizedBox(width: 14),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(listing.agent.name,
                                      style: const TextStyle(
                                          fontWeight: FontWeight.w900,
                                          fontSize: 16)),
                                  Text(
                                      '${listing.agent.role} · ${listing.agent.rating} (${listing.agent.reviewCount})'),
                                ],
                              ),
                            ),
                            if (!widget.isOwnerView)
                              IconButton.filled(
                                onPressed: () => _openChat(listing),
                                icon: const Icon(Icons.chat_bubble_rounded),
                              ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
            ],
          );
        },
      ),
      bottomNavigationBar: widget.isOwnerView
          ? null
          : SafeArea(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(18, 10, 18, 18),
                child: ElevatedButton.icon(
                  onPressed: () async {
                    final future = _future;
                    if (future == null) return;
                    final listing = await future;
                    await _openChat(listing);
                  },
                  icon: const Icon(Icons.chat_rounded),
                  label: const Text('Написать продавцу'),
                ),
              ),
            ),
    );
  }
}

ButtonStyle _imageOverlayButtonStyle() {
  return IconButton.styleFrom(
    backgroundColor: Colors.white.withValues(alpha: 0.72),
    foregroundColor: AppTheme.ink,
    surfaceTintColor: Colors.transparent,
    shadowColor: Colors.black.withValues(alpha: 0.12),
  );
}

class _DetailsImagePlaceholder extends StatelessWidget {
  const _DetailsImagePlaceholder();

  @override
  Widget build(BuildContext context) {
    return Container(
      color: const Color(0xFFE8EAF2),
    );
  }
}

class _Fact extends StatelessWidget {
  const _Fact({required this.label, required this.caption});

  final String label;
  final String caption;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 92,
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
          color: Colors.white, borderRadius: BorderRadius.circular(20)),
      child: Column(
        children: [
          Text(label,
              style:
                  const TextStyle(fontSize: 20, fontWeight: FontWeight.w900)),
          const SizedBox(height: 4),
          Text(caption, style: const TextStyle(color: AppTheme.muted)),
        ],
      ),
    );
  }
}
