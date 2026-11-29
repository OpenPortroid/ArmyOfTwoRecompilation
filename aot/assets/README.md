# Game files

Put the extracted contents of your own copy of the game disc here
(`default.xex`, `AO2Game/`, ...). They are not part of this repository.

This branch is built for Title Update 2: also put `default.xexp` (the only
file in the TU2 package `TU_12K222C_0000004000000.00000000000G1`) next to
`default.xex`. Codegen and the game both apply it on load. Downloadable
content goes, extracted, to the user data folder
(`Documents/armyoftworecomp_tu2/0000000000000000/4541084C/00000002/<package>/`,
see ../docs/tu2.md).

## USA build

Extract the USA disc (title `454107F8`, media `38595BF0`) to `aot/assets-usa/`. Extract
`default.xexp` from `TU_12K21VO_0000004000000.00000000000G1` into that same folder.
From the repository root, with `ao2_install.exe` already built:

```powershell
$tool = "aot/out/build/win-amd64-release/ao2_install.exe"
& $tool extract "game/Army of Two (USA).iso" "aot/assets-usa" '--skip=$SystemUpdate'
& $tool extract "<path to USA Title Update 2>" "aot/assets-usa" --only=default.xexp
& .\build.cmd usa
```

The build verifies both SHA-1 hashes and writes `armyoftworecomp_usa.exe` to
`aot/out/build/win-amd64-usa/`. For a direct launch from a source checkout, the executable reads
`aot/assets-usa/` by default. In a packaged release the launcher installs either edition into
`assets/` and selects its executable. See [issue #53](https://github.com/OpenPortroid/ArmyOfTwoRecompilation/issues/53)
for the USA TU2 address comparison.
