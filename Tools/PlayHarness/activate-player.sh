#!/bin/zsh
# Focus the specific standalone Mac player once, when its key driver is ready.
# The verification clone and the regular player can have identical bundle IDs.
[[ ${1:-} == <1-> ]] || exit 2
/usr/bin/osascript -l JavaScript - "$1" <<'JS'
ObjC.import('AppKit')
function run(args) {
    const pid = Number(args[0])
    const player = $.NSRunningApplication.runningApplicationWithProcessIdentifier(pid)
    if (!player || player.isTerminated) throw new Error("Playtest has exited")
    if (player.isActive) return
    player.activateWithOptions($.NSApplicationActivateAllWindows | $.NSApplicationActivateIgnoringOtherApps)
    for (let i = 0; i < 10; ++i) {
        if ($.NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier === pid) return
        delay(0.1)
    }
    throw new Error("macOS did not bring the playtest to the front")
}
JS
