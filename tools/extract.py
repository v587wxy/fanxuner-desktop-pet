import cv2 as c, numpy as np, glob, os
from PIL import Image, ImageDraw

from pathlib import Path

ids = sorted(
    {
        int(pair.split(":")[0])
        for row in Path("clips.txt").read_text("utf-8-sig").splitlines()
        for pair in row.split()[2:]
    }
)
os.makedirs("assets", exist_ok=True)
sources = glob.glob("*.mp4")
if len(sources) != 1:
    raise ValueError("Place exactly one source MP4 in the project root")
v = c.VideoCapture(sources[0])
if (v.get(3), v.get(4), v.get(5)) != (1920, 1080, 24):
    raise ValueError("Expected 1080p 24 fps")
frames = {}
tops = {}
for i in range(768):
    if not v.grab():
        raise ValueError("Missing source frame")
    if i in ids + [98, 360, 767]:
        raw = v.retrieve()[1]
        frames[i] = raw[160:960, 320:1600].copy()
        if i in (564, 360):
            tops[i] = raw[60:160, 320:1600].copy()
bg = frames[360].copy()
bg[505:610, 318:391] = frames[767][505:610, 318:391]

bg[465:675, 430:590] = frames[98][465:675, 430:590]
for i in ids:
    f = frames[i]
    d = c.absdiff(f, bg if i < 655 else frames[767]).max(2)
    if 193 <= i < 240:
        # Reject the pink reflection on the right but retain light hair.
        region = f[595:675, 870:]
        d[595:675, 870:][region[:, :, 2] < 165] = 0
    m = (d > 21).astype("uint8") * 255
    m[675:] = 0
    m = c.medianBlur(m, 5)
    m = c.morphologyEx(m, c.MORPH_CLOSE, c.getStructuringElement(2, (15, 15)))
    cs = c.findContours(m, 0, 2)[0]
    m[:] = 0
    c.drawContours(m, [a for a in cs if c.contourArea(a) > 1000], -1, 255, -1)
    m = c.morphologyEx(m, c.MORPH_OPEN, c.getStructuringElement(2, (10, 10)))
    m[675:] = 0
    if i < 655:
        m[610:675, 290:415] |= ((f[610:675, 290:415, 2] > 110) * 255).astype("uint8")
        if 407 <= i < 510 or 590 <= i < 655:
            m[510:675, 300:385] &= ((f[510:675, 300:385, 2] > 100) * 255).astype(
                "uint8"
            )
        if i in (4, 5, 14, 407, 419):
            end = {4: 1100, 5: 1080, 14: 1090, 407: 1071, 419: 1070}[i]
            y = {4: 416, 5: 421, 14: 420, 407: 402, 419: 402}[i]
            pts = np.array(
                [
                    [1034, y],
                    [end - 20, y - 4],
                    [end + 6, y + 6],
                    [end + 12, y + 19],
                    [end + 7, y + 32],
                    [end, 460],
                    [1034, 460],
                ]
            )
            c.fillPoly(m, [pts], 255)
            c.fillPoly(f, [pts], (177, 164, 226))
            c.polylines(f, [pts[:-1]], False, (28, 13, 31), 5, c.LINE_AA)
        m[675:] = 0
        m[610:675, 285:410] = c.morphologyEx(
            m[610:675, 285:410], c.MORPH_CLOSE, np.ones((9, 9), np.uint8)
        )
        m[505:605, 910:986] |= ((f[505:605, 910:986, 1] > 170) * 255).astype("uint8")
    if i < 655:
        if 356 <= i <= 397 or 526 <= i <= 551:
            m[506:606, 318:390] = ((f[506:606, 318:390, 1] > 140) * 255).astype("uint8")
        if not 240 <= i <= 257:
            m[605:675, :297] = 0
        if not (144 <= i <= 148 or 193 <= i <= 257 or 328 <= i <= 346 or i == 545):
            m[605:675, 993:] = 0
        if 407 <= i < 510 or 590 <= i < 655:
            m[600:675, 420:458] = 255
            m[600:675, 300:385] = 0
        if i in (407, 419):
            c.ellipse(f, (1067, 432), (26, 28), 0, 0, 360, (177, 164, 226), -1)
            c.ellipse(m, (1067, 432), (26, 28), 0, 0, 360, 255, -1)
            c.ellipse(f, (1067, 432), (26, 28), 0, -75, 85, (28, 13, 31), 5, c.LINE_AA)
        if (
            144 <= i <= 158
            or 193 <= i <= 217
            or 240 <= i <= 246
            or 328 <= i <= 353
            or 510 <= i <= 523
            or i in (564, 567)
        ):
            # Clear the unoccupied space around the left question mark.
            area = f[500:610, 314:395]
            m[500:610, 314:395][(area[:, :, 2] < 93) & (area[:, :, 2] > 25)] = 0
        if (
            144 <= i <= 148
            or 240 <= i <= 246
            or 356 <= i <= 397
            or i in (563, 564, 567)
        ):
            m[605:675, 290:417] = 0
        if i in (563, 564, 567, 590, 592, 542, 243, 246):
            # Round off hair hidden behind the foreground sign.
            ys = np.where((m[:460, 1032] > 0) & (f[:460, 1032, 2] > 110))[0]
            if len(ys) > 15:
                y0, y1 = ys.min(), ys.max()
                if y1 - y0 < 150:
                    mid = (y0 + y1) // 2
                    axes = (max(18, (y1 - y0) // 2), (y1 - y0) // 2)
                    c.ellipse(m, (1031, mid), axes, 0, -90, 90, 255, -1)
                    c.ellipse(f, (1031, mid), axes, 0, -90, 90, (177, 164, 226), -1)
                    c.ellipse(
                        f, (1031, mid), axes, 0, -90, 90, (28, 13, 31), 5, c.LINE_AA
                    )
        if i == 246:
            # Reconstruct the occluded tuft over the raised hand.
            edge = np.array(
                [
                    [1034, 201],
                    [1063, 203],
                    [1090, 196],
                    [1082, 217],
                    [1063, 239],
                    [1080, 260],
                    [1105, 274],
                    [1089, 279],
                    [1063, 277],
                    [1034, 262],
                ]
            )
            c.fillPoly(m, [edge], 255)
            c.fillPoly(f, [edge], (177, 164, 226))
            c.polylines(f, [edge], False, (28, 13, 31), 5, c.LINE_AA)
        cups = (350, 645, 939)
        if 193 <= i < 240 or 328 <= i < 407 or 510 <= i < 590:
            cups = (350,)
        for x in cups:
            c.ellipse(m, (x, 624), (53, 8), 0, 0, 360, 255, -1)
            c.fillConvexPoly(
                m,
                np.array(
                    [
                        (x - 53, 624),
                        (x + 53, 624),
                        (x + 35, 758),
                        (x + 28, 765),
                        (x + 13, 770),
                        (x - 13, 770),
                        (x - 28, 765),
                        (x - 35, 758),
                    ]
                ),
                255,
            )
            c.ellipse(m, (x + 3, 587), (11, 9), 0, 0, 360, 255, -1)
    rgba = Image.fromarray(c.cvtColor(f, c.COLOR_BGR2RGB))
    rgba.putalpha(Image.fromarray(c.GaussianBlur(m, (5, 5), 1)))
    if i == 564:
        upper = Image.fromarray(c.cvtColor(tops[i], c.COLOR_BGR2RGB))
        mask = (c.absdiff(tops[i], tops[360]).max(2) > 22).astype("uint8") * 255
        mask[:, :410] = 0
        mask[:, 900:] = 0
        upper.putalpha(Image.fromarray(c.medianBlur(mask, 5)))
        merged = Image.new("RGBA", (1280, 900))
        merged.paste(upper, (0, 0))
        merged.paste(rgba, (0, 100))
        rgba.paste(
            merged.crop((0, 0, 1280, 775)).resize(
                (1280, 675), Image.Resampling.LANCZOS
            ),
            (0, 0),
        )
    # Fit wide poses into the fixed window without moving the bar.
    if 193 <= i < 240 or 240 <= i < 260 or i == 545 or 740 <= i <= 751:
        left, right = (53, 1170) if i < 240 else (0, 1280)
        if i >= 545:
            left, right = 160, 1280
        body = rgba.crop((left, 0, right, 800)).resize(
            (1040, 800), Image.Resampling.LANCZOS
        )
        rgba = Image.new("RGBA", (1280, 800))
        rgba.paste(body, (120, 0))
    base = Image.new("RGBA", rgba.size)
    p = ImageDraw.Draw(base)
    p.rounded_rectangle((209, 675, 1071, 755), 38, "#40243b", "#241226", 8)
    p.rounded_rectangle((186, 673, 1094, 733), 29, "#874554", "#29152b", 7)
    p.rounded_rectangle((192, 672, 1088, 713), 20, "#ea98a3", "#371b31", 6)
    p.line((226, 685, 1054, 685), "#ffdac5", 5)
    base.alpha_composite(rgba)
    base.crop((120, 0, 1160, 800)).resize((520, 400), Image.Resampling.LANCZOS).save(
        "assets/%d.png" % i
    )
