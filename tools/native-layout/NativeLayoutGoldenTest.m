#import "RANNativeLayout.h"
#import "FixedNativeTextMeasure.h"
#include <math.h>

static NSDictionary *Output(NativeLayoutResult *r) {
    NSMutableDictionary *d=[NSMutableDictionary new];
#define V(k) d[@#k]=@(r->k)
    d[@"Reason"]=r->Reason;
    V(Renderable);V(Arrangement);V(CreativeKind);V(ListingStyle);V(Radius);
    V(HasReturnPill);V(HasMedia);V(HasCard);V(HasIcon);V(HasHeadline);V(HasAdvertiser);V(HasBody);V(HasAction);V(HasControl);V(HasTab);V(Veil);
    V(HeadlineSize);V(AdvertiserSize);V(BodySize);V(ActionSize);V(HeadlineLines);V(BodyLines);
#undef V
#define R(k) d[@#k]=@{@"X":@(r->k.X),@"Y":@(r->k.Y),@"W":@(r->k.W),@"H":@(r->k.H)}
    R(Frame);R(Safe);R(ReturnPill);R(Media);R(Creative);R(Info);R(Card);R(Listing);R(Icon);R(Headline);R(Advertiser);R(Body);R(Action);R(Badge);R(Choices);R(Control);R(Tab);
#undef R
    return d;
}
static void Compare(NSDictionary *expected, NSDictionary *actual, NSString *path) {
    NSCAssert(expected.count==actual.count,@"%@ field count",path);
    for(NSString *key in expected) {
        id e=expected[key],a=actual[key];NSString *at=[path stringByAppendingFormat:@".%@",key];
        if ([e isKindOfClass:[NSDictionary class]]) {
            Compare(e,a,at);
            for(NSString *axis in @[@"X",@"Y"]) {
                NSString *size=[axis isEqual:@"X"]?@"W":@"H";
                NSCAssert(fabs([e[axis] doubleValue]+[e[size] doubleValue]-[a[axis] doubleValue]-[a[size] doubleValue])<=.01,@"%@ far edge",at);
            }
        } else if ([e isKindOfClass:[NSString class]]) NSCAssert([e isEqual:a],@"%@ %@ != %@",at,e,a);
        else {
            double tolerance=([key hasPrefix:@"Has"] || [@[@"Renderable",@"Arrangement",@"CreativeKind",@"ListingStyle",@"Veil",@"HeadlineLines",@"BodyLines"] containsObject:key]) ? 0 : .01;
            NSCAssert(isfinite([a doubleValue]) && fabs([e doubleValue]-[a doubleValue])<=tolerance,@"%@ %@ != %@",at,e,a);
        }
    }
}
int main(int argc,const char **argv) { @autoreleasepool {
    NSString *root=argc>1 ? @(argv[1]) : @".";
    NSDictionary *(^read)(NSString *)=^NSDictionary *(NSString *name) { return [NSJSONSerialization JSONObjectWithData:[NSData dataWithContentsOfFile:[root stringByAppendingPathComponent:name]] options:0 error:nil]; };
    NSArray *inputs=read(@"cases.json")[@"Cases"],*goldens=read(@"golden.json")[@"Cases"];
    NSCAssert(inputs.count>0 && inputs.count==goldens.count,@"fixture inventory");
    NSMutableSet *seen=[NSMutableSet new];int passed=0;
    FixedNativeTextMeasure *measure=[FixedNativeTextMeasure new];
    for(NSUInteger index=0;index<inputs.count;index++) { @autoreleasepool {
        NSDictionary *item=inputs[index],*golden=goldens[index];NSString *identifier=item[@"Id"];
        NSCAssert(![seen containsObject:identifier] && [identifier isEqual:golden[@"Id"]],@"case ordering");[seen addObject:identifier];
        NativeLayoutInput *input=[NativeLayoutInput new];[input setValuesForKeysWithDictionary:item[@"Input"]];
        NativeLayoutResult *result=[RANNativeLayout Layout:input measure:measure];
        NSCAssert([golden[@"Error"] isEqual:@""],@"reference exception");
        if(item[@"expected"] && item[@"expected"]!=[NSNull null]) NSCAssert(result->Renderable==[item[@"expected"] boolValue],@"%@ renderability",identifier);
        Compare(golden[@"Output"],Output(result),identifier);++passed;
    } }
    printf("Objective-C golden: %d/%lu passed (all fields and rect edges, tolerance 0.01)\n",passed,(unsigned long)inputs.count);
    return 0;
} }
