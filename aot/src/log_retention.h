// Limit old diagnostic logs at startup; never follow links or touch other files.
#pragma once
#include <algorithm>
#include <chrono>
#include <cstdint>
#include <filesystem>
#include <vector>

namespace ao2
{
  inline void PruneOldLogs(const std::filesystem::path &root)
  {
    namespace fs = std::filesystem;
    struct File { fs::path path; fs::file_time_type time; uintmax_t size; };
    std::vector<File> files;
    std::error_code ec;
    if (fs::is_symlink(fs::symlink_status(root, ec)) || ec) return;
    fs::recursive_directory_iterator it(root, fs::directory_options::skip_permission_denied, ec), end;
    while (it != end)
    {
      const auto entry = *it;
      auto status = entry.symlink_status(ec);
      if (!ec && fs::is_regular_file(status) && entry.path().extension() == ".log")
      {
        auto time = entry.last_write_time(ec);
        if (!ec)
        {
          auto size = entry.file_size(ec);
          if (!ec) files.push_back({entry.path(), time, size});
        }
      }
      ec.clear();
      it.increment(ec);
      if (ec) break;
    }
    std::sort(files.begin(), files.end(), [](const File &a, const File &b) { return a.time < b.time; });
    uintmax_t total = 0;
    for (const auto &f : files) total += f.size;
    constexpr uintmax_t budget = 100ull * 1024 * 1024;
    const auto cutoff = fs::file_time_type::clock::now() - std::chrono::hours(24 * 14);
    for (const auto &f : files)
    {
      if (f.time >= cutoff && total <= budget) break;
      ec.clear();
      if (fs::remove(f.path, ec)) total -= f.size;
    }
  }
}
