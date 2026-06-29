import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../theme/app_theme.dart';
import '../widgets/assistant_entry_card.dart';
import '../widgets/listing_card.dart';
import '../widgets/loading_state.dart';
import 'assistant_screen.dart';
import 'listing_details_screen.dart';

class ListingsScreen extends StatefulWidget {
  const ListingsScreen({
    super.key,
    required this.api,
    required this.title,
    this.showHero = false,
    this.autofocusSearch = false,
  });

  final ApiClient api;
  final String title;
  final bool showHero;
  final bool autofocusSearch;

  @override
  State<ListingsScreen> createState() => _ListingsScreenState();
}

class _ListingsScreenState extends State<ListingsScreen> {
  final _searchController = TextEditingController();
  Future<List<Listing>>? _future;
  String? _dealType;
  String _sortBy = 'date_desc';

  @override
  void initState() {
    super.initState();
    _future = _load();
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<List<Listing>> _load() {
    return widget.api.listings(
      query: _searchController.text.trim(),
      dealType: _dealType,
      sortBy: _sortBy,
    );
  }

  void _refresh() {
    setState(() {
      _future = _load();
    });
  }

  Future<void> _toggleFavorite(Listing listing) async {
    try {
      if (listing.isFavorite) {
        await widget.api.removeFavorite(listing.id);
      } else {
        await widget.api.addFavorite(listing.id);
      }
      if (!mounted) return;
      setState(() {
        _future = (_future ?? _load()).then((items) {
          return items
              .map((item) => item.id == listing.id
                  ? item.copyWith(isFavorite: !listing.isFavorite)
                  : item)
              .toList();
        });
      });
    } catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.toString())));
    }
  }

  Future<void> _openDetails(Listing listing) async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) =>
          ListingDetailsScreen(api: widget.api, listingId: listing.id),
    ));
    _refresh();
  }

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: RefreshIndicator(
        onRefresh: () async {
          _refresh();
          final future = _future;
          if (future != null) {
            await future;
          }
        },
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
                Row(
                  children: [
                    Expanded(
                      child: Text(
                        widget.title,
                        style: Theme.of(context)
                            .textTheme
                            .headlineMedium
                            ?.copyWith(fontWeight: FontWeight.w900),
                      ),
                    ),
                    IconButton.filledTonal(
                      onPressed: () => _openFilters(context),
                      icon: const Icon(Icons.tune_rounded),
                    ),
                  ],
                ),
                const SizedBox(height: 18),
                TextField(
                  controller: _searchController,
                  autofocus: widget.autofocusSearch,
                  textInputAction: TextInputAction.search,
                  onSubmitted: (_) => _refresh(),
                  decoration: InputDecoration(
                    hintText: 'Город, район, метро или ЖК',
                    prefixIcon: const Icon(Icons.search_rounded),
                    suffixIcon: IconButton(
                      onPressed: _refresh,
                      icon: const Icon(Icons.arrow_forward_rounded),
                    ),
                  ),
                ),
                const SizedBox(height: 16),
                Row(
                  children: [
                    _FilterChip(
                      label: 'Все',
                      selected: _dealType == null,
                      onTap: () {
                        setState(() {
                          _dealType = null;
                          _future = _load();
                        });
                      },
                    ),
                    const SizedBox(width: 10),
                    _FilterChip(
                      label: 'Купить',
                      selected: _dealType == 'buy',
                      onTap: () {
                        setState(() {
                          _dealType = 'buy';
                          _future = _load();
                        });
                      },
                    ),
                    const SizedBox(width: 10),
                    _FilterChip(
                      label: 'Аренда',
                      selected: _dealType == 'rent',
                      onTap: () {
                        setState(() {
                          _dealType = 'rent';
                          _future = _load();
                        });
                      },
                    ),
                  ],
                ),
                if (widget.showHero) ...[
                  const SizedBox(height: 18),
                  AssistantEntryCard(
                    onTap: () => Navigator.of(context).push(MaterialPageRoute(
                      builder: (_) => AssistantScreen(api: widget.api),
                    )),
                  ),
                  const SizedBox(height: 24),
                  Text(
                    'Актуальные объявления',
                    style: Theme.of(context)
                        .textTheme
                        .titleLarge
                        ?.copyWith(fontWeight: FontWeight.w900),
                  ),
                  const SizedBox(height: 14),
                ] else
                  const SizedBox(height: 22),
                if (listings.isEmpty)
                  const SizedBox(
                    height: 360,
                    child: EmptyState(
                      title: 'Ничего не найдено',
                      subtitle: 'Попробуйте изменить запрос или фильтры.',
                    ),
                  )
                else
                  for (final listing in listings)
                    ListingCard(
                      listing: listing,
                      onTap: () => _openDetails(listing),
                      onFavoriteTap: () => _toggleFavorite(listing),
                    ),
              ],
            );
          },
        ),
      ),
    );
  }

  Future<void> _openFilters(BuildContext context) async {
    final selectedSort = await showModalBottomSheet<String>(
      context: context,
      showDragHandle: true,
      builder: (context) => SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(22),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text('Сортировка',
                  style: Theme.of(context)
                      .textTheme
                      .titleLarge
                      ?.copyWith(fontWeight: FontWeight.w900)),
              const SizedBox(height: 12),
              ListTile(
                title: const Text('Сначала новые'),
                onTap: () => Navigator.pop(context, 'date_desc'),
              ),
              ListTile(
                title: const Text('Цена по возрастанию'),
                onTap: () => Navigator.pop(context, 'price_asc'),
              ),
              ListTile(
                title: const Text('Цена по убыванию'),
                onTap: () => Navigator.pop(context, 'price_desc'),
              ),
            ],
          ),
        ),
      ),
    );

    if (selectedSort != null) {
      setState(() {
        _sortBy = selectedSort;
        _future = _load();
      });
    }
  }
}

class _FilterChip extends StatelessWidget {
  const _FilterChip({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return ActionChip(
      onPressed: onTap,
      label: Text(label),
      backgroundColor: selected ? AppTheme.blue : Colors.white,
      labelStyle: TextStyle(
        color: selected ? Colors.white : AppTheme.ink,
        fontWeight: FontWeight.w800,
      ),
      side: BorderSide.none,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(999)),
    );
  }
}
