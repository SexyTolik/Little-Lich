> Архив старого набора палитр. Рабочие палитры теперь находятся в `Assets/GameAssets/Reworked/Tileset/Palettes`, источники спрайтов — в `Assets/GameAssets/Reworked/GFX/Sprites`. Актуальная инструкция: [RoomVisuals](../../RoomVisuals/README.md). Старые изображения и Tile assets сохранены для совместимости.

# Палитры арен, 16 px

Основная папка: Assets/GameAssets/Reworked/Tileset/Arena16/Palettes.
Новый лист: Assets/GameAssets/GFX/Sprites/Tiles/SpecialRooms/SpecialRoomProps.png.

Все новые спрайты — 16×16 px, 16 PPU, Point, без mipmaps и сжатия. Лист 128×128 px содержит 64 предмета. SpecialRoomLandmarks.png — второй лист 128×128 px: 16 крупных вариантов по 32×32 px, каждый нарезан на четыре спрайта 16×16. Он технически уменьшен с новой генерации ближайшим соседом с бинарной прозрачностью; это рабочий пиксельный экспорт, а не исходный большой рендер. Первый, отклонённый мультяшный вариант не используется.

Откройте Window > 2D > Tile Palette. Выберите нужную палитру, затем Active Tilemap своей сцены. Сетка Rectangle, Cell Size (1,1,0). Масштаб Grid и Tilemap должен быть (1,1,1). Для крупных объектов из главного атласа выделяйте прямоугольник клеток целиком; исходное взаимное расположение фрагментов сохранено. Рисовать пол, стены, воду и декор удобнее на отдельных Tilemap. У стен Collider Type Grid; у остальных None. Для физических стен нужен TilemapCollider2D на соответствующем слое.

| Палитра | Комната |
|---|---|
| 00 Main Walls and Floors | Стены, ворота и зелёный/каменный пол из главного атласа |
| 01 Overgrown Ruins | Заросшие руины |
| 02 Cursed Swamp | Проклятое болото |
| 03 Ancient Necropolis | Древний некрополь |
| 04 Defiled Fields | Осквернённые поля |
| 05 Abandoned Cemetery | Заброшенное кладбище |
| 06 Infected Fields | Заражённые поля |
| 07 Old Quarry | Старый карьер |
| 08 Defiled Temple | Осквернённый храм |
| 09 Desecrated Cemetery | Осквернённое кладбище |
| 10 Ritual Circle | Ритуальный круг |
| 11 Ruined Manor | Разрушенная усадьба |
| 12 Abandoned Fortress | Заброшенная крепость |
| 13 Sanctuary Ruins | Руины святилища |

В комнатных палитрах сверху три ряда тематических предметов с промежутками, под ними — крупные объекты 2×2 клетки, затем подходящие части главного атласа: вода/земля, листва, дерево или могилы. В 00 сверху пол, ниже стены. Имена предметов доступны при выборе Tile asset; полный список клеток записан в TileIndex.csv рядом с папкой Palettes.

Новые объекты — визуальные тайлы для ручной сборки. Механики, упомянутые на референсах, этим набором не реализуются. Сцены и существующие палитры не заменяются.

Повторное создание: Little Lich > Tileset > Arena 16px > Create room palettes. Открытие основной палитры: там же > Open main palette. Генератор изменяет только Arena16 и импорт новых SpecialRoomProps.png и SpecialRoomLandmarks.png, сохраняет GUID уже созданных файлов и имена спрайтов. Для отката достаточно убрать новые папки Arena16, SpecialRooms и Arena16PaletteAuthoring.cs вместе с их .meta; исходный атлас и прежние пользовательские изменения не затрагиваются.

Создание изображений: встроенный ImageGen. Текст последнего запроса и схема предметов — в ImageGeneration.txt. Исходный большой рендер сохранён в SourceGeneration-v2.png и используется только для повторного экспорта; Unity его не импортирует. Скрипт Tools/PrepareArenaAtlas.ps1 выполняет только технический экспорт.

Документация API: https://docs.unity3d.com/Packages/com.unity.2d.sprite@1.0/manual/DataProvider.html и https://docs.unity.com/en-us/engine/6000.3/manual/unity2d/tilemaps/create-tile-palette/assets.
