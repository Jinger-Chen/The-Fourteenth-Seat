from pathlib import Path

from PIL import Image, ImageDraw


HERE = Path(__file__).resolve().parent.parent
RESOLUTION = 6

# Each sign uses the same 12 × 16 writing area. An angular hoof trace and
# short chisel cuts recur in unrelated signs without assigning sound values.
SIGNS = {
    "arch": (((2, 4), (6, 1), (10, 4), (10, 10), (7, 14)), ((2, 9), (2, 12), (5, 15))),
    "hold": (((3, 2), (1, 7), (3, 13), (8, 15), (11, 11)), ((5, 3), (8, 6), (8, 9))),
    "leaf": (((1, 5), (5, 1), (9, 4), (8, 8), (11, 11)), ((2, 9), (4, 13), (7, 15))),
    "track": (((1, 3), (4, 6), (3, 10), (6, 14), (10, 13)), ((7, 2), (11, 6), (9, 9))),
    "brace": (((1, 6), (5, 8), (5, 12), (2, 15)), ((4, 2), (9, 2), (11, 6), (8, 10))),
    "threshold": (((2, 2), (2, 7), (6, 11), (9, 8), (9, 2)), ((7, 15), (11, 11))),
    "strike": (((3, 1), (1, 5), (4, 9), (9, 9), (11, 6)), ((6, 12), (9, 15), (11, 13))),
    "recess": (((2, 3), (5, 1), (9, 3), (11, 9), (7, 13)), ((2, 8), (5, 9), (5, 15))),
    "mirror": (((2, 2), (2, 6), (5, 9), (3, 13)), ((7, 1), (10, 4), (10, 10), (7, 15))),
    "ribbon": (((2, 1), (5, 4), (4, 8), (7, 11), (11, 9)), ((2, 12), (4, 15)), ((8, 2), (11, 4))),
    "volume": (((2, 2), (6, 4), (10, 2)), ((1, 6), (1, 10), (5, 14), (9, 12), (11, 7))),
    "absence": (((2, 6), (5, 2), (9, 2), (10, 6)), ((2, 10), (6, 10), (7, 14), (11, 15))),
    "notch": (((2, 2), (5, 5), (3, 8), (3, 11), (8, 15)), ((7, 2), (10, 1), (10, 6))),
    "countermark": (((2, 4), (6, 2), (10, 5), (9, 10), (6, 13)), ((2, 11), (3, 15))),
}


def canvas(width, height):
    return Image.new("L", (width * RESOLUTION, height * RESOLUTION))


def stroke(draw, path, width):
    points = [(round(x * RESOLUTION), round(y * RESOLUTION)) for x, y in path]
    pixels = round(width * RESOLUTION)
    draw.line(points, fill=255, width=pixels, joint="curve")


def export(alpha, name):
    rgba = Image.new("RGBA", alpha.size, color=(255, 255, 255, 0))
    rgba.putalpha(alpha)
    rgba.save(HERE / f"{name}.png")


def set_line(name, words, width, height, letter_width, letter_height, gap, word_gap, stroke_width):
    alpha = canvas(width, height)
    draw = ImageDraw.Draw(alpha)
    word_widths = [len(word) * letter_width + (len(word) - 1) * gap for word in words]
    total_width = sum(word_widths) + word_gap * (len(words) - 1)
    left = (width - total_width) / 2
    top = (height - letter_height) / 2

    for word, word_width in zip(words, word_widths):
        for offset, sign in enumerate(word):
            x = left + offset * (letter_width + gap)
            for path in SIGNS[sign]:
                stroke(draw, [(x + px * letter_width / 12, top + py * letter_height / 16)
                              for px, py in path], stroke_width)
        left += word_width + word_gap
    export(alpha, name)


def station_pictogram():
    alpha = canvas(100, 24)
    draw = ImageDraw.Draw(alpha)
    for center in (28, 72):
        # The base and frame repeat. The left side still has the attendant's hoof stamp.
        stroke(draw, [(center - 10, 18), (center - 7, 18), (center - 7, 9),
                      (center + 7, 9), (center + 7, 18), (center + 10, 18)], 1.6)
        stroke(draw, [(center - 11, 21), (center + 11, 21)], 1.5)
    stroke(draw, [(24, 3), (26, 1.7), (30, 1.7), (32, 3), (31, 5.8), (25, 5.8), (24, 3)], 1.45)
    stroke(draw, [(45, 13), (54, 13), (51, 10)], 1.6)
    stroke(draw, [(51, 16), (54, 13)], 1.6)
    export(alpha, "NoticeMeaning")


def main():
    set_line("CouncilName", [["arch", "brace", "volume", "hold", "countermark"]],
             110, 26, 16, 19, 4.3, 0, 1.65)
    set_line("GalleryName", [["arch", "leaf", "track", "threshold", "mirror"]],
             110, 26, 16, 19, 4.3, 0, 1.65)
    set_line("NoticeHeading", [["ribbon", "track", "hold", "strike"]],
             100, 27, 16.5, 20, 4.8, 0, 1.8)
    set_line("NoticeCode", [["volume", "notch", "countermark"]],
             48, 21, 11, 13, 5, 0, 1.5)
    set_line("NoticeLine", [["brace", "recess", "hold"], ["leaf", "track", "recess"],
                            ["threshold", "hold", "absence"]],
             180, 20, 13, 14, 3.5, 14, 1.5)
    station_pictogram()


if __name__ == "__main__":
    main()
