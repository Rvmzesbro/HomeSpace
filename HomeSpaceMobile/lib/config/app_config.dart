class AppConfig {
  static const apiBaseUrl = String.fromEnvironment(
    'API_BASE_URL',
    defaultValue: 'http://localhost:5140',
  );

  static String get apiUrl => '$apiBaseUrl/api';

  static String get chatHubUrl => '$apiBaseUrl/hubs/chat';
}
