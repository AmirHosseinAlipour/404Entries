#import <Foundation/Foundation.h>

int IsPreferredDeviceLanguagePersian(void)
{
    NSString *preferred = NSLocale.preferredLanguages.firstObject;
    if (preferred == nil)
        return 0;

    NSString *language = [NSLocale componentsFromLocaleIdentifier:preferred][NSLocaleLanguageCode];
    return [language isEqualToString:@"fa"];
}
