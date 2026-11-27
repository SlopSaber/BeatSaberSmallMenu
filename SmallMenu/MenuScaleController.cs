using System;
using System.ComponentModel;
using Legato.Presentation;
#if LEGATO_EARLY_SCENE_SETUP
using BeatSaberMarkupLanguage.Util;
#else
using HMUI;
using Zenject;
#endif
#if !LEGATO_BEFORE_MULTIPLAYER && !LEGATO_EARLY_SCENE_SETUP
using UnityEngine;
#endif
using Logger = IPA.Logging.Logger;

namespace SmallMenu;

#if LEGATO_EARLY_SCENE_SETUP
internal class MenuScaleController : IDisposable
#else
internal class MenuScaleController : IInitializable, IDisposable
#endif
{
#if LEGATO_EARLY_SCENE_SETUP
    private readonly Logger _logger;
    private readonly Settings _settings;
    private IDisposable _menuSubscription;
#else
    private Logger _logger;
    private Settings _settings;
    private HierarchyManager _hierarchyManager;
#endif
#if LEGATO_BEFORE_MULTIPLAYER || LEGATO_EARLY_SCENE_SETUP
    private MenuScreenLayout _layout;
#else
    private ScreenModeController _screenModeController;

    private Transform _bottomScreen;
#endif

#if LEGATO_EARLY_SCENE_SETUP
    public MenuScaleController(Logger logger, Settings settings)
    {
        _logger = logger;
        _settings = settings;
    }
#else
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
#endif

    public void Initialize()
    {
#if LEGATO_EARLY_SCENE_SETUP
        _menuSubscription = MainMenuEvents.Subscribe(OnMenuInitializing);
#elif LEGATO_BEFORE_MULTIPLAYER
        _layout = MenuScreenLayout.Capture(_hierarchyManager);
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

#if LEGATO_EARLY_SCENE_SETUP
        if (MainMenuAwaiter.WaitForMainMenuAsync().IsCompleted)
            OnMenuInitializing();
#else
        UpdateScale();
#endif
    }

#if LEGATO_EARLY_SCENE_SETUP
    private void OnMenuInitializing()
    {
        _layout?.Restore();
        _layout = MenuScreenLayout.CaptureActiveMenu();
        if (_layout == null)
        {
            _logger.Error("The native main menu screen was unavailable.");
            return;
        }

        UpdateScale();
    }
#endif

    public void Dispose()
    {
        _settings.PropertyChanged -= OnSettingsPropertyChanged;
#if LEGATO_EARLY_SCENE_SETUP
        _menuSubscription?.Dispose();
        _menuSubscription = null;
#endif
#if LEGATO_BEFORE_MULTIPLAYER || LEGATO_EARLY_SCENE_SETUP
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

#if LEGATO_BEFORE_MULTIPLAYER || LEGATO_EARLY_SCENE_SETUP
        _layout?.ApplyScale(scale);
#else
        // menu screen (scale 1.0) was originally at y = 1.35 and at scale 1.5 it is at y = 0.85
        // therefore, at scale 1.0, the screen system must be moved up by y += 0.5
        float offset = Mathf.Max(0, 1.5f - 1f * scale);

        MenuScreenLayout.SetDefaultScale(_screenModeController, scale, offset);

        if (!_bottomScreen) return;

        Vector3 bottomScreenPosition = _bottomScreen.position;
        bottomScreenPosition.y = 0.02f;
        _bottomScreen.position = bottomScreenPosition;
#endif
    }
}
