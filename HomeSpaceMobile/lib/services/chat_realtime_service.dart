import 'package:signalr_netcore/signalr_client.dart';

import '../config/app_config.dart';
import '../models.dart';

class ChatRealtimeService {
  HubConnection? _connection;

  bool get isConnected => _connection?.state == HubConnectionState.Connected;

  Future<void> connect({
    required String token,
    required String chatId,
    required void Function(ChatThread chat) onChatUpdated,
  }) async {
    await disconnect();

    final options = HttpConnectionOptions(
      accessTokenFactory: () async => token,
    );

    _connection = HubConnectionBuilder()
        .withUrl(AppConfig.chatHubUrl, options: options)
        .withAutomaticReconnect()
        .build();

    _connection!.on('ChatUpdated', (arguments) {
      final payload = arguments?.isNotEmpty == true ? arguments!.first : null;
      if (payload is Map) {
        onChatUpdated(ChatThread.fromJson(
            payload.map((key, value) => MapEntry(key.toString(), value))));
      }
    });

    await _connection!.start();
    await _connection!.invoke('JoinChat', args: [chatId]);
  }

  Future<ChatThread?> send(String chatId, String text) async {
    if (!isConnected) return null;
    try {
      final result =
          await _connection!.invoke('SendMessage', args: [chatId, text]);
      if (result is Map) {
        return ChatThread.fromJson(
            result.map((key, value) => MapEntry(key.toString(), value)));
      }
    } catch (_) {
      return null;
    }
    return null;
  }

  Future<void> disconnect() async {
    final connection = _connection;
    _connection = null;
    if (connection != null) {
      await connection.stop();
    }
  }
}
