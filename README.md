# HomeSpace

Pet-проект мобильного приложения для поиска, публикации и обсуждения объявлений о недвижимости на базе ASP.NET Core Web API и Flutter.

Проект разрабатывается как production-like приложение с полноценным backend, мобильным клиентом, авторизацией, чатами в реальном времени, загрузкой фотографий, избранным, управлением объявлениями и ИИ-ассистентом для подбора объектов внутри каталога HomeSpace.

## Цели проекта

Основная цель - разработать клиент-серверное приложение для недвижимости, которое можно постепенно довести до production-ready состояния.

Планируемый и реализуемый функционал:

Создание и управление объявлениями;
Загрузка фотографий объектов;
Поиск и фильтрация объявлений;
Добавление объявлений в избранное;
Профиль пользователя;
Редактирование профиля;
Раздел "Мои объявления";
Редактирование и удаление своих объявлений;
Чаты между покупателем и продавцом;
Обновление сообщений в реальном времени через SignalR;
Отображение карточки объявления внутри чата;
Очистка чатов при удалении объявления;
ИИ-ассистент для поиска объектов по базе HomeSpace;
Сохранение истории ИИ-чата;
JWT-аутентификация;
Хранение данных в PostgreSQL;
Миграции Entity Framework Core;
Подготовка проекта к деплою и публикации на GitHub.

## Стек технологий

### Backend

.NET 8  
ASP.NET Core Web API  
Entity Framework Core  
PostgreSQL  
SignalR  
JWT Bearer Authentication  
Swagger / OpenAPI  
Docker  
Groq API для ИИ-ассистента  

### Mobile

Flutter  
Dart  
HTTP client  
Flutter Secure Storage  
Image Picker  
SignalR client  
iOS Simulator  

## Архитектура

Проект построен как клиент-серверное приложение.

Backend отвечает за бизнес-логику, хранение данных, авторизацию, работу с объявлениями, чатами, избранным, профилем, загрузкой файлов и ИИ-ассистентом.

Flutter-клиент отвечает за пользовательский интерфейс, навигацию, формы, отображение каталога, карточек объявлений, чатов и профиля.

На текущем этапе backend реализован как ASP.NET Core Web API с разделением по слоям:

Controllers  
Services  
Models / Contracts  
Data / EF Core DbContext  
Entities  
Migrations  
Hubs  

В дальнейшем проект можно расширить до более модульной архитектуры:

HomeSpace.Auth  
HomeSpace.Listings  
HomeSpace.Chats  
HomeSpace.Files  
HomeSpace.Assistant  
HomeSpace.Notifications  
HomeSpace.SharedKernel  

## Текущая структура проекта

```text
HomeSpace
├── HomeSpaceApi
│   ├── HomeSpaceApi
│   │   ├── Controllers
│   │   ├── Data
│   │   ├── Hubs
│   │   ├── Models
│   │   ├── Services
│   │   ├── Program.cs
│   │   └── appsettings.example.json
│   ├── database
│   ├── docker-compose.yml
│   └── HomeSpaceApi.sln
└── HomeSpaceMobile
    ├── lib
    │   ├── config
    │   ├── screens
    │   ├── services
    │   ├── theme
    │   ├── widgets
    │   └── main.dart
    ├── ios
    └── pubspec.yaml
```

## Основные модули backend

AuthController - регистрация, вход и получение текущего пользователя.  
ListingsController - каталог, создание, редактирование и удаление объявлений.  
FavoritesController - добавление и удаление избранных объявлений.  
ChatsController - список чатов, сообщения и история диалогов.  
ProfileController - профиль пользователя и редактирование данных.  
UploadsController - загрузка изображений объявлений.  
AssistantController - ИИ-ассистент и история диалога.  
ChatHub - SignalR Hub для real-time сообщений.  

## Основные экраны Flutter

AuthScreen - авторизация и регистрация.  
ListingsScreen - главная и поиск объявлений.  
ListingDetailsScreen - детальная карточка объекта.  
ListingFormScreen - создание и редактирование объявления.  
MyListingsScreen - объявления текущего пользователя.  
FavoritesScreen - избранное.  
ChatsScreen - список чатов.  
ChatScreen - диалог с продавцом.  
AssistantScreen - ИИ-ассистент.  
ProfileScreen - профиль пользователя.  

## Демо-пользователь

```text
Email: ramazan@example.com
Password: 123456
```

## ИИ-ассистент

ИИ-ассистент использует Groq API, но поиск недвижимости выполняется только по объявлениям из базы HomeSpace.

Для работы ассистента нужно добавить ключ:

```bash
export GROQ_API_KEY=your_groq_key
```
