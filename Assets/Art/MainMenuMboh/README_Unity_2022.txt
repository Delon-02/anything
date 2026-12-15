THE LITTLE MATCHA BAKERY — MAIN MENU PNG ASSETS
Unity 2022 LTS | Separate PNG files

Files are individual crops from the generated pixel-art asset sheet:
- Bakery_Front, Neighbor_House
- Game_Logo, Blank_Name_Plaque
- Button_New_Game, Button_Continue, Button_Settings, Button_Exit
- Tree_Round, Tree_Slim, Flower_Planter, Flower_Bush
- Street_Lamp, Park_Bench, Cafe_Table_Umbrella, Bakery_Noticeboard

UNITY IMPORT SETTINGS
1. Copy this folder into Assets/Art/MainMenu/.
2. Select PNGs and set Texture Type = Sprite (2D and UI).
3. Sprite Mode = Single.
4. Filter Mode = Point (no filter).
5. Compression = None; Generate Mip Maps = Off.
6. Use one consistent Pixels Per Unit value compatible with your project.
7. For UI buttons, use Image + Button components. The PNGs are artwork only; wire their OnClick events in the Inspector.
8. Use TextMeshPro for button labels if you want editable text or localization.

SUGGESTED SCENE HIERARCHY (Mainmenu1)
Canvas
  Background
  TownArt
  Bakery_Front
  Game_Logo
  MenuButtons
    NewGame
    Continue
    Settings
    Exit
  SettingsPanel
EventSystem

IMPORTANT
- The building and prop PNGs are separate images but are not modular tilemap tiles.
- Some generated art may need manual pixel cleanup and scaling to match the exact in-game sprite resolution.
- The generated logo/button lettering is baked into the image. Use TextMeshPro overlays if text must be changed.
- Keep the project palette consistent: Cream #E8D6B7, Sage #A6B887, Matcha #6F8D62, Caramel #B77B55, Warm Gold #F0C98E, Dark Brown #49372D, Muted Sky #AFC8C4, Leaf Shadow #657A55.
