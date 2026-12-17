// Link with the port's cvar.cpp and the release SDK. Each file must
// change the setting, even when the path cannot use the Windows ANSI code page.
#include <rex/cvar.h>

#include <filesystem>
#include <fstream>
#include <random>

REXCVAR_DEFINE_BOOL(aot_path_test, false, "Test", "Unicode config path test");

int main()
{
  namespace fs = std::filesystem;
  fs::path dir = fs::temp_directory_path() / u8"ao2-\u0418\u0433\u0440\u0430-\u6E38\u620F-";
  dir += std::to_string(std::random_device{}());
  if (!fs::create_directory(dir))
    return 2;
  for (auto name : {"hardware.toml", "mapping.toml", "online.toml"})
  {
    auto path = dir / name;
    bool expected = !REXCVAR_GET(aot_path_test);
    std::ofstream(path) << "aot_path_test = " << std::boolalpha << expected;
    rex::cvar::LoadConfig(path);
    fs::remove(path);
    if (REXCVAR_GET(aot_path_test) != expected)
    {
      fs::remove(dir);
      return 1;
    }
  }
  fs::remove(dir);
}
