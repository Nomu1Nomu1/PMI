"""Generator tombol UI siap pakai (teks tertanam).

Pakai:  python gen_buttons.py
Butuh:  pip install pillow numpy
Font :  LilitaOne.ttf (satu folder dengan script ini, lisensi OFL)

Ubah daftar BUTTONS di bawah untuk mengganti teks / warna / nama file.
Hasil ditulis ke folder ../ (satu tingkat di atas tools/).
"""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(os.path.join(HERE, ".."))
FONT = os.path.join(HERE, "LilitaOne.ttf")

W, H = 520, 132          # ukuran akhir tiap gambar (piksel)
BODY_H = 116             # tinggi badan tombol; sisanya = sisi tebal (lip)
RADIUS = 40
OUTLINE = 6
PRESS_DY = 10            # tombol turun saat ditekan
FONT_SIZE = 68
SS = 4                   # supersampling

# nama_file, teks, warna
BUTTONS = [
    ("btn_main",      "MAIN",       "green"),
    ("btn_quit",      "KELUAR",     "red"),
    ("btn_resume",    "LANJUT",     "green"),
    ("btn_restart",   "ULANG",      "amber"),
    ("btn_menu",      "MENU UTAMA", "red"),
    ("btn_playagain", "MAIN LAGI",  "green"),
    ("btn_retry",     "COBA LAGI",  "amber"),
]

# (atas, bawah, outline, lip)
PALETTES = {
    "green": {
        "normal":  ("#7DE650", "#3DB02D", "#1E4A14", "#2A7A1E"),
        "hover":   ("#A2F57A", "#58CC40", "#1E4A14", "#2F8A22"),
        "pressed": ("#5CBB3C", "#2F9626", "#1E4A14", "#2A7A1E"),
    },
    "red": {
        "normal":  ("#FF7A66", "#D8261C", "#5A0F0A", "#8E140E"),
        "hover":   ("#FF9886", "#EC3A2D", "#5A0F0A", "#A31A12"),
        "pressed": ("#DD5444", "#B81F16", "#5A0F0A", "#8E140E"),
    },
    "amber": {
        "normal":  ("#FFD65E", "#F29A1A", "#5A3205", "#9A5A0C"),
        "hover":   ("#FFE88A", "#FFB535", "#5A3205", "#AE6810"),
        "pressed": ("#E8B53F", "#D98410", "#5A3205", "#9A5A0C"),
    },
}


def hexc(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def vgrad(w, h, top, bot):
    t = np.linspace(0, 1, h)[:, None, None]
    arr = np.array(top, float) + (np.array(bot, float) - np.array(top, float)) * t
    return Image.fromarray(np.repeat(arr, w, axis=1).astype(np.uint8), "RGBA")


def rr_mask(w, h, box, r):
    m = Image.new("L", (w, h), 0)
    ImageDraw.Draw(m).rounded_rectangle(box, r, fill=255)
    return m


def draw_button(label, palette, state):
    top, bot, outline, lip = [hexc(c) for c in palette[state]]
    w, h = W * SS, H * SS
    r, ol = RADIUS * SS, OUTLINE * SS
    dy = PRESS_DY * SS if state == "pressed" else 0
    body_h = BODY_H * SS
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))

    # sisi tebal di bawah
    img.paste(Image.new("RGBA", (w, h), lip), (0, 0),
              rr_mask(w, h, (0, 14 * SS, w - 1, h - 1), r))
    # outline + badan
    img.paste(Image.new("RGBA", (w, h), outline), (0, 0),
              rr_mask(w, h, (0, dy, w - 1, dy + body_h - 1), r))
    inner = rr_mask(w, h, (ol, dy + ol, w - 1 - ol, dy + body_h - 1 - ol), r - ol)
    img.paste(vgrad(w, h, top, bot), (0, 0), inner)

    # kilap atas
    hl = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ImageDraw.Draw(hl).rounded_rectangle(
        (ol + 18 * SS, dy + ol + 8 * SS, w - 1 - ol - 18 * SS, dy + ol + 8 * SS + 28 * SS),
        14 * SS, fill=(255, 255, 255, 70))
    hl = Image.composite(hl, Image.new("RGBA", (w, h), (0, 0, 0, 0)), inner)
    img = Image.alpha_composite(img, hl)

    # teks: putih + outline gelap + bayangan
    font = ImageFont.truetype(FONT, FONT_SIZE * SS)
    d = ImageDraw.Draw(img)
    tw = d.textlength(label, font=font)
    x = (w - tw) / 2
    bb = d.textbbox((0, 0), label, font=font)
    th = bb[3] - bb[1]
    y = dy + (body_h - th) / 2 - bb[1] - 2 * SS
    d.text((x, y + 5 * SS), label, font=font, fill=(0, 0, 0, 90), stroke_width=6 * SS, stroke_fill=(0, 0, 0, 90))
    d.text((x, y), label, font=font, fill="white", stroke_width=6 * SS, stroke_fill="#1B1B1B")
    d.text((x, y), label, font=font, fill="white")

    return img.resize((W, H), Image.LANCZOS)


if __name__ == "__main__":
    for name, label, color in BUTTONS:
        for state in ("normal", "hover", "pressed"):
            draw_button(label, PALETTES[color], state).save(os.path.join(OUT, f"{name}_{state}.png"))
    print("selesai:", len(BUTTONS) * 3, "file ->", OUT)
