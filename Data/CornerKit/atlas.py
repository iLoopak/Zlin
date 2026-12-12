"""West four modules of Atlas. The remaining nine retain the runtime generator."""
from math import hypot
from kit import Part, BRICK, STONE, METAL

FRAME = 0xcac1ab
SHADE = 0x726e69
DARK = 0x253035
SILL = 0xe2d8c3
TIN = (0x839191, METAL, 0)
DIM = (0x52636c, METAL, 0)
WARM = (0xedbd82, 0, .56)


def window(b, centre, floor, span, tone, blind):
    """Three factory sashes behind a stepped masonry reveal, each with a hopper."""
    lower, upper = floor, floor + 3.55 * .61
    left, right = centre - span/2, centre + span/2
    # Return faces, a dark rebate and projecting pre-cast lintel with drip edge.
    for a in [left, right - .085]:
        b.box(SHADE, a, a+.085, -.014, .34, lower, upper)
    b.box(DARK, left+.085, right-.085, .252, .31, lower, upper)
    b.profile(SILL, left-.025, right+.025,
              ((-.245, upper+.037), (-.18, upper), (.34, upper), (.34, upper+.132), (-.245, upper+.132)))
    b.profile(FRAME, left-.01, right+.01,
              ((-.225, lower-.118), (.344, lower-.118), (.344, lower+.021), (-.239, lower-.006)))
    b.box(TIN, left-.017, right+.017, -.264, .239, lower-.017, lower+.009)
    # Thin shadow line at head; main stiles and transom have different depths.
    mid = lower + (upper-lower)*.695
    b.box(FRAME, left+.056, right-.056, .073, .237, mid-.045, mid+.045)
    b.box(SHADE, left+.072, right-.072, .165, .235, upper-.082, upper-.024)
    w = (span-.136)/3
    for i in range(4):
        x = left+.068+i*w
        b.box(FRAME, x-.048, x+.048, .05, .245, lower+.009, upper-.003)
    for i in range(3):
        a = left+.068+i*w+.048
        r = a+w-.096
        # The Dusk window shader draws its own grid. Use colour/glow (kind 0)
        # here so only the real sashes divide these panes at game scale.
        def pane(y, z, h, color):
            b.face(color, (a, y, z), (r, y, z), (r, y, h), (a, y, h))
        pane(.224, lower+.02, mid-.045, tone)
        pane(.225, mid+.045, upper-.082, (0xeeb876, 0, .35) if tone == WARM else 0x78949d)
        if blind == i:
            # One half-drawn roller shutter, not an identical motif on every floor.
            pane(.201, mid-.79, mid-.045, (0xbbafa0, 0, .12))
            b.box(SHADE, a, r, .159, .215, mid-.81, mid-.76)


def atlas(site):
    top, ring = site.parcel(55729300)
    west, east = ring[3], ring[2]
    direction = (east[0]-west[0], east[1]-west[1])
    pitch = hypot(*direction)/13
    assert 6.15 < pitch < 6.25 and direction[0] > 80
    b = Part('Atlas | cornice and frame', west, direction)
    # Stop inside the existing fifth column. The base mesh is recessed 0.50 m.
    width = 4*pitch - .15
    for j in range(4):
        x = j*pitch
        b.box(0xd8cdbb, x-.184, x+.19, -.218, .51, -3.1, top-.079)
        for level in range(5):
            z = top-(level+.48)*3.55-3.55*.305
            b.box(SHADE, x-.182, x+.188, -.226, -.212, z-.35, z-.32)
        b.box((0x9b9792, STONE, 0), x-.204, x+.203, -.24, .12, -3.2, -.15)
    # Return behind the retained fifth pier closes the deep reveal at a grazing angle.
    b.box(SHADE, width-.054, width+.145, .087, .51, -3.2, top-.1)
    b.box(FRAME, -.04, width, -.224, .52, top-.395, top-.083)
    b.box((0xcac0b2, STONE, 0), -.06, width, -.063, .36, top-.083, top+.58)
    b.profile(TIN, -.08, width,
              ((-.115, top+.55), (.28, top+.55), (.285, top+.66), (-.081, top+.66), (-.115, top+.63)))
    # Slender rainwater stack with flared shoe and clamps on a single pier.
    x = 2*pitch
    b.lathe(DIM, x, -.26, [(-1.1,.08),(-.12,.08),(-.035,.059),(top-.64,.059),(top-.4,.117)])
    for i in range(5):
        h = top - .8 - 3.55*i
        b.lathe(TIN, x, -.26, [(h-.039,.074),(h+.039,.074)])
    yield b.finish()

    for j in range(4):
        b = Part(f'Atlas | bay {13-j}', west, direction)
        x = (j+.5)*pitch
        left, right = j*pitch+.181, (j+1)*pitch-.181
        brick = (0xc47a59 if j % 3 else 0xbe7253, BRICK, 0)
        for level in range(5):
            y = top - (level+.48)*3.55
            floor = y - 3.55*.305
            light = (j, level) in {(0,3), (2,1), (2,2), (3,3), (3,4)}
            tone = WARM if light else (0x456073, 0x415867, 0x354956)[(j+level)%3]
            blind = {(0,1):1, (2,2):2, (2,4):1, (3,1):0}.get((j,level), -1)
            window(b, x, floor, pitch-.39, tone, blind)
            bottom = -.29 if level==4 else floor - 3.55*(1-.61) + .123
            b.box(brick, left, right, .0, .43, bottom, floor-.104)
            if level == 0:
                b.box(brick, left, right, .004, .43, y+3.55*.305+.113, top-.38)
        # The west end falls by ~1.5 m. The plinth continues into grade, not midair.
        b.box((0x978d7e, STONE, 0), left, right, -.049, .43, -3.2, -.27)
        if j in (0, 2):
            for cx in (x-1.6, x+1.6):
                b.box(DARK, cx-.52, cx+.52, -.093, -.042, -.675, -.36)
                for k in range(4):
                    z = -.645 + k*.077
                    b.box(DIM, cx-.482, cx+.482, -.121, -.091, z, z+.032)
        yield b.finish()
