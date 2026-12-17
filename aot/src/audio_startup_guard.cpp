// sub_82C1E700 reads [0x83217B08] + 60 before its first call. During
// startup the worker can reach it without an initialized audio engine.
// sub_82C1F0C8 checks for a negative HRESULT before using the size.
#include <rex/ppc.h>

#include <cstring>

extern "C" REX_FUNC(__imp__sub_82C1E700);
extern "C" REX_FUNC(sub_82C1E700)
{
  uint32_t engine;
  std::memcpy(&engine, base + 0x83217B08u, sizeof(engine));
  if (!engine)
  {
    ctx.r3.s64 = -2147467259; // E_FAIL
    return;
  }
  __imp__sub_82C1E700(ctx, base);
}
