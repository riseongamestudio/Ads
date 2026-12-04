#import "FixedNativeTextMeasure.h"
#include <math.h>
@implementation FixedNativeTextMeasure
- (double)Width:(int)role size:(double)size text:(NSString *)text { return text.length * .55 * size; }
- (double)Height:(int)role size:(double)size text:(NSString *)text width:(double)width maxLines:(int)maxLines lines:(int *)lines {
    *lines=0;
    if (text.length==0 || size<=0 || width<=0) return 0;
    int capacity=MAX(1,(int)floor(width/(.55*size)+1e-9));
    for (NSString *paragraph in [[text stringByReplacingOccurrencesOfString:@"\r\n" withString:@"\n"] componentsSeparatedByString:@"\n"]) {
        int length=0;
        for (NSString *word in [paragraph componentsSeparatedByString:@" "]) {
            if (word.length==0) continue;
            if (length>0 && length+1+word.length<=capacity) { length+=1+word.length;continue; }
            if (length>0) { ++*lines;length=0; }
            int offset=0;
            while (word.length-offset>capacity) { ++*lines;offset+=capacity; }
            length=(int)word.length-offset;
        }
        ++*lines;
    }
    return (maxLines>0 ? MIN(maxLines,*lines) : *lines)*1.3*size;
}
@end
