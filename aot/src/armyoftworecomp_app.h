// armyoftworecomp - ReXGlue Recompiled Project
//
// Customize your app by overriding virtual hooks from rex::ReXApp.

#pragma once

#include <cstdlib>

#include <rex/cvar.h>
#include <rex/filesystem.h>
#include <rex/input/input_system.h>
#include <rex/logging.h>
#include <rex/memory/utils.h>
#include <rex/rex_app.h>
#include <rex/runtime.h>
#include <rex/system/gpu_plugin.h>
#include <rex/ui/overlay/achievement_notification.h>

#include "achievements.h"
#include "aspect_ratio.h"
#include "debug_menu.h"
#include "debug_tools.h"
#include "dlc_folder.h"
#include "coop_invite.h"
#include "coop_net_status.h"
#include "ea_server.h"
#include "identity.h"
#include "game_cvars.h"
#include "hang_watchdog.h"
#include "game_language.h"
#include "graphics_menu.h"
#include "steam_net.h"
#include "menu_mouse.h"
#include "gpu/native/native_graphics_system.h"
#include "gpu/native/renderer.h"
#include "game_patches.h"
#include "cutscene_skip.h"
#include "log_files.h"
#include "log_retention.h"
#include "mouse_aim.h"
#include "ui_text.h"
#include "utils.h"

#ifdef REXGLUE_ENABLE_PERF_COUNTERS
#include <rex/perf/counter.h>
#endif

REXCVAR_DECLARE(std::string, ao2_native_gpu);
REXCVAR_DECLARE(std::string, ao2_generated_gamertag);

class ArmyoftworecompApp : public rex::ReXApp
{
public:
  using rex::ReXApp::ReXApp;

  static std::unique_ptr<rex::ui::WindowedApp> Create(
      rex::ui::WindowedAppContext &ctx)
  {
    return std::unique_ptr<ArmyoftworecompApp>(new ArmyoftworecompApp(ctx, "armyoftworecomp",
                                                                                  PPCImageConfig));
  }

  void OnPreSetup(rex::RuntimeConfig &config) override
  {
    if (REXCVAR_GET(ao2_native_gpu) == "on")
    {
      // Native D3D12 renderer: the Xenos emulation plugin is never loaded.
      config.graphics = ao2::gpu::CreateNativeGraphicsSystem();
      return;
    }
    std::string backend = REXCVAR_GET(graphics_backend);
    if (backend != "any" && !config.gpu_plugin.empty())
    {
      config.graphics = rex::system::LoadGpuPlugin(config.gpu_plugin, backend);
      if (!config.graphics)
      {
        REXLOG_WARN("graphics_backend '{}' unavailable, falling back to automatic selection",
                    backend);
      }
    }
  }

  // void OnLoadXexImage(std::string& xex_image) override {}
  void OnPostLoadXexImage() override
  {
    game_patches::DisableMsaa();
  }

  void OnPostSetup() override
  {
    utils::LoadSettingsFiles();
    rex::cvar::SetFlagByName("log_to_files", "true");
    // The logs folder: what it is and what to send with a bug report
    // (logs\README.txt, log_files.h). With log files off nothing is written.
    ao2::WriteLogsReadme();
    if (!std::filesystem::exists(utils::SettingsDir() / "mapping.toml"))
    {
      REXLOG_WARN("{} not found (was the game moved without its settings folder?): default keys",
                  rex::path_to_utf8(utils::SettingsDir() / "mapping.toml"));
    }
    // After the runtime's own setup, so its filter does not replace ours.
    ao2::hang::InstallCrashHandler();
    // The port's own menus speak the game's language.
    ao2::text::Init();

    // The downloadable content: in the game's folder (moved there from the
    // user data folder of earlier versions).
    ao2::dlc::Setup(user_data_root());

    // The game's text (Russian, keyboard keys in place of the controller
    // buttons): mounted before the game reads its localization.
    ao2::lang::Install(runtime(), game_data_root(), user_data_root());
    // The achievements in that language (the runtime read them in English),
    // and for the launcher.
    ao2::ach::Setup(runtime()->cache_root());

    // The player's key pair: one ID (and XUID) on every network, signed presence.
    ao2::identity::Start();
    if (rex::cvar::GetFlagByName("net_gamertag").find_first_not_of(" \t\r\n") == std::string::npos)
    {
      const std::string name = REXCVAR_GET(ao2_generated_gamertag);
      rex::cvar::SetFlagByName("net_gamertag", name.empty() ? ao2::identity::DefaultGamertag() : name);
    }
    // Online co-op: where the game finds EA's (emulated) servers, and the
    // built-in server when this player hosts.
    ao2::ea::Start();
    // Steam can supply the gamertag before presence announces it.
    ao2::steam::Start();
    // Invites (Private Co-op): finds the other players, carries invites.
    ao2::invite::Start();
    // Online co-op: the connection overlay and a dropped partner's rejoin.
    ao2::coop::status::Start();

    if (window())
    {
      ao2::gpu::SetPresentWindow(window()->GetNativeWindowHandle());
      ao2::aspect::SetWindow(window()->GetNativeWindowHandle());
      ao2::mouse::Attach(window());
      ao2::skip::Attach(window());
      ao2::gfxmenu::Attach(window());
      ao2::menumouse::Attach(window());
      ao2::menu::Attach(window(), imgui_drawer(), immediate_drawer(),
                        static_cast<rex::input::InputSystem *>(runtime()->input_system()), game_data_root());
      if (!window()->IsFullscreen())
      {
        // The default window (1280x720 logical at the display's DPI) can be
        // larger than the screen, which crops the picture.
        ao2::gpu::FitWindowToMonitor(window()->GetNativeWindowHandle());
      }
    }

#ifdef REXGLUE_ENABLE_PERF_COUNTERS
    // SDK exposes the perf_log_csv cvar but never wires it up; do it here so
    // --perf_log_csv=<path> actually produces per-frame CSV output.
    // Use GetFlagByName to avoid needing a cross-DLL declaration of the cvar.
    rex::perf::SetCsvLogPath(rex::cvar::GetFlagByName("perf_log_csv"));
#endif

    // Run debug tools only if enabled via hardware.toml (dev_debug_runtime = true)
    if (REXCVAR_GET(dev_debug_runtime))
    {
      debug_tools::PerformMissingFunctionScan();
      debug_tools::PerformStubSweep();
    }
  }

  void OnConfigureFonts(ImFontAtlas *atlas) override
  {
    ao2::menu::ConfigureFonts(atlas);
  }

  // The unlock notice is the port's (achievements.cpp): the SDK's toast is
  // drawn by no one with the native renderer.
  std::unique_ptr<rex::ui::AchievementNotificationDialog> CreateAchievementNotificationDialog() override
  {
    return nullptr;
  }

  void OnShutdown() override
  {
#ifdef REXGLUE_ENABLE_PERF_COUNTERS
    rex::perf::FlushCsv();
#endif
  }

  void OnConfigureLogging(rex::LogConfig &config) override
  {
    // Existing settings may contain the old default (false).
    rex::cvar::SetFlagByName("log_to_files", "true");
    ao2::PruneOldLogs(config.log_dir);
    if (std::filesystem::path("logs") != config.log_dir) ao2::PruneOldLogs("logs");
  }

  void OnConfigurePaths(rex::PathConfig &paths) override
  {
    // --game_data_root / REX_GAME_DATA_ROOT still win: this cvar is read
    // before any config file loads, so it's already non-empty here if set.
    if (paths.game_data_root.empty())
    {
      auto root = utils::RepoRoot();
      paths.game_data_root = root / "assets";
#ifdef AO2_USA
      if (std::filesystem::exists(root / "armyoftworecomp_manifest.toml"))
      {
        paths.game_data_root = root / "assets-usa";
      }
#endif
    }

    // The path flags are UTF-8 (the launcher passes --user_data_root and
    // --cache_root for a profile other than the main one), but the SDK made
    // them paths in the ANSI code page: "Документы" became "Р”РѕРєСѓРјРµРЅС‚С‹",
    // a folder of its own the launcher never reads. Taken again as UTF-8.
    // (The launcher moves what went to such folders back where it belongs.)
    auto utf8 = [](const std::string &flag, std::filesystem::path &path)
    {
      if (!flag.empty())
      {
        path = rex::to_path(flag);
      }
    };
    utf8(REXCVAR_GET(game_data_root), paths.game_data_root);
    utf8(REXCVAR_GET(user_data_root), paths.user_data_root);
    utf8(REXCVAR_GET(update_data_root), paths.update_data_root);
    utf8(REXCVAR_GET(cache_root), paths.cache_root);
    utf8(REXCVAR_GET(metadata_root), paths.metadata_root);

    // TU2 keeps its own saves and profile next to the disc version's
    // (Documents\armyoftworecomp); the downloadable content is in the game's
    // folder (dlc_folder.cpp). --user_data_root / --cache_root still win.
    if (REXCVAR_GET(user_data_root).empty())
    {
      paths.user_data_root = paths.user_data_root.parent_path() / "armyoftworecomp_tu2";
      if (REXCVAR_GET(cache_root).empty())
      {
        paths.cache_root = paths.user_data_root / "cache";
      }
    }

    // Hardware/rendering settings become the SDK's primary config file, so
    // the in-game Settings overlay's "Save to config" also lands here.
    paths.config_path = utils::SettingsDir() / "hardware.toml";

    // Input mapping lives in its own file, loaded manually below (the SDK
    // only auto-loads the single path above).
    utils::LoadSettingsFiles();
  }

  // Override virtual hooks for customization:
  // void OnPostInitLogging() override {}
  // void OnPreSetup(rex::RuntimeConfig& config) override {}
  // void OnLoadXexImage(std::string& xex_image) override {}
  // void OnPostLoadXexImage() override {}
  // void OnPostSetup() override {}
  // void OnCreateDialogs(rex::ui::ImGuiDrawer* drawer) override {}
  // std::unique_ptr<rex::ui::ImGuiDialog> CreateAchievementsOverlay() override;
  // std::unique_ptr<rex::ui::ImGuiDialog> CreateAchievementNotificationDialog() override;
  // void OnShutdown() override {}
  // void OnConfigurePaths(rex::PathConfig& paths) override {}
};
