#import <Foundation/Foundation.h>
#import <Security/Security.h>
#include <stdlib.h>
#include <string.h>
static NSMutableDictionary *LRDeletionQuery(){
 return [@{(__bridge id)kSecClass:(__bridge id)kSecClassGenericPassword,
 (__bridge id)kSecAttrService:[[NSBundle mainBundle] bundleIdentifier],
 (__bridge id)kSecAttrAccount:@"localreference.account.deletion.v1"} mutableCopy];
}
extern "C" char *LRDeletionLoad(){
 NSMutableDictionary *query=LRDeletionQuery();query[(__bridge id)kSecReturnData]=@YES;
 CFTypeRef value=NULL;OSStatus status=SecItemCopyMatching((__bridge CFDictionaryRef)query,&value);
 if(status==errSecItemNotFound)return strdup("");
 if(status!=errSecSuccess)return NULL;
 NSData *data=(__bridge_transfer NSData*)value;NSString *text=[[NSString alloc]initWithData:data encoding:NSUTF8StringEncoding];
 return text?strdup([text UTF8String]):NULL;
}
extern "C" int LRDeletionSave(const char *text){
 NSMutableDictionary *query=LRDeletionQuery();NSData *data=[[NSString stringWithUTF8String:text] dataUsingEncoding:NSUTF8StringEncoding];
 NSDictionary *update=@{(__bridge id)kSecValueData:data};
 OSStatus status=SecItemUpdate((__bridge CFDictionaryRef)query,(__bridge CFDictionaryRef)update);
 if(status==errSecItemNotFound){query[(__bridge id)kSecValueData]=data;query[(__bridge id)kSecAttrAccessible]=(__bridge id)kSecAttrAccessibleAfterFirstUnlockThisDeviceOnly;status=SecItemAdd((__bridge CFDictionaryRef)query,NULL);}
 return (int)status;
}
extern "C" void LRDeletionFree(char *value){free(value);}
