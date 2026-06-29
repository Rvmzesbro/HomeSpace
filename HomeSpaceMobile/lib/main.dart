import 'package:flutter/material.dart';

import 'models.dart';
import 'screens/auth_screen.dart';
import 'screens/home_shell.dart';
import 'services/api_client.dart';
import 'theme/app_theme.dart';
import 'widgets/loading_state.dart';

void main() {
  WidgetsFlutterBinding.ensureInitialized();
  runApp(const HomeSpaceApp());
}

class HomeSpaceApp extends StatefulWidget {
  const HomeSpaceApp({super.key});

  @override
  State<HomeSpaceApp> createState() => _HomeSpaceAppState();
}

class _HomeSpaceAppState extends State<HomeSpaceApp> {
  final ApiClient _api = ApiClient();
  AuthResponse? _session;
  bool _bootstrapping = true;

  @override
  void initState() {
    super.initState();
    _restoreSession();
  }

  Future<void> _restoreSession() async {
    final session = await _api.restoreSession();
    if (!mounted) return;
    setState(() {
      _session = session;
      _bootstrapping = false;
    });
  }

  Future<void> _logout() async {
    await _api.logout();
    if (!mounted) return;
    setState(() => _session = null);
  }

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      debugShowCheckedModeBanner: false,
      title: 'HomeSpace',
      theme: AppTheme.light,
      home: _bootstrapping
          ? const Scaffold(body: LoadingState(message: 'Проверяем сессию...'))
          : _session == null
              ? AuthScreen(
                  api: _api,
                  onSignedIn: (session) => setState(() => _session = session),
                )
              : HomeShell(
                  api: _api,
                  initialProfile: _session!.user,
                  onLogout: _logout,
                ),
    );
  }
}
