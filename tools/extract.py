import cv2 as c, numpy as np, glob, os
from PIL import Image, ImageDraw

ids = [4, 5, 6, 10, 12, 14, *range(407, 431, 3), 670, 674, 677, 681, 684]
os.makedirs("assets", exist_ok=True)
sources = glob.glob("*.mp4")
if len(sources) != 1:
    raise ValueError("Place exactly one source MP4 in the project root")
v = c.VideoCapture(sources[0])
if (v.get(3), v.get(4), v.get(5)) != (1920, 1080, 24):
    raise ValueError("Expected 1080p 24 fps")
frames = {}
for i in range(768):
    if not v.grab():
        raise ValueError("Missing source frame")
    if i in ids + [360, 767]:
        frames[i] = v.retrieve()[1][160:960, 320:1600].copy()
bg = frames[360].copy()
bg[505:610, 318:391] = bg[505:610, 399:400]

for i in ids:
    f = frames[i]
    d = c.absdiff(f, bg if i < 670 else frames[767]).max(2)
    m = (d > 21).astype("uint8") * 255
    m[675:] = 0
    m = c.medianBlur(m, 5)
    m = c.morphologyEx(m, c.MORPH_CLOSE, c.getStructuringElement(2, (15, 15)))
    cs = c.findContours(m, 0, 2)[0]
    m[:] = 0
    c.drawContours(m, [a for a in cs if c.contourArea(a) > 1000], -1, 255, -1)
    m = c.morphologyEx(m, c.MORPH_OPEN, c.getStructuringElement(2, (10, 10)))
    m[675:] = 0
    if i < 670:
        m[610:675, 290:415] |= ((f[610:675, 290:415, 2] > 110) * 255).astype("uint8")
        if i >= 407:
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
    if i < 670:
        m[605:675, :297] = 0
        m[605:675, 993:] = 0
        if i >= 407:
            m[600:675, 420:458] = 255
            m[600:675, 300:385] = 0
        if i in (407, 419):
            c.ellipse(f, (1067, 432), (26, 28), 0, 0, 360, (177, 164, 226), -1)
            c.ellipse(m, (1067, 432), (26, 28), 0, 0, 360, 255, -1)
            c.ellipse(f, (1067, 432), (26, 28), 0, -75, 85, (28, 13, 31), 5, c.LINE_AA)
        for x in (350, 645, 939):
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
