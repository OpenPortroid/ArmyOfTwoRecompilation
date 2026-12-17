// Run with the release SDK on PATH. Only the guest callees and UE class
// lookup are stubbed. Inaccessible guest pages stay reserved, as in a dump.
#include <windows.h>
#include <rex/ppc.h>
#include <bit>
#include <cassert>
#include <cstring>
#include "../src/ue3_reflect.h"

extern "C" REX_FUNC(sub_82C1E700);
extern "C" REX_FUNC(sub_82531730);
static int calls, collections;
extern "C" REX_FUNC(__imp__sub_82C1E700) { ++calls; ctx.r3.u64 = 123; }
extern "C" REX_FUNC(__imp__sub_82531730) { ++collections; }
namespace ao2::ue3
{
  uint32_t FindClass(const uint8_t *, const char *) { return 1; }
  bool IsA(const uint8_t *, uint32_t, uint32_t) { return true; }
}

int main()
{
  auto base = static_cast<uint8_t *>(VirtualAlloc(nullptr, 0x84000000, MEM_RESERVE, PAGE_NOACCESS));
  assert(base);
  auto put = [&](uint32_t addr, uint32_t value) {
    auto page = VirtualAlloc(base + addr, 4, MEM_COMMIT, PAGE_READWRITE);
    assert(page);
    value = std::byteswap(value);
    std::memcpy(base + addr, &value, 4);
  };
  PPCContext ctx{};
  put(0x83217B08, 0);
  sub_82C1E700(ctx, base);
  assert(ctx.r3.s32 < 0 && calls == 0);
  put(0x83217B08, 0x40000000);
  sub_82C1E700(ctx, base);
  assert(ctx.r3.u64 == 123 && calls == 1);

  put(0x831EFCBC, 0x40000000);
  put(0x40000000 + 756, 0x40001000);
  put(0x40001000 + 152, 0x40002000);
  put(0x40002004, 0);
  put(0x831E4E3C, 0x40003000);
  put(0x831E4E40, 2);
  put(0x40003000, 0x40002000);
  put(0x40003004, 0x40005000);
  put(0x40005004, 1);
  put(0x40002000 + 136, 0x40004000);
  put(0x40002000 + 140, 2);
  put(0x40004000, 0x40005000);
  for (auto bad : {0x696E7420u, 0x65206578u})
  {
    put(0x40004000 + 52, bad);
    sub_82531730(ctx, base);
    uint32_t values[14];
    std::memcpy(values, base + 0x40004000, sizeof(values));
    assert(values[0] == std::byteswap(0x40005000u) && values[13] == 0);
  }
  assert(collections == 2);
  VirtualFree(base, 0, MEM_RELEASE);
}
