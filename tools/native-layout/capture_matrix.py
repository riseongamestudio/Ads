"""Production capture requests. Pixel sizes are physical slot sizes, not dp/pt."""
import json
from pathlib import Path


def base_cases():
    for wide in (False, True):
        orientation = 'landscape' if wide else 'portrait'
        for theme in ('light', 'dark'):
            for assets, asset_name in enumerate(('media', 'icon', 'text')):
                for form, name in enumerate(('interstitial', 'end-card', 'app-open', 'collapsible', 'in-feed')):
                    sizes = [(0, 0, 1, 'screen')]
                    if form == 3:
                        sizes = [(0, 0, p / 100, f'{p}pct') for p in (50, 30, 20, 12, 6)]
                    if form == 4:
                        if wide:
                            continue
                        sizes = [(w, h, 1, f'{w}x{h}') for w, h in ((600, 600), (1016, 300), (1016, 200), (600, 1400))]
                    for w, h, ratio, size in sizes:
                        for control in (('none',) if form == 4 else ('close', 'timer')):
                            yield dict(id=f'{name}-{size}-{orientation}-{asset_name}-{control}-{theme}',
                                       form=form, w=w, h=h, ratio=ratio, wide=wide,
                                       assets=assets, control=control, theme=theme)


def cases():
    yield from base_cases()
    # A video test ad's SDK-provided still also exercises static-image Background
    # geometry. This explicit asset fixture never changes served-video behavior.
    for item in base_cases():
        if item['form'] == 3 and item['assets'] == 0:
            yield dict(item, assets=3, id=item['id'].replace('-media-', '-image-still-'))


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser()
    parser.add_argument('output', type=Path)
    args = parser.parse_args()
    data = list(cases())
    args.output.write_text(json.dumps(data, indent=2), encoding='utf-8')
    print(f'{len(data)} requests per platform')
