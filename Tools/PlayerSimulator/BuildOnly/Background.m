// Loaded into our standalone only. Unity's logical focus can remain true in background.
#import <AppKit/AppKit.h>

static void checkBackground(void) {
    if (NSApp.activationPolicy != NSApplicationActivationPolicyProhibited ||
        NSApp.isActive || NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier == getpid())
        _exit(82);
}

__attribute__((constructor)) static void install(void) {
    @autoreleasepool {
        NSNotificationCenter *center = NSNotificationCenter.defaultCenter;
        [center addObserverForName:NSApplicationWillFinishLaunchingNotification object:nil
            queue:nil usingBlock:^(NSNotification *note) {
                [NSApp setActivationPolicy:NSApplicationActivationPolicyProhibited];
                checkBackground();
            }];
        [center addObserverForName:NSApplicationDidFinishLaunchingNotification object:nil
            queue:nil usingBlock:^(NSNotification *note) {
                checkBackground();
                NSDictionary *env = NSProcessInfo.processInfo.environment;
                NSString *path = [env[@"COO_KEYS"] stringByAppendingPathComponent:@"background"];
                NSString *proof = [NSString stringWithFormat:@"%d %@",getpid(),env[@"SIM_LAUNCH"]];
                if (![proof writeToFile:path atomically:YES encoding:NSUTF8StringEncoding error:nil])
                    _exit(81);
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
        [center addObserverForName:NSWindowDidBecomeKeyNotification object:nil
            queue:nil usingBlock:^(NSNotification *note) { checkBackground(); }];
    }
}
