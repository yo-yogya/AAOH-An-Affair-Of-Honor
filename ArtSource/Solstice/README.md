# Solstice Court

Open `HighCourt.blend` in Blender 5.3. The scene camera frames the desktop composition. The file contains 19 editable mesh modules, 10 packed images, preview lights and two animated rings. The wizard and controls live in Unity so guild changes and localization remain independent of the scenery.

## Rebuilding

1. Keep module names, material slots with the `SC_` prefix, and object origins intact. The two astrolabe rings turn around their individual centers. The letterforms are editable meshes.
2. Export only the meshes of the court scene to `Assets/_AAOH/Art/Solstice/HighCourt.fbx` at frame 1. Use FBX Units Scale, −Z Forward, Y Up, Apply Transform, triangulation, Strip Path and no baked animation. Keep the FBX meta file.
3. In Unity use **AAOH → UI → Build Main Menu 3D Environment Prefab** to update the prefab after topology or material-slot changes. Existing Unity materials are preserved. The launch scene is `Assets/_AAOH/Scenes/AAOH_MainMenu.unity`.
4. Inspect the title, staff tip, banners and navigation in portrait and landscape. The runtime controller moves the columns, banners, rings, sky and braziers based on the lens aspect. The Unity shader handles the glint, cloth, embers, flames, aerial haze, flock and cloud motion. Blender displays a simplified material preview.

## Materials and lettering

- [Monastery Stone Floor](https://polyhaven.com/a/monastery_stone_floor) by Amal Kumar and [Old Sandstone 02](https://polyhaven.com/a/old_sandstone_02) by Dimitrios Savva, [CC0 via Poly Haven](https://polyhaven.com/license). Diffuse and OpenGL normal textures use 4096×4096 source JPGs. The Unity import limit for these four files is 4096 on desktop and 2048 on Android and iOS, with mipmaps and anisotropic filtering.
- The goldwork, enamel, marble, banner, dial and painted sky reuse AAOH's existing menu art from `Assets/_AAOH/Prefabs/MainMenu/Textures`.
- Lettering derived from [Cinzel](https://github.com/google/fonts/tree/main/ofl/cinzel), weight 700. See [Cinzel-OFL.txt](Cinzel-OFL.txt). No runtime font dependency for the title.

