using HMUI;
using System;
using System.ComponentModel;
#if !LEGATO_BEFORE_MULTIPLAYER
using UnityEngine;
#endif
using Zenject;
using Logger = IPA.Logging.Logger;

namespace SmallMenu;

internal class MenuScaleController : IInitializable, IDisposable
{
    private Logger _logger;
    private Settings _settings;
    private HierarchyManager _hierarchyManager;
#if LEGATO_BEFORE_MULTIPLAYER
    private Legato.Presentation.MenuScreenLayout _layout;
#else
    private ScreenModeController _screenModeController;

    private Transform _bottomScreen;
#endif

    [Inject]
#if LEGATO_BEFORE_MULTIPLAYER
    public void Construct(Logger logger, Settings settings, HierarchyManager hierarchyManager)
#else
    public void Construct(Logger logger, Settings settings, HierarchyManager hierarchyManager, ScreenModeController screenModeController)
#endif
    {
        _logger = logger;
        _settings = settings;
        _hierarchyManager = hierarchyManager;
#if !LEGATO_BEFORE_MULTIPLAYER
        _screenModeController = screenModeController;
#endif
    }

    public void Initialize()
    {
#if LEGATO_BEFORE_MULTIPLAYER
        _layout = Legato.Presentation.MenuScreenLayout.Capture(_hierarchyManager);
        if (_layout == null)
        {
            _logger.Error("Menu screen system is missing its main or bottom screen.");
            return;
        }
#else
        _bottomScreen = _hierarchyManager.transform.Find("BottomScreen");

        if (!_bottomScreen)
        {
            _logger.Error("BottomScreen transform not found!");
            return;
        }
#endif

        _settings.PropertyChanged += OnSettingsPropertyChanged;

        UpdateScale();
    }

    public void Dispose()
    {
        _settings.PropertyChanged -= OnSettingsPropertyChanged;
#if LEGATO_BEFORE_MULTIPLAYER
        _layout?.Restore();
#endif
    }

    private void OnSettingsPropertyChanged(object sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(Settings.scale))
        {
            UpdateScale();
        }
    }

    private void UpdateScale()
    {
        float scale = _settings.scale;
        // Use the settings default without rewriting the saved value.
        if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f)
        {
            scale = 1f;
        }

#if LEGATO_BEFORE_MULTIPLAYER
        _layout?.ApplyScale(scale);
#else
        // menu screen (scale 1.0) was originally at y = 1.35 and at scale 1.5 it is at y = 0.85
        // therefore, at scale 1.0, the screen system must be moved up by y += 0.5
        float offset = Mathf.Max(0, 1.5f - 1f * scale);

        Legato.Presentation.MenuScreenLayout.SetDefaultScale(_screenModeController, scale, offset);

        if (!_bottomScreen) return;

        Vector3 bottomScreenPosition = _bottomScreen.position;
        bottomScreenPosition.y = 0.02f;
        _bottomScreen.position = bottomScreenPosition;
#endif
    }
}
