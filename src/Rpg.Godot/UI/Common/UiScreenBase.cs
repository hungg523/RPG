using Godot;
using Rpg.Godot.Adapters;

namespace Rpg.Godot.UI.Common;

public interface IUiScreenLayoutProvider
{
    string ScreenId { get; }
    UiScreenLayoutManifest GetLayoutManifest();
}

/// <summary>
/// Base class for all 10 canonical ARPG UI screens + ScreenPreviewGallery (`17` §2).
/// Guarantees pre-embedded Screenshot & Grid Inspector tooling, consistent UI scale,
/// and deterministic ESC close handling (`17` §11).
/// </summary>
public abstract partial class UiScreenBase : Control, IUiScreenLayoutProvider
{
    public abstract string ScreenId { get; }
    public GameSessionController? Session { get; private set; }
    public UiScreenshotHelper ScreenshotHelper { get; private set; } = null!;

    public void BindSession(GameSessionController session)
    {
        Session = session;
        OnSessionBound(session);
    }

    protected virtual void OnSessionBound(GameSessionController session) { }

    public virtual UiScreenLayoutManifest GetLayoutManifest()
        => UiLayoutCatalog.BuildCanonicalManifest(ScreenId, Session?.UiScalePercent ?? 100f);

    public override void _Ready()
    {
        AssetRegistry.MarkGodotRuntimeActive();
        SetAnchorsPreset(LayoutPreset.FullRect);

        // Ensure standalone scene launch (`F6` in Godot Editor) always has live GameSessionController data
        Session ??= new GameSessionController();

        var gdFallback = GetNodeOrNull<CanvasLayer>("ScreenshotHelper");
        if (gdFallback is UiScreenshotHelper existingCs)
        {
            ScreenshotHelper = existingCs;
        }
        else
        {
            if (gdFallback != null) gdFallback.Visible = false;
            SetMeta(UiScreenshotHelper.HandlerMetaKey, "csharp");
            ScreenshotHelper = new UiScreenshotHelper { Name = "CSharpScreenshotHelper" };
            AddChild(ScreenshotHelper);
        }

        ScreenshotHelper.Configure(ScreenId, Session.UiScalePercent);
        BuildScreenUi();
        OnSessionBound(Session);
    }

    protected abstract void BuildScreenUi();
}
