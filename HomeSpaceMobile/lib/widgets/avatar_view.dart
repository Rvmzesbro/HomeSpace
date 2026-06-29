import 'package:flutter/material.dart';

import '../theme/app_theme.dart';

class AvatarView extends StatelessWidget {
  const AvatarView({
    super.key,
    required this.imageUrl,
    this.radius = 24,
    this.isOnline = false,
    this.showOnline = false,
  });

  final String imageUrl;
  final double radius;
  final bool isOnline;
  final bool showOnline;

  @override
  Widget build(BuildContext context) {
    final avatar = CircleAvatar(
      radius: radius,
      backgroundColor: const Color(0xFFE5E7EB),
      foregroundImage:
          imageUrl.trim().isEmpty ? null : NetworkImage(imageUrl.trim()),
      child: Icon(
        Icons.person_rounded,
        size: radius,
        color: AppTheme.muted,
      ),
    );

    if (!showOnline) {
      return avatar;
    }

    return Stack(
      clipBehavior: Clip.none,
      children: [
        avatar,
        Positioned(
          right: radius * 0.02,
          bottom: radius * 0.02,
          child: Container(
            width: radius * 0.42,
            height: radius * 0.42,
            decoration: BoxDecoration(
              color:
                  isOnline ? const Color(0xFF22C55E) : const Color(0xFF9CA3AF),
              borderRadius: BorderRadius.circular(999),
              border: Border.all(color: Colors.white, width: 2),
            ),
          ),
        ),
      ],
    );
  }
}
