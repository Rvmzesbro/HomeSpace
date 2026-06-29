import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import 'chats_screen.dart';
import 'favorites_screen.dart';
import 'listing_form_screen.dart';
import 'listings_screen.dart';
import 'profile_screen.dart';

class HomeShell extends StatefulWidget {
  const HomeShell({
    super.key,
    required this.api,
    required this.initialProfile,
    required this.onLogout,
  });

  final ApiClient api;
  final UserProfile initialProfile;
  final Future<void> Function() onLogout;

  @override
  State<HomeShell> createState() => _HomeShellState();
}

class _HomeShellState extends State<HomeShell> {
  int _index = 0;
  int _favoritesRefreshToken = 0;

  @override
  Widget build(BuildContext context) {
    final screens = [
      ListingsScreen(api: widget.api, title: 'Главная', showHero: true),
      ListingsScreen(api: widget.api, title: 'Поиск', autofocusSearch: true),
      FavoritesScreen(
        api: widget.api,
        refreshToken: _favoritesRefreshToken,
      ),
      ChatsScreen(api: widget.api),
      ProfileScreen(
        api: widget.api,
        initialProfile: widget.initialProfile,
        onLogout: widget.onLogout,
        onCreateListing: _openCreateListing,
      ),
    ];

    return Scaffold(
      body: IndexedStack(index: _index, children: screens),
      bottomNavigationBar: DecoratedBox(
        decoration: const BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.vertical(top: Radius.circular(22)),
        ),
        child: ClipRRect(
          borderRadius: const BorderRadius.vertical(top: Radius.circular(22)),
          child: SafeArea(
            top: false,
            child: BottomNavigationBar(
              currentIndex: _index,
              onTap: (index) {
                setState(() {
                  _index = index;
                  if (index == 2) {
                    _favoritesRefreshToken++;
                  }
                });
              },
              items: const [
                BottomNavigationBarItem(
                    icon: Icon(Icons.home_outlined),
                    activeIcon: Icon(Icons.home_rounded),
                    label: 'Главная'),
                BottomNavigationBarItem(
                    icon: Icon(Icons.search_rounded), label: 'Поиск'),
                BottomNavigationBarItem(
                    icon: Icon(Icons.favorite_border_rounded),
                    activeIcon: Icon(Icons.favorite_rounded),
                    label: 'Избранное'),
                BottomNavigationBarItem(
                    icon: Icon(Icons.chat_bubble_outline_rounded),
                    activeIcon: Icon(Icons.chat_bubble_rounded),
                    label: 'Чаты'),
                BottomNavigationBarItem(
                    icon: Icon(Icons.person_outline_rounded),
                    activeIcon: Icon(Icons.person_rounded),
                    label: 'Профиль'),
              ],
            ),
          ),
        ),
      ),
    );
  }

  Future<void> _openCreateListing() async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => ListingFormScreen(api: widget.api),
    ));
  }
}
