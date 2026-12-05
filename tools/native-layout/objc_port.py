"""Translate the reviewed Java port into plain Objective-C/C value geometry."""
from pathlib import Path
import re
from port import ROOT, JAVA, LOCAL_TYPES

IOS = ROOT/'AdMob.Native/Runtime/Platforms/iOS/Bridge/Native'
RECTS = 'Frame Safe ReturnPill Media Creative Info Listing Icon Headline Advertiser Body Action Badge Choices Control'.split()

def objc():
    java=(JAVA/'NativeLayout.java').read_text(encoding='utf-8')
    # Restore the reference's inferred locals before translating them to C; a nil start keeps its type, which C cannot infer.
    for name, kind in LOCAL_TYPES.items():
        java = re.sub(r'(?m)^(\s*)' + re.escape(kind) + ' ' + name + r' =(?! null;)', r'\1var ' + name + ' =', java)
    java = java.replace('for (int style : styles)', 'for (var style : styles)')
    header='''#import <Foundation/Foundation.h>
#include <stdbool.h>

// Value-for-value port of Core/Runtime/NativeLayout/NativeLayout.cs. No UIKit.
typedef struct { double X, Y, W, H; } NativeRect;
'''
    for name,values in re.findall(r'public static final class (Native\w+) \{ public static final int ([^;]+);',java):
        header+='typedef enum { '+', '.join(name+'_'+v.strip() for v in values.split(','))+' } '+name+';\n'
    header+='''@protocol INativeTextMeasure <NSObject>
- (double)Height:(int)role size:(double)size text:(NSString *)text width:(double)width maxLines:(int)maxLines lines:(int *)lines;
- (double)Width:(int)role size:(double)size text:(NSString *)text;
@end
@interface NativeLayoutInput : NSObject { @public
    int Form, Control;
    double Width, Height, InsetLeft, InsetTop, InsetRight, InsetBottom, MediaAspect, IconAspect, ReturnWidth;
    bool ControlLeft, Video;
    NSString *Headline, *Advertiser, *Body, *Action;
}
@end
@interface NativeLayoutResult : NSObject { @public
    bool Renderable;
    NSString *Reason;
    int Arrangement, CreativeKind, ListingStyle;
    double Radius;
    NativeRect '''+', '.join(RECTS)+''';
    bool HasReturnPill, HasMedia, HasIcon, HasHeadline, HasAdvertiser, HasBody, HasAction, HasControl, Veil, HeadlineScroll, ActionScroll;
    double HeadlineSize, AdvertiserSize, BodySize, ActionSize;
    int HeadlineLines, BodyLines;
}
@end
@interface RANNativeLayout : NSObject
+ (NativeLayoutResult *)Layout:(NativeLayoutInput *)input measure:(id<INativeTextMeasure>)measure;
+ (double)PanelFloor;
+ (double)AdMin;
+ (double)MarkHeight;
+ (double)Disc;
+ (double)ActionPaddingMin;
@end
'''
    body=java[java.index('        // Kept value'):java.rfind('}')]
    body=re.sub(r'public static final double (.*?);',r'static const double \1;',body,flags=re.S)
    begin=body.index('        private static final class Recipe')
    end=body.index('        // Indexed by NativeForm.',begin)
    body=body[:begin]+'''typedef struct {
    double Radius, Pad, ActionGap;
    int Sizes;
    double InfoMinWidth, CardMargin;
    bool ReturnChrome, Background, FrameIsCard;
} Recipe;

'''+body[end:]
    body=body.replace('private static final Recipe[] recipes = {','static const Recipe recipes[] = {')
    body=re.sub(r'new Recipe\((.*?)\)',r'{\1}',body)
    body=body.replace('private static final double[][] textSizes','static const double textSizes[][4]')
    body=body.replace('recipes.length','(sizeof(recipes)/sizeof(recipes[0]))')
    body=body.replace('public static ', 'static ').replace('private static ', 'static ')
    body=body.replace('var ', '__auto_type ').replace('boolean', 'bool')
    body=body.replace('new NativeLayoutResult()', '[NativeLayoutResult new]').replace('new NativeRect(', 'Rect(')
    body=body.replace('new int[1]', '&(int){0}').replace('int[] headLines', 'int *headLines').replace('int[] lines', 'int *lines').replace('int[] keptLines', 'int *keptLines')
    body=body.replace('Double.MAX_VALUE','DBL_MAX').replace('Double.isInfinite','isinf')
    for a,b in [('Math.max','fmax'),('Math.min','fmin'),('Math.floor','floor'),('Math.abs','fabs'),('Math.ceil','ceil')]: body=body.replace(a,b)
    body=body.replace('throw new IllegalArgumentException("input")','@throw [NSException exceptionWithName:NSInvalidArgumentException reason:@"input" userInfo:nil]').replace('throw new IllegalArgumentException("measure")','@throw [NSException exceptionWithName:NSInvalidArgumentException reason:@"measure" userInfo:nil]')
    body=body.replace('null','nil')
    # Rect instance operations become value functions, preserving struct value semantics.
    methods={'Right':'Right','Bottom':'Bottom','Empty':'Empty','Inset':'Inset','Below':'Below','Intersect':'Intersect','Fit':'Fit','Overlaps':'Overlaps','Set':'Set'}
    for _ in range(500):
        m=re.search(r'\.(Right|Bottom|Empty|Inset|Below|Intersect|Fit|Overlaps|Set)\(',body)
        if not m: break
        i=m.start()-1
        if body[i] in ')]':
            close=body[i]; opening='(' if close==')' else '['
            depth=1;i-=1
            while depth:
                if body[i]==close: depth+=1
                if body[i]==opening: depth-=1
                i-=1
        while i>=0 and (body[i].isalnum() or body[i] in '_.'): i-=1
        left=i+1
        j=m.end(); depth=1
        while depth:
            if body[j]=='(':depth+=1
            if body[j]==')':depth-=1
            j+=1
        receiver=body[left:m.start()]; args=body[m.end():j-1]
        name=m[1]
        if name=='Set': replacement=receiver+' = '+args
        else:
            if name=='Inset':
                depth=0; commas=0
                for c in args:
                    if c=='(':depth+=1
                    elif c==')':depth-=1
                    elif c==',' and depth==0:commas+=1
                name='InsetAll' if commas==0 else 'Inset'
            replacement=name+'('+receiver+(', '+args if args else '')+')'
        body=body[:left]+replacement+body[j:]
    body=re.sub(r'NativeLayout(Input|Result) (\w+)',r'NativeLayout\1 *\2',body)
    body=body.replace('[NativeLayoutResult *new]', '[NativeLayoutResult new]').replace('String reason', 'NSString *reason')
    body=body.replace('INativeTextMeasure measure','id<INativeTextMeasure> measure')
    # Objective-C measure messages, parsed as balanced calls.
    for method,labels in [('Height',['size','text','width','maxLines','lines']),('Width',['size','text'])]:
        while 'measure.'+method+'(' in body:
            start=body.index('measure.'+method+'('); pos=start+len('measure.'+method+'('); depth=0; args=[]; last=pos
            while True:
                c=body[pos]
                if c=='(' or c=='{':depth+=1
                elif c==')':
                    if depth==0:args.append(body[last:pos]);break
                    depth-=1
                elif c=='}':depth-=1
                elif c==',' and depth==0:args.append(body[last:pos]);last=pos+1
                pos+=1
            rep='[measure '+method+':'+args[0]+''.join(' '+label+':'+arg.strip() for label,arg in zip(labels,args[1:]))+']'
            body=body[:start]+rep+body[pos+1:]
    body=re.sub(r'(input|result|shell|side|stack)\.',r'\1->',body)
    body=re.sub(r'Native(Form|Control|Arrangement|Creative|ListingStyle|TextRole)\.',r'Native\1_',body)
    body=body.replace('.length()', '.length')
    body=re.sub(r'(?<!@)"([^"\n]*)"',r'@"\1"',body)
    body=body.replace('var ', '__auto_type ')
    body=body.replace('String kept = input->Headline.length > HeadlineKept ? input->Headline.substring(0, (int)HeadlineKept) + @"\\u2026" : input->Headline;',
        'NSString *kept = input->Headline.length > HeadlineKept ? [[input->Headline substringToIndex:(int)HeadlineKept] stringByAppendingString:@"\\u2026"] : input->Headline;')
    a=body.index('            __auto_type styles ='); b=body.index('            // A one-row panel',a)
    body=body[:a]+'''            int styles[3] = {NativeListingStyle_Rail, NativeListingStyle_Row, 0};
            int styleCount = 2;
            if (bottom) { styles[0] = NativeListingStyle_Row; styles[1] = NativeListingStyle_Rail; }
            else if (column && sizes < 2) { styles[0] = NativeListingStyle_Column; styles[1] = NativeListingStyle_Rail; styles[2] = NativeListingStyle_Row; styleCount = 3; }
'''+body[b:]
    body=body.replace('for (__auto_type style : styles) {','for (int index = 0; index < styleCount; index++) {\n                    int style = styles[index];')
    # Generate declarations so the implementation order stays identical to the reference.
    protos='\n'.join(m.group(0).rsplit('{',1)[0].strip()+';' for m in re.finditer(r'static (?:NativeLayoutResult \*|bool |double |void |NativeRect )(?:\w+)\([^{}]*?\) \{',body))
    prefix='''#import "RANNativeLayout.h"
#include <math.h>
#include <float.h>

@implementation NativeLayoutInput
- (instancetype)init { if ((self = [super init])) { Headline = Advertiser = Body = Action = @""; } return self; }
@end
@implementation NativeLayoutResult
- (instancetype)init { if ((self = [super init])) Reason = @""; return self; }
@end
static NativeRect Rect(double x,double y,double w,double h) { return (NativeRect){x,y,fmax(0,w),fmax(0,h)}; }
static double Right(NativeRect r) { return r.X+r.W; }
static double Bottom(NativeRect r) { return r.Y+r.H; }
static bool Empty(NativeRect r) { return r.W<=0 || r.H<=0; }
static NativeRect Inset(NativeRect r,double l,double t,double right,double b) { return Rect(r.X+l,r.Y+t,r.W-l-right,r.H-t-b); }
static NativeRect InsetAll(NativeRect r,double all) { return Inset(r,all,all,all,all); }
static NativeRect Below(NativeRect r,double y) { return Inset(r,0,fmax(0,y-r.Y),0,0); }
static NativeRect Intersect(NativeRect r,NativeRect other) { double x=fmax(r.X,other.X),y=fmax(r.Y,other.Y); return Rect(x,y,fmin(Right(r),Right(other))-x,fmin(Bottom(r),Bottom(other))-y); }
static bool Overlaps(NativeRect r,NativeRect other) { return !Empty(r) && !Empty(other) && r.X<Right(other) && other.X<Right(r) && r.Y<Bottom(other) && other.Y<Bottom(r); }
static NativeRect Fit(NativeRect r,double aspect) { double w=fmin(r.W,r.H*aspect),h=w/aspect; return Rect(r.X+(r.W-w)/2,r.Y+(r.H-h)/2,w,h); }
'''
    point=body.index('        static NativeLayoutResult *Layout')
    # Prototypes require Recipe, so insert after the recipe/text tables.
    body=body[:point]+protos+'\n'+body[point:]
    suffix='''
@implementation RANNativeLayout
+ (NativeLayoutResult *)Layout:(NativeLayoutInput *)input measure:(id<INativeTextMeasure>)measure { return Layout(input, measure); }
+ (double)PanelFloor { return PanelFloor; }
+ (double)AdMin { return AdMin; }
+ (double)MarkHeight { return MarkHeight; }
+ (double)Disc { return Disc; }
+ (double)ActionPaddingMin { return ActionPaddingMin; }
@end
'''
    (IOS/'RANNativeLayout.h').write_text(header,encoding='utf-8',newline='\n')
    implementation=prefix+body+suffix
    implementation=re.sub(r'\bRect\(', 'NativeRectMake(', implementation)
    # Foundation imports legacy MacTypes.Size. Function macro keeps the reference spelling.
    implementation=implementation.replace('#include <float.h>', '#include <float.h>\n#define Size(...) RANSize(__VA_ARGS__)')
    (IOS/'RANNativeLayout.m').write_text(implementation,encoding='utf-8',newline='\n')

if __name__=='__main__':objc()
