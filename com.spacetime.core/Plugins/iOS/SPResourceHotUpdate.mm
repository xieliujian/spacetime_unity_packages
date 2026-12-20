#import <Foundation/Foundation.h>

extern "C" long long STResourceHotUpdateAvailableBytes(const char* path)
{
    @autoreleasepool
    {
        if (path == NULL)
        {
            return -1;
        }

        NSString* rootPath = [NSString stringWithUTF8String:path];
        if (rootPath.length == 0)
        {
            return -1;
        }

        NSFileManager* fileManager = [NSFileManager defaultManager];
        NSString* existingPath = rootPath;
        BOOL isDirectory = NO;
        while (![fileManager fileExistsAtPath:existingPath isDirectory:&isDirectory] &&
               existingPath.length > 1)
        {
            existingPath = [existingPath stringByDeletingLastPathComponent];
        }

        if (![fileManager fileExistsAtPath:existingPath])
        {
            return -1;
        }

        NSError* error = nil;
        NSDictionary<NSFileAttributeKey, id>* attributes =
            [fileManager attributesOfFileSystemForPath:existingPath error:&error];
        NSNumber* freeBytes = attributes[NSFileSystemFreeSize];
        if (freeBytes == nil || freeBytes.longLongValue < 0)
        {
            return -1;
        }

        return freeBytes.longLongValue;
    }
}
