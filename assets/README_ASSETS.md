# Drop-In Asset Pipeline

Place PNG sprites/icons and OGG sound files matching `asset_manifest.json` IDs into the corresponding subdirectories.
When an image/audio file is absent, `AssetRegistry` transparently falls back to procedural canvas rendering without runtime errors.
