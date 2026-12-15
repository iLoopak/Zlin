"""Analyze actual player captures. Never synthesize a missing timer or frame."""
import argparse
import csv
import math
import statistics
from pathlib import Path


def require(ok, message):
    if not ok:
        raise SystemExit(message)


def table(file):
    with file.open(newline='') as stream:
        return list(csv.DictReader(stream))


def stats(values):
    seq=sorted(values)
    rank=lambda q: seq[max(0,math.ceil(q*len(seq))-1)]
    return (len(seq),statistics.median(seq),rank(.95),rank(.99))


def describe(values):
    n,mid,high,tail=stats(values)
    return f'n={n} median={mid:.3f} p95={high:.3f} p99={tail:.3f} ms'


def bench(path):
    meta=dict(row.split('=',1) for row in (path/'skyline-bench.txt').read_text().splitlines())
    order=meta['order']
    require(order in ('ABBA','BAAB'),'missing balanced epoch order')
    count=int(meta['frames_per_block'])
    rows=table(path/'skyline-bench.csv')
    require(len(rows)==4*count,'missing or extra sample rows')
    print(f"{meta['width']}×{meta['height']} {meta['graphics_api']}, order {order}, VSync={meta['vsync']} target={meta['target']} refresh={meta['refresh_hz']} Hz")
    fields=('wall_ms','cpu_main_ms','cpu_render_ms','gpu_ms')
    total={a:{c:[] for c in fields} for a in ('A','B')}
    epochs={}
    for i,variant in enumerate(order):
        chunk=rows[i*count:(i+1)*count]
        require(all(int(r['epoch'])==i+1 and r['variant']==variant and int(r['index'])==n
                    for n,r in enumerate(chunk)),'unexpected sample order')
        for field in fields:
            v=[float(r[field]) for r in chunk if r[field]]
            require(all(math.isfinite(x) and x>0 for x in v),f'invalid {field}')
            if field=='wall_ms':
                require(len(v)==count,'missing real-frame intervals')
                epochs[i+1]=statistics.median(v)
                print(f"  epoch {i+1} {variant}: {describe(v)}; >20 ms {100*sum(x>20 for x in v)/len(v):.1f}%")
            total[variant][field].extend(v)
    for field in fields:
        a,b=(total[v][field] for v in ('A','B'))
        if min(len(a),len(b))<20:
            print(f'  {field}: not measured or insufficient unique samples (A={len(a)}, B={len(b)})')
            continue
        mid=1;p95=2
        av,bv=stats(a),stats(b)
        print(f'  {field} A {describe(a)}; B {describe(b)}; B−A median {bv[mid]-av[mid]:+.3f}; p95 {bv[p95]-av[p95]:+.3f} ms')
    a,b=({i+1 for i,c in enumerate(order) if c==m} for m in 'AB')
    h=[({1,2}&a,{1,2}&b),({3,4}&a,{3,4}&b)]
    print('  paired wall medians B−A: '+' / '.join(f'{epochs[next(iter(bb))]-epochs[next(iter(aa))]:+.3f} ms' for aa,bb in h))
    rate=float(meta['refresh_hz'])
    pacing=[1000/rate] if rate>0 else []
    if int(meta['target'])>0:pacing.append(1000/int(meta['target']))
    if int(meta['vsync'])>0 and rate>0:pacing.append(1000*int(meta['vsync'])/rate)
    for nominal in pacing:
        if all(sum(abs(x-nominal)<.75 for x in total[m]['wall_ms'])>.70*len(total[m]['wall_ms']) for m in 'AB'):
            print('  Both variants cluster at a cap/display period. Equal wall times do not show zero rendering cost.')
            break
    print('Wall intervals are presentation/player-loop pacing, not GPU-only time. Repeat BAAB and treat sign reversals as inconclusive.')


def motion(path):
    from PIL import Image,ImageChops
    trace=table(path/'skyline-motion.csv')
    captures=table(path/'skyline-motion-captures.csv')
    require(len({r['stem'] for r in captures})==len(captures),'duplicate capture')
    for trial in ('0','1'):
        rows=[r for r in trace if r['trial']==trial]
        require(len(rows)>50,'missing walking samples')
        mix=[float(r['mix']) for r in rows]
        steps=lambda f:[math.dist(f(a),f(b)) for a,b in zip(rows,rows[1:])]
        require(max(steps(lambda r:(float(r['x']),float(r['z']))))<.15,'player path teleported')
        require(max(steps(lambda r:(float(r['mix']),)))<=.06001,'abrupt mix jump')
        require(max(float(r['yaw']) for r in rows)-min(float(r['yaw']) for r in rows)>120 or trial=='0','missing angular crossing')
        require(max(mix)>(.32 if trial=='0' else .98),'missing envelope interior')
        require(not int(rows[-1]['visible']) if trial=='1' else int(rows[-1]['visible']),'wrong end gate')
        require(all(int(r['frame'])==i+1 for i,r in enumerate(rows)),'discontinuous capture sequence')
        roles={r['role'] for r in captures if r['trial']==trial}
        wanted={'outside-start','entry-weak','inside'}|({'exit-weak','outside-end'} if trial=='1' else set())
        require(roles==wanted,f'missing exact pair(s) trial {trial}: {wanted-roles}')
    for r in captures:
        stem=r['stem']
        off=Image.open(path/(stem+'-off.png')).convert('RGB')
        on=Image.open(path/(stem+'-on.png')).convert('RGB')
        require(off.size==on.size,f'{stem}: different resolution')
        rgb=ImageChops.difference(off,on).split()
        delta=ImageChops.lighter(ImageChops.lighter(rgb[0],rgb[1]),rgb[2])
        frequencies=delta.histogram();count=off.width*off.height
        changed=count-frequencies[0]
        cumulative=0
        for p99,n in enumerate(frequencies):
            cumulative+=n
            if cumulative>=.99*count:break
        role=r['role'];mix=float(r['mix'])
        if role.startswith('outside'):
            require(sum(frequencies[2:])==0,f'{stem}: effect outside the pilot')
        if role.endswith('weak'):
            # Bright dry held setup. This allows quantization/AA, but a
            # contrast jump across a big sky region at this small alpha fails.
            mean=sum(i*n for i,n in enumerate(frequencies))/count
            require(0<mix<=.0651 and p99<=math.ceil(255*mix*1.25)+3 and mean<=2,
                    f'{stem}: weak transition flashed (mix {mix:.3f}, mean {mean:.2f}, p99 {p99})')
        if role=='inside' and r['trial']=='1':
            require(sum(frequencies[3:])>max(100,.002*count),
                    f'{stem}: full-strength frame had no visible context')
            lower=delta.crop((0,int(off.height*.80),off.width,off.height)).histogram()
            require(sum(lower[3:])<max(20,.005*sum(lower)),
                    f'{stem}: distant layer changed the known foreground strip; inspect orientation/occlusion')
        print(f'{stem}: mix={mix:.3f} changed={changed} px; p99 RGB delta={p99}')
    print('Native pair gates passed. Inspect the on/off triplets for horizon direction and seams; numeric checks do not replace that review.')


if __name__=='__main__':
    p=argparse.ArgumentParser()
    p.add_argument('mode',choices=('bench','motion'))
    p.add_argument('captures',type=Path)
    opt=p.parse_args()
    {'bench':bench,'motion':motion}[opt.mode](opt.captures)
