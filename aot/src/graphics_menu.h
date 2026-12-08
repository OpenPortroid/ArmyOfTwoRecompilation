// graphics_menu.h - The game's Options screen gets a Graphics page and, from that, a Controls
// page (see graphics_menu.cpp).
#pragma once

#include <cstdint>
#include <string>

#include <rex/ppc.h>

namespace rex::ui
{
  class Window;
}

namespace ao2::gfxmenu
{
  // The window "Display mode" switches between fullscreen and windowed.
  void Attach(rex::ui::Window *window);

  // A label button's caption becomes `english` (ui_text.cpp) in the game's
  // language and fonts. Game thread.
  void SetCaption(PPCContext &ctx, uint8_t *base, uint32_t button, const char *english);

  // The Controls page waits for a key (or has just got one and
  // waits for the keys to go up): the menus' mouse and keys keep off.
  bool Capturing();

  // The Graphics page's settings, for the F1 debug menu (UI thread). Labels
  // and choice names are English (ui_text.h Tr).
  int SettingCount();
  int SettingSectionCount();
  const char *SettingSectionLabel(int section);
  int SettingSection(int setting);
  const char *SettingLabel(int setting);
  int ChoiceCount(int setting);
  const char *ChoiceName(int setting, int choice);
  int Chosen(int setting);
  struct HdrSlider
  {
    double minimum, maximum, value, display_scale;
    const char *format;
  };
  bool GetHdrSlider(int setting, HdrSlider &slider);
  void SetHdrSlider(int setting, double value, bool save);
  // The pick is saved, but only a restart applies it.
  bool WaitsForRestart(int setting);
  void ResetHdrSettings(bool purist);
  // Picks a choice, applied and saved as the page does; the render
  // resolution switches at once (the page waits for its Accept).
  void Pick(int setting, int choice);

  // `cvar = value` (as written in TOML) saved in settings/`file` and, with a
  // `launcher_key` and the launcher's settings file (ao2_launcher_settings),
  // there too: the launcher passes its value at every start. For the F1
  // menu's sliders (field of view, sensitivity).
  void SaveValue(const char *cvar, const std::string &value, const char *file, const char *launcher_key);

  // The pause menu's Options row "Graphics and controls": an option button
  // that acts as a plain button (A opens the Graphics page).
  bool IsOpenButton(const uint8_t *base, uint32_t widget);

  // Every pad poll (XInputGetState) of `user`, after the menus' mouse: true
  // when the page takes the input and the state was emptied. Game thread.
  bool OnPadPoll(PPCContext &ctx, uint8_t *base, uint32_t user, uint32_t state);
} // namespace ao2::gfxmenu
