import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../theme/app_theme.dart';
import '../widgets/avatar_view.dart';
import 'assistant_screen.dart';
import 'my_listings_screen.dart';
import 'profile_settings_screen.dart';

class ProfileScreen extends StatefulWidget {
  const ProfileScreen({
    super.key,
    required this.api,
    required this.initialProfile,
    required this.onLogout,
    required this.onCreateListing,
  });

  final ApiClient api;
  final UserProfile initialProfile;
  final Future<void> Function() onLogout;
  final VoidCallback onCreateListing;

  @override
  State<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends State<ProfileScreen> {
  late Future<UserProfile> _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.me();
  }

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: FutureBuilder<UserProfile>(
        future: _future,
        initialData: widget.initialProfile,
        builder: (context, snapshot) {
          final profile = snapshot.data ?? widget.initialProfile;
          return ListView(
            padding: const EdgeInsets.fromLTRB(22, 18, 22, 110),
            children: [
              Text(
                'Профиль',
                style: Theme.of(context)
                    .textTheme
                    .headlineMedium
                    ?.copyWith(fontWeight: FontWeight.w900),
              ),
              const SizedBox(height: 22),
              Container(
                padding: const EdgeInsets.all(20),
                decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(28)),
                child: Row(
                  children: [
                    AvatarView(imageUrl: profile.avatarUrl, radius: 36),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(profile.fullName,
                              style: const TextStyle(
                                  fontWeight: FontWeight.w900, fontSize: 20)),
                          const SizedBox(height: 4),
                          Text(profile.email,
                              style: const TextStyle(color: AppTheme.muted)),
                          const SizedBox(height: 4),
                          Text(profile.city,
                              style: const TextStyle(color: AppTheme.muted)),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
              const SizedBox(height: 16),
              Row(
                children: [
                  Expanded(
                      child: _Metric(
                          label: 'Избранное',
                          value: '${profile.favoriteCount}')),
                  const SizedBox(width: 12),
                  Expanded(
                      child: _Metric(
                          label: 'Чаты', value: '${profile.activeChats}')),
                  const SizedBox(width: 12),
                  Expanded(
                      child: _Metric(
                          label: 'Поиски', value: '${profile.savedSearches}')),
                ],
              ),
              const SizedBox(height: 22),
              ElevatedButton.icon(
                onPressed: widget.onCreateListing,
                icon: const Icon(Icons.add_home_work_rounded),
                label: const Text('Создать объявление'),
              ),
              const SizedBox(height: 18),
              _ProfileTile(
                icon: Icons.apartment_rounded,
                title: 'Мои объявления',
                subtitle: 'Редактирование и удаление объектов',
                onTap: () async {
                  await Navigator.of(context).push(MaterialPageRoute(
                    builder: (_) => MyListingsScreen(api: widget.api),
                  ));
                  setState(() {
                    _future = widget.api.me();
                  });
                },
              ),
              _ProfileTile(
                icon: Icons.settings_outlined,
                title: 'Настройки',
                subtitle: 'Профиль, город, уведомления',
                onTap: () async {
                  final updated = await Navigator.of(context).push<UserProfile>(
                    MaterialPageRoute(
                      builder: (_) => ProfileSettingsScreen(
                        api: widget.api,
                        initialProfile: profile,
                      ),
                    ),
                  );
                  if (updated != null) {
                    setState(() {
                      _future = Future.value(updated);
                    });
                  }
                },
              ),
              _ProfileTile(
                icon: Icons.auto_awesome_rounded,
                title: 'ИИ-асистент',
                subtitle: 'Помощь по поиску, сделкам и приложению',
                onTap: () => Navigator.of(context).push(
                  MaterialPageRoute(
                    builder: (_) => AssistantScreen(api: widget.api),
                  ),
                ),
              ),
              _ProfileTile(
                icon: Icons.logout_rounded,
                title: 'Выйти',
                subtitle: 'Завершить текущую сессию',
                onTap: widget.onLogout,
              ),
            ],
          );
        },
      ),
    );
  }
}

class _Metric extends StatelessWidget {
  const _Metric({required this.label, required this.value});

  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
          color: Colors.white, borderRadius: BorderRadius.circular(22)),
      child: Column(
        children: [
          Text(value,
              style:
                  const TextStyle(fontSize: 24, fontWeight: FontWeight.w900)),
          const SizedBox(height: 4),
          Text(label,
              style: const TextStyle(color: AppTheme.muted, fontSize: 12)),
        ],
      ),
    );
  }
}

class _ProfileTile extends StatelessWidget {
  const _ProfileTile({
    required this.icon,
    required this.title,
    required this.subtitle,
    required this.onTap,
  });

  final IconData icon;
  final String title;
  final String subtitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 12),
      decoration: BoxDecoration(
          color: Colors.white, borderRadius: BorderRadius.circular(22)),
      child: ListTile(
        onTap: onTap,
        leading: CircleAvatar(
          backgroundColor: const Color(0xFFEAF0FF),
          child: Icon(icon, color: AppTheme.blue),
        ),
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.w900)),
        subtitle: Text(subtitle),
        trailing: const Icon(Icons.chevron_right_rounded),
      ),
    );
  }
}
