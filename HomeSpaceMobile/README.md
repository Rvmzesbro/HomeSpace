# HomeSpace Mobile

Flutter-клиент для HomeSpace: авторизация, каталог недвижимости, фильтрация, избранное, создание объявлений, профиль и чат через ASP.NET Core SignalR.

## Запуск

1. Установите Flutter SDK.
2. В этой папке выполните `flutter create .`, чтобы добавить `android/`, `ios/` и остальные платформенные каталоги.
3. Выполните `flutter pub get`.
4. Запустите backend: `dotnet run --project ../HomeSpaceApi/HomeSpaceApi`.
5. Запустите приложение:

```bash
flutter run --dart-define=API_BASE_URL=http://localhost:5140
```

Для Android Emulator используйте:

```bash
flutter run --dart-define=API_BASE_URL=http://10.0.2.2:5140
```

Демо-пользователь: `ramazan@example.com`, пароль: `123456`.
