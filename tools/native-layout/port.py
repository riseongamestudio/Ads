"""Mechanical Java port of the manager's reference. Never modifies the reference."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
JAVA = ROOT / 'AdMob.Native/Runtime/Platforms/Android/Bridge/RiseOnAdsAdMobNative.androidlib/src/main/java/com/riseon/ads/admobnative'
SOURCE = ROOT / 'Core/Runtime/NativeLayout/NativeLayout.cs'
LOCAL_TYPES = {'recipe': 'Recipe', 'frame': 'NativeRect', 'shell': 'NativeLayoutResult', 'best': 'NativeLayoutResult', 'plain': 'NativeLayoutResult', 'safe': 'NativeRect', 'result': 'NativeLayoutResult', 'area': 'NativeRect', 'row': 'NativeRect', 'content': 'NativeRect', 'mark': 'NativeRect', 'styles': 'int[]', 'style': 'int', 'badge': 'NativeRect', 'choices': 'NativeRect'}

def java():
    src = SOURCE.read_text(encoding='utf-8-sig')
    body = src[src.index('        // Kept value'):src.rfind('    }')]
    body = body.replace('public const double', 'public static final double').replace('private readonly struct Recipe', 'private static final class Recipe')
    body = body.replace('public readonly double', 'public final double').replace('public readonly int', 'public final int').replace('public readonly bool', 'public final boolean')
    body = body.replace('private static readonly Recipe[]', 'private static final Recipe[]').replace('private static readonly double[,]', 'private static final double[][]')
    body = re.sub(r'new\(([^\n]+?)\),?(?=\s*//)', lambda m:'new Recipe('+m[1]+'),', body)
    body = body.replace('throw new ArgumentNullException(nameof(input))', 'throw new IllegalArgumentException("input")').replace('throw new ArgumentNullException(nameof(measure))', 'throw new IllegalArgumentException("measure")')
    body = body.replace('(int)input.Form', 'input.Form').replace('recipes.Length', 'recipes.length')
    body = re.sub(r'input\.(\w+) \?\?= "";', r'if (input.\1 == null) input.\1 = "";', body)
    body = body.replace('var shell = new NativeLayoutResult {\n                Renderable = true, Radius = recipe.Radius, Frame = frame,\n                Safe = frame.Intersect(frame.Inset(input.InsetLeft, input.InsetTop, input.InsetRight, input.InsetBottom))\n            };', 'var shell = new NativeLayoutResult();\n            shell.Renderable = true; shell.Radius = recipe.Radius; shell.Frame = frame;\n            shell.Safe = frame.Intersect(frame.Inset(input.InsetLeft, input.InsetTop, input.InsetRight, input.InsetBottom));')
    body = body.replace('return Plain(input, measure, recipe, shell) ?? Fail(shell, "listing-does-not-fit");', 'var plain = Plain(input, measure, recipe, shell);\n            return plain != null ? plain : Fail(shell, "listing-does-not-fit");')
    body = body.replace('bool ', 'boolean ').replace('string ', 'String ')
    # Local functions are lifted without changing their names or bodies.
    body = body.replace('            static NativeRect InfoArea', '        }\n\n        private static NativeRect InfoArea').replace('            static double Names', '        }\n\n        private static double Names')
    body = body.replace(' =>\n                ', ' { return ').replace('out _', 'new int[1]')
    body = body.replace('recipe.Radius);', 'recipe.Radius, false);')
    body = body.replace('boolean anchorIsRounded = false', 'boolean anchorIsRounded')
    body = body.replace('ref NativeRect area', 'NativeRect area').replace('ref area', 'area').replace('ref row', 'row')
    body = body.replace('area = area.Below(result.Control.Bottom + ControlInset);\n            return !area.Empty;', 'area.Set(area.Below(result.Control.Bottom + ControlInset));\n            return !area.Empty;')
    body = re.sub(r'new\[\] \{ ([^\n]+?) \}', r'new int[] { \1 }', body)
    body = body.replace('foreach (var style in styles)', 'for (var style : styles)')
    body = re.sub(r'NativeListingStyle (style)', r'int \1', body)
    for name in ['headLines', 'lines']:
        body = body.replace('out int '+name, name)
        # Insert an out holder inside each function where it is used.
    body = body.replace('double head = measure.Height', 'int[] headLines = new int[1];\n            double head = measure.Height')
    body = body.replace('double full = measure.Height', 'int[] lines = new int[1];\n                double full = measure.Height')
    body = re.sub(r'\bheadLines\b(?! =|\)|\])', 'headLines[0]', body) if False else body
    body = body.replace('Math.Min(headLines, headMax)', 'Math.min(headLines[0], headMax)').replace('lines > 0 ? full / lines', 'lines[0] > 0 ? full / lines[0]').replace('Math.Min(lines,', 'Math.min(lines[0],')
    body = body.replace('style switch {\n                NativeListingStyle.Column => IconColumn,\n                NativeListingStyle.Rail => IconRail,\n                _ => Math.Max(IconRowMin, Math.Min(IconColumn, area.H))\n            }', 'style == NativeListingStyle.Column ? IconColumn : style == NativeListingStyle.Rail ? IconRail : Math.max(IconRowMin, Math.min(IconColumn, area.H))')
    body = body.replace('style switch {\n                NativeListingStyle.Column => (iconSize > 0 ? iconSize + 12 : 0) + names,\n                NativeListingStyle.Rail => Math.Max(names, iconSize),\n                _ => Math.Max(Math.Max(names, iconSize), action ? actionHeight : 0)\n            }', 'style == NativeListingStyle.Column ? (iconSize > 0 ? iconSize + 12 : 0) + names : style == NativeListingStyle.Rail ? Math.max(names, iconSize) : Math.max(Math.max(names, iconSize), action ? actionHeight : 0)')
    start = body.index('            foreach (var (has, rect)')
    end = body.index('\n\n            return false;', start)
    body = body[:start]+'''            boolean[] has = {result.HasIcon, result.HasHeadline, result.HasAdvertiser, result.HasBody, result.HasAction};
            NativeRect[] rects = {result.Icon, result.Headline, result.Advertiser, result.Body, result.Action};
            for (int i = 0; i < has.length; i++) {
                if (has[i] && (rects[i].Overlaps(badge) || rects[i].Overlaps(choices))) return true;
            }'''+body[end:]
    body = re.sub(r'private static NativeLayoutResult Clone\(NativeLayoutResult shell\) => new\(\) \{.*?\n        \};', '''private static NativeLayoutResult Clone(NativeLayoutResult shell) {
            var result = new NativeLayoutResult();
            result.Renderable = true; result.Frame = shell.Frame; result.Safe = shell.Safe; result.Radius = shell.Radius;
            result.ReturnPill = shell.ReturnPill; result.HasReturnPill = shell.HasReturnPill;
            return result;
        }''', body, flags=re.S)
    body = re.sub(r'(private static [^\n]+?) =>\s*([^;]+);', r'\1 { return \2; }', body)
    body = body.replace('new(left ?', 'new NativeRect(left ?')
    body = body.replace('Double.MaxValue', 'Double.MAX_VALUE').replace('double.MaxValue', 'Double.MAX_VALUE').replace('double.IsInfinity', 'Double.isInfinite')
    body = body.replace('.Length', '.length()')
    body = re.sub(r'textSizes\[([^,]+), ([^\]]+)\]', r'textSizes[\1][\2]', body)
    for a,b in [('Math.Max','Math.max'),('Math.Min','Math.min'),('Math.Floor','Math.floor'),('Math.Abs','Math.abs'),('Math.Ceiling','Math.ceil')]: body=body.replace(a,b)
    # Properties in the reference are read-only methods in Java.
    body = re.sub(r'\.(Right|Bottom|Empty)\b', r'.\1()', body)
    body = re.sub(r'\bNative(Form|Control|Arrangement|Creative|ListingStyle|TextRole) (\w+)', r'int \2', body)
    prefix='''package com.riseon.ads.admobnative;

// Value-for-value port of Core/Runtime/NativeLayout/NativeLayout.cs.
// Ordinals are the reference enums; no Android or advertising SDK dependencies.
public final class NativeLayout {
    public static final class NativeForm { public static final int Interstitial=0, EndCard=1, AppOpen=2, Collapsible=3, InFeed=4; }
    public static final class NativeControl { public static final int None=0, Timer=1, Close=2; }
    public static final class NativeArrangement { public static final int None=0, Side=1, Stack=2, Background=3; }
    public static final class NativeCreative { public static final int None=0, Media=1, Icon=2; }
    public static final class NativeListingStyle { public static final int None=0, Column=1, Rail=2, Row=3; }
    public static final class NativeTextRole { public static final int Headline=0, Advertiser=1, Body=2, Action=3; }
    public interface INativeTextMeasure {
        // lines is the count the whole text needs, independently of maxLines.
        double Height(int role, double size, String text, double width, int maxLines, int[] lines);
        double Width(int role, double size, String text);
    }
    public static final class NativeRect {
        public double X, Y, W, H;
        public NativeRect() {}
        public NativeRect(double x,double y,double w,double h) { X=x; Y=y; W=Math.max(0,w); H=Math.max(0,h); }
        public double Right() { return X+W; }
        public double Bottom() { return Y+H; }
        public boolean Empty() { return W<=0 || H<=0; }
        public NativeRect Inset(double left,double top,double right,double bottom) { return new NativeRect(X+left,Y+top,W-left-right,H-top-bottom); }
        public NativeRect Inset(double all) { return Inset(all,all,all,all); }
        public NativeRect Below(double y) { return Inset(0,Math.max(0,y-Y),0,0); }
        public NativeRect Intersect(NativeRect other) { double x=Math.max(X,other.X),y=Math.max(Y,other.Y); return new NativeRect(x,y,Math.min(Right(),other.Right())-x,Math.min(Bottom(),other.Bottom())-y); }
        public boolean Overlaps(NativeRect other) { return !Empty() && !other.Empty() && X<other.Right() && other.X<Right() && Y<other.Bottom() && other.Y<Bottom(); }
        public NativeRect Fit(double aspect) { double w=Math.min(W,H*aspect),h=w/aspect; return new NativeRect(X+(W-w)/2,Y+(H-h)/2,w,h); }
        private void Set(NativeRect other) { X=other.X; Y=other.Y; W=other.W; H=other.H; }
    }
    public static final class NativeLayoutInput {
        public int Form, Control;
        public double Width, Height, InsetLeft, InsetTop, InsetRight, InsetBottom, MediaAspect, IconAspect, ReturnWidth;
        public boolean ControlLeft, Video;
        public String Headline="", Advertiser="", Body="", Action="";
    }
    public static final class NativeLayoutResult {
        public boolean Renderable;
        public String Reason="";
        public int Arrangement, CreativeKind, ListingStyle;
        public double Radius;
'''
    for name in 'Frame Safe ReturnPill Media Creative Info Card Listing Icon Headline Advertiser Body Action Badge Choices Control Tab'.split():
        prefix+='        public NativeRect '+name+' = new NativeRect();\n'
    prefix+='''        public boolean HasReturnPill, HasMedia, HasCard, HasIcon, HasHeadline, HasAdvertiser, HasBody, HasAction, HasControl, HasTab, Veil;
        public double HeadlineSize, AdvertiserSize, BodySize, ActionSize;
        public int HeadlineLines, BodyLines;
    }
'''
    java_source = prefix + body + '}\n'
    # Keep the Android library's existing Java 8 language level.
    for name, kind in LOCAL_TYPES.items():
        java_source = re.sub(r'\bvar ' + name + r'\b', kind + ' ' + name, java_source)
    (JAVA/'NativeLayout.java').write_text(java_source,encoding='utf-8',newline='\n')

if __name__ == '__main__': java()
