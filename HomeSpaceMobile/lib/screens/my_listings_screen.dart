import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../widgets/listing_card.dart';
import '../widgets/loading_state.dart';
import 'listing_details_screen.dart';
import 'listing_form_screen.dart';

class MyListingsScreen extends StatefulWidget {
  const MyListingsScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<MyListingsScreen> createState() => _MyListingsScreenState();
}

class _MyListingsScreenState extends State<MyListingsScreen> {
  Future<List<Listing>>? _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.myListings();
  }

  void _refresh() {
    setState(() {
      _future = widget.api.myListings();
    });
  }

  Future<void> _editListing(Listing listing) async {
    final changed = await Navigator.of(context).push<bool>(MaterialPageRoute(
      builder: (_) => ListingFormScreen(api: widget.api, listing: listing),
    ));
    if (changed == true) {
      _refresh();
    }
  }

  Future<void> _deleteListing(Listing listing) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Удалить объявление?'),
        content: Text('“${listing.title}” больше не будет отображаться.'),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: const Text('Отмена'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Удалить'),
          ),
        ],
      ),
    );

    if (confirmed != true) return;

    try {
      await widget.api.deleteListing(listing.id);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Объявление удалено')),
      );
      _refresh();
    } catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Мои объявления')),
      body: FutureBuilder<List<Listing>>(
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

          if (listings.isEmpty) {
            return const EmptyState(
              title: 'Нет объявлений',
              subtitle: 'Создайте первое объявление из профиля.',
              icon: Icons.add_home_work_outlined,
            );
          }

          return ListView(
            padding: const EdgeInsets.fromLTRB(22, 12, 22, 30),
            children: [
              for (final listing in listings)
                Column(
                  children: [
                    ListingCard(
                      listing: listing,
                      onTap: () async {
                        await Navigator.of(context).push(MaterialPageRoute(
                          builder: (_) => ListingDetailsScreen(
                            api: widget.api,
                            listingId: listing.id,
                            isOwnerView: true,
                          ),
                        ));
                        _refresh();
                      },
                      showFavoriteButton: false,
                    ),
                    Row(
                      children: [
                        Expanded(
                          child: OutlinedButton.icon(
                            onPressed: () => _editListing(listing),
                            icon: const Icon(Icons.edit_rounded),
                            label: const Text('Редактировать'),
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: OutlinedButton.icon(
                            onPressed: () => _deleteListing(listing),
                            icon: const Icon(Icons.delete_outline_rounded),
                            label: const Text('Удалить'),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 22),
                  ],
                ),
            ],
          );
        },
      ),
    );
  }
}
