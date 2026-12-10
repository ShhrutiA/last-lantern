"""Draws the little sprites used by Last Lantern (trees, rocks, mushrooms, logs, cobblestones, Shades).
Run:  python3 Tools/make_art.py      -> writes PNGs into Assets/Art/
The sprites are drawn in light greys so the game can tint them for each world theme."""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), "..", "Assets", "Art")
S = 512  # draw big, shrink for smooth edges
random.seed(11)

def save(img, name):
    img = img.resize((256, 256), Image.LANCZOS)
    img.save(os.path.join(OUT, name))
    print("wrote", name)

def grey(v, a=255): return (v, v, v, a)

def tree():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((228, 330, 284, 500), 14, fill=grey(120))           # trunk
    d.rounded_rectangle((228, 330, 252, 500), 10, fill=grey(150))
    d.ellipse((60, 150, 300, 390), fill=grey(190))                          # canopy blobs (back)
    d.ellipse((210, 150, 450, 390), fill=grey(190))
    d.ellipse((120, 40, 390, 310), fill=grey(215))
    d.ellipse((140, 70, 300, 230), fill=grey(240))                          # highlight
    d.ellipse((120, 260, 400, 380), outline=None, fill=grey(175))
    for _ in range(14):                                                     # leaf specks
        x, y = random.randint(110, 400), random.randint(70, 350)
        d.ellipse((x, y, x + 22, y + 22), fill=grey(random.choice([170, 235])))
    return im

def rock():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    pts = [(80, 380), (60, 270), (140, 160), (270, 120), (390, 190), (450, 320), (400, 410), (240, 440)]
    d.polygon(pts, fill=grey(165))
    d.polygon([(140, 160), (270, 120), (390, 190), (300, 250), (190, 260)], fill=grey(215))   # lit top
    d.polygon([(80, 380), (60, 270), (190, 260), (240, 440)], fill=grey(140))                 # shadowed left
    d.line([(190, 260), (240, 440)], fill=grey(110), width=6)
    return im

def mushroom():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((225, 260, 290, 440), 24, fill=grey(215))
    d.pieslice((90, 100, 430, 420), 180, 360, fill=grey(255))
    d.ellipse((90, 250, 430, 300), fill=grey(255))
    for x, y, r in [(190, 200, 22), (290, 170, 28), (350, 230, 18), (240, 120, 16)]:
        d.ellipse((x - r, y - r, x + r, y + r), fill=grey(200))
    return im

def log():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((40, 190, 470, 340), 40, fill=grey(150))                # bark
    for y in (215, 250, 285, 315): d.line([(80, y), (430, y + random.randint(-6, 6))], fill=grey(120), width=5)
    d.ellipse((410, 185, 500, 345), fill=grey(225)); d.ellipse((425, 205, 485, 325), outline=grey(170), width=6)
    d.ellipse((448, 240, 462, 290), fill=grey(170))
    return im

def cobble():
    im = Image.new("RGBA", (S, S), grey(95)); d = ImageDraw.Draw(im)       # grout colour
    n = 4; cell = S // n
    for i in range(n):
        for j in range(n):
            j0 = random.randint(-10, 10)
            x0, y0 = i * cell + 10 + j0 // 2, j * cell + 10
            v = random.randint(150, 205)
            d.rounded_rectangle((x0, y0, x0 + cell - 22, y0 + cell - 22), 26, fill=grey(v))
            d.rounded_rectangle((x0 + 8, y0 + 8, x0 + cell - 40, y0 + cell - 44), 18, fill=grey(min(255, v + 25)))
    return im

def shade():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.ellipse((50, 40, 462, 440), fill=grey(235))                                # head/body
    d.rectangle((50, 240, 462, 420), fill=grey(235))
    for k in range(5):                                                           # wavy ragged bottom
        x = 50 + k * 82
        d.ellipse((x, 380, x + 82, 480), fill=grey(235) if k % 2 == 0 else (0, 0, 0, 0))
    d.ellipse((60, 60, 300, 260), fill=grey(255))                                # soft highlight
    im = im.filter(ImageFilter.GaussianBlur(2))
    return im

for name, fn in [("Tree.png", tree), ("Rock.png", rock), ("Mushroom.png", mushroom),
                 ("Log.png", log), ("Cobble.png", cobble), ("Shade.png", shade)]:
    save(fn(), name)
