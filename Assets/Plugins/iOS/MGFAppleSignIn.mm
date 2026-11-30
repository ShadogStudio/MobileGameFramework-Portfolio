#import <AuthenticationServices/AuthenticationServices.h>
#import <UIKit/UIKit.h>
#import "UnityInterface.h"

@interface MGFAppleDelegate : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding>
@property(nonatomic, strong) ASAuthorizationController *controller;
@end

static MGFAppleDelegate *activeAppleLogin;

@implementation MGFAppleDelegate
- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController *)controller {
    return UnityGetGLViewController().view.window;
}
- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithAuthorization:(ASAuthorization *)authorization {
    if (![authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]]) {
        UnitySendMessage("MGFAppleSignIn", "Fail", "credential");
    } else {
        ASAuthorizationAppleIDCredential *credential = (ASAuthorizationAppleIDCredential *)authorization.credential;
        NSString *token = [[NSString alloc] initWithData:credential.identityToken encoding:NSUTF8StringEncoding];
        UnitySendMessage("MGFAppleSignIn", token.length ? "Complete" : "Fail", token.length ? token.UTF8String : "token");
    }
    self.controller = nil;
    activeAppleLogin = nil;
}
- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithError:(NSError *)error {
    UnitySendMessage("MGFAppleSignIn", "Fail", error.code == ASAuthorizationErrorCanceled ? "cancelled" : "failed");
    self.controller = nil;
    activeAppleLogin = nil;
}
@end

extern "C" void MGFAppleSignIn(const char *hashedNonce) {
    NSString *nonce = hashedNonce ? [NSString stringWithUTF8String:hashedNonce] : nil;
    dispatch_async(dispatch_get_main_queue(), ^{
        if (activeAppleLogin || !nonce.length || !UnityGetGLViewController().view.window) {
            UnitySendMessage("MGFAppleSignIn", "Fail", "unavailable");
            return;
        }
        ASAuthorizationAppleIDRequest *request = [[[ASAuthorizationAppleIDProvider alloc] init] createRequest];
        request.requestedScopes = @[ASAuthorizationScopeFullName, ASAuthorizationScopeEmail];
        request.nonce = nonce;
        activeAppleLogin = [[MGFAppleDelegate alloc] init];
        activeAppleLogin.controller = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[request]];
        activeAppleLogin.controller.delegate = activeAppleLogin;
        activeAppleLogin.controller.presentationContextProvider = activeAppleLogin;
        [activeAppleLogin.controller performRequests];
    });
}
