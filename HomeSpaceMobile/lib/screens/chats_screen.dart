import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../theme/app_theme.dart';
import '../widgets/assistant_entry_card.dart';
import '../widgets/avatar_view.dart';
import '../widgets/loading_state.dart';
import 'assistant_screen.dart';
import 'chat_screen.dart';

class ChatsScreen extends StatefulWidget {
  const ChatsScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<ChatsScreen> createState() => _ChatsScreenState();
}

class _ChatsScreenState extends State<ChatsScreen> {
  Future<List<ChatThread>>? _future;

  @override
  void initState() {
    super.initState();
    _future = widget.api.chats();
  }

  void _refresh() {
    setState(() {
      _future = widget.api.chats();
    });
  }

  @override
  Widget build(BuildContext context) {
    return SafeArea(
      child: FutureBuilder<List<ChatThread>>(
        future: _future,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const LoadingState();
          }
          if (snapshot.hasError) {
            return ErrorState(
                message: snapshot.error.toString(), onRetry: _refresh);
          }
          final chats = snapshot.data ?? const <ChatThread>[];

          return ListView(
            padding: const EdgeInsets.fromLTRB(22, 18, 22, 110),
            children: [
              Row(
                children: [
                  const Icon(Icons.chat_bubble_outline_rounded,
                      color: AppTheme.blue),
                  const SizedBox(width: 12),
                  Text(
                    'Чаты',
                    style: Theme.of(context)
                        .textTheme
                        .headlineMedium
                        ?.copyWith(fontWeight: FontWeight.w900),
                  ),
                  const Spacer(),
                  IconButton.filledTonal(
                      onPressed: _refresh,
                      icon: const Icon(Icons.refresh_rounded)),
                ],
              ),
              const SizedBox(height: 20),
              if (chats.isEmpty)
                const SizedBox(
                  height: 420,
                  child: EmptyState(
                    icon: Icons.chat_bubble_outline_rounded,
                    title: 'Нет диалогов',
                    subtitle: 'Откройте объявление и напишите продавцу.',
                  ),
                )
              else
                for (final chat in chats)
                  _ChatTile(
                    chat: chat,
                    onTap: () async {
                      await Navigator.of(context).push(MaterialPageRoute(
                        builder: (_) =>
                            ChatScreen(api: widget.api, initialChat: chat),
                      ));
                      _refresh();
                    },
                  ),
              const SizedBox(height: 24),
              Text(
                'ИИ-помощь',
                style: Theme.of(context)
                    .textTheme
                    .titleMedium
                    ?.copyWith(fontWeight: FontWeight.w900),
              ),
              const SizedBox(height: 12),
              AssistantEntryCard(
                onTap: () => Navigator.of(context).push(MaterialPageRoute(
                  builder: (_) => AssistantScreen(api: widget.api),
                )),
              ),
            ],
          );
        },
      ),
    );
  }
}

class _ChatTile extends StatelessWidget {
  const _ChatTile({required this.chat, required this.onTap});

  final ChatThread chat;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Container(
      margin: const EdgeInsets.only(bottom: 16),
      decoration: BoxDecoration(
          color: Colors.white, borderRadius: BorderRadius.circular(24)),
      child: ListTile(
        onTap: onTap,
        contentPadding:
            const EdgeInsets.symmetric(horizontal: 16, vertical: 10),
        leading: Stack(
          children: [
            AvatarView(
              imageUrl: chat.agentAvatarUrl,
              radius: 28,
              showOnline: true,
              isOnline: chat.agentOnline,
            ),
          ],
        ),
        title: Text(chat.agentName,
            style: const TextStyle(fontWeight: FontWeight.w900)),
        subtitle: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(chat.propertyTitle,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(color: AppTheme.blue)),
            Text(chat.lastMessage,
                maxLines: 1, overflow: TextOverflow.ellipsis),
          ],
        ),
        trailing: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Text(_time(chat.lastMessageAt),
                style: const TextStyle(color: AppTheme.muted, fontSize: 12)),
            if (chat.unreadCount > 0) ...[
              const SizedBox(height: 6),
              CircleAvatar(
                radius: 11,
                backgroundColor: AppTheme.blue,
                child: Text('${chat.unreadCount}',
                    style: const TextStyle(color: Colors.white, fontSize: 12)),
              ),
            ],
          ],
        ),
      ),
    );
  }

  String _time(DateTime date) {
    final now = DateTime.now();
    if (now.difference(date).inDays == 0) {
      return '${date.hour.toString().padLeft(2, '0')}:${date.minute.toString().padLeft(2, '0')}';
    }
    return '${date.day}.${date.month.toString().padLeft(2, '0')}';
  }
}
