# The Little Matcha Bakery — Sprite Assets

## Files
- `SpriteSheet/Bakery_Props_SpriteSheet.png`: full sprite sheet (1536 x 1024).
- `Individual_Cutouts/`: 39 transparent PNG cutouts extracted from separated visible components.
- `Documentation/cutouts.json`: cutout bounds and metadata.

## Unity import
For each PNG:
- Texture Type: Sprite (2D and UI)
- Sprite Mode: Single
- Pixels Per Unit: 100
- Filter Mode: Point
- Compression: None
- Mesh Type: Tight (or Full Rect if you prefer rectangular bounds)

For the full sheet, choose Sprite Mode = Multiple and use Sprite Editor to slice by hand. This sheet is arranged with spacing but not on a perfectly uniform grid, so use manual slicing / tight crop rather than Grid By Cell Size.

## Important notes
The cutouts are extracted from the generated sheet's transparent alpha regions. A few furniture units (for example, stocked shelves and the prep counter with items on it) are intentionally combined into one cutout because their visible pixels touch/overlap. They are not guaranteed to be separately movable sub-objects.
The sprite sheet follows the supplied reference's warm wood, cream, and metal palette with a consistent pixel-art outline. Review each cutout in Unity before production use; generated art may need cleanup and pivot adjustment.
