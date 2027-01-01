#import <AppKit/AppKit.h>
#import <CoreGraphics/CoreGraphics.h>
#import <ServiceManagement/ServiceManagement.h>
#import <math.h>

// All calls run on the AppKit thread. NSWindow and NSView handles are borrowed.
static NSWindow *windowOf(void *handle) {
    id object = (__bridge id)handle;
    if ([object isKindOfClass:NSView.class]) return [(NSView *)object window];
    return [object isKindOfClass:NSWindow.class] ? object : nil;
}
void pet_overlay(void *handle) {
    NSWindow *window = windowOf(handle);
    window.hasShadow = NO;
    window.opaque = NO;
    window.backgroundColor = NSColor.clearColor;
    window.hidesOnDeactivate = NO;
    window.animationBehavior = NSWindowAnimationBehaviorNone;
    window.collectionBehavior = NSWindowCollectionBehaviorCanJoinAllSpaces |
        NSWindowCollectionBehaviorFullScreenAuxiliary | NSWindowCollectionBehaviorIgnoresCycle;
}
void pet_pass(void *handle) { windowOf(handle).ignoresMouseEvents = YES; }
int pet_passed(void *handle) { return windowOf(handle).ignoresMouseEvents; }
void pet_below(void *handle,void *sibling) {
    NSWindow *w=windowOf(handle), *other=windowOf(sibling);
    if (!w || !other) return;
    w.level=other.level;
    [w orderWindow:NSWindowBelow relativeTo:other.windowNumber];
}
static CGFloat desktopTop(void){return NSMaxY(NSScreen.screens.firstObject.frame);}
void pet_cursor(int *x,int *y) {
    NSPoint p=NSEvent.mouseLocation;
    *x=(int)round(p.x); *y=(int)round(desktopTop()-p.y);
}
void pet_area(double *x,double *y,double *width,double *height) {
    NSRect r=NSScreen.screens.firstObject.visibleFrame;
    *x=r.origin.x; *y=desktopTop()-NSMaxY(r); *width=r.size.width; *height=r.size.height;
}
double pet_idle(void){
    return CGEventSourceSecondsSinceLastEventType(kCGEventSourceStateCombinedSessionState,kCGAnyInputEventType);
}
int pet_reduce(void){return NSWorkspace.sharedWorkspace.accessibilityDisplayShouldReduceMotion;}
int pet_theme(void){
    return [[NSApp.effectiveAppearance bestMatchFromAppearancesWithNames:
        @[NSAppearanceNameAqua,NSAppearanceNameDarkAqua]] isEqual:NSAppearanceNameDarkAqua];
}
// Read bounds and numeric identities only. No screenshots, titles, AX or key monitors.
typedef struct { int l,t,r,b; } PetBounds;
uint32_t pet_window(uint32_t wanted,PetBounds *bounds,int *pid) {
    @autoreleasepool {
        pid_t foreground=NSWorkspace.sharedWorkspace.frontmostApplication.processIdentifier;
        NSArray *list=CFBridgingRelease(CGWindowListCopyWindowInfo(
            kCGWindowListOptionOnScreenOnly|kCGWindowListExcludeDesktopElements,kCGNullWindowID));
        for (NSDictionary *info in list) {
            uint32_t number=[info[(__bridge NSString *)kCGWindowNumber] unsignedIntValue];
            int owner=[info[(__bridge NSString *)kCGWindowOwnerPID] intValue];
            if (wanted ? number!=wanted : owner!=foreground) continue;
            if (owner==NSProcessInfo.processInfo.processIdentifier ||
                [info[(__bridge NSString *)kCGWindowLayer] intValue]!=0) continue;
            CGRect frame;
            if (!CGRectMakeWithDictionaryRepresentation((__bridge CFDictionaryRef)info[(__bridge NSString *)kCGWindowBounds],&frame)
                || frame.size.width<60 || frame.size.height<60) continue;
            *pid=owner;
            *bounds=(PetBounds){(int)round(CGRectGetMinX(frame)),(int)round(CGRectGetMinY(frame)),
                                (int)round(CGRectGetMaxX(frame)),(int)round(CGRectGetMaxY(frame))};
            return number;
        }
        return 0;
    }
}
int pet_login(int action) {
    if (@available(macOS 13.0,*)) {
        SMAppService *service=SMAppService.mainAppService;
        NSError *error=nil;
        if(action==1 && service.status!=SMAppServiceStatusEnabled) [service registerAndReturnError:&error];
        if(action==0 && service.status!=SMAppServiceStatusNotRegistered) [service unregisterAndReturnError:&error];
        if(error)return -1;
        if(service.status==SMAppServiceStatusRequiresApproval)return 2;
        return service.status==SMAppServiceStatusEnabled;
    }
    return -1;
}
int pet_dialog(const char *text,int confirm){
    NSAlert *alert=[NSAlert new];
    alert.messageText=@"DesktopPets";
    alert.informativeText=[NSString stringWithUTF8String:text];
    [alert addButtonWithTitle:confirm?@"Да":@"ОК"];
    if(confirm)[alert addButtonWithTitle:@"Отмена"];
    return [alert runModal]==NSAlertFirstButtonReturn;
}
void *pet_sound(const void *bytes,int length){
    NSSound *s=[[NSSound alloc] initWithData:[NSData dataWithBytes:bytes length:length]];
    [s play];return (__bridge_retained void *)s;
}
void pet_stop(void *item){ NSSound *sound=CFBridgingRelease(item);[sound stop]; }

// Test against a window created by the test process without changing other apps.
int pet_fixture(void *handle,PetBounds *bounds){
    NSWindow *w=windowOf(handle);
    if(!w || !w.isVisible)return 0;
    NSRect frame=w.frame;
    *bounds=(PetBounds){(int)round(NSMinX(frame)),(int)round(desktopTop()-NSMaxY(frame)),
                        (int)round(NSMaxX(frame)),(int)round(desktopTop()-NSMinY(frame))};
    return 1;
}
