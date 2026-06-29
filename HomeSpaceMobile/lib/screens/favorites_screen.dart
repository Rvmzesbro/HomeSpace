import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../widgets/listing_card.dart';
import '../widgets/loading_state.dart';
import 'listing_details_screen.dart';

class FavoritesScreen extends StatefulWidget {
  const FavoritesScreen({
    super.key,
    required this.api,
    required this.refreshToken,
  });

  final ApiClient api;
  final int refreshToken;

  @override
  State<FavoritesScreen> createState() => _FavoritesScreenState();
}

class _FavoritesScreenState extends State<FavoritesScreen> {
  Future<List<Listing>>? _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.favorites();
  }

  @override
  void didUpdateWidget(covariant FavoritesScreen oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.refreshToken != widget.refreshToken) {
      _refresh();
    }
  }

  void _refresh() {
    setState(() {
      _future = widget.api.favorites();
    });
  }

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: FutureBuilder<List<Listing>>(
        future: _future,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const LoadingState();
          }
          if (snapshot.hasError) {
            return ErrorState(
                message: snapshot.error.toString(), onRetry: _refresh);
          }
          final listings = snapshot.data ?? const <Listing>[];

          return ListView(
            padding: const EdgeInsets.fromLTRB(22, 18, 22, 110),
            children: [
              Text(
                'Избранное',
                style: Theme.of(context)
                    .textTheme
                    .headlineMedium
                    ?.copyWith(fontWeight: FontWeight.w900),
              ),
              const SizedBox(height: 20),
              if (listings.isEmpty)
                const SizedBox(
                  height: 420,
                  child: EmptyState(
                    icon: Icons.favorite_border_rounded,
                    title: 'Пока пусто',
                    subtitle:
                        'Добавляйте объявления в избранное, чтобы быстро вернуться к ним.',
                  ),
                )
              else
                for (final listing in listings)
                  ListingCard(
                    listing: listing,
                    onTap: () async {
                      await Navigator.of(context).push(MaterialPageRoute(
                        builder: (_) => ListingDetailsScreen(
                            api: widget.api, listingId: listing.id),
                      ));
                      _refresh();
                    },
                    onFavoriteTap: () async {
                      await widget.api.removeFavorite(listing.id);
                      _refresh();
                    },
                  ),
            ],
          );
        },
      ),
    );
  }
}
