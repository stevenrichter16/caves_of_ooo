import AppKit
import CoreGraphics
import Darwin

struct InputError: Error, CustomStringConvertible {
    let description: String
    init(_ message: String) { self.description = message }
}

func run() throws {
    let args = CommandLine.arguments
    guard args.count >= 4, let pid = Int32(args[2]), let app = NSRunningApplication(processIdentifier: pid),
          let path = app.executableURL?.resolvingSymlinksInPath().path,
          path == URL(fileURLWithPath: args[3]).resolvingSymlinksInPath().path else {
        throw InputError("The exact packaged game process is unavailable")
    }
    if args[1] == "window" {
        let windows = CGWindowListCopyWindowInfo([.optionOnScreenOnly, .excludeDesktopElements], kCGNullWindowID) as? [[String: Any]] ?? []
        let ownWindows = windows.filter { window in
            (window[kCGWindowOwnerPID as String] as? Int32) == pid && (window[kCGWindowLayer as String] as? Int) == 0
        }
        guard let number = ownWindows.first?[kCGWindowNumber as String] as? Int else {
            throw InputError("There is no visible main window for the owned standalone game")
        }
        print(number)
        return
    }
    guard args[1] == "keys", args.count >= 5, AXIsProcessTrusted() else {
        throw InputError("Targeted native input requires the existing accessibility permission")
    }
    let codes: [String: CGKeyCode] = ["1":18, "2":19, "C":8, "I":34, "F4":118, "F5":96, "Left":123, "Right":124, "Down":125,
                                    "Up":126, "Enter":36, "Escape":53, "Slash":44, "Period":47, "Tab":48, "F1":122, "Space":49,
                                    "A":0, "B":11, "D":2, "E":14, "F":3, "G":5, "H":4, "J":38,
                                    "K":40, "L":37, "M":46, "N":45, "O":31, "P":35, "R":15, "S":1,
                                    "T":17, "U":32, "V":9, "W":13, "X":7, "Y":16, "Z":6, "Keypad1":83, "Keypad3":85, "Keypad7":89, "Keypad9":92, "ShiftComma":43, "ShiftPeriod":47, "Q":12]
    let keys = try args.dropFirst(4).map { name -> (CGKeyCode, Bool) in
        guard let code = codes[name] else { throw InputError("Unknown key \(name)") }
        return (code, name.hasPrefix("Shift"))
    }
    if NSWorkspace.shared.frontmostApplication?.processIdentifier != pid {
        guard app.activate(options: [.activateIgnoringOtherApps]) else { throw InputError("Could not focus the owned game") }
        let deadline = Date().addingTimeInterval(1.2)
        while Date() < deadline && NSWorkspace.shared.frontmostApplication?.processIdentifier != pid {
            RunLoop.current.run(until: Date().addingTimeInterval(0.04))
        }
    }
    guard NSWorkspace.shared.frontmostApplication?.processIdentifier == pid else {
        throw InputError("Foreground changed before native input")
    }
    let source = CGEventSource(stateID: .hidSystemState)
    for (code, willShift) in keys {
        guard NSWorkspace.shared.frontmostApplication?.processIdentifier == pid,
              let pressed = CGEvent(keyboardEventSource: source, virtualKey: code, keyDown: true),
              let released = CGEvent(keyboardEventSource: source, virtualKey: code, keyDown: false) else {
            throw InputError("Owned input lost its foreground window")
        }
        let flags: CGEventFlags = willShift ? .maskShift : []
        if willShift, let shift = CGEvent(keyboardEventSource: source, virtualKey: 56, keyDown: true) {
            shift.flags = flags
            shift.post(tap: .cghidEventTap)
            usleep(45_000)
        }
        pressed.flags = flags
        released.flags = flags
        pressed.post(tap: .cghidEventTap)
        usleep(70_000)
        released.post(tap: .cghidEventTap)
        if willShift, let shift = CGEvent(keyboardEventSource: source, virtualKey: 56, keyDown: false) {
            shift.flags = []
            shift.post(tap: .cghidEventTap)
        }
        usleep(140_000)
    }
}

do { try run() } catch {
    fputs("\(error)\n", stderr)
    exit(1)
}
