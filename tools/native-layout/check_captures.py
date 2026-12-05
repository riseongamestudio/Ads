"""Check production renderer evidence; absent telemetry is a failure, never a pass.

Each PNG has a JSON sidecar with input/result, actual view bounds in solver
coordinates, surface origin in screen points, pixel scale, and drawn text lines.
Rejections are reported separately and cannot count as successful captures.
"""
import argparse
import json
import math
from pathlib import Path
from PIL import Image
import numpy as np

MAPPING = dict(frame='Frame', picture='Creative', icon='Icon', headline='Headline',
               advertiser='Advertiser', body='Body', action='Action', badge='Badge',
               choices='Choices', control='Control', returnPill='ReturnPill')


def check(path):
    data = json.loads(path.read_text(encoding='utf-8-sig'))
    failures = []
    def require(value, message):
        if not value:
            failures.append(message)
    r, i = data.get('result', {}), data.get('input', {})
    require(bool(r) and bool(i), 'missing input/result')
    if not r.get('Renderable'):
        return dict(file=path.name, platform=data.get('platform',path.parent.name), status='rejected', reason=r.get('Reason', 'missing result'), failures=failures)
    png = path.with_suffix('.png')
    require(png.exists(), 'missing screenshot')
    scale = data.get('scale', 0)
    require(scale > 0, 'missing pixel scale')
    if failures:
        return dict(file=path.name, platform=data.get('platform',path.parent.name), status='fail', failures=failures)
    image = np.asarray(Image.open(png).convert('RGB'))
    origin, top = data['origin'], data['top']
    def pixels(rect, inset=0):
        x = (rect['X'] + origin['X']) * scale
        y = (rect['Y'] + origin['Y'] - top) * scale
        x0, y0 = math.ceil(x + inset), math.ceil(y + inset)
        x1, y1 = math.floor(x + rect['W'] * scale - inset), math.floor(y + rect['H'] * scale - inset)
        return image[max(0,y0):min(len(image),y1), max(0,x0):min(image.shape[1],x1)].astype(np.float32) / 255
    def visible_mark(name):
        p = pixels(r[name], 1)
        # A uniform surface/veil is insufficient: identification must contain drawn detail.
        return p.size > 0 and np.max(np.std(p, axis=(0,1))) > .025
    require(visible_mark('Badge'), 'badge has no visible pixel detail')
    require(visible_mark('Choices'), 'AdChoices has no visible pixel detail')
    if r.get('HasControl'):
        c = r['Control']
        for name in ('Badge','Choices'):
            b=r[name]
            # A control under its own mark, or beside it on the shortest panels, sits one mark gap (2-4) from it.
            if 2-.01<=c['Y']-b['Y']-b['H']<=4+.01 and c['X']<b['X']+b['W'] and b['X']<c['X']+c['W']:
                continue
            if abs(c['Y']-b['Y'])<.01 and 2-.01<=max(c['X']-b['X']-b['W'],b['X']-c['X']-c['W'])<=4+.01:
                continue
            dx=max(b['X']-c['X']-c['W'],c['X']-b['X']-b['W'],0)
            dy=max(b['Y']-c['Y']-c['H'],c['Y']-b['Y']-b['H'],0)
            require(math.hypot(dx,dy)>=8-.01, f'control less than 8 from {name}')
    views=data.get('views',{})
    for name, field in MAPPING.items():
        visible = field in ('Frame','Badge','Choices') or r.get('Has'+field, field=='Creative' and r.get('HasMedia'))
        if not visible:
            continue
        v=views.get(name)
        require(bool(v),f'missing actual {name} bounds')
        if v:
            require(v['visible'] and v.get('alpha',1)>0,f'{name} hidden')
            a,b=v['rect'],r[field]
            for edge in ('X','Y','Right','Bottom'):
                def value(rect):
                    return rect[edge] if edge in rect else rect['X']+rect['W'] if edge=='Right' else rect['Y']+rect['H']
                require(abs(value(a)-value(b))*scale<=1.01,f'{name}.{edge} differs by more than 1 px')
    texts=data.get('texts',{})
    for name,flag in (('headline','HasHeadline'),('advertiser','HasAdvertiser'),('body','HasBody'),('action','HasAction'),('returnPill','HasReturnPill')):
        if not r.get(flag):
            continue
        t=texts.get(name)
        require(bool(t),f'missing drawn {name} text evidence')
        if not t:
            continue
        require('lineWidths' in t,f'missing drawn {name} line widths')
        require(t.get('lineCount',0)>0,f'{name} has no drawn text line')
        kept = r.get('HeadlineLines',1) if name=='headline' else r.get('BodyLines',1) if name=='body' else 1
        require(t.get('lineCount',0)<=kept,f'{name} draws more than its whole-line budget')
        require('overflow' in t,f'missing {name} overflow evidence')
        for width in t.get('lineWidths',[]):
            require(width<=t['width']+1/scale,f'{name} line clipped')
        if t.get('overflow'):
            require(t.get('lastLine','').rstrip().endswith('…') or t.get('ellipsisCount',0)>0,f'{name} overflow without ellipsis')
        if name=='returnPill':
            require(t.get('lineCount')==1,'return pill is not one line')
    if i.get('Form')==2:
        p=pixels(r['Frame'],max(2,round(4*scale)))
        # Sample a card corner away from media/marks and a screen margin beside it.
        x=round((origin['X']+r['Frame']['X']/2)*scale)
        y=round((origin['Y']-top+r['Frame']['Y']+r['Frame']['H']/2)*scale)
        card_color=np.asarray(data.get('surfaceColor',[]))
        require(len(card_color)==3,'missing card surface color')
        if len(card_color)==3 and 0<=x<image.shape[1] and 0<=y<len(image):
            lum=lambda rgb:float(np.dot(rgb,[.2126,.7152,.0722]))
            delta=abs(lum(card_color)-lum(image[y,x]/255))
            require(delta>=.25,f'card/backdrop luminance delta {delta:.3f} below .25')
    if i.get('Form') in (0,1,2):
        screen=data.get('screen',{})
        require(abs(image.shape[1]-screen.get('W',0)*scale)<=1 and abs(len(image)-screen.get('H',0)*scale)<=1,'fullscreen screenshot does not cover window')
        require(abs(i.get('Width',0)-screen.get('W',0))*scale<=1 and abs(i.get('Height',0)-screen.get('H',0))*scale<=1,'fullscreen input excludes part of the window')
        require(origin['X']*scale<=1 and origin['Y']*scale<=1,'fullscreen surface leaves an unpainted band')
        require(any(i.get('Inset'+side,0)>0 for side in ('Top','Bottom','Left','Right')),'fullscreen input has no real safe-area insets')
    return dict(file=path.name,platform=data.get('platform',path.parent.name),status='fail' if failures else 'pass',failures=failures)


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('directory',type=Path)
    parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args()
    results=[]
    for path in sorted(args.directory.rglob('*.json')):
        if path.name in ('manifest.json','matrix.json') or path==args.output:
            continue
        try: results.append(check(path))
        except Exception as error: results.append(dict(file=str(path),status='fail',failures=[str(error)]))
    summary={status:sum(r['status']==status for r in results) for status in ('pass','fail','rejected')}
    args.output.write_text(json.dumps(dict(summary=summary,captures=results),indent=2),encoding='utf-8')
    print(json.dumps(summary))
    raise SystemExit(bool(summary['fail']) or not results)
