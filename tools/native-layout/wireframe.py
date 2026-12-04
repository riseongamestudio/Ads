"""Render reference-engine JSON without recomputing layout. Requires Pillow.

python tools/native-layout/wireframe.py
Defaults write the requested 2x gallery outside the repository. Insets and geometry
are in dp/pt; transparent margins preserve controls on tabs above a panel.
"""
import argparse
from collections import defaultdict
import html
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


ROOT = Path(__file__).resolve().parents[2]
SCALE = 2


def font(size):
    for name in ['C:/Windows/Fonts/arial.ttf', 'DejaVuSans.ttf']:
        try:
            return ImageFont.truetype(name, max(10, round(size * SCALE)))
        except OSError:
            pass
    return ImageFont.load_default()


def render(case, output, error):
    inp = case['Input']
    result = output or {}
    tab = result.get('Tab', {}) if result.get('HasTab') else {}
    top = max(0, -tab.get('Y', 0))
    margin = 8
    image = Image.new('RGB', (math.ceil((inp['Width'] + margin * 2) * SCALE),
                              math.ceil((inp['Height'] + top + margin * 2) * SCALE)), '#f1f5f9')
    draw = ImageDraw.Draw(image)

    def box(rect):
        x, y, w, h = (rect.get(k, 0) for k in ['X', 'Y', 'W', 'H'])
        return [(x + margin) * SCALE, (y + margin + top) * SCALE,
                (x + w + margin) * SCALE, (y + h + margin + top) * SCALE]

    def rect(name, fill=None, outline='#64748b', radius=0, label=None, labelsize=9):
        r = result.get(name, {})
        if r.get('W', 0) <= 0 or r.get('H', 0) <= 0:
            return
        bounds = box(r)
        draw.rounded_rectangle(bounds, radius=radius * SCALE, fill=fill, outline=outline, width=2)
        if label:
            # Labels are diagram annotations, not a second font/layout implementation.
            size = min(labelsize, max(5, r['H'] * .45))
            label_font = font(size)
            while draw.textlength(label, font=label_font) > max(1, r['W'] * SCALE - 4) and size > 5:
                size -= 1
                label_font = font(size)
            if name in ['Action', 'Badge', 'Choices', 'Control', 'ReturnPill', 'Icon']:
                draw.text(((bounds[0]+bounds[2])/2, (bounds[1]+bounds[3])/2), label,
                          font=label_font, fill='#0f172a', anchor='mm')
            else:
                draw.text((bounds[0] + 3, bounds[1] + 2), label, font=label_font, fill='#0f172a')

    def dashed(name):
        r = result.get(name, {})
        if r.get('W', 0) <= 0 or r.get('H', 0) <= 0:
            return
        x0, y0, x1, y1 = box(r)
        for x in range(round(x0), round(x1), 14):
            draw.line([(x, y0), (min(x + 7, x1), y0)], fill='#ef4444', width=2)
            draw.line([(x, y1), (min(x + 7, x1), y1)], fill='#ef4444', width=2)
        for y in range(round(y0), round(y1), 14):
            draw.line([(x0, y), (x0, min(y + 7, y1))], fill='#ef4444', width=2)
            draw.line([(x1, y), (x1, min(y + 7, y1))], fill='#ef4444', width=2)

    # Preserve the outer input frame too: AppOpen's returned Frame is the inset card.
    draw.rectangle(box(dict(X=0, Y=0, W=inp['Width'], H=inp['Height'])), fill='white', outline='#cbd5e1', width=2)
    rect('Frame', '#ffffff', '#0f172a', result.get('Radius', 0))
    if result.get('HasMedia'):
        rect('Media', '#d9dde3', '#a1a8b0')
        rect('Creative', '#93c5fd', '#2563eb', label=case['Creative'])
    if result.get('Veil'):
        r = result['Frame']
        hatch = Image.new('RGBA', image.size)
        hd = ImageDraw.Draw(hatch)
        bounds = box(r)
        hd.rectangle(bounds, fill=(15, 23, 42, 35))
        for offset in range(-round(bounds[3] - bounds[1]), round(bounds[2] - bounds[0]), 16):
            x0 = max(0, offset)
            y0 = max(0, -offset)
            length = min(bounds[2] - bounds[0] - x0, bounds[3] - bounds[1] - y0)
            hd.line([(bounds[0]+x0, bounds[1]+y0), (bounds[0]+x0+length, bounds[1]+y0+length)], fill=(30,41,59,80), width=2)
        image = Image.alpha_composite(image.convert('RGBA'), hatch).convert('RGB')
        draw = ImageDraw.Draw(image)
    rect('Info', outline='#8b5cf6', label='info', labelsize=7)
    if result.get('HasCard'):
        rect('Card', '#fffdf7', '#d97706', 16, 'card', 7)
    rect('Listing', outline='#22a06b')
    if result.get('HasIcon'):
        rect('Icon', '#ddd6fe', '#7c3aed', 6, 'icon')
    for name, count in [('Headline', result.get('HeadlineLines', 0)),
                        ('Advertiser', 1), ('Body', result.get('BodyLines', 0))]:
        if result.get('Has' + name):
            rect(name, '#ecfdf5', '#059669', label=f'{name} {count}L')
            r = result[name]
            for line in range(1, count):
                x0,y0,x1,y1=box(r)
                y=y0+(y1-y0)*line/count
                draw.line([(x0,y),(x1,y)],fill='#a7d8c5',width=1)
    if result.get('HasAction'):
        rect('Action', '#bbf7d0', '#15803d', result['Action']['H']/2, inp['Action'])
    rect('Badge', '#fde68a', '#92400e', label='Ad')
    rect('Choices', '#bfdbfe', '#1d4ed8', label='i')
    if result.get('HasTab'):
        rect('Tab', '#e2e8f0', '#475569', 6)
    if result.get('HasControl'):
        rect('Control', '#e5e7eb', '#111827', result['Control']['H']/2,
             'T' if inp['Control']==1 else 'X', 13)
    if result.get('HasReturnPill'):
        rect('ReturnPill', '#e2e8f0', '#475569', result['ReturnPill']['H']/2, 'Return to app')
    # Draw the rounded boundary last so flush media/hatching cannot erase it.
    rect('Frame', outline='#0f172a', radius=result.get('Radius', 0))
    dashed('Safe')
    if not result.get('Renderable') or error:
        text = error or result.get('Reason', 'missing output')
        draw.rectangle((2,2,image.width-2,28), fill='#fee2e2')
        draw.text((5,3), text, font=font(9), fill='#991b1b')
    return image


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--cases', type=Path, default=ROOT/'Core/Tests/NativeLayout/cases.json')
    parser.add_argument('--golden', type=Path, default=ROOT/'Core/Tests/NativeLayout/golden.json')
    parser.add_argument('--output', type=Path, default=Path('D:/Temp/native_redesign/v3/wire'))
    args=parser.parse_args()
    inputs=json.loads(args.cases.read_text(encoding='utf-8-sig'))['Cases']
    golden=json.loads(args.golden.read_text(encoding='utf-8-sig'))['Cases']
    outputs={c['Id']:c for c in golden}
    if len(outputs)!=len(golden) or len(inputs)!=len(golden) or {c['Id'] for c in inputs}!=outputs.keys():
        raise ValueError('Inputs and golden must contain the same unique case IDs')
    args.output.mkdir(parents=True,exist_ok=True)
    groups=defaultdict(list)
    index=[]
    for case in inputs:
        item=outputs[case['Id']]
        image=render(case,item.get('Output'),item.get('Error'))
        filename=case['Id']+'.png'
        image.save(args.output/filename)
        image.thumbnail((250,230),Image.Resampling.LANCZOS)
        caption=case['Id'].removeprefix(case['Form']+'-')
        groups[case['Form']].append((image.copy(),caption,filename))
        index.append(dict(id=case['Id'],file=filename,form=case['Form'],renderable=(item.get('Output') or {}).get('Renderable',False),
                          reason=item.get('Error') or (item.get('Output') or {}).get('Reason','')))
    for form,items in groups.items():
        # Each screen/panel group has 18 cases (six creatives x three controls).
        columns=6 if form=='InFeed' else 9
        cellw,cellh=266,256
        sheet=Image.new('RGB',(columns*cellw,math.ceil(len(items)/columns)*cellh),'#f8fafc')
        draw=ImageDraw.Draw(sheet)
        for n,(thumb,caption,_) in enumerate(items):
            x,y=(n%columns)*cellw,(n//columns)*cellh
            sheet.paste(thumb,(x+(cellw-thumb.width)//2,y+4))
            draw.text((x+5,y+235),caption,font=font(5),fill='#0f172a')
        sheet.save(args.output/f'contact-{form}.png')
    (args.output/'index.json').write_text(json.dumps(index,indent=2)+'\n',encoding='utf-8')
    content=['<!doctype html><meta charset="utf-8"><title>Native layout reference wireframes</title>',
             '<style>body{font:14px sans-serif} img{max-width:240px;max-height:260px} .cases{display:flex;flex-wrap:wrap} figure{width:260px;margin:8px} figcaption{font-size:11px}</style>',
             '<h1>Native layout reference wireframes</h1><p>2 pixels per dp/pt. Red dashed: safe area; gray: blur; blue: sharp creative; purple: info; green: listing/text; hatch: veil. T: timer left; X: close right. Text labels include kept line counts. Failed cases preserve returned shell geometry.</p>']
    for form,items in groups.items():
        content += [f'<h2>{form} ({len(items)})</h2><a href="contact-{form}.png">Contact sheet</a><div class="cases">']
        for _,caption,filename in items:
            content.append(f'<figure><a href="{filename}"><img loading="lazy" src="{filename}"></a><figcaption>{html.escape(caption)}</figcaption></figure>')
        content.append('</div>')
    (args.output/'index.html').write_text('\n'.join(content)+'\n',encoding='utf-8')
    print(f'{len(index)} case PNGs, {len(groups)} contact sheets -> {args.output}')


if __name__=='__main__':
    main()
