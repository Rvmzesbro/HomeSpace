import 'dart:convert';

import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:http/http.dart' as http;

import '../config/app_config.dart';
import '../models.dart';

class ApiException implements Exception {
  ApiException(this.message, this.statusCode);

  final String message;
  final int statusCode;

  @override
  String toString() => message;
}

class ApiClient {
  ApiClient({
    http.Client? httpClient,
    FlutterSecureStorage? storage,
  })  : _http = httpClient ?? http.Client(),
        _storage = storage ?? const FlutterSecureStorage();

  final http.Client _http;
  final FlutterSecureStorage _storage;
  String? _accessToken;

  String? get accessToken => _accessToken;

  Future<AuthResponse?> restoreSession() async {
    _accessToken = await _storage.read(key: 'accessToken');
    if (_accessToken == null) return null;

    try {
      final profile = await me();
      return AuthResponse(accessToken: _accessToken!, user: profile);
    } catch (_) {
      await logout();
      return null;
    }
  }

  Future<AuthResponse> login({
    required String email,
    required String password,
  }) async {
    final response = await _jsonRequest(
      'POST',
      '/auth/login',
      body: {'email': email, 'password': password},
      authenticated: false,
    );
    final auth = AuthResponse.fromJson(response);
    await _saveToken(auth.accessToken);
    return auth;
  }

  Future<AuthResponse> register({
    required String fullName,
    required String email,
    required String password,
    String? phone,
    String? city,
  }) async {
    final response = await _jsonRequest(
      'POST',
      '/auth/register',
      body: {
        'fullName': fullName,
        'email': email,
        'password': password,
        'phone': phone,
        'city': city,
      },
      authenticated: false,
    );
    final auth = AuthResponse.fromJson(response);
    await _saveToken(auth.accessToken);
    return auth;
  }

  Future<void> logout() async {
    _accessToken = null;
    await _storage.delete(key: 'accessToken');
  }

  Future<UserProfile> me() async {
    final response = await _jsonRequest('GET', '/auth/me');
    return UserProfile.fromJson(response);
  }

  Future<List<Listing>> listings({
    String? query,
    String? dealType,
    String? objectType,
    int? rooms,
    String? sortBy,
  }) async {
    final response = await _jsonRequest(
      'GET',
      '/listings',
      query: {
        if (query != null && query.isNotEmpty) 'query': query,
        if (dealType != null && dealType.isNotEmpty) 'dealType': dealType,
        if (objectType != null && objectType.isNotEmpty)
          'objectType': objectType,
        if (rooms != null) 'rooms': rooms.toString(),
        if (sortBy != null && sortBy.isNotEmpty) 'sortBy': sortBy,
      },
    );
    return _asList(response).map(Listing.fromJson).toList();
  }

  Future<Listing> listing(String id) async {
    final response = await _jsonRequest('GET', '/listings/$id');
    return Listing.fromJson(response);
  }

  Future<List<Listing>> myListings() async {
    final response = await _jsonRequest('GET', '/listings/my');
    return _asList(response).map(Listing.fromJson).toList();
  }

  Future<Listing> createListing(Map<String, dynamic> payload) async {
    final response = await _jsonRequest('POST', '/listings', body: payload);
    return Listing.fromJson(response);
  }

  Future<Listing> updateListing(String id, Map<String, dynamic> payload) async {
    final response = await _jsonRequest('PUT', '/listings/$id', body: payload);
    return Listing.fromJson(response);
  }

  Future<String> uploadListingImage(String filePath) async {
    final uri = Uri.parse('${AppConfig.apiUrl}/uploads/listing-images');
    final request = http.MultipartRequest('POST', uri)
      ..headers['Accept'] = 'application/json';

    if (_accessToken != null) {
      request.headers['Authorization'] = 'Bearer $_accessToken';
    }

    request.files.add(await http.MultipartFile.fromPath('file', filePath));

    final response = await _http.send(request);
    final bodyBytes = await response.stream.toBytes();
    final body = utf8.decode(bodyBytes);

    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException(_errorMessageFromBody(body, response.statusCode),
          response.statusCode);
    }

    if (body.isEmpty) return '';
    final decoded = jsonDecode(body);
    if (decoded is Map) {
      return decoded['url']?.toString() ?? '';
    }
    return '';
  }

  Future<void> deleteListing(String id) async {
    await _jsonRequest('DELETE', '/listings/$id');
  }

  Future<List<Listing>> favorites() async {
    final response = await _jsonRequest('GET', '/favorites');
    return _asList(response).map(Listing.fromJson).toList();
  }

  Future<Listing> addFavorite(String listingId) async {
    final response = await _jsonRequest('POST', '/favorites/$listingId');
    return Listing.fromJson(response);
  }

  Future<void> removeFavorite(String listingId) async {
    await _jsonRequest('DELETE', '/favorites/$listingId');
  }

  Future<List<ChatThread>> chats() async {
    final response = await _jsonRequest('GET', '/chats');
    return _asList(response).map(ChatThread.fromJson).toList();
  }

  Future<ChatThread> chat(String id) async {
    final response = await _jsonRequest('GET', '/chats/$id');
    return ChatThread.fromJson(response);
  }

  Future<ChatThread> createChat(String listingId) async {
    final response =
        await _jsonRequest('POST', '/chats', body: {'listingId': listingId});
    return ChatThread.fromJson(response);
  }

  Future<ChatThread> sendMessage(String chatId, String text) async {
    final response = await _jsonRequest('POST', '/chats/$chatId/messages',
        body: {'text': text});
    return ChatThread.fromJson(response);
  }

  Future<UserProfile> updateProfile(Map<String, dynamic> payload) async {
    final response = await _jsonRequest('PUT', '/profile', body: payload);
    return UserProfile.fromJson(response);
  }

  Future<List<AssistantMessage>> assistantMessages() async {
    final response = await _jsonRequest('GET', '/assistant/messages');
    return _asList(response).map(AssistantMessage.fromJson).toList();
  }

  Future<AssistantMessage> askAssistant({
    required String message,
    required List<AssistantMessage> history,
  }) async {
    final response = await _jsonRequest(
      'POST',
      '/assistant/chat',
      body: {
        'message': message,
        'history': history.map((item) => item.toJson()).toList(),
      },
    );
    final messageBody = response['message'];
    if (messageBody is Map) {
      return AssistantMessage.fromJson(
        messageBody.map((key, value) => MapEntry(key.toString(), value)),
      );
    }
    return AssistantMessage(role: 'assistant', content: messageBody.toString());
  }

  Future<void> _saveToken(String token) async {
    _accessToken = token;
    await _storage.write(key: 'accessToken', value: token);
  }

  Future<dynamic> _jsonRequest(
    String method,
    String path, {
    Map<String, String>? query,
    Map<String, dynamic>? body,
    bool authenticated = true,
  }) async {
    final uri =
        Uri.parse('${AppConfig.apiUrl}$path').replace(queryParameters: query);
    final headers = <String, String>{
      'Accept': 'application/json',
      if (body != null) 'Content-Type': 'application/json',
      if (authenticated && _accessToken != null)
        'Authorization': 'Bearer $_accessToken',
    };

    final requestBody = body == null ? null : jsonEncode(body);
    final response = switch (method) {
      'GET' => await _http.get(uri, headers: headers),
      'POST' => await _http.post(uri, headers: headers, body: requestBody),
      'PUT' => await _http.put(uri, headers: headers, body: requestBody),
      'DELETE' => await _http.delete(uri, headers: headers),
      _ => throw ArgumentError('Unsupported HTTP method $method'),
    };

    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw ApiException(_errorMessage(response), response.statusCode);
    }

    if (response.body.isEmpty) return <String, dynamic>{};
    return jsonDecode(utf8.decode(response.bodyBytes));
  }

  String _errorMessage(http.Response response) {
    if (response.body.isEmpty) return 'Ошибка API (${response.statusCode})';
    return _errorMessageFromBody(
        utf8.decode(response.bodyBytes), response.statusCode);
  }

  String _errorMessageFromBody(String body, int statusCode) {
    if (body.isEmpty) return 'Ошибка API ($statusCode)';
    try {
      final decoded = jsonDecode(body);
      return decoded is String ? decoded : decoded.toString();
    } catch (_) {
      return body;
    }
  }

  List<Map<String, dynamic>> _asList(dynamic value) {
    if (value is List) {
      return value
          .whereType<Map>()
          .map<Map<String, dynamic>>(
              (item) => item.map((key, item) => MapEntry(key.toString(), item)))
          .toList();
    }
    return const [];
  }
}
