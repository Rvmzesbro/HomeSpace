class Agent {
  const Agent({
    required this.id,
    required this.name,
    required this.role,
    required this.rating,
    required this.reviewCount,
    required this.avatarUrl,
    required this.isOnline,
  });

  final String id;
  final String name;
  final String role;
  final double rating;
  final int reviewCount;
  final String avatarUrl;
  final bool isOnline;

  factory Agent.fromJson(Map<String, dynamic> json) => Agent(
        id: _string(json['id']),
        name: _string(json['name']),
        role: _string(json['role']),
        rating: _double(json['rating']),
        reviewCount: _int(json['reviewCount']),
        avatarUrl: _string(json['avatarUrl']),
        isOnline: json['isOnline'] == true,
      );
}

class LocationPoint {
  const LocationPoint({
    required this.latitude,
    required this.longitude,
    required this.address,
  });

  final double latitude;
  final double longitude;
  final String address;

  factory LocationPoint.fromJson(Map<String, dynamic> json) => LocationPoint(
        latitude: _double(json['latitude']),
        longitude: _double(json['longitude']),
        address: _string(json['address']),
      );
}

class Listing {
  const Listing({
    required this.id,
    required this.ownerId,
    required this.dealType,
    required this.objectType,
    required this.title,
    required this.city,
    required this.address,
    required this.district,
    required this.metroStation,
    required this.metroMinutes,
    required this.price,
    required this.rooms,
    required this.area,
    required this.floor,
    required this.totalFloors,
    required this.yearBuilt,
    required this.description,
    required this.publishedAt,
    required this.isVerified,
    required this.isFavorite,
    required this.coverImageUrl,
    required this.galleryImageUrls,
    required this.location,
    required this.agent,
    required this.amenities,
  });

  final String id;
  final String ownerId;
  final String dealType;
  final String objectType;
  final String title;
  final String city;
  final String address;
  final String district;
  final String metroStation;
  final int metroMinutes;
  final double price;
  final int rooms;
  final double area;
  final int floor;
  final int totalFloors;
  final int yearBuilt;
  final String description;
  final DateTime publishedAt;
  final bool isVerified;
  final bool isFavorite;
  final String coverImageUrl;
  final List<String> galleryImageUrls;
  final LocationPoint location;
  final Agent agent;
  final List<String> amenities;

  String get formattedPrice {
    final value = price.round().toString().replaceAllMapped(
          RegExp(r'\B(?=(\d{3})+(?!\d))'),
          (match) => ' ',
        );
    return dealType == 'rent' ? '$value ₽/мес' : '$value ₽';
  }

  String get facts =>
      '$rooms комн. · ${area.round()} м² · $floor/$totalFloors эт.';

  Listing copyWith({bool? isFavorite}) => Listing(
        id: id,
        ownerId: ownerId,
        dealType: dealType,
        objectType: objectType,
        title: title,
        city: city,
        address: address,
        district: district,
        metroStation: metroStation,
        metroMinutes: metroMinutes,
        price: price,
        rooms: rooms,
        area: area,
        floor: floor,
        totalFloors: totalFloors,
        yearBuilt: yearBuilt,
        description: description,
        publishedAt: publishedAt,
        isVerified: isVerified,
        isFavorite: isFavorite ?? this.isFavorite,
        coverImageUrl: coverImageUrl,
        galleryImageUrls: galleryImageUrls,
        location: location,
        agent: agent,
        amenities: amenities,
      );

  factory Listing.fromJson(Map<String, dynamic> json) => Listing(
        id: _string(json['id']),
        ownerId: _string(json['ownerId']),
        dealType: _string(json['dealType']),
        objectType: _string(json['objectType']),
        title: _string(json['title']),
        city: _string(json['city']),
        address: _string(json['address']),
        district: _string(json['district']),
        metroStation: _string(json['metroStation']),
        metroMinutes: _int(json['metroMinutes']),
        price: _double(json['price']),
        rooms: _int(json['rooms']),
        area: _double(json['area']),
        floor: _int(json['floor']),
        totalFloors: _int(json['totalFloors']),
        yearBuilt: _int(json['yearBuilt']),
        description: _string(json['description']),
        publishedAt:
            DateTime.tryParse(_string(json['publishedAt'])) ?? DateTime.now(),
        isVerified: json['isVerified'] == true,
        isFavorite: json['isFavorite'] == true,
        coverImageUrl: _string(json['coverImageUrl']),
        galleryImageUrls: _list(json['galleryImageUrls']),
        location: LocationPoint.fromJson(_map(json['location'])),
        agent: Agent.fromJson(_map(json['agent'])),
        amenities: _list(json['amenities']),
      );
}

class ChatMessage {
  const ChatMessage({
    required this.id,
    required this.senderId,
    required this.text,
    required this.sentAt,
    required this.isMine,
  });

  final String id;
  final String senderId;
  final String text;
  final DateTime sentAt;
  final bool isMine;

  factory ChatMessage.fromJson(Map<String, dynamic> json) => ChatMessage(
        id: _string(json['id']),
        senderId: _string(json['senderId']),
        text: _string(json['text']),
        sentAt: DateTime.tryParse(_string(json['sentAt'])) ?? DateTime.now(),
        isMine: json['isMine'] == true,
      );
}

class ChatThread {
  const ChatThread({
    required this.id,
    required this.listingId,
    required this.buyerId,
    required this.sellerId,
    required this.agentName,
    required this.agentAvatarUrl,
    required this.agentOnline,
    required this.propertyTitle,
    required this.listing,
    required this.lastMessage,
    required this.lastMessageAt,
    required this.unreadCount,
    required this.messages,
  });

  final String id;
  final String listingId;
  final String buyerId;
  final String sellerId;
  final String agentName;
  final String agentAvatarUrl;
  final bool agentOnline;
  final String propertyTitle;
  final ChatListingPreview listing;
  final String lastMessage;
  final DateTime lastMessageAt;
  final int unreadCount;
  final List<ChatMessage> messages;

  factory ChatThread.fromJson(Map<String, dynamic> json) => ChatThread(
        id: _string(json['id']),
        listingId: _string(json['listingId']),
        buyerId: _string(json['buyerId']),
        sellerId: _string(json['sellerId']),
        agentName: _string(json['agentName']),
        agentAvatarUrl: _string(json['agentAvatarUrl']),
        agentOnline: json['agentOnline'] == true,
        propertyTitle: _string(json['propertyTitle']),
        listing: ChatListingPreview.fromJson(_map(json['listing'])),
        lastMessage: _string(json['lastMessage']),
        lastMessageAt:
            DateTime.tryParse(_string(json['lastMessageAt'])) ?? DateTime.now(),
        unreadCount: _int(json['unreadCount']),
        messages: _maps(json['messages']).map(ChatMessage.fromJson).toList(),
      );
}

class ChatListingPreview {
  const ChatListingPreview({
    required this.id,
    required this.title,
    required this.price,
    required this.coverImageUrl,
    required this.address,
  });

  final String id;
  final String title;
  final double price;
  final String coverImageUrl;
  final String address;

  String get formattedPrice {
    final value = price.round().toString().replaceAllMapped(
          RegExp(r'\B(?=(\d{3})+(?!\d))'),
          (match) => ' ',
        );
    return '$value ₽';
  }

  factory ChatListingPreview.fromJson(Map<String, dynamic> json) =>
      ChatListingPreview(
        id: _string(json['id']),
        title: _string(json['title']),
        price: _double(json['price']),
        coverImageUrl: _string(json['coverImageUrl']),
        address: _string(json['address']),
      );
}

class AssistantMessage {
  const AssistantMessage({
    this.id = '',
    required this.role,
    required this.content,
    this.sentAt,
    this.listings = const [],
  });

  final String id;
  final String role;
  final String content;
  final DateTime? sentAt;
  final List<AssistantListingPreview> listings;

  bool get isLocalOnly => id.isEmpty;

  Map<String, dynamic> toJson() => {
        'role': role,
        'content': content,
      };

  factory AssistantMessage.fromJson(Map<String, dynamic> json) =>
      AssistantMessage(
        id: _string(json['id']),
        role: _string(json['role']),
        content: _string(json['content']),
        sentAt: DateTime.tryParse(_string(json['sentAt'])),
        listings: _maps(json['listings'])
            .map(AssistantListingPreview.fromJson)
            .toList(),
      );
}

class AssistantListingPreview {
  const AssistantListingPreview({
    required this.id,
    required this.title,
    required this.price,
    required this.coverImageUrl,
    required this.address,
    required this.dealType,
    required this.rooms,
    required this.area,
    required this.floor,
    required this.totalFloors,
    required this.metroStation,
    required this.metroMinutes,
  });

  final String id;
  final String title;
  final double price;
  final String coverImageUrl;
  final String address;
  final String dealType;
  final int rooms;
  final double area;
  final int floor;
  final int totalFloors;
  final String metroStation;
  final int metroMinutes;

  String get formattedPrice {
    final value = price.round().toString().replaceAllMapped(
          RegExp(r'\B(?=(\d{3})+(?!\d))'),
          (match) => ' ',
        );
    return dealType == 'rent' ? '$value ₽/мес' : '$value ₽';
  }

  String get facts =>
      '$rooms комн. · ${area.round()} м² · $floor/$totalFloors эт.';

  String get locationLine {
    final metro =
        metroStation.isEmpty ? '' : '$metroStation, $metroMinutes мин';
    if (address.isEmpty) return metro;
    if (metro.isEmpty) return address;
    return '$metro · $address';
  }

  factory AssistantListingPreview.fromJson(Map<String, dynamic> json) =>
      AssistantListingPreview(
        id: _string(json['id']),
        title: _string(json['title']),
        price: _double(json['price']),
        coverImageUrl: _string(json['coverImageUrl']),
        address: _string(json['address']),
        dealType: _string(json['dealType']),
        rooms: _int(json['rooms']),
        area: _double(json['area']),
        floor: _int(json['floor']),
        totalFloors: _int(json['totalFloors']),
        metroStation: _string(json['metroStation']),
        metroMinutes: _int(json['metroMinutes']),
      );
}

class UserProfile {
  const UserProfile({
    required this.id,
    required this.fullName,
    required this.city,
    required this.phone,
    required this.email,
    required this.avatarUrl,
    required this.savedSearches,
    required this.favoriteCount,
    required this.activeChats,
  });

  final String id;
  final String fullName;
  final String city;
  final String phone;
  final String email;
  final String avatarUrl;
  final int savedSearches;
  final int favoriteCount;
  final int activeChats;

  factory UserProfile.fromJson(Map<String, dynamic> json) => UserProfile(
        id: _string(json['id']),
        fullName: _string(json['fullName']),
        city: _string(json['city']),
        phone: _string(json['phone']),
        email: _string(json['email']),
        avatarUrl: _string(json['avatarUrl']),
        savedSearches: _int(json['savedSearches']),
        favoriteCount: _int(json['favoriteCount']),
        activeChats: _int(json['activeChats']),
      );
}

class AuthResponse {
  const AuthResponse({required this.accessToken, required this.user});

  final String accessToken;
  final UserProfile user;

  factory AuthResponse.fromJson(Map<String, dynamic> json) => AuthResponse(
        accessToken: _string(json['accessToken']),
        user: UserProfile.fromJson(_map(json['user'])),
      );
}

String _string(dynamic value) => value?.toString() ?? '';

int _int(dynamic value) {
  if (value is int) return value;
  if (value is num) return value.toInt();
  return int.tryParse(value?.toString() ?? '') ?? 0;
}

double _double(dynamic value) {
  if (value is double) return value;
  if (value is num) return value.toDouble();
  return double.tryParse(value?.toString() ?? '') ?? 0;
}

Map<String, dynamic> _map(dynamic value) {
  if (value is Map<String, dynamic>) return value;
  if (value is Map) {
    return value.map((key, item) => MapEntry(key.toString(), item));
  }
  return <String, dynamic>{};
}

List<Map<String, dynamic>> _maps(dynamic value) {
  if (value is List) return value.map(_map).toList();
  return const [];
}

List<String> _list(dynamic value) {
  if (value is List) return value.map((item) => item.toString()).toList();
  return const [];
}
