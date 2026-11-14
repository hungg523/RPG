# UI Screenshot & Alignment Inspector Guide

Every `.tscn` scene in `src/Rpg.Godot/UI/` has a pre-embedded `ScreenshotHelper` overlay (`UiScreenshotHelper.cs` + `ui_screenshot_helper.gd`).

## Hotkeys (Runtime or Godot Editor `F6` Single Screen)
- `F11`: Toggle 8/32/64px grid overlay + 24px safe-margin border + hovered Control `Rect` inspector.
- `F12`: Auto-hide dev toolbar and save clean `1920x1080` PNG screenshot into `res://screenshots/`.
- `Shift + F12`: Capture clean PNG + cropped panel PNGs + live `.layout.json` node rect tree.
- `Ctrl + Shift + F12`: In `ScreenPreviewGallery.tscn`, batch-capture all 10 screens across 80% / 100% / 120% UI scales.
