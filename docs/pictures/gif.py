# Joins the pictures from the demo's tour into one GIF.
# Usage: python gif.py folder out.gif
import glob
import os
import sys

from PIL import Image

files = sorted(glob.glob(os.path.join(sys.argv[1], "*.png")))
frames = [Image.open(f).convert("RGB") for f in files]
times = [int(os.path.basename(f)[:-4].split("_")[1]) for f in files]

# One set of colours for every frame, so nothing flickers.
strip = Image.new("RGB", (frames[0].width, frames[0].height * len(frames)))
for i, frame in enumerate(frames):
    strip.paste(frame, (0, i * frame.height))
colours = strip.quantize(255, dither=Image.Dither.NONE)
frames = [f.quantize(palette=colours, dither=Image.Dither.NONE) for f in frames]
frames[0].save(sys.argv[2], save_all=True, append_images=frames[1:], duration=times, loop=0, optimize=False)
