#import <AuthenticationServices/AuthenticationServices.h>
#import <UIKit/UIKit.h>

extern void UnitySendMessage(const char *obj, const char *method, const char *msg);

@interface SummitAppleAuthDelegate : NSObject <ASAuthorizationControllerDelegate, ASAuthorizationControllerPresentationContextProviding>
@end

@implementation SummitAppleAuthDelegate

- (void)authorizationController:(ASAuthorizationController *)controller
   didCompleteWithAuthorization:(ASAuthorization *)authorization
{
    if (![authorization.credential isKindOfClass:[ASAuthorizationAppleIDCredential class]])
    {
        UnitySendMessage("SummitPlatformAuth", "OnAppleError", "invalid credential");
        return;
    }

    ASAuthorizationAppleIDCredential *credential = authorization.credential;
    NSString *token = [[NSString alloc] initWithData:credential.identityToken encoding:NSUTF8StringEncoding];
    if (token.length == 0)
    {
        UnitySendMessage("SummitPlatformAuth", "OnAppleError", "missing token");
        return;
    }

    UnitySendMessage("SummitPlatformAuth", "OnAppleIdToken", [token UTF8String]);
}

- (void)authorizationController:(ASAuthorizationController *)controller didCompleteWithError:(NSError *)error
{
    const char *message = "failed";
    if (error.code == ASAuthorizationErrorCanceled)
    {
        message = "canceled";
    }
    else if (error.localizedDescription.length > 0)
    {
        message = [error.localizedDescription UTF8String];
    }

    UnitySendMessage("SummitPlatformAuth", "OnAppleError", message);
}

- (ASPresentationAnchor)presentationAnchorForAuthorizationController:(ASAuthorizationController *)controller
{
    UIWindow *window = UIApplication.sharedApplication.keyWindow;
    if (window == nil)
    {
        for (UIWindow *candidate in UIApplication.sharedApplication.windows)
        {
            if (candidate.isKeyWindow)
            {
                window = candidate;
                break;
            }
        }
    }

    return window;
}

@end

static SummitAppleAuthDelegate *s_delegate;

extern "C"
{
    void SummitAppleAuth_SignIn()
    {
        if (s_delegate == nil)
        {
            s_delegate = [SummitAppleAuthDelegate new];
        }

        ASAuthorizationAppleIDProvider *provider = [ASAuthorizationAppleIDProvider new];
        ASAuthorizationAppleIDRequest *request = [provider createRequest];
        request.requestedScopes = @[ASAuthorizationScopeFullName, ASAuthorizationScopeEmail];
        ASAuthorizationController *controller = [[ASAuthorizationController alloc] initWithAuthorizationRequests:@[request]];
        controller.delegate = s_delegate;
        controller.presentationContextProvider = s_delegate;
        [controller performRequests];
    }
}
