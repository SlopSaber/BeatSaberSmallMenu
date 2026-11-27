using IPA;
using IPA.Config;
using IPA.Config.Stores;
using IPA.Logging;
#if LEGATO_EARLY_SCENE_SETUP
using BeatSaberMarkupLanguage.Settings;
#else
using SiraUtil.Zenject;
#endif

namespace SmallMenu;

[Plugin(RuntimeOptions.SingleStartInit)]
[NoEnableDisable]
public class Plugin
{
#if LEGATO_EARLY_SCENE_SETUP
    private readonly Logger _logger;
    private readonly Settings _settings;
    private MenuScaleController _scaleController;
    private SettingsHost _settingsHost;

    [Init]
    public Plugin(Logger logger, Config config)
    {
        _logger = logger;
        _settings = config.Generated<Settings>();
    }

    [OnStart]
    public void OnStart()
    {
        _scaleController = new MenuScaleController(_logger, _settings);
        _settingsHost = new SettingsHost(_settings, BSMLSettings.Instance);
        _scaleController.Initialize();
        _settingsHost.Initialize();
    }

    [OnExit]
    public void OnExit()
    {
        _settingsHost?.Dispose();
        _scaleController?.Dispose();
    }
#else
    [Init]
    public Plugin(Zenjector zenjector, Logger logger, Config config)
    {
        zenjector.Install<SmallMenuInstaller>(Location.Menu, logger, config.Generated<Settings>());
    }
#endif
}
