import 'package:flutter/material.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../services/chat_realtime_service.dart';
import '../theme/app_theme.dart';
import '../widgets/avatar_view.dart';
import 'listing_details_screen.dart';

class ChatScreen extends StatefulWidget {
  const ChatScreen({
    super.key,
    required this.api,
    required this.initialChat,
  });

  final ApiClient api;
  final ChatThread initialChat;

  @override
  State<ChatScreen> createState() => _ChatScreenState();
}

class _ChatScreenState extends State<ChatScreen> {
  final _messageController = TextEditingController();
  final _realtime = ChatRealtimeService();
  late ChatThread _chat;
  bool _loading = false;
  String? _connectionLabel;

  @override
  void initState() {
    super.initState();
    _chat = widget.initialChat;
    _load();
    _connectRealtime();
  }

  @override
  void dispose() {
    _messageController.dispose();
    _realtime.disconnect();
    super.dispose();
  }

  Future<void> _load() async {
    setState(() => _loading = true);
    try {
      final chat = await widget.api.chat(widget.initialChat.id);
      if (!mounted) return;
      setState(() => _chat = chat);
    } catch (error) {
      if (!mounted) return;
      if (error is ApiException && error.statusCode == 404) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content:
                Text('Чат удален, потому что объявление больше не доступно.'),
          ),
        );
        Navigator.of(context).pop();
        return;
      }

      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.toString())));
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _connectRealtime() async {
    final token = widget.api.accessToken;
    if (token == null) return;

    try {
      await _realtime.connect(
        token: token,
        chatId: widget.initialChat.id,
        onChatUpdated: (chat) {
          if (mounted) setState(() => _chat = chat);
        },
      );
      if (mounted) setState(() => _connectionLabel = 'Онлайн');
    } catch (_) {
      if (mounted) setState(() => _connectionLabel = 'REST-режим');
    }
  }

  Future<void> _send() async {
    final text = _messageController.text.trim();
    if (text.isEmpty) return;
    _messageController.clear();

    try {
      final realtimeChat = await _realtime.send(_chat.id, text);
      if (realtimeChat != null) {
        setState(() => _chat = realtimeChat);
        return;
      }

      final chat = await widget.api.sendMessage(_chat.id, text);
      if (!mounted) return;
      setState(() => _chat = chat);
    } catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.toString())));
    }
  }

  Future<void> _openListing() async {
    await Navigator.of(context).push(MaterialPageRoute(
      builder: (_) => ListingDetailsScreen(
        api: widget.api,
        listingId:
            _chat.listing.id.isEmpty ? _chat.listingId : _chat.listing.id,
      ),
    ));
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Row(
          children: [
            AvatarView(
              imageUrl: _chat.agentAvatarUrl,
              radius: 18,
              showOnline: true,
              isOnline: _chat.agentOnline,
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(_chat.agentName,
                      style: const TextStyle(
                          fontSize: 16, fontWeight: FontWeight.w900)),
                  Text(
                    '${_chat.agentOnline ? 'Онлайн' : 'Не в сети'} · ${_connectionLabel ?? 'подключаемся'}',
                    style: const TextStyle(fontSize: 12, color: AppTheme.muted),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
      body: Column(
        children: [
          if (_loading) const LinearProgressIndicator(minHeight: 2),
          _ChatListingCard(
            listing: _chat.listing,
            fallbackTitle: _chat.propertyTitle,
            onTap: _openListing,
          ),
          Expanded(
            child: ListView.builder(
              reverse: true,
              padding: const EdgeInsets.fromLTRB(16, 20, 16, 20),
              itemCount: _chat.messages.length,
              itemBuilder: (context, index) {
                final message = _chat.messages.reversed.toList()[index];
                return Align(
                  alignment: message.isMine
                      ? Alignment.centerRight
                      : Alignment.centerLeft,
                  child: Container(
                    margin: const EdgeInsets.only(bottom: 10),
                    padding: const EdgeInsets.symmetric(
                        horizontal: 14, vertical: 12),
                    constraints: BoxConstraints(
                        maxWidth: MediaQuery.sizeOf(context).width * 0.76),
                    decoration: BoxDecoration(
                      color: message.isMine ? AppTheme.blue : Colors.white,
                      borderRadius: BorderRadius.circular(18).copyWith(
                        bottomRight:
                            message.isMine ? const Radius.circular(4) : null,
                        bottomLeft:
                            message.isMine ? null : const Radius.circular(4),
                      ),
                    ),
                    child: Text(
                      message.text,
                      style: TextStyle(
                          color: message.isMine ? Colors.white : AppTheme.ink,
                          height: 1.3),
                    ),
                  ),
                );
              },
            ),
          ),
          SafeArea(
            top: false,
            child: Padding(
              padding: const EdgeInsets.fromLTRB(16, 10, 16, 16),
              child: Row(
                children: [
                  Expanded(
                    child: TextField(
                      controller: _messageController,
                      minLines: 1,
                      maxLines: 4,
                      decoration: const InputDecoration(hintText: 'Сообщение'),
                    ),
                  ),
                  const SizedBox(width: 10),
                  IconButton.filled(
                    onPressed: _send,
                    icon: const Icon(Icons.send_rounded),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _ChatListingCard extends StatelessWidget {
  const _ChatListingCard({
    required this.listing,
    required this.fallbackTitle,
    required this.onTap,
  });

  final ChatListingPreview listing;
  final String fallbackTitle;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final title = listing.title.isEmpty ? fallbackTitle : listing.title;

    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 4),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(22),
        child: Container(
          padding: const EdgeInsets.all(10),
          decoration: BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.circular(22),
            boxShadow: [
              BoxShadow(
                color: Colors.black.withValues(alpha: 0.04),
                blurRadius: 18,
                offset: const Offset(0, 8),
              ),
            ],
          ),
          child: Row(
            children: [
              ClipRRect(
                borderRadius: BorderRadius.circular(16),
                child: SizedBox(
                  width: 76,
                  height: 64,
                  child: listing.coverImageUrl.trim().isEmpty
                      ? const _ListingImagePlaceholder()
                      : Image.network(
                          listing.coverImageUrl,
                          fit: BoxFit.cover,
                          errorBuilder: (_, __, ___) =>
                              const _ListingImagePlaceholder(),
                        ),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      title,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontWeight: FontWeight.w900),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      listing.formattedPrice,
                      style: const TextStyle(
                        color: AppTheme.blue,
                        fontWeight: FontWeight.w900,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      listing.address,
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style:
                          const TextStyle(color: AppTheme.muted, fontSize: 12),
                    ),
                  ],
                ),
              ),
              const Icon(Icons.chevron_right_rounded),
            ],
          ),
        ),
      ),
    );
  }
}

class _ListingImagePlaceholder extends StatelessWidget {
  const _ListingImagePlaceholder();

  @override
  Widget build(BuildContext context) {
    return Container(
      color: const Color(0xFFE8EAF2),
    );
  }
}
