// Launch-time shim for the isolated test build only: Unity's player asks the HID manager
// for every joystick and gamepad at startup, and one synthetic gamepad on this machine
// blocks whoever opens it. This narrows the request to a device that does not exist.
#include <IOKit/hid/IOHIDManager.h>
#include <IOKit/hid/IOHIDKeys.h>
#include <CoreFoundation/CoreFoundation.h>
static void none(IOHIDManagerRef manager, CFArrayRef multiple)
{
    int vendor = 0x7FFE, product = 0x7FFE;
    CFNumberRef v = CFNumberCreate(NULL, kCFNumberIntType, &vendor), p = CFNumberCreate(NULL, kCFNumberIntType, &product);
    const void *keys[] = { CFSTR(kIOHIDVendorIDKey), CFSTR(kIOHIDProductIDKey) }, *values[] = { v, p };
    CFDictionaryRef match = CFDictionaryCreate(NULL, keys, values, 2, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks);
    IOHIDManagerSetDeviceMatching(manager, match);
    CFRelease(match); CFRelease(v); CFRelease(p);
}
__attribute__((used)) static struct { const void *replacement, *replacee; } interpose
    __attribute__((section("__DATA,__interpose"))) = { (const void *)&none, (const void *)&IOHIDManagerSetDeviceMatchingMultiple };
