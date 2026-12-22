// Loaded into our standalone only. Keep the window off focus even during startup.
#import <AppKit/AppKit.h>
__attribute__((constructor)) static void install(void) {
    @autoreleasepool {
        NSNotificationCenter *center = NSNotificationCenter.defaultCenter;
        [center addObserverForName:NSApplicationWillFinishLaunchingNotification object:nil
            queue:nil usingBlock:^(NSNotification *note) {
                if (![NSApp setActivationPolicy:NSApplicationActivationPolicyProhibited] &&
                    NSApp.activationPolicy != NSApplicationActivationPolicyProhibited) _exit(81);
            }];
        [center addObserverForName:NSWindowDidUpdateNotification object:nil queue:nil
            usingBlock:^(NSNotification *note) {
                NSWindow *window = note.object;
                window.ignoresMouseEvents = YES;
                if (window.level != kCGDesktopWindowLevel + 1)
                    window.level = kCGDesktopWindowLevel + 1;
            }];
        [center addObserverForName:NSApplicationDidBecomeActiveNotification object:nil
            queue:nil usingBlock:^(NSNotification *note) { _exit(82); }];
    }
}
