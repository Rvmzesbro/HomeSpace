import 'dart:io';

import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';

import '../models.dart';
import '../services/api_client.dart';
import '../theme/app_theme.dart';

class ListingFormScreen extends StatefulWidget {
  const ListingFormScreen({
    super.key,
    required this.api,
    this.listing,
  });

  final ApiClient api;
  final Listing? listing;

  @override
  State<ListingFormScreen> createState() => _ListingFormScreenState();
}

class _ListingFormScreenState extends State<ListingFormScreen> {
  late final TextEditingController _title;
  late final TextEditingController _city;
  late final TextEditingController _address;
  late final TextEditingController _district;
  late final TextEditingController _metro;
  late final TextEditingController _price;
  late final TextEditingController _rooms;
  late final TextEditingController _area;
  late final TextEditingController _floor;
  late final TextEditingController _totalFloors;
  late final TextEditingController _year;
  late final TextEditingController _description;

  final _picker = ImagePicker();
  final List<XFile> _pickedImages = [];
  late List<String> _existingImageUrls;

  String _dealType = 'buy';
  String _objectType = 'apartment';
  bool _saving = false;

  bool get _isEditing => widget.listing != null;

  @override
  void initState() {
    super.initState();
    final listing = widget.listing;
    _dealType = listing?.dealType ?? 'buy';
    _objectType = listing?.objectType ?? 'apartment';
    _existingImageUrls = [...?listing?.galleryImageUrls];

    _title = TextEditingController(
        text: listing?.title ?? '2-комн. квартира, 64 м²');
    _city = TextEditingController(text: listing?.city ?? 'Москва');
    _address = TextEditingController(
        text: listing?.address ?? 'Москва, ул. Петровка, 15');
    _district = TextEditingController(text: listing?.district ?? 'Тверской');
    _metro = TextEditingController(text: listing?.metroStation ?? 'Трубная');
    _price = TextEditingController(
        text: listing?.price.round().toString() ?? '17400000');
    _rooms = TextEditingController(text: listing?.rooms.toString() ?? '2');
    _area =
        TextEditingController(text: listing?.area.round().toString() ?? '64');
    _floor = TextEditingController(text: listing?.floor.toString() ?? '6');
    _totalFloors =
        TextEditingController(text: listing?.totalFloors.toString() ?? '11');
    _year =
        TextEditingController(text: listing?.yearBuilt.toString() ?? '2020');
    _description = TextEditingController(
      text: listing?.description ??
          'Уютная квартира с современной планировкой, готовым ремонтом и тихими окнами во двор.',
    );
  }

  @override
  void dispose() {
    _title.dispose();
    _city.dispose();
    _address.dispose();
    _district.dispose();
    _metro.dispose();
    _price.dispose();
    _rooms.dispose();
    _area.dispose();
    _floor.dispose();
    _totalFloors.dispose();
    _year.dispose();
    _description.dispose();
    super.dispose();
  }

  Future<void> _pickImages() async {
    final images = await _picker.pickMultiImage(
      imageQuality: 86,
      maxWidth: 1800,
    );
    if (images.isEmpty || !mounted) return;
    setState(() => _pickedImages.addAll(images));
  }

  Future<void> _save() async {
    if (_saving) return;
    setState(() => _saving = true);

    try {
      final uploadedImageUrls = <String>[];
      for (final image in _pickedImages) {
        final url = await widget.api.uploadListingImage(image.path);
        if (url.isNotEmpty) {
          uploadedImageUrls.add(url);
        }
      }

      final payload = {
        'dealType': _dealType,
        'objectType': _objectType,
        'title': _title.text.trim(),
        'city': _city.text.trim(),
        'address': _address.text.trim(),
        'district': _district.text.trim(),
        'metroStation': _metro.text.trim(),
        'metroMinutes': widget.listing?.metroMinutes ?? 7,
        'price': double.tryParse(_price.text.replaceAll(',', '.')) ?? 0,
        'rooms': int.tryParse(_rooms.text) ?? 0,
        'area': double.tryParse(_area.text.replaceAll(',', '.')) ?? 0,
        'floor': int.tryParse(_floor.text) ?? 0,
        'totalFloors': int.tryParse(_totalFloors.text) ?? 0,
        'yearBuilt': int.tryParse(_year.text) ?? 0,
        'description': _description.text.trim(),
        'latitude': widget.listing?.location.latitude ?? 55.7612,
        'longitude': widget.listing?.location.longitude ?? 37.6208,
        'imageUrls': [..._existingImageUrls, ...uploadedImageUrls],
        'amenities': widget.listing?.amenities ??
            ['Готова к въезду', 'Лифт', 'Тихий двор'],
      };

      if (_isEditing) {
        await widget.api.updateListing(widget.listing!.id, payload);
      } else {
        await widget.api.createListing(payload);
      }

      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content:
              Text(_isEditing ? 'Объявление обновлено' : 'Объявление создано'),
        ),
      );
      Navigator.of(context).pop(true);
    } catch (error) {
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(error.toString())));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
          title: Text(_isEditing ? 'Редактировать' : 'Новое объявление')),
      body: SafeArea(
        child: ListView(
          padding: const EdgeInsets.fromLTRB(22, 12, 22, 110),
          children: [
            SegmentedButton<String>(
              segments: const [
                ButtonSegment(value: 'buy', label: Text('Продажа')),
                ButtonSegment(value: 'rent', label: Text('Аренда')),
              ],
              selected: {_dealType},
              onSelectionChanged: (values) =>
                  setState(() => _dealType = values.first),
            ),
            const SizedBox(height: 14),
            _PhotoSection(
              existingImageUrls: _existingImageUrls,
              pickedImages: _pickedImages,
              onPick: _saving ? null : _pickImages,
              onRemoveExisting: (url) {
                setState(() => _existingImageUrls.remove(url));
              },
              onRemovePicked: (image) {
                setState(() => _pickedImages.remove(image));
              },
            ),
            const SizedBox(height: 14),
            _Field(controller: _title, label: 'Название'),
            _Field(controller: _city, label: 'Город'),
            _Field(controller: _address, label: 'Адрес'),
            _Field(controller: _district, label: 'Район'),
            _Field(controller: _metro, label: 'Метро'),
            DropdownButtonFormField<String>(
              initialValue: _objectType,
              decoration: const InputDecoration(labelText: 'Тип объекта'),
              items: const [
                DropdownMenuItem(value: 'apartment', child: Text('Квартира')),
                DropdownMenuItem(value: 'studio', child: Text('Студия')),
                DropdownMenuItem(value: 'house', child: Text('Дом')),
                DropdownMenuItem(value: 'penthouse', child: Text('Пентхаус')),
              ],
              onChanged: _saving
                  ? null
                  : (value) => setState(() {
                        _objectType = value ?? 'apartment';
                      }),
            ),
            const SizedBox(height: 12),
            Row(
              children: [
                Expanded(
                  child: _Field(
                    controller: _price,
                    label: 'Цена',
                    keyboardType: TextInputType.number,
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: _Field(
                    controller: _rooms,
                    label: 'Комнат',
                    keyboardType: TextInputType.number,
                  ),
                ),
              ],
            ),
            Row(
              children: [
                Expanded(
                  child: _Field(
                    controller: _area,
                    label: 'Площадь',
                    keyboardType: TextInputType.number,
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: _Field(
                    controller: _floor,
                    label: 'Этаж',
                    keyboardType: TextInputType.number,
                  ),
                ),
              ],
            ),
            Row(
              children: [
                Expanded(
                  child: _Field(
                    controller: _totalFloors,
                    label: 'Этажей',
                    keyboardType: TextInputType.number,
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: _Field(
                    controller: _year,
                    label: 'Год',
                    keyboardType: TextInputType.number,
                  ),
                ),
              ],
            ),
            _Field(
              controller: _description,
              label: 'Описание',
              minLines: 4,
              maxLines: 7,
            ),
          ],
        ),
      ),
      bottomNavigationBar: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(18, 10, 18, 18),
          child: ElevatedButton(
            onPressed: _saving ? null : _save,
            child: Text(_saving
                ? 'Сохраняем...'
                : _isEditing
                    ? 'Сохранить изменения'
                    : 'Опубликовать'),
          ),
        ),
      ),
    );
  }
}

class _PhotoSection extends StatelessWidget {
  const _PhotoSection({
    required this.existingImageUrls,
    required this.pickedImages,
    required this.onPick,
    required this.onRemoveExisting,
    required this.onRemovePicked,
  });

  final List<String> existingImageUrls;
  final List<XFile> pickedImages;
  final VoidCallback? onPick;
  final ValueChanged<String> onRemoveExisting;
  final ValueChanged<XFile> onRemovePicked;

  @override
  Widget build(BuildContext context) {
    final hasImages = existingImageUrls.isNotEmpty || pickedImages.isNotEmpty;

    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(24),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              const Expanded(
                child: Text(
                  'Фотографии',
                  style: TextStyle(fontWeight: FontWeight.w900, fontSize: 16),
                ),
              ),
              TextButton.icon(
                onPressed: onPick,
                icon: const Icon(Icons.add_photo_alternate_rounded),
                label: const Text('Добавить'),
              ),
            ],
          ),
          const SizedBox(height: 10),
          if (!hasImages)
            InkWell(
              onTap: onPick,
              borderRadius: BorderRadius.circular(20),
              child: Container(
                height: 132,
                decoration: BoxDecoration(
                  color: const Color(0xFFF3F5FB),
                  borderRadius: BorderRadius.circular(20),
                  border: Border.all(color: const Color(0xFFE1E6F4)),
                ),
                child: const Center(
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Icon(Icons.cloud_upload_rounded,
                          color: AppTheme.blue, size: 34),
                      SizedBox(height: 8),
                      Text('Прикрепить фото из галереи'),
                    ],
                  ),
                ),
              ),
            )
          else
            SizedBox(
              height: 116,
              child: ListView(
                scrollDirection: Axis.horizontal,
                children: [
                  for (final url in existingImageUrls)
                    _ImageThumb(
                      onRemove: () => onRemoveExisting(url),
                      child: Image.network(
                        url,
                        fit: BoxFit.cover,
                        errorBuilder: (_, __, ___) =>
                            Container(color: const Color(0xFFE8EAF2)),
                      ),
                    ),
                  for (final image in pickedImages)
                    _ImageThumb(
                      onRemove: () => onRemovePicked(image),
                      child: Image.file(File(image.path), fit: BoxFit.cover),
                    ),
                ],
              ),
            ),
        ],
      ),
    );
  }
}

class _ImageThumb extends StatelessWidget {
  const _ImageThumb({
    required this.child,
    required this.onRemove,
  });

  final Widget child;
  final VoidCallback onRemove;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 126,
      margin: const EdgeInsets.only(right: 10),
      clipBehavior: Clip.antiAlias,
      decoration: BoxDecoration(borderRadius: BorderRadius.circular(18)),
      child: Stack(
        fit: StackFit.expand,
        children: [
          child,
          Positioned(
            right: 6,
            top: 6,
            child: IconButton.filled(
              onPressed: onRemove,
              icon: const Icon(Icons.close_rounded, size: 18),
              style: IconButton.styleFrom(
                backgroundColor: Colors.white,
                foregroundColor: AppTheme.ink,
                minimumSize: const Size(32, 32),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _Field extends StatelessWidget {
  const _Field({
    required this.controller,
    required this.label,
    this.keyboardType,
    this.minLines = 1,
    this.maxLines = 1,
  });

  final TextEditingController controller;
  final String label;
  final TextInputType? keyboardType;
  final int minLines;
  final int maxLines;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: TextField(
        controller: controller,
        keyboardType: keyboardType,
        minLines: minLines,
        maxLines: maxLines,
        decoration: InputDecoration(labelText: label),
      ),
    );
  }
}
